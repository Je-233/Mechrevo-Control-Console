"""一次性 60 W 负载调度诊断。默认仅检查已准备的文件。"""

import argparse
import ctypes
from datetime import datetime, timezone
import hashlib
import json
import os
from pathlib import Path
import re
import shutil
import subprocess
import sys
import time
from uuid import UUID

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
DIAG = UUID('49ec55b3-bc6d-4426-8862-0058e508f0a2')
RUN = UUID('95f00a6c-57f7-4313-b616-3210541e4511')
WORK = ROOT / '.tools/wd' / DIAG.hex
CONTROL = ROOT / '.tools/gcu-pl1-control'
PACKAGE = CONTROL / 'packages' / RUN.hex
LAUNCH = CONTROL / 'evidence/full-cpu-launch' / RUN.hex
RESULT = CONTROL / 'results' / RUN.hex
DOTNET = ROOT / '.tools/dotnet/dotnet.exe'
CPU = ROOT / '.build/pf/bin/CpuCalibration/Release/net10.0/CpuCalibration.dll'
PYTHON = ROOT / '.tools/b52/5.2/python/bin/python.exe'
PWSH = Path(r'C:\Program Files\PowerShell\7\pwsh.exe')
WPR = Path(r'C:\Windows\System32\wpr.exe')
PROFILE = HERE / 'Wait60.wprp'
INSTANCE = 'WD_' + DIAG.hex
SESSIONS = {role: f'WPR_initiated_{INSTANCE}_{name}' for role, name in
            [('system', 'WPR System Collector'), ('clr', 'Codex Wait CLR')]}
SECONDS = 600
RAW_LIMIT = 2 * 1024**3
RESERVE = 3 * 1024**3


def require(ok, message):
    if not ok:
        raise ValueError(message)


def digest(path):
    with path.open('rb') as f:
        return hashlib.file_digest(f, 'sha256').hexdigest().upper()


def read(path):
    return json.loads(path.read_bytes())


def publish(path, data):
    # Readers must not see a partly written ready or stop receipt.
    temp = path.with_suffix(path.suffix + '.part')
    with temp.open('x', encoding='utf-8') as f:
        json.dump(data, f, ensure_ascii=False, indent=2, allow_nan=False)
    temp.rename(path)  # On Windows rename refuses an existing destination.


def stamp(**extra):
    return dict(diagnosticId=str(DIAG), runId=str(RUN), wprInstance=INSTANCE,
                atUtc=datetime.now(timezone.utc).isoformat(), **extra)


def isolated_env(folder):
    env = os.environ.copy()
    for name in ('TEMP', 'TMP', 'APPDATA', 'LOCALAPPDATA', 'USERPROFILE', 'DOTNET_CLI_HOME',
                 'XDG_CACHE_HOME', 'XDG_CONFIG_HOME'):
        target = folder / name
        target.mkdir(parents=True, exist_ok=True)
        env[name] = str(target)
    env.update(PSModuleAnalysisCachePath=str(folder / 'module.cache'), DOTNET_ROOT=str(DOTNET.parent),
               DOTNET_ROOT_X64=str(DOTNET.parent), DOTNET_CLI_TELEMETRY_OPTOUT='1',
               DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1', DOTNET_MULTILEVEL_LOOKUP='0',
               POWERSHELL_TELEMETRY_OPTOUT='1', POWERSHELL_UPDATECHECK='Off')
    return env


def check_plan(expected, *, completed=False):
    path = WORK / 'plan.json'
    require(path.resolve() == path, '诊断路径包含链接')
    raw = path.read_bytes()
    require(hashlib.sha256(raw).hexdigest().upper() == expected, '诊断清单摘要不匹配')
    plan = json.loads(raw)
    require((plan['diagnosticId'], plan['runId'], plan['wprInstance'], plan['appliedPl1']) ==
            (str(DIAG), str(RUN), INSTANCE, 60) and plan['trackSeconds'] == SECONDS
            and plan['rawBudgetBytes'] == RAW_LIMIT and plan['reserveBytes'] == RESERVE,
            '诊断身份、功率或预算不匹配')
    require(Path(sys.executable) == PYTHON and sys.flags.isolated and sys.flags.no_site
            and sys.dont_write_bytecode, '请使用工程 Python 和 -I -B -S')
    for rel, sha in plan['files'].items():
        source = ROOT / rel
        require(source.resolve() == source and source.is_relative_to(ROOT) and digest(source) == sha,
                f'诊断输入已变化：{rel}')
    pointer = read(CONTROL / 'full60-input-baseline.json')
    base_id = UUID(pointer['packageId'])
    require(base_id != RUN and pointer['packageId'] == plan['baselinePackageId']
            and pointer['sha256'] == plan['baselineSha256'], '独立基准不匹配')
    for guid, sha in ((base_id, pointer['sha256']), (RUN, plan['packageSha256'])):
        folder = CONTROL / 'packages' / guid.hex
        require(digest(folder / 'package.json') == sha, '包摘要不符')
        if completed and guid == RUN:
            continue
        for item in (folder / 'launch.once', folder / 'launch-completion.json',
                     CONTROL / 'evidence/full-cpu-launch' / guid.hex, CONTROL / 'results' / guid.hex,
                     ROOT / 'outputs/cpu-gpu' / f'{guid}.json'):
            require(item.resolve() == item and not item.exists(), f'已有使用记录或路径异常：{item.name}')
    return plan


