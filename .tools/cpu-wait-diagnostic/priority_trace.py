"""两版完整 60 W 的单次调度记录。默认只检查工程文件。"""

import argparse
import ctypes
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import shutil
import subprocess
import sys
import time
from uuid import UUID, uuid5

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import closeout
import diagnostic as recorder
from diagnostic import digest, publish, read, require

ROOT = HERE.parents[1]
PAIR = ROOT / 'outputs/cpu-priority/pair-20261212'
INDEX_SHA = '5B96B4D9DF1509C708E0D7B3B1FF932C8BD166CB4DE2AB8AA48A49249412BCE8'
CONTROL = ROOT / '.tools/gcu-pl1-control'
FRONT = ROOT / '.tools/cpu-priority-diagnostic/Invoke-Priority60.ps1'
SECONDS = 1500
GIB = 1024**3
RAW, RESERVE = 3 * GIB, 4 * GIB
COOLDOWN = 600
VARIANTS = ('control', 'diagnostic')
USED = ('intent.json', 'output', 'raw', 'recorder.once', 'ready.json', 'cancel.request',
        'stop.request', 'stopping.json', 'recorder.json', 'analysis', 'closeout.json', 'review')
ERRORS = (OSError, ValueError, KeyError, TypeError, AttributeError, IndexError)


def local(path):
    require(path.is_relative_to(ROOT) and path.resolve() == path, f'工程内路径不符：{path.name}')
    return path


def identity(variant):
    require(variant in VARIANTS and digest(local(PAIR / 'artifact-index.json')) == INDEX_SHA,
            '版本或本轮封存索引不符')
    index = read(PAIR / 'artifact-index.json')['files']
    receipt = local(PAIR / f'{variant}-verified.json')
    require(digest(receipt) == index[receipt.relative_to(ROOT).as_posix()]['sha256'], '候选核验回执变化')
    verified = read(receipt)
    run = UUID(verified['packageId'])
    diag = uuid5(run, 'priority-trace-20261212')
    return local(ROOT / '.tools/wd' / diag.hex), diag, verified


