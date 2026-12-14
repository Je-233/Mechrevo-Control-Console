"""Read recorded CPU safety checks. No capture, device or service access."""

import argparse
from collections import Counter
import hashlib
import json
import os
from pathlib import Path
import re
import sys
from uuid import UUID
from zipfile import BadZipFile, ZipFile

ROOT = Path(__file__).resolve().parents[2]
SCENE = re.compile(r'(Warming up|Benchmarking) (monster|junkshop|classroom)\b')
CLOCK = re.compile(r'PT_SCORE_CLOCK_V1 phase=begin pid=(\d+) qpf=(\d+) before=(\d+) now_s=\S+ after=(\d+)')


def require(condition, message):
    if not condition:
        raise ValueError(message)


def milliseconds(ticks, frequency):
    return round(ticks * 1000 / frequency, 7)


def scene_markers(text, frequency):
    markers = []
    active = None
    for line_number, line in enumerate(text.splitlines(), 1):
        start = SCENE.search(line)
        if start:
            active = start.groups()
        clock = CLOCK.search(line)
        if clock and active:
            pid, rate, before, after = map(int, clock.groups())
            require(rate == frequency and 0 <= before <= after, '场景时钟不匹配')
            markers.append(dict(stage=active[0], scene=active[1], processId=pid,
                                line=line_number, beforeQpc=before, afterQpc=after))
            active = None
    return markers


def select_window(trace, logs):
    frequency = trace['timestampFrequency']
    require(type(frequency) is int and frequency > 0 and trace['processId'] > 0
            and trace['timestampSource'] == 'TimeProvider.System (Stopwatch)', '缺少进程或统一时钟')
    margin = frequency // 4
    suite_rows, marked = [], []
    longest = first_over = None
    total = waits = over = 0
    for suite in trace['suites']:
        phase, index = suite['phase'], suite['index']
        lower, upper = suite['startedTimestamp'], suite['endedTimestamp']
        thread = suite['safetyWorkerOsThreadId']
        require(suite['timestampFrequency'] == frequency and thread > 0 and 0 <= lower <= upper,
                '套次时钟、线程号或时间范围无效')
        checks = suite['safetyCheckTimings']
        readings = suite['temperatureChecks']
        require(len(readings) <= len(checks) <= len(readings) + 1, '温控记录数量不匹配')
        markers = scene_markers(logs.get((phase, index), ''), frequency)
        previous = previous_decision = peak = tail = None
        for number, timing in enumerate(checks, 1):
            decision = timing.get('decisionTimestamp')
            if decision is None:
                require(number == len(checks), '未完成的温控检查不在末尾')
                tail = timing
                break
            require(timing['temperatureCheckIndex'] == number and number <= len(readings),
                    '温度序号不匹配')
            reading = readings[number - 1]
            call = reading['call']
            before, after = call['beforeTimestamp'], call['afterTimestamp']
            require(reading['ok'] is True and call['timestampFrequency'] == frequency
                    and lower <= before <= after <= decision <= upper, '温度样本或判定时间无效')
            if previous is not None:
                gap = decision - previous
                wait_start = timing.get('waitStartedTimestamp')
                start = timing.get('waitCallStartedTimestamp')
                end = timing.get('waitCallReturnedTimestamp')
                requested = timing.get('waitRequestMilliseconds')
                require(previous_decision <= before and (wait_start is None or
                        previous_decision <= wait_start <= before), '温控时间顺序无效')
                row = dict(phase=phase, index=index, processId=trace['processId'], threadId=thread,
                           sampleIndex=number, timestampFrequency=frequency, previousReadQpc=previous,
                           decisionQpc=decision, fromQpc=max(lower, previous - margin),
                           toQpc=min(upper, decision + margin), gapMs=milliseconds(gap, frequency),
                           readMs=milliseconds(after - before, frequency),
                           readToDecisionMs=milliseconds(decision - after, frequency),
                           waitStartQpc=start, waitEndQpc=end, requestMs=requested, waitMs=None)
                if start is None:
                    require(end is None and requested is None, '等待边界不完整')
                    row['previousDecisionToWaitMs'] = (None if wait_start is None else
                                                       milliseconds(wait_start - previous_decision, frequency))
                else:
                    require(wait_start is not None and end is not None and wait_start <= start <= end <= before
                            and type(requested) is int and requested > 0 and timing.get('waitSignaled') is False
                            and timing.get('waitCallError') is None, '等待调用不完整或已取消')
                    waits += 1
                    row.update(beforeWaitMs=milliseconds(start - previous, frequency),
                               waitMs=milliseconds(end - start, frequency),
                               waitToReadMs=milliseconds(before - end, frequency))
                    matches = [m for m in markers if start <= m['beforeQpc'] <= m['afterQpc'] <= end]
                    if len(matches) == 1:
                        marker = matches[0]
                        row['marker'] = dict(marker, afterWaitStartMs=milliseconds(marker['beforeQpc'] - start, frequency))
                        marked.append(row)
                total += 1
                if gap * 10 > frequency:
                    over += 1
                    first_over = first_over or row
                if peak is None or gap > peak['decisionQpc'] - peak['previousReadQpc']:
                    peak = row
                if longest is None or gap > longest['decisionQpc'] - longest['previousReadQpc']:
                    longest = row
            previous, previous_decision = before, decision
        suite_rows.append(dict(phase=phase, index=index, threadId=thread, maximum=peak, incompleteTail=tail))

    target = first_over or longest
    controls = []
    if target and 'marker' in target:
        for prior in suite_rows:
            if (prior['phase'], prior['index']) == (target['phase'], target['index']):
                break
            same_stage = [row for row in marked if row['phase'] == prior['phase'] and row['index'] == prior['index']
                          and row['marker']['stage'] == target['marker']['stage']
                          and row['marker']['scene'] == target['marker']['scene']]
            controls.append(same_stage[0] if len(same_stage) == 1 else None)
    return dict(intervalCount=total, waitCount=waits, overLimitCount=over, limitMs=100,
                selection='first_over_limit' if first_over else 'maximum' if longest else 'no_interval',
                target=target, controls=controls[-2:], suites=suite_rows)