def check_clocks(clocks):
    require(clocks['ready'] is True and clocks['runId'] == str(RUN)
            and clocks['timestampSource'] == 'System.Diagnostics.Stopwatch'
            and clocks['timestampFrequency'] > 0 and clocks['runtimeVersion'] == '10.0.15'
            and len(clocks['sessions']) == 2, '时钟查询未确认本次运行')
    paths = {}
    for row in clocks['sessions']:
        role = row['role']
        require(role in SESSIONS and role not in paths and row['ready'] is True
                and row['sessionName'] == row['requestedName'] == SESSIONS[role]
                and row['win32Result'] == 0 and row['error'] is None and row['clientContext'] == 1
                and row['clock'] == 'qpc' and row['logFileMode'] & 0x403 == 1,
                '会话名称、时钟或顺序文件模式不符')
        path = Path(row['logFileName'])
        require(path == WORK / 'raw' / (SESSIONS[role] + '.etl') and path.resolve() == path,
                '跟踪路径不属于本次记录')
        paths[role] = path
    return paths


def check_idle(text):
    require(re.search(r'(?m)^WPR is not recording\s*$', text) and 'Collector Name' not in text
            and 'recording is in progress' not in text, '无法确认记录器空闲')


def own_collectors(text):
    parts = re.split(r'(?m)^Collector Name[ \t]*:[ \t]*([^\r\n]+)', text)
    require(sorted(parts[1::2]) == sorted(SESSIONS.values()), '未能确认本次两个采集器的完整名称')
    return parts[2::2]


def check_recording(text):
    collectors = own_collectors(text)
    require(re.search(r'(?m)^Logging mode\s*:\s*File\s*$', text)
            and re.findall(r'(?m)^Dropped event\s*:\s*(\d+)\s*$', text) == ['0']
            and all(re.findall(r'(?m)^Events Lost\s*:\s*(\d+)\s*$', part) == ['0'] for part in collectors),
            '顺序写盘或每条会话的事件丢失状态未确认')


def budget_reason(deadline):
    if time.monotonic() >= deadline:
        return 'time_limit'
    if shutil.disk_usage(WORK).free < RESERVE:
        return 'space_low'
    if sum(p.stat().st_size for p in (WORK / 'raw').glob('*.etl')) >= RAW_LIMIT:
        return 'raw_limit'
    return None


def command(args, name=None):
    result = subprocess.run(args, cwd=ROOT, capture_output=True, creationflags=subprocess.CREATE_NO_WINDOW)
    if name:
        for suffix, content in (('stdout.txt', result.stdout), ('stderr.txt', result.stderr)):
            with (WORK / 'output' / f'{name}.{suffix}').open('xb') as log:
                log.write(content)
    require(result.returncode == 0, f'{name or "WPR 状态查询"} 返回 {result.returncode}')
    return result.stdout


def wpr(*args, name=None):
    return command([WPR, *args, '-instancename', INSTANCE], name).decode('mbcs', errors='replace')


def index_traces(paths):
    files = []
    for role, path in {**paths, 'merged': WORK / 'output/capture.etl'}.items():
        require(path.resolve() == path and path.is_file() and path.stat().st_size > 0,
                f'缺少本轮 {role} 跟踪原件')
        files.append(dict(Role=role, Path=str(path), Size=path.stat().st_size, Sha256=digest(path)))
    (WORK / 'analysis').mkdir()
    publish(WORK / 'analysis/etl-inputs.json', dict(RunId=str(RUN), Files=files))