def build_plan(variant, *, completed=False, recording=False, all_inputs=True):
    folder, diag, verified = identity(variant)
    run = UUID(verified['packageId'])
    baseline = UUID(verified['baselinePackageId'])
    pointer = local(PAIR / f'{variant}-baseline.json')
    cpu = ROOT / '.build/pri60/pair-20261212' / variant / 'CpuCalibration.dll'
    require(verified['variant'] == variant and verified['calibration'] == str(cpu.relative_to(ROOT))
            and verified['calibrationSha256'] == digest(local(cpu)) and run != baseline
            and read(pointer) == dict(schemaVersion=1, packageId=str(baseline), sha256=verified['baselineSha256']),
            '程序或独立基准与已验收版本不符')
    files = {}
    for key, expected in [(run, verified['sha256']), (baseline, verified['baselineSha256'])]:
        directory = CONTROL / 'packages' / key.hex
        file = local(directory / 'package.json')
        require(digest(file) == expected, f'包摘要不符：{key}')
        files[file.relative_to(ROOT).as_posix()] = expected
        if completed and key == run:
            continue
        for entry in (directory / 'launch.once', directory / 'launch-completion.json',
                      CONTROL / 'evidence/full-cpu-launch' / key.hex, CONTROL / 'results' / key.hex,
                      ROOT / f'outputs/cpu-gpu/{key}.json', ROOT / 'outputs/cpu-gpu/staging' / key.hex):
            require(not local(entry).exists(), f'基准或候选已有使用痕迹：{entry}')
    if not completed and not recording:
        require(not any((folder / name).exists() for name in USED), '本次跟踪已使用或存在残留')
    # Both package digests were pinned by the four-package acceptance; the candidate lists the shared inputs.
    package = read(CONTROL / 'packages' / run.hex / 'package.json')
    for entry in package['files']:
        relative = Path(entry['path']).as_posix()
        needed = relative.startswith(('.tools/dotnet/', '.tools/gcu-', '.tools/cpu-priority-diagnostic/',
                                      '.build/pri60/', 'outputs/cpu-priority/'))
        if all_inputs or needed:
            require(digest(local(ROOT / relative)) == entry['sha256'], f'测量输入变化：{relative}')
        if needed:
            files[relative] = entry['sha256']
    for path in [Path(__file__), HERE / 'Start-PriorityRecorder.ps1', recorder.PROFILE,
                 HERE / 'diagnostic.py', HERE / 'closeout.py', HERE / 'export_wait.py',
                 ROOT / '.tools/cpu-wait-analysis/analyze.py', ROOT / 'Archive/Old-20261201/inventory.ndjson',
                 recorder.PYTHON, recorder.PYTHON.with_name('python3.dll'), recorder.PYTHON.with_name('python313.dll'),
                 PAIR / 'artifact-index.json', PAIR / f'{variant}-verified.json', pointer,
                 *(ROOT / '.build/wde/bin').iterdir()]:
        files[path.relative_to(ROOT).as_posix()] = digest(local(path))
    instance = 'WD_' + diag.hex
    sessions = dict(system=f'WPR_initiated_{instance}_WPR System Collector',
                    clr=f'WPR_initiated_{instance}_Codex Wait CLR')
    return dict(schemaVersion=2, purpose='priority_60w_pair', variant=variant, diagnosticId=str(diag),
                runId=str(run), packageSha256=verified['sha256'], baselinePackageId=str(baseline),
                baselineSha256=verified['baselineSha256'], calibration=verified['calibration'],
                calibrationSha256=verified['calibrationSha256'], measurementInputs=len(package['files']),
                appliedPl1=60, scope=package['scope'], wprInstance=instance, sessions=sessions,
                runtimeVersion='10.0.15', trackSeconds=SECONDS, rawBudgetBytes=RAW, reserveBytes=RESERVE,
                maximumUacPrompts=2, minimumCooldownSeconds=COOLDOWN, formalEligible=False,
                files=dict(sorted(files.items())))


def check_plan(variant, *, completed=False, recording=False):
    plan = build_plan(variant, completed=completed, recording=recording, all_inputs=not (completed or recording))
    folder = ROOT / '.tools/wd' / UUID(plan['diagnosticId']).hex
    data = local(folder / 'plan.json').read_bytes()
    expected = hashlib.sha256(data).hexdigest().upper()
    require(expected == local(folder / 'plan.sha256').read_text('ascii').strip()
            and data.replace(b'\r\n', b'\n') == json.dumps(plan, ensure_ascii=False, indent=2).encode(),
            '本轮清单摘要、版本、输入或预算不匹配')
    return plan, expected


def configure(plan):
    # Each invocation owns one recorder process. Leave the consumed diagnostic and its source files intact.
    recorder.DIAG, recorder.RUN = UUID(plan['diagnosticId']), UUID(plan['runId'])
    recorder.WORK = ROOT / '.tools/wd' / recorder.DIAG.hex
    recorder.LAUNCH = CONTROL / 'evidence/full-cpu-launch' / recorder.RUN.hex
    recorder.RESULT = CONTROL / 'results' / recorder.RUN.hex
    recorder.PACKAGE = CONTROL / 'packages' / recorder.RUN.hex
    recorder.CPU = ROOT / plan['calibration']
    recorder.INSTANCE, recorder.SESSIONS = plan['wprInstance'], plan['sessions']
    recorder.SECONDS, recorder.RAW_LIMIT, recorder.RESERVE = SECONDS, RAW, RESERVE


def check_approval(plan, expected, approval):
    closeout._expect(approval, '本轮单次现场确认', variant=plan['variant'], diagnosticId=plan['diagnosticId'],
                     runId=plan['runId'], wprInstance=plan['wprInstance'], planSha256=expected,
                     packageSha256=plan['packageSha256'], one60wRunWithSystemTrace=True,
                     approvalByUser=True, conditionsConfirmed=True, maximumUacPrompts=2, trackBudgetSeconds=SECONDS,
                     systemWideWindowsTrace=True, serviceMaySaveOfficialProfileAndLogsOnSystemDrive=True,
                     maximumMeasurementAttempts=1, retryAllowed=False, allow75W=False, allowGpu=False)