def field_report(run_id):
    control = ROOT / '.tools/gcu-pl1-control'
    result = control / 'results' / run_id.hex
    completion_path = result / 'completion.json'
    hashes = {}

    def read(path, digest=None):
        require(path.resolve().is_relative_to(ROOT), '文件超出工作区')
        raw = path.read_bytes()
        actual = hashlib.sha256(raw).hexdigest()
        require(path == completion_path or (isinstance(digest, str) and actual == digest.lower()),
                f'{path.name} 摘要缺失或不符')
        hashes[path.relative_to(ROOT).as_posix()] = actual
        return raw

    completion = json.loads(read(completion_path))
    require(completion['runId'] == str(run_id) and completion['stage'] == 'Finished', '运行未收尾或编号不匹配')
    final = completion['value']
    work = final['work']
    binding = work['workerResult']
    worker_path = result / 'cpu-worker-result.json'
    require(Path(binding['path']) == worker_path.relative_to(ROOT), '工作进程路径不符')
    worker = json.loads(read(worker_path, binding['sha256']))
    request = json.loads(read(result / 'cpu-request.json', worker['requestSha256']))
    package = json.loads(read(control / 'packages' / run_id.hex / 'package.json', request['packageSha256']))
    capture = UUID(request['captureId'])
    kind = 'cpu_gaming60_4w3s_v1'
    require(package['packageId'] == request['runId'] == worker['runId'] == str(run_id)
            and worker['packageSha256'] == request['packageSha256'] and worker['captureId'] == str(capture)
            and package['scope']['kind'] == worker['measurementKind'] == request['measurementKind'] == kind
            and package['scope']['applyPl1'] == 60, '包、请求或采集身份不符')
    directory = ROOT / '.tools/blender/results' / ('blender-cpu-stage-' + capture.hex)
    manifest_path = directory / 'blender-open-data-manifest.json'
    require(Path(worker['manifestPath']) == manifest_path.relative_to(ROOT), '采集清单路径不符')
    manifest = json.loads(read(manifest_path, worker['manifestSha256']))
    trace = manifest['captureTrace']
    context = trace['stageContext']
    require(trace['captureId'] == str(capture) and context['runId'] == str(run_id)
            and context['measurementKind'] == kind and context['requestedPowerLimitW'] == 60
            and context['mode'] == 'gaming', '清单与本轮 60 W 请求不一致')
    logs = {}
    for suite in trace['suites']:
        phase, index = suite['phase'], suite['index']
        require(phase in ('warmup', 'scoring') and type(index) is int and index > 0
                and (phase, index) not in logs, '无效或重复套次')
        role = f'suite:{phase}:{index}:stderr'
        references = [entry for entry in manifest['evidenceFiles'] if entry['role'] == role]
        path = Path('suites') / phase / f'{index:02}' / 'stderr.txt'
        if references and references[0]['exists']:
            require(len(references) == 1 and Path(references[0]['path']) == path, '场景日志引用不匹配')
            logs[phase, index] = read(directory / path, references[0]['sha256']).decode('utf-8-sig')
        else:
            logs[phase, index] = ''
    report = select_window(trace, logs)
    report.update(runId=str(run_id), captureId=str(capture), manifestSha256=worker['manifestSha256'],
                  inputs=hashes, scheduling=dict(status='no_events', readyToRunMs=None),
                  measurement={key: final[key] for key in ('status', 'recovery', 'hardwareVerified', 'recoveryConfirmed')})
    report['measurement'].update({key: work[key] for key in ('cleanupConfirmed', 'measurementCompleted', 'settled')})
    return report