def record(expected):
    intent = read(WORK / 'intent.json')
    require(intent['planSha256'] == expected and intent['runId'] == str(RUN)
            and intent['diagnosticId'] == str(DIAG), '缺少本轮普通权限入口记录')
    (WORK / 'recorder.once').touch(exist_ok=False)
    (WORK / 'raw').mkdir()
    os.environ.update(isolated_env(WORK / 'recorder-env'))
    state = stamp(started=False, stopped=False, cancelAttempted=False, idle=False, reason='failed', issues=[])
    paths = None
    try:
        require(shutil.disk_usage(WORK).free >= RAW_LIMIT + RESERVE, '启动前空间不足')
        check_idle(command([WPR, '-status'], 'default-status').decode('mbcs', errors='replace'))
        check_idle(wpr('-status', name='before'))
        command([WPR, '-profiles', PROFILE], 'profiles')
        require(not (WORK / 'stop.request').exists(), '已请求停止')
        # Mark ownership from the native return code before writing any logs.
        start = subprocess.run([WPR, '-start', f'{PROFILE}!Wait60.Verbose', '-filemode',
                                '-recordtempto', WORK / 'raw', '-instancename', INSTANCE],
                               cwd=ROOT, capture_output=True, creationflags=subprocess.CREATE_NO_WINDOW)
        state['started'] = start.returncode == 0
        deadline = time.monotonic() + SECONDS
        publish(WORK / 'output/start.json', stamp(exitCode=start.returncode, deadline=deadline,
                message=(start.stdout + start.stderr).decode('mbcs', errors='replace')))
        require(state['started'], '记录器未确认启动')
        check_recording(wpr('-status', 'collectors', '-details', name='active'))
        clocks = json.loads(command([DOTNET, CPU, '--query-etw-session-clocks', '--run-id', str(RUN),
                           '--system-session', SESSIONS['system'], '--clr-session', SESSIONS['clr']],
                          'session-clocks'))
        paths = check_clocks(clocks)
        require(not budget_reason(deadline) and not (WORK / 'stop.request').exists(), '记录已到停止条件')
        publish(WORK / 'ready.json', stamp(planSha256=expected, deadline=deadline,
                clocksSha256=digest(WORK / 'output/session-clocks.stdout.txt')))
        next_check = time.monotonic() + 5
        while True:
            reason = budget_reason(deadline)
            if reason or (WORK / 'stop.request').exists():
                state['reason'] = reason or 'frontend_stop'
                break
            if time.monotonic() >= next_check:
                check_recording(wpr('-status', 'collectors', '-details'))
                next_check = time.monotonic() + 5
            time.sleep(0.25)
    except (OSError, ValueError, KeyError, TypeError) as exc:
        state['issues'].append(str(exc))
    finally:
        if state['started']:
            try:
                publish(WORK / 'stopping.json', stamp(reason=state['reason']))
                check_recording(wpr('-status', 'collectors', '-details', name='before-stop'))
            except (OSError, ValueError) as exc:
                state['issues'].append(str(exc))
            try:
                wpr('-stop', WORK / 'output/capture.etl', '-skipPdbGen', name='stop')
                state['stopped'] = True
            except (OSError, ValueError) as exc:
                state['issues'].append(str(exc))
            try:
                after = wpr('-status', name='after')
                if not state['stopped'] and 'recording is in progress' in after:
                    own_collectors(wpr('-status', 'collectors', '-details', name='remaining'))
                    state['cancelAttempted'] = True
                    try:
                        wpr('-cancel', name='cancel')
                    except (ValueError, OSError) as exc:
                        state['issues'].append(str(exc))
                    after = wpr('-status', name='after-cancel')
                check_idle(after)
                state['idle'] = True
            except (OSError, ValueError) as exc:
                state['issues'].append(str(exc))
        state['finishedUtc'] = datetime.now(timezone.utc).isoformat()
        publish(WORK / 'recorder.json', state)
    if paths and state['stopped'] and state['idle'] and not state['issues']:
        index_traces(paths)
        return 0
    return 1


def history(label):
    data = json.loads(command([DOTNET, CPU, '--check-measurement-history'], label))
    require(data.get('allowed') is True and data.get('reasons') == [], '测量历史未放行')


def await_recorder(recorder, expected):
    ready = WORK / 'ready.json'
    while not ready.exists():
        require(recorder.poll() is None and not (WORK / 'stop.request').exists()
                and not (WORK / 'cancel.request').exists(), '未确认记录器就绪，未启动测量')
        time.sleep(0.2)
    data = read(ready)
    clocks = WORK / 'output/session-clocks.stdout.txt'
    require(data['planSha256'] == expected and data['diagnosticId'] == str(DIAG)
            and data['runId'] == str(RUN) and data['wprInstance'] == INSTANCE
            and digest(clocks) == data['clocksSha256'], '记录器就绪回执不匹配')
    check_clocks(read(clocks))
    deadline = data['deadline']
    require(0 < deadline - time.monotonic() <= SECONDS and not budget_reason(deadline)
            and recorder.poll() is None and not any((WORK / f).exists() for f in
                ('stop.request', 'cancel.request', 'stopping.json', 'recorder.json')), '记录已停止或已到预算')
    return deadline