def check_priority(trace, variant):
    for suite in trace['suites']:
        if variant == 'diagnostic':
            row = suite.get('safetyPriority')
            closeout._expect(row, '温控优先级', original='aboveNormal', requested='highest',
                             applied='highest', restored='aboveNormal')
            require(row.get('applyError') is None and row.get('restoreError') is None, '提级或恢复有误')
        else:
            require('safetyPriority' not in suite, '普通版出现诊断优先级记录')
        for scene in suite['scenes']:
            closeout._expect(scene, '场景渲染配置', deviceType='CPU', deviceCpuThreads=12, systemCpuThreads=12)


def measurement_review(plan, exit_code):
    result = closeout.review(ROOT, plan, exit_code)
    if not result.get('captureId'):
        return result
    launch = CONTROL / 'evidence/full-cpu-launch' / UUID(plan['runId']).hex
    try:
        for name in ('launch-intent.json', 'exit.json', 'verification.json'):
            receipt = read(local(launch / name))
            closeout._expect(receipt, name, variant=plan['variant'])
        closeout._expect(receipt, '前台程序', calibration=plan['calibration'], calibrationSha256=plan['calibrationSha256'])
        manifest = ROOT / '.tools/blender/results' / ('blender-cpu-stage-' + UUID(result['captureId']).hex)
        data = local(manifest / 'blender-open-data-manifest.json').read_bytes()
        require(hashlib.sha256(data).hexdigest().upper() == result['manifestSha256'], '采集清单已变化')
        trace = json.loads(data)['captureTrace']
        check_priority(trace, plan['variant'])
        first = trace['suites'][0]['temperatureChecks'][0]
        require(first['ok'] is True and type(first['temperatureCelsius']) is int, '首个原始温度读数无效')
        result['firstTemperatureC'] = first['temperatureCelsius']
        result['exitUtc'] = read(launch / 'exit.json')['atUtc']
        result['variantConfirmed'] = True
    except ERRORS as exc:
        result['issues'].append(f'版本和场景核对失败：{exc}')
    return result


def trace_evidence(folder, plan, expected):
    import export_wait

    state = read(local(folder / 'recorder.json'))
    closeout._expect(state, '记录器收尾', diagnosticId=plan['diagnosticId'], runId=plan['runId'],
                     wprInstance=plan['wprInstance'], started=True, stopped=True, idle=True,
                     cancelAttempted=False, issues=[])
    clock_bytes = local(folder / export_wait.CLOCK_FILE).read_bytes()
    clock_sha = hashlib.sha256(clock_bytes).hexdigest().upper()
    closeout._expect(read(local(folder / 'ready.json')), '记录器就绪', diagnosticId=plan['diagnosticId'],
                     runId=plan['runId'], wprInstance=plan['wprInstance'], planSha256=expected, clocksSha256=clock_sha)
    clocks = json.loads(clock_bytes)
    paths = export_wait.verified_etls(folder, read(local(folder / export_wait.ETL_FILE)), plan['runId'], {})
    require(clocks['ready'] is True and clocks['runId'] == plan['runId'] and len(clocks['sessions']) == 2
            and {row['role'] for row in clocks['sessions']} == {'system', 'clr'}
            and clocks['timestampSource'] == 'System.Diagnostics.Stopwatch' and clocks['timestampFrequency'] > 0
            and clocks['runtimeVersion'] == plan['runtimeVersion'],
            '记录会话与测量不匹配')
    for row in clocks['sessions']:
        role = row['role']
        require(row['ready'] is True and row['clock'] == 'qpc' and row['clientContext'] == 1
                and row['sessionName'] == row['requestedName'] == plan['sessions'][role]
                and Path(row['logFileName']) == paths[role], '会话与记录文件不匹配')
    return dict(recorderReason=state['reason'], recorderSha256=digest(folder / 'recorder.json'),
                clocksSha256=clock_sha, etlInputsSha256=digest(folder / export_wait.ETL_FILE))


