"""单次游戏 60 W 温控线程 Highest 诊断，默认只核验本轮文件。"""

import argparse
import ctypes
import hashlib
import json
from pathlib import Path
import sys
from uuid import UUID

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
SHARED = ROOT / '.tools/cpu-wait-diagnostic'
sys.path.insert(0, str(SHARED))
import priority_trace as trace
from diagnostic import digest, publish, read, require
from priority_trace import local, recorder

SOLO = ROOT / 'outputs/cpu-priority/solo-20261213'
IDS_FILE = SOLO / 'ids.json'
IDS_SHA = '481AAC7A739380EA34AAB01D4D71A514DA1345F59749D3E3304837F85A0064FB'
CPU = ROOT / '.build/pri60/pair-20261212/diagnostic/CpuCalibration.dll'
FRONT = HERE / 'Invoke-Priority60.ps1'
PURPOSE = 'standalone_highest_60w'


def identity():
    require(digest(local(IDS_FILE)) == IDS_SHA, '本次独立诊断编号清单已变更')
    ids = read(IDS_FILE)
    return ids, local(ROOT / '.tools/wd' / UUID(ids['diagnosticId']).hex)


def build_plan(*, completed=False, recording=False):
    ids, work = identity()
    proof = local(SOLO / 'diagnostic-verified.json')
    verified = read(proof)
    pointer = local(SOLO / 'diagnostic-baseline.json')
    expected_cpu = digest(local(CPU))
    trace.closeout._expect(verified, '独立候选', schemaVersion=1, status='verified', executed=False,
                           packageId=ids['candidate'], baselinePackageId=ids['baseline'], variant='diagnostic',
                           calibration=str(CPU.relative_to(ROOT)), calibrationSha256=expected_cpu,
                           applyPl1=60, measurementKind='cpu_gaming60_4w3s_v1')
    trace.closeout._expect(read(pointer), '独立基准', schemaVersion=1, packageId=ids['baseline'],
                           sha256=verified['baselineSha256'])
    files, packages = {}, {}
    for role, key in [('baseline', 'baselineSha256'), ('candidate', 'sha256')]:
        code = ids[role]
        token = UUID(code).hex
        folder = trace.CONTROL / 'packages' / token
        path = local(folder / 'package.json')
        raw = path.read_bytes()
        require(hashlib.sha256(raw).hexdigest().upper() == verified[key], '包文件摘要不符')
        files[path.relative_to(ROOT).as_posix()] = verified[key]
        package = packages[role] = json.loads(raw)
        trace.closeout._expect(package, role, schemaVersion=4, packageId=code, status='prepared',
                               executed=False, inputKind='field_diagnostic')
        if completed and role == 'candidate':
            continue
        for p in (folder / 'launch.once', folder / 'launch-completion.json', trace.CONTROL / 'results' / token,
                  trace.CONTROL / 'evidence/full-cpu-launch' / token, ROOT / f'outputs/cpu-gpu/{code}.json',
                  ROOT / 'outputs/cpu-gpu/staging' / token):
            require(not local(p).exists(), f'独立基准或候选已有使用记录：{p.name}')
    if not (completed or recording):
        require(not any((work / name).exists() for name in trace.USED), '本次记录已使用或存在残留')
    candidate, baseline = packages['candidate'], packages['baseline']
    trace.closeout._expect(candidate, '独立输入', scope=baseline['scope'], runtime=baseline['runtime'],
                           files=baseline['files'])
    trace.closeout._expect(candidate['scope'], '本轮范围', kind='cpu_gaming60_4w3s_v1', applyPl1=60,
                           restorePl1=80, operatingMode=1, profileIndex=0, load=True, warmups=4, scoring=3,
                           scenes=['monster', 'junkshop', 'classroom'], formalEligible=False)
    require(len(candidate['files']) == verified['inputCount'], '核验回执与包的输入数量不一致')
    for item in candidate['files']:
        rel = Path(item['path']).as_posix()
        needed = rel.startswith(('.tools/dotnet/', '.tools/gcu-', '.tools/cpu-highest-60/',
                                 '.build/pri60/', 'outputs/cpu-priority/'))
        if needed or not (completed or recording):
            require(digest(local(ROOT / rel)) == item['sha256'], f'测量输入变化：{rel}')
        if needed:
            files[rel] = item['sha256']
    for path in (CPU, FRONT, HERE / 'PriorityPackage.ps1', IDS_FILE):
        require(path.relative_to(ROOT).as_posix() in files, f'新测量包缺少 {path.name}')
    for path in (Path(__file__), HERE / 'Start-PriorityRecorder.ps1', SHARED / 'priority_trace.py',
                 SHARED / 'diagnostic.py', SHARED / 'closeout.py', SHARED / 'export_wait.py', recorder.PROFILE,
                 ROOT / '.tools/cpu-wait-analysis/analyze.py', ROOT / 'Archive/Old-20261201/inventory.ndjson',
                 recorder.PYTHON, recorder.PYTHON.with_name('python3.dll'), recorder.PYTHON.with_name('python313.dll'),
                 pointer, proof, *(ROOT / '.build/wde/bin').iterdir()):
        files[path.relative_to(ROOT).as_posix()] = digest(local(path))
    instance = 'WD_' + UUID(ids['diagnosticId']).hex
    sessions = dict(system=f'WPR_initiated_{instance}_WPR System Collector',
                    clr=f'WPR_initiated_{instance}_Codex Wait CLR')
    return dict(schemaVersion=2, purpose=PURPOSE, variant='diagnostic', diagnosticId=ids['diagnosticId'],
                runId=ids['candidate'], packageSha256=verified['sha256'], baselinePackageId=ids['baseline'],
                baselineSha256=verified['baselineSha256'], calibration=verified['calibration'],
                calibrationSha256=expected_cpu, measurementInputs=verified['inputCount'], scope=candidate['scope'],
                appliedPl1=60, runtimeVersion='10.0.15', wprInstance=instance, sessions=sessions,
                trackSeconds=trace.SECONDS, rawBudgetBytes=trace.RAW, reserveBytes=trace.RESERVE,
                maximumUacPrompts=2, formalEligible=False, files=dict(sorted(files.items())))