KERNEL = '9e814aad-3204-11d2-9a82-006008a86939'
THREAD = '3d6fa8d1-fe05-11d0-9dda-00c04fd7ba7c'
RUNTIME = 'e13c0d23-ccbc-4e12-931b-d9cc2eee27e4'
WAIT = 'e90049d8-8ab8-4799-b072-eef41265bca4'
EVENT_TYPES = {
    'cswitch': (KERNEL, THREAD, 65535, 36, 5, 28, 'decoded_public_prefix'),
    'ready_thread': (KERNEL, THREAD, 65535, 50, 2, 8, 'library_fields'),
    'clr_wait_start': (RUNTIME, WAIT, 301, 1, 0, 11, 'decoded'),
    'clr_wait_stop': (RUNTIME, WAIT, 302, 2, 0, 2, 'decoded'),
}


def target_events(window, events):
    target = (window['processId'], window['threadId'])
    start, end = window['waitStartQpc'], window['waitEndQpc']
    prior_runtime = next_runtime = None
    stream = []
    for event in events:
        category = event['selectedCategory']
        tick = int(event['timeStampQpc'])
        if category not in EVENT_TYPES:
            continue
        if not start <= tick <= end:
            if category.startswith('clr_wait_') and (event['libraryProcessId'], event['libraryThreadId']) == target:
                if tick < start:
                    prior_runtime = category
                elif next_runtime is None:
                    next_runtime = category
            continue
        signature = tuple(event[key] for key in ('libraryProviderGuid', 'libraryTaskGuid', 'libraryEventId',
                          'libraryOpcode', 'version', 'eventDataLength', 'decodeStatus'))
        require(signature == EVENT_TYPES[category], '不支持的事件版本或载荷')
        data = event['payload']
        cpu = event['processorNumber']
        if category == 'ready_thread':
            if (data['awakenedLibraryProcessId'], data['awakenedThreadId']) == target:
                stream.append(('ready', tick, cpu))
        elif category == 'cswitch':
            if (data['oldLibraryProcessId'], data['oldThreadId']) == target:
                stream.append(('out' if data['oldThreadState'] == 'Wait' else 'preempted', tick, cpu))
            if (data['newLibraryProcessId'], data['newThreadId']) == target:
                stream.append(('in', tick, cpu))
        elif (event['libraryProcessId'], event['libraryThreadId']) == target:
            stream.append((category.removeprefix('clr_wait_'), tick, data['clrInstanceId']))
    # An open CLR wait at either boundary contradicts the application timestamps.
    if prior_runtime == 'clr_wait_start' or next_runtime == 'clr_wait_stop':
        return []
    return stream