def require_control(now):
    plan, expected = check_plan('control', completed=True)
    folder = ROOT / '.tools/wd' / UUID(plan['diagnosticId']).hex
    check_approval(plan, expected, read(local(folder / 'authorization.json')))
    summary = read(local(folder / 'closeout.json'))
    closeout._expect(summary, '普通版收尾', variant='control', runId=plan['runId'], planSha256=expected,
                     diagnosticId=plan['diagnosticId'], wprInstance=plan['wprInstance'], issues=[],
                     wrapperExit=0, recorderExit=0, cancelRequested=False, historyAllowedAfter=True,
                     completed=True, recorderReason='frontend_stop')
    result = measurement_review(plan, 0)
    closeout._expect(result, '普通版原件', status='diagnostic_completed', measurementCompleted=True,
                     cleanupConfirmed=True, recoveryObserved=True, issues=[], variantConfirmed=True)
    require(result == summary['measurement'] and result['firstTemperatureC'] <= 70, '普通版原件或起温不符合对照条件')
    require((now - datetime.fromisoformat(result['exitUtc'])).total_seconds() >= COOLDOWN,
            '普通版完整退出后尚不足 10 分钟')
    closeout._expect(summary, '普通版跟踪', **trace_evidence(folder, plan, expected))
    return result['firstTemperatureC']


def run_once(plan, expected, control_temperature):
    work = recorder.WORK
    free = shutil.disk_usage(work).free
    require(free >= RAW + RESERVE, '本次记录至少需要 7 GiB 可用空间')
    (work / 'output').mkdir()
    os.environ.update(recorder.isolated_env(work / 'frontend-env'))
    publish(work / 'intent.json', recorder.stamp(planSha256=expected, variant=plan['variant'],
            packageSha256=plan['packageSha256'], freeBytes=free))
    ps = [recorder.PWSH, '-NoProfile', '-NonInteractive', '-File']
    result = recorder.stamp(variant=plan['variant'], planSha256=expected, issues=[], completed=False,
                            wrapperExit=None, recorderExit=None, historyAllowedAfter=None, formalEligible=False,
                            stopReason='before_measurement', cancelRequested=False)
    child = wrapper = None
    try:
        recorder.history('history-before')
        require(not (work / 'cancel.request').exists(), '已在记录前请求取消')
        print('正在启动本次记录器，请保持前台打开。', flush=True)
        child = subprocess.Popen([*ps, HERE / 'Start-PriorityRecorder.ps1', '-Variant', plan['variant'],
                                  '-ApprovedPlan', expected], cwd=ROOT, creationflags=subprocess.CREATE_NO_WINDOW)
        deadline = recorder.await_recorder(child, expected)
        print('系统和 .NET 记录已就绪，进入本版 60 W 核验。', flush=True)
        wrapper = subprocess.Popen([*ps, FRONT, '-Variant', plan['variant'], '-PackageId', plan['runId'],
                                    '-ExpectedSha256', plan['packageSha256'], '-Start'],
                                   cwd=ROOT, creationflags=subprocess.CREATE_NO_WINDOW)
        result['stopReason'], result['cancelRequested'] = recorder.monitor(plan, child, wrapper, deadline)
    except (*ERRORS, KeyboardInterrupt) as exc:
        result['issues'].append(str(exc) or '前台中断')
        result['stopReason'] = 'frontend_error'
    finally:
        try:
            (work / 'stop.request').touch(exist_ok=True)
        except OSError as exc:
            result['issues'].append(str(exc))
        if wrapper is not None:
            if result['issues'] and not result['cancelRequested']:
                try:
                    while wrapper.poll() is None and not (recorder.LAUNCH / 'exit.json').exists():
                        if recorder.send_cancel(plan):
                            result['cancelRequested'] = True
                            break
                        time.sleep(0.1)
                except ERRORS as exc:
                    result['issues'].append(f'取消未确认，继续等待退出。{exc}')
            result['wrapperExit'] = wrapper.wait()
        if child is not None:
            result['recorderExit'] = child.wait()
    if result['recorderExit'] == 0:
        try:
            result.update(trace_evidence(work, plan, expected))
            require(result['recorderReason'] == 'frontend_stop', '记录器到达时间、容量或空间限制')
        except ERRORS as exc:
            result['issues'].append(f'跟踪收尾未通过。{exc}')
    if wrapper is not None:
        measurement = result['measurement'] = measurement_review(plan, result['wrapperExit'])
        try:
            recorder.history('history-after')
            result['historyAllowedAfter'] = True
        except ERRORS as exc:
            result['issues'].append(f'事后历史未通过。{exc}')
        if control_temperature is not None and 'firstTemperatureC' in measurement:
            first = measurement['firstTemperatureC']
            result['initialTemperaturesComparable'] = first <= 70 and abs(first - control_temperature) <= 3
        result['completed'] = (not result['issues'] and result['recorderExit'] == result['wrapperExit'] == 0
                and result['stopReason'] in ('worker_returned', 'wrapper_exited') and not result['cancelRequested']
                and not (work / 'cancel.request').exists() and not measurement['issues']
                and measurement.get('variantConfirmed') is True and measurement['measurementCompleted']
                and measurement['cleanupConfirmed'] and measurement['recoveryObserved'])
    result['finishedUtc'] = datetime.now(timezone.utc).isoformat()
    publish(work / 'closeout.json', result)
    print(json.dumps(result, ensure_ascii=False, indent=2))
    return 0 if result['completed'] else 1


