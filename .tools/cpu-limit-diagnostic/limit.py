"""独立 CPU 限频诊断。默认只显示说明，只有 record 会启动只读采样。"""
import argparse
import ctypes
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import subprocess
import sys
import time
from uuid import UUID, uuid4

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from build import BUILD, DOTNET, ROOT, environment
from analysis import CONTROL, analyze, closeout, document, intervals, joint, missing_signals, reference_from_run, require, summary

WORK = ROOT / 'outputs/cpu-limit/sessions'
APP = BUILD / 'bin/CpuLimitObserver/Release/net10.0/CpuLimitObserver.dll'
PYTHON = ROOT / '.tools/b52/5.2/python/bin/python.exe'


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest().upper()


def publish(path, data):
    # On Windows rename publishes a complete receipt and refuses an existing destination.
    temp = path.with_suffix(path.suffix + '.part')
    with temp.open('x', encoding='utf-8') as stream:
        json.dump(data, stream, ensure_ascii=False, indent=2, allow_nan=False)
    temp.rename(path)


def local(path):
    require(path.is_relative_to(ROOT) and path.resolve() == path and ':' not in str(path.relative_to(ROOT)),
            '诊断输入或输出路径超出工程或经过重定向')
    return path


def unused(uid):
    token = UUID(uid).hex
    package = CONTROL / 'packages' / token
    for path in (package / 'launch.once', package / 'launch-completion.json',
                 CONTROL / 'evidence/full-cpu-launch' / token, CONTROL / 'results' / token,
                 ROOT / 'outputs/cpu-gpu' / (uid + '.json'), ROOT / 'outputs/cpu-gpu/staging' / token):
        require(not os.path.lexists(local(path)), '包已使用或已出现启动记录')


def make_plan(session, candidate=None, reference=None):
    deps = [HERE / name for name in ('limit.py', 'analysis.py', 'build.py')]
    deps.append(ROOT / '.tools/cpu-wait-diagnostic/closeout.py')
    deps += [PYTHON, PYTHON.with_name('python313.dll'), PYTHON.with_name('python3.dll'), DOTNET,
             APP, APP.with_name('PerformanceTuner.Core.dll'), APP.with_suffix('.deps.json'),
             APP.with_suffix('.runtimeconfig.json')]
    hashes = {p.relative_to(ROOT).as_posix(): digest(local(p)) for p in deps}
    plan = dict(schema=1, diagnosticId=session, mode='watch' if candidate else 'probe', files=hashes,
                periodMs=1000, seconds=2100 if candidate else 5, formalEligible=False,
                launchMeasurement=False, changePower=False)
    if not candidate:
        require(not reference, '短检查不能绑定渲染对照')
        return plan
    path = CONTROL / 'packages' / UUID(candidate).hex / 'package.json'
    package = document(path)
    power = package['scope']['applyPl1']
    kind = closeout.measurement_kind(power)
    baseline = document(CONTROL / f'full{power}-input-baseline.json')
    base = closeout._guid(baseline['packageId'])
    require(base != candidate and baseline['schemaVersion'] == 1, '候选与基准必须独立')
    base_path = CONTROL / 'packages' / UUID(base).hex / 'package.json'
    original = document(base_path)
    for run, item in ((base, original), (candidate, package)):
        closeout._expect(item, '测量包', schemaVersion=4, packageId=run, status='prepared',
                         executed=False, inputKind='field_diagnostic')
        closeout._expect(item['scope'], '诊断范围', kind=kind, applyPl1=power, restorePl1=80,
                         operatingMode=1, profileIndex=0, load=True, warmups=4, scoring=3,
                         scenes=closeout.SCENES, formalEligible=False)
        unused(run)
    require(digest(base_path) == baseline['sha256'], '基准摘要变化')
    require(all(original[k] == package[k] for k in ('scope', 'runtime', 'files')), '两包输入不一致')
    files = package['files']
    names = {str(local(ROOT / x['path'])).casefold() for x in files}
    require(len(names) == len(files) > 0 and str(CONTROL / 'Start-GcuFullCpuMeasurement.ps1').casefold() in names,
            '候选输入为空、重复或缺少前台脚本')
    plan.update(runId=candidate, baselinePackageId=base, baselineSha256=baseline['sha256'],
                packageSha256=digest(path), inputCount=len(files), applyPl1=power, measurementKind=kind)
    if reference:
        plan['reference'] = reference_from_run(reference)
        require(plan['reference']['controls']['Applied']['pl1W'] == power, '同场景低功耗对照须使用相同功耗档位')
    return plan