def correlate(window, events):
    start, end = window['waitStartQpc'], window['waitEndQpc']
    frequency = window['timestampFrequency']
    unknown = dict(status='insufficient', readyToRunMs=None, reason='事件缺失、顺序矛盾或无法唯一配对')
    if not events or not start <= events[0][1] <= events[-1][1] <= end:
        return unknown
    if any(left[1] > right[1] for left, right in zip(events, events[1:])):
        return unknown
    has_runtime = any(kind in ('start', 'stop') for kind, _, _ in events)
    if has_runtime:
        if (events[0][0] != 'start' or events[-1][0] != 'stop'
                or events[0][2] is None or events[0][2] != events[-1][2]):
            return unknown
        events = events[1:-1]
    if not events or len(events) % 3:
        return unknown
    segments = []
    queued = 0
    prior = start
    for offset in range(0, len(events), 3):
        out, ready, resumed = events[offset:offset + 3]
        if ((out[0], ready[0], resumed[0]) != ('out', 'ready', 'in')
                or (segments and segments[-1]['inCpu'] != out[2])):
            return unknown
        queued += resumed[1] - ready[1]
        segments.append(dict(outQpc=out[1], readyQpc=ready[1], inQpc=resumed[1],
                             outCpu=out[2], inCpu=resumed[2],
                             beforeSwitchOutMs=milliseconds(out[1] - prior, frequency),
                             blockedMs=milliseconds(ready[1] - out[1], frequency),
                             readyToRunMs=milliseconds(resumed[1] - ready[1], frequency)))
        prior = resumed[1]
    return dict(status='matched' if has_runtime else 'kernel_only', segments=segments,
                readyToRunMs=milliseconds(queued, frequency), afterSwitchInMs=milliseconds(end - prior, frequency))


def export_rows(window, role, original, summary, coverage, raw):
    rate = window['timestampFrequency']
    start, end = window['fromQpc'], window['toQpc']
    for info in (summary, coverage):
        require(info['status'] == 'complete' and info['processCompleted'] is True
                and info['error'] is None and info['libraryEventsLost'] == 0, f'{role} 导出或覆盖统计有缺失')
        require(info['input'] == original['Path'] and int(info['inputBytes']) == original['Size']
                and info['inputSha256Before'].upper() == info['inputSha256After'].upper() == original['Sha256'].upper(),
                f'{role} 跟踪来源不匹配')
    require(summary['selectionStatus'] == 'complete' and int(summary['rowsOmittedByCap']) == 0
            and int(summary['failedEvents']) == 0 and len(raw) == int(summary['bytesWritten']) <= 32 * 1024**2,
            f'{role} 有截断、解码失败或字节数不符')
    lines = raw.splitlines()
    require(0 < len(lines) == int(summary['rowsWritten']) == int(summary['rowsMatchingSelector']) <= 25000,
            f'{role} 导出行数不符')
    data = coverage['coverage']
    selected = data['window']
    require((selected['processId'], selected['threadId'], int(selected['fromQpc']), int(selected['toQpc'])) ==
            (window['processId'], window['threadId'], start, end), f'{role} 线程或选窗不符')
    rows = [json.loads(line) for line in lines]
    require(rows[0]['selectedCategory'] == 'header' and len(summary['headers']) == len(data['headers']) == 1,
            f'{role} 跟踪文件头缺失')
    for header in (rows[0]['payload'], summary['headers'][0], data['headers'][0]):
        require(int(header['perfFreq']) == rate and header['reservedFlags'] == 1
                and header['eventsLost'] == header['buffersLost'] == 0, f'{role} 时钟不匹配或事件丢失')
    categories = data['categories']
    if role in ('system', 'merged'):
        for kind in ('cswitch', 'ready_thread'):
            bounds = categories[kind]['all']['range']
            require(int(bounds['minQpc']) <= start and int(bounds['maxQpc']) >= end, '系统事件未覆盖目标窗口')
        lifetime = categories['thread_lifecycle']['targetFullFile']
        require(int(lifetime['count']) == 2 and int(lifetime['minQpc']) <= window['previousReadQpc']
                and int(lifetime['maxQpc']) >= window['decisionQpc'], '线程生命周期范围不符')
    rows = rows[1:]
    require(all(start <= int(row['timeStampQpc']) <= end for row in rows), '事件时间超出选窗')
    for kind in EVENT_TYPES:
        bounds = categories[kind]['targetWindow']
        ticks = [int(row['timeStampQpc']) for row in rows if row['selectedCategory'] == kind]
        require(len(ticks) == int(bounds['count'])
                and min(ticks, default=None) == (None if bounds['minQpc'] is None else int(bounds['minQpc']))
                and max(ticks, default=None) == (None if bounds['maxQpc'] is None else int(bounds['maxQpc'])),
                f'{role} 窗口内 {kind} 事件数量或时间范围不符')
    return rows