def main(argv=None):
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', nargs='?', default='check', choices=('check', 'run', 'record', 'cancel', 'review'))
    parser.add_argument('--variant', required=True, choices=VARIANTS)
    parser.add_argument('--approved-plan')
    args = parser.parse_args(argv)
    require(Path(sys.executable) == recorder.PYTHON and sys.flags.isolated and sys.flags.no_site
            and sys.dont_write_bytecode, '请使用工程 Python 和 -I -B -S')
    if args.action == 'cancel':
        folder, diag, verified = identity(args.variant)
        intent = read(local(folder / 'intent.json'))
        closeout._expect(intent, '取消目标', diagnosticId=str(diag), variant=args.variant,
                         runId=verified['packageId'], packageSha256=verified['sha256'])
        require(not (folder / 'closeout.json').exists(), '本次已经结束')
        (folder / 'cancel.request').touch(exist_ok=False)
        print('已请求正常停止。请拒绝尚未处理的提权提示，等待前台退出。')
        return 0
    plan, expected = check_plan(args.variant, completed=args.action == 'review', recording=args.action == 'record')
    if args.action == 'check':
        print(json.dumps(dict(variant=args.variant, runId=plan['runId'], diagnosticId=plan['diagnosticId'],
                              planSha256=expected, inputs=plan['measurementInputs'], files=len(plan['files']),
                              trackSeconds=SECONDS, executed=False), indent=2))
        return 0
    configure(plan)
    if args.action == 'review':
        return recorder.review_trace(expected)
    require(args.approved_plan == expected, '需要本版已确认的计划摘要')
    check_approval(plan, expected, read(local(recorder.WORK / 'authorization.json')))
    elevated = bool(ctypes.windll.shell32.IsUserAnAdmin())
    require(elevated == (args.action == 'record'), '普通权限前台启动，只有记录器子进程使用管理员权限')
    if elevated:
        intent = read(local(recorder.WORK / 'intent.json'))
        closeout._expect(intent, '记录请求', variant=args.variant, packageSha256=plan['packageSha256'],
                         wprInstance=plan['wprInstance'])
        return recorder.record(expected)
    first = require_control(datetime.now(timezone.utc)) if args.variant == 'diagnostic' else None
    return run_once(plan, expected, first)


if __name__ == '__main__':
    try:
        sys.exit(main())
    except ERRORS as error:
        sys.exit(f'本轮未确认完成。请保留原件。{error}')