def check_plan(work, action):
    raw = local(work / 'plan.json').read_bytes()
    expected = hashlib.sha256(raw).hexdigest().upper()
    require(expected == local(work / 'plan.sha256').read_text('ascii').strip(), '记录计划原始摘要不符')
    plan = build_plan(completed=action == 'review', recording=action == 'record')
    require(raw.replace(b'\r\n', b'\n') == json.dumps(plan, ensure_ascii=False, indent=2).encode(),
            '独立计划、程序、依赖或预算已改变')
    return plan, expected


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', nargs='?', default='check', choices=('check', 'run', 'record', 'cancel', 'review'))
    parser.add_argument('--variant', choices=('diagnostic',), default='diagnostic')
    parser.add_argument('--approved-plan')
    args = parser.parse_args(argv)
    require(Path(sys.executable) == recorder.PYTHON and sys.flags.isolated and sys.flags.no_site
            and sys.dont_write_bytecode, '请使用工程 Python 和 -I -B -S')
    ids, work = identity()
    if args.action == 'cancel':
        intent = read(local(work / 'intent.json'))
        trace.closeout._expect(intent, '取消目标', diagnosticId=ids['diagnosticId'], runId=ids['candidate'],
                               variant='diagnostic', packageSha256=read(local(SOLO / 'diagnostic-verified.json'))['sha256'])
        require(not (work / 'closeout.json').exists(), '本轮已结束')
        (work / 'cancel.request').touch(exist_ok=False)
        print('已请求正常停止。请拒绝待处理的提权提示，并等待前台自然退出。')
        return 0
    plan, expected = check_plan(work, args.action)
    if args.action == 'check':
        print(json.dumps(dict(purpose=PURPOSE, variant=plan['variant'], runId=plan['runId'],
                              diagnosticId=plan['diagnosticId'], planSha256=expected, inputs=plan['measurementInputs'],
                              files=len(plan['files']), trackSeconds=plan['trackSeconds'], executed=False), indent=2))
        return 0
    trace.configure(plan)
    if args.action == 'review':
        return recorder.review_trace(expected)
    require(args.approved_plan == expected, '需要本轮确认的独立计划摘要')
    approval = read(local(work / 'authorization.json'))
    trace.check_approval(plan, expected, approval)
    trace.closeout._expect(approval, '独立诊断授权', purpose=PURPOSE, appliedPl1=60, restorePl1=80)
    elevated = bool(ctypes.windll.shell32.IsUserAnAdmin())
    require(elevated == (args.action == 'record'), '前台使用普通权限，只有记录器子进程使用管理员权限')
    if elevated:
        trace.closeout._expect(read(local(work / 'intent.json')), '记录请求', variant='diagnostic',
                               packageSha256=plan['packageSha256'], wprInstance=plan['wprInstance'])
        return recorder.record(expected)
    # The shared coordinator starts its two children from these paths in this process only.
    trace.HERE, trace.FRONT = HERE, FRONT
    return trace.run_once(plan, expected, None)


if __name__ == '__main__':
    try:
        sys.exit(main())
    except trace.ERRORS as error:
        sys.exit(f'独立诊断未确认完成，请保留原件。{error}')