def check_session(folder, approved):
    source = local(folder / 'plan.json')
    require(approved and digest(source) == approved.upper(), '本次计划摘要不符')
    plan = document(source)
    require(not os.path.lexists(folder / 'attempt.once'), '本次记录计划已使用')
    source_run = plan.get('reference', {}).get('runId')
    require(plan == make_plan(str(UUID(folder.name)), plan.get('runId'), source_run), '计划、程序、测量包或对照已变化')
    require(Path(sys.executable).resolve() == PYTHON and sys.flags.isolated and sys.flags.no_site
            and sys.dont_write_bytecode, '请使用工程 Python 和 -I -B -S')
    return plan


def compare_files(files, tick):
    start = tick()
    for item in files:
        require(digest(local(ROOT / item['path'])) == item['sha256'], '前后对照文件不匹配 ' + item['path'])
    return [start, tick()]


def check_ready(stream, now):
    last = stream['rows'][-2:]
    require(len(last) == 2 and all(joint(row) for row in last)
            and last[0]['index'] + 1 == last[1]['index'] and last[1]['end'] == stream['last']
            and 0 <= now - stream['last'] <= 2 * stream['frequency'],
            '最近两段采样缺失或过期，请勿启动测量。若已启动，等待测量前台自行恢复退出')


def watch(plan, process, folder, approved):
    run = plan['runId']
    token = UUID(run).hex
    front = CONTROL / 'evidence/full-cpu-launch' / token
    pkg = CONTROL / 'packages' / token / 'package.json'
    require(digest(pkg) == plan['packageSha256'], '候选摘要已变化')
    files = document(pkg)['files']
    clock = ctypes.WinDLL('kernel32.dll').QueryPerformanceCounter

    def tick():
        stamp = ctypes.c_int64()
        require(clock(ctypes.byref(stamp)), '无法取得单调时钟')
        return stamp.value

    # 记录器独立于测量前台，停止它不会打断控制程序的清理和条件恢复。
    def preview():
        raw = (folder / 'samples.jsonl').read_bytes().split(b'\n')[:-1]
        return intervals(raw, plan, approved, preview=True) if len(raw) >= 4 else None

    deadline = time.monotonic() + 15
    missing = ['samples']
    while time.monotonic() < deadline:
        require(process.poll() is None, '记录器已退出，请勿启动测量')
        stream = preview()
        if stream:
            missing = missing_signals(stream)
            if not missing:
                break
        time.sleep(.25)
    require(not missing, '缺少可用的采样信号，请勿启动测量 ' + ', '.join(missing))
    unused(run)
    pre = compare_files(files, tick)
    unused(run)
    require(process.poll() is None, '观察器已停止，请勿启动测量')
    stream = preview()
    require(stream, '未读到连续采样，请勿启动测量')
    current = tick()
    check_ready(stream, current)
    remaining = plan['seconds'] - (current - stream['first']) / stream['frequency']
    require(remaining >= 30 * 60, '剩余记录时间不足 30 分钟，请勿启动测量')
    publish(folder / 'before.json', pre)
    ready = time.monotonic()
    power = plan['applyPl1']
    print(f'已记录设置前的对照。剩余约 {int(remaining)} 秒。请立即在另一个普通权限窗口启动已获准的 {power} W 候选 {run}。'
          '120 秒内需观察到前台启动标记。', flush=True)
    next_check = ready + 1
    while True:
        launched = (front / 'launch-intent.json').is_file()
        now = time.monotonic()
        require(process.poll() is None and now <= ready + 120,
                '未及时观察到前台启动意图，请勿再启动。若已启动，请等待测量前台自行恢复退出')
        if launched or now >= next_check:
            stream = preview()
            require(stream, '采样中断，请勿启动测量。若已启动，请等待测量自行恢复退出')
            check_ready(stream, tick())
            next_check = now + 1
        if launched:
            break
        time.sleep(.25)
    while not (front / 'exit.json').is_file():
        require(process.poll() is None, '记录器已结束，请保留测量前台等待清理')
        time.sleep(1)
    # 前台独占写入 exit.json，等待句柄关闭后再读取。
    for attempt in range(10):
        try:
            receipt = document(front / 'exit.json')
            break
        except PermissionError:
            if attempt == 9:
                raise
            time.sleep(.1)
    status = closeout.review(ROOT, plan, receipt['exitCode'], power=power)
    publish(folder / 'measurement.json', status)
    require(status['measurementCompleted'] and status['recoveryObserved'] and not status['issues'],
            '原测量或恢复没有通过，保留采样并停止')
    post = compare_files(files, tick)
    publish(folder / 'after.json', post)
    time.sleep(2)