def send_cancel(plan):
    intent = LAUNCH / 'launch-intent.json'
    if not intent.exists():
        return False
    require(intent.resolve() == intent, '启动记录路径异常')
    data = read(intent)
    require(data['packageId'] == str(RUN) and data['sha256'] == plan['packageSha256']
            and data['applyPl1'] == 60 and data['measurementKind'] == 'cpu_gaming60_4w3s_v1',
            '不向其他运行发送取消')
    path = LAUNCH / 'cancel.request'
    if not path.exists():
        with path.open('xb') as f:
            f.write(b'cancel')
    return True


def monitor(plan, recorder, wrapper, deadline):
    reason = None
    sent = False
    while wrapper.poll() is None:
        if (RESULT / 'cpu-worker-result.json').exists() or (LAUNCH / 'exit.json').exists():
            reason = reason or 'worker_returned'
            break
        if not reason:
            if (WORK / 'cancel.request').exists():
                reason = 'manual'
            elif (WORK / 'stopping.json').exists() or (WORK / 'recorder.json').exists() or recorder.poll() is not None:
                reason = 'recorder_ended'
            else:
                reason = budget_reason(deadline)
            if reason:
                print('正在正常取消。如有未处理的测量提权提示请拒绝，等程序恢复退出。', flush=True)
                (WORK / 'stop.request').touch(exist_ok=True)
        if reason and not sent:
            sent = send_cancel(plan)
        time.sleep(0.1)
    return reason or 'wrapper_exited', sent


def run_once(plan, expected):
    sys.path.insert(0, str(HERE))
    import closeout

    require(shutil.disk_usage(WORK).free >= RAW_LIMIT + RESERVE, '本次至少需要 5 GiB 空间')
    require(not any((WORK / n).exists() for n in ('intent.json', 'recorder.once', 'raw', 'output',
            'ready.json', 'stop.request', 'stopping.json', 'cancel.request', 'recorder.json', 'analysis')),
            '本次诊断已使用或已有残留，不能启动')
    (WORK / 'output').mkdir()
    os.environ.update(isolated_env(WORK / 'frontend-env'))
    publish(WORK / 'intent.json', stamp(planSha256=expected, packageSha256=plan['packageSha256'],
            freeBytes=shutil.disk_usage(WORK).free))
    history('history-before')
    powershell = [PWSH, '-NoProfile', '-NonInteractive', '-File']
    recorder = wrapper = None
    result = stamp(planSha256=expected, issues=[], wrapperExit=None, recorderExit=None, formalEligible=False,
                   stopReason='before_measurement', cancelRequested=False, historyAllowedAfter=None)
    try:
        print('正在启动本次记录器。请保持窗口打开，等待收尾。', flush=True)
        recorder = subprocess.Popen([*powershell, HERE / 'Start-Recorder.ps1', '-ApprovedPlan', expected],
                                    cwd=ROOT, creationflags=subprocess.CREATE_NO_WINDOW)
        deadline = await_recorder(recorder, expected)
        print('系统和 .NET 记录已就绪，进入 60 W 前台核验。', flush=True)
        wrapper = subprocess.Popen([*powershell, CONTROL / 'Start-GcuFullCpuMeasurement.ps1',
                '-PackageId', str(RUN), '-ExpectedSha256', plan['packageSha256'], '-AppliedPl1', '60'],
                cwd=ROOT, creationflags=subprocess.CREATE_NO_WINDOW)
        result['stopReason'], result['cancelRequested'] = monitor(plan, recorder, wrapper, deadline)
    except (OSError, ValueError, KeyError, TypeError, KeyboardInterrupt) as exc:
        result['issues'].append(str(exc) or 'interrupted')
        result['stopReason'] = 'frontend_error'
    finally:
        try:
            (WORK / 'stop.request').touch(exist_ok=True)
        except OSError as exc:
            result['issues'].append(str(exc))
        if wrapper is not None:
            if result['issues'] and not result['cancelRequested']:
                try:
                    while wrapper.poll() is None and not (LAUNCH / 'exit.json').exists():
                        if send_cancel(plan):
                            result['cancelRequested'] = True
                            break
                        time.sleep(0.1)
                except (OSError, ValueError, KeyError, TypeError) as exc:
                    result['issues'].append(f'取消未确认：{exc}')
            result['wrapperExit'] = wrapper.wait()
        if recorder is not None:
            result['recorderExit'] = recorder.wait()
    if result['recorderExit'] == 0:
        try:
            result['etlInputsSha256'] = digest(WORK / 'analysis/etl-inputs.json')
            result['clocksSha256'] = digest(WORK / 'output/session-clocks.stdout.txt')
            result['recorderSha256'] = digest(WORK / 'recorder.json')
        except OSError as exc:
            result['issues'].append(f'跟踪收尾记录缺失：{exc}')
    if wrapper is not None:
        result['measurement'] = closeout.review(ROOT, plan, result['wrapperExit'])
        try:
            history('history-after')
            result['historyAllowedAfter'] = True
        except (OSError, ValueError, TypeError, AttributeError) as exc:
            result['issues'].append(str(exc))
    result['finishedUtc'] = datetime.now(timezone.utc).isoformat()
    publish(WORK / 'closeout.json', result)
    print(json.dumps(result, ensure_ascii=False, indent=2))
    measurement = result.get('measurement', {})
    if (result['issues'] or result['recorderExit'] != 0 or result['wrapperExit'] != 0
            or measurement.get('issues') or not measurement.get('cleanupConfirmed')
            or not measurement.get('recoveryObserved') or not measurement.get('measurementCompleted')):
        return 1
    return 0