def replay(report, read):
    window = report['target']
    require(window is not None and window['waitStartQpc'] is not None, '选中间隔没有可配对的等待')
    selection = json.loads(read('export-selection.json'))
    if 'captureId' in report:
        require(selection.get('CaptureId') == report['captureId']
                and selection.get('ManifestSha256', '').upper() == report['manifestSha256'].upper(),
                '调度事件与本轮采集编号或清单摘要不符')
    clocks = json.loads(read('output/session-clocks.stdout.txt'))
    sources = json.loads(read('analysis/etl-inputs.json'))
    require(selection['RunId'] == clocks['runId'] == sources['RunId'] == report['runId']
            and clocks['ready'] is True and clocks['timestampFrequency'] == window['timestampFrequency'],
            '跟踪与测量的编号或时钟不符')
    expected = {'ProcessId': 'processId', 'ThreadId': 'threadId', 'TimestampFrequency': 'timestampFrequency',
                'SampleIndex': 'sampleIndex', 'PreviousReadStartQpc': 'previousReadQpc', 'DecisionQpc': 'decisionQpc',
                'WaitCallStartedQpc': 'waitStartQpc', 'WaitCallReturnedQpc': 'waitEndQpc',
                'WaitRequestedMilliseconds': 'requestMs', 'FromQpc': 'fromQpc', 'ToQpc': 'toQpc'}
    require(all(int(selection[key]) == window[field] for key, field in expected.items()), '等待选择与清单不符')
    files = {item['Role']: item for item in sources['Files']}
    sessions = {item['role']: item for item in clocks['sessions']}
    require(len(files) == len(sources['Files']) == len({item['Path'] for item in files.values()})
            and len(clocks['sessions']) == 2
            and set(sessions) == {'system', 'clr'} and selection['WprInstance'], '跟踪实例不唯一')
    for role, collector in (('system', 'WPR System Collector'), ('clr', 'Codex Wait CLR')):
        session = sessions[role]
        expected_name = f"WPR_initiated_{selection['WprInstance']}_{collector}"
        require(session['ready'] is True and session['clientContext'] == 1 and session['clock'] == 'qpc'
                and session['sessionName'] == session['requestedName'] == expected_name
                and session['logFileName'] == files[role]['Path'] and session['logFileMode'] & 0x403 == 1,
                f'{role} 会话与记录文件不符')
    combined = Counter()
    for role in ('system', 'clr', 'merged'):
        folder = f'analysis/export-{role}/'
        rows = export_rows(window, role, files[role], json.loads(read(folder + 'summary.json')),
                           json.loads(read(f'analysis/coverage-{role}/summary.json')), read(folder + 'events.ndjson'))
        signatures = Counter(json.dumps({k: v for k, v in row.items() if k != 'sequence'}, sort_keys=True)
                             for row in rows)
        if role != 'merged':
            combined.update(signatures)
        else:
            require(combined == signatures, '原始与合并事件内容或重复次数不符')
            scheduling = correlate(window, target_events(window, rows))
            scheduling.update(rawMatched=len(rows), lifetimeEvidence='range_only')
            return scheduling