def record(folder, approved):
    plan = check_session(folder, approved)
    require(os.name == 'nt' and not ctypes.windll.shell32.IsUserAnAdmin(), '只在普通权限 Windows 前台采样')
    publish(folder / 'attempt.once', dict(startedUtc=datetime.now(timezone.utc).isoformat(), digest=approved))
    env = environment(local(folder / 'env'))
    args = [DOTNET, APP, '--read-only', plan['mode'], plan['diagnosticId'], approved]
    raw = folder / 'samples.jsonl'
    with raw.open('xb') as output, (folder / 'stderr.txt').open('xb') as errors:
        with subprocess.Popen(args, cwd=ROOT, env=env, stdin=subprocess.PIPE, stdout=output, stderr=errors) as proc:
            try:
                if plan['mode'] == 'watch':
                    watch(plan, proc, folder, approved)
                else:
                    proc.wait(timeout=20)
            finally:
                if proc.poll() is None:
                    try:
                        proc.communicate(b'stop\n', timeout=10)
                    except subprocess.TimeoutExpired:
                        # 只收尾本次创建的只读记录器，独立测量前台继续负责恢复。
                        proc.kill()
                        proc.wait()
                        raise
    require(proc.returncode == 0 and not (folder / 'stderr.txt').stat().st_size, '采样异常，保留原始输出')
    stream = intervals(raw.read_bytes().splitlines(), plan, approved)
    report = dict(diagnosticId=plan['diagnosticId'], mode=plan['mode'], samplesSha256=digest(raw),
                  planSha256=approved, openErrors=stream['openErrors'], energyOpenError=stream['energyOpenError'],
                  gapIndices=stream['gaps'], unavailableEnergyIndices=stream['unavailableEnergyIndices'],
                  formalEligible=False)
    if plan['mode'] == 'probe':
        report['capabilities'] = summary(stream['rows'], stream['first'], stream['last'])
        report['missingSignals'] = missing_signals(stream)
        report['coreSignalsAvailable'] = not report['missingSignals']
    else:
        checks = [document(folder / name) for name in ('before.json', 'after.json')]
        report.update(analyze(plan['runId'], plan, stream, checks, plan.get('reference')))
    publish(folder / 'report.json', report)
    return report


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest='command')
    prepare = commands.add_parser('prepare', help='只生成独立计划，默认是五秒可用性检查')
    prepare.add_argument('--candidate', type=UUID, help='绑定未使用的完整游戏模式 60 W 或 75 W 候选')
    prepare.add_argument('--reference', type=UUID, help='绑定同功耗档位的完整运行作低功耗对照')
    replay = commands.add_parser('replay', help='只读复算历史完整游戏模式 60 W 或 75 W 记录')
    replay.add_argument('run', type=UUID)
    replay.add_argument('--reference', type=UUID, help='以已通过的同档完整记录作同场景对照')
    active = commands.add_parser('record', help='仅在另行确认实机范围后使用')
    active.add_argument('session', type=UUID)
    active.add_argument('--approved-plan', required=True)
    args = parser.parse_args(argv)
    if args.command == 'replay':
        result = analyze(str(args.run), reference=reference_from_run(str(args.reference)) if args.reference else None)
    elif args.command == 'prepare':
        session = uuid4()
        plan = make_plan(str(session), str(args.candidate) if args.candidate else None,
                         str(args.reference) if args.reference else None)
        folder = local(WORK / session.hex)
        folder.mkdir(parents=True)
        publish(folder / 'plan.json', plan)
        result = dict(session=str(session), mode=plan['mode'], sha256=digest(folder / 'plan.json'),
                      seconds=plan['seconds'], path=str(folder / 'plan.json'), recorded=False)
    elif args.command == 'record':
        result = record(local(WORK / args.session.hex), args.approved_plan.upper())
    else:
        parser.print_help()
        return
    print(json.dumps(result, ensure_ascii=False, indent=2, allow_nan=False))


if __name__ == '__main__':
    try:
        main()
    except (OSError, ValueError, TypeError, KeyError, IndexError, AttributeError, subprocess.TimeoutExpired) as exc:
        raise SystemExit(f'诊断未完成，已保留现有记录。{exc}') from exc