def review_trace(expected):
    sys.path.insert(0, str(HERE))
    import export_wait

    summary = read(WORK / 'closeout.json')
    require(summary['planSha256'] == expected and summary['runId'] == str(RUN)
            and summary['diagnosticId'] == str(DIAG) and summary['wrapperExit'] is not None
            and summary['recorderExit'] == 0, '本次前台或记录器的收尾尚未确认')
    for name, key in [('analysis/etl-inputs.json', 'etlInputsSha256'), ('recorder.json', 'recorderSha256'),
                      ('output/session-clocks.stdout.txt', 'clocksSha256')]:
        require(digest(WORK / name) == summary[key], f'{name} 与收尾记录不符')
    measurement = summary['measurement']
    require(measurement.get('captureId') and measurement.get('manifestSha256'), '缺少本轮采集编号或清单摘要')
    report = export_wait.review(WORK, measurement=measurement)
    print(WORK / 'review/report.json')
    return 1 if report['scheduling']['status'] == 'insufficient' else 0


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('action', nargs='?', default='check', choices=('check', 'run', 'record', 'cancel', 'review'))
    parser.add_argument('--approved-plan', help='现场确认所绑定的 plan.json SHA-256')
    args = parser.parse_args()
    if args.action == 'cancel':
        require(WORK.resolve() == WORK and (WORK / 'intent.json').is_file()
                and not (WORK / 'closeout.json').exists(), '本次没有待取消的诊断')
        (WORK / 'cancel.request').touch(exist_ok=False)
        print('已请求本次正常停止。请拒绝仍未处理的提权提示，等待前台退出。')
        return 0
    if args.action in ('check', 'review'):
        expected = (WORK / 'plan.sha256').read_text('ascii').strip()
        plan = check_plan(expected, completed=args.action == 'review')
        if args.action == 'review':
            return review_trace(expected)
        print(json.dumps(dict(runId=plan['runId'], planSha256=expected, files=len(plan['files']),
                         packageSha256=plan['packageSha256'], executed=False), indent=2))
        return 0
    require(args.approved_plan and re.fullmatch('[A-Fa-f0-9]{64}', args.approved_plan), '需要单独确认的清单摘要')
    expected = args.approved_plan.upper()
    plan = check_plan(expected)
    approval = read(WORK / 'authorization.json')
    require(approval['diagnosticId'] == str(DIAG) and approval['runId'] == str(RUN)
            and approval['planSha256'] == expected and approval['packageSha256'] == plan['packageSha256']
            and approval['one60wRunWithSystemTrace'] is True and approval['conditionsConfirmed'] is True,
            '未确认本次 60 W 现场范围或工况')
    elevated = bool(ctypes.windll.shell32.IsUserAnAdmin())
    require(elevated == (args.action == 'record'), '前台须普通权限，只有记录器入口使用管理员权限')
    return record(expected) if elevated else run_once(plan, expected)


if __name__ == '__main__':
    try:
        sys.exit(main())
    except (OSError, ValueError, KeyError, TypeError) as error:
        sys.exit(f'诊断未确认完成，请保留原件：{error}')