def attach_events(report, folder):
    directory = folder.resolve()
    require(directory.is_relative_to(ROOT) and directory.is_dir(), '事件文件夹必须位于工作区内')

    def read(name):
        path = directory / name
        require(path.resolve().is_relative_to(directory), '事件输入越出指定目录')
        require(path.stat().st_size <= 32 * 1024**2, '定向导出文件超过 32 MiB')
        raw = path.read_bytes()
        report['inputs'][path.relative_to(ROOT).as_posix()] = hashlib.sha256(raw).hexdigest()
        return raw

    report['scheduling'] = replay(report, read)
    for position, control in enumerate(report['controls'], 1):
        if control is None:
            continue
        comparison = directory / 'controls' / str(position)
        if not comparison.exists():
            control['scheduling'] = dict(status='no_events', readyToRunMs=None)
            continue
        subreport = dict(report, target=control, controls=[])
        attach_events(subreport, comparison)
        control['scheduling'] = subreport['scheduling']


def save_report(folder, name, text):
    require(re.fullmatch(r'[A-Za-z0-9_-]+', name) and not os.path.isreserved(name),
            '报告名只允许英文字母、数字、下划线和短横线，不能使用保留名')
    require(folder.resolve().is_relative_to(ROOT), '报告目录必须位于工作区内')
    folder.mkdir(parents=True, exist_ok=True)
    path = folder / (name + '.json')
    with path.open('x', encoding='utf-8', newline='\n') as output:
        output.write(text + '\n')
    return path


def archive_report():
    archive = ROOT / 'Archive/Old-20261201'
    cases = ('render-wait-filemode-2026-11-29', 'safety-priority-2026-11-29')
    prefixes = tuple(f'.tools/blender/{name}/' for name in cases)
    inventory = {}
    with (archive / 'inventory.ndjson').open('rb') as catalog:
        for line in catalog:
            if b'.tools/blender/' in line:
                item = json.loads(line)
                if item['type'] == 'file' and item['rel'].startswith(prefixes + ('.tools/blender/results/',)):
                    inventory[item['rel']] = item
    reports = []
    with ZipFile(archive / 'Old.zip') as bundle:
        for prefix in prefixes:
            hashes = {}

            def read(name):
                path = prefix + name if not name.startswith('.tools/blender/results/') else name
                info = inventory[path]
                member = bundle.getinfo('Old/' + path)
                require(member.file_size == info['length'] <= 32 * 1024**2, f'{name} 归档长度不符')
                raw = bundle.read(member)
                hashes[path] = hashlib.sha256(raw).hexdigest()
                require(hashes[path].upper() == info['sha256'].upper(), f'{name} 归档摘要不符')
                return raw

            config = json.loads(read('run-config.json'))
            result_name = Path(config['ResultDirectory'].replace('\\', '/')).name
            manifest = f'.tools/blender/results/{result_name}/blender-open-data-manifest.json'
            require(result_name.endswith(UUID(config['RunId']).hex), '归档采集目录与运行编号不符')
            trace = json.loads(read(manifest))['captureTrace']
            report = select_window(trace, {})
            report.update(runId=config['RunId'], inputs=hashes, captureStatus=trace['status'])
            report['scheduling'] = replay(report, read)
            reports.append(report)
    return dict(windows=reports)


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    mode = parser.add_mutually_exclusive_group(required=True)
    mode.add_argument('--run', type=UUID)
    mode.add_argument('--archive', action='store_true')
    parser.add_argument('--events', type=Path, help='已有定向事件导出目录，须与 --run 的采集编号匹配')
    parser.add_argument('--save', metavar='NAME', help='在 outputs/cpu-wait 内新建 NAME.json')
    args = parser.parse_args()
    if args.archive and args.events:
        parser.error('旧归档自带事件，不可追加事件目录')
    report = archive_report() if args.archive else field_report(args.run)
    if args.events:
        attach_events(report, args.events)
    text = json.dumps(report, ensure_ascii=False, indent=2, allow_nan=False)
    if args.save is None:
        print(text)
    else:
        print(save_report(ROOT / 'outputs/cpu-wait', args.save, text))


if __name__ == '__main__':
    try:
        main()
    except (OSError, ValueError, KeyError, TypeError, BadZipFile) as error:
        sys.exit(f'分析未完成，输入或输出错误：{error}')
