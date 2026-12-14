"""Offline comparison of the two December 60 W captures and six exported windows."""

import argparse
import hashlib
import json
from pathlib import Path
import sys
from uuid import UUID

sys.path.insert(0, str(Path(__file__).resolve().parent))
import analyze
from analyze import ROOT, require

FIELD = 'bc690edf-4474-4db5-85ff-44c21b54a2ec'
DIAGNOSTIC = '95f00a6c-57f7-4313-b616-3210541e4511'
WD = ROOT / '.tools/wd/49ec55b3bc6d442688620058e508f0a2'
MS = 10_000  # Both traces use 10 MHz, also the resolution of .NET TimeSpan.
STEP = 50 * MS
LIMIT = 100 * MS


def cadence(suite):
    checks = suite['safetyCheckTimings']
    loop = checks[2:]
    first = loop[0]
    require(first['waitRequestMilliseconds'] is not None, '本对照需要首次周期检查有等待请求')
    # The origin is unlogged. A ceiling of q ms implies (q-1, q] ms remaining.
    last = first['waitStartedTimestamp'] + first['waitRequestMilliseconds'] * MS - STEP
    lo = max(checks[0]['decisionTimestamp'], last - MS + 1)
    hi = min(suite['acChecks'][1]['timestamp'], last)
    origins = list(range(lo, hi + 1))
    previous = first['waitReturnedTimestamp']
    for timing in loop[1:]:
        start = timing['waitStartedTimestamp']
        request = timing['waitRequestMilliseconds']
        # RunSuite chooses the first grid point strictly after the previous return.
        upper = start + (request or 0) * MS
        lower = upper - MS if request is not None else previous
        origins = [a for a in origins if lower < previous + STEP - (previous - a) % STEP <= upper]
        previous = timing['waitReturnedTimestamp']
    require(origins, '无法用同一个 50 毫秒节拍解释本套等待请求')
    return dict(suite=suite['index'], loopChecks=len(loop),
                noWait=sum(x['waitRequestMilliseconds'] is None for x in loop),
                possibleOriginTicks=len(origins), firstOriginQpc=min(origins), lastOriginQpc=max(origins))


def distribution(ticks):
    values = sorted(ticks)
    return {name: values[(len(values) * rank - 1) // 1000] / MS
            for name, rank in [('p50', 500), ('p99', 990), ('p99_9', 999), ('max', 1000)]}


def cap_sensitivity(waits, cap):
    # Independent substitutions on recorded calls, never feed a changed time into the next call.
    changes = [max(0, request - cap) * MS for request, _, _ in waits]
    gaps = [gap - delta for (_, _, gap), delta in zip(waits, changes)]
    return dict(capMs=cap, requestsAffected=sum(d > 0 for d in changes),
                maxGapIfOnlyRequestChangesMs=max(gaps) / MS,
                overLimitIfOnlyRequestChanges=sum(gap > LIMIT for gap in gaps))


def summarize(trace):
    require(trace['timestampFrequency'] == 1000 * MS, '此对照仅用于两份 10 MHz 原件')
    gaps, waits, long_calls, grids = [], [], [], []
    cancelled = 0
    peak = None
    for suite in trace['suites']:
        require(suite['phase'] == 'warmup' and suite['confirmedProfile'] == '游戏', '非游戏预热')
        grids.append(cadence(suite))
        readings = suite['temperatureChecks']
        for i, timing in enumerate(suite['safetyCheckTimings'][1:], 2):
            decision = timing['decisionTimestamp']
            if decision is None:
                require(timing['waitSignaled'] is True, '未知的未完成尾项')
                cancelled += 1
                continue
            gap = decision - readings[i - 2]['call']['beforeTimestamp']
            gaps.append(gap)
            request = timing['waitRequestMilliseconds']
            duration = None
            if request is not None:
                duration = timing['waitCallReturnedTimestamp'] - timing['waitCallStartedTimestamp']
                waits.append((request, duration, gap))
                if duration - request * MS >= 30 * MS:
                    long_calls.append([suite['index'], i])
            if peak is None or gap > peak['gapTicks']:
                peak = dict(suite=suite['index'], sample=i, gapTicks=gap, gapMs=gap / MS,
                            requestMs=request, waitMs=None if duration is None else duration / MS,
                            marginMs=(LIMIT - gap) / MS)
    return dict(cadence=grids, intervalCount=len(gaps), waitCount=len(waits), cancelledTails=cancelled,
                overLimitCount=sum(gap > LIMIT for gap in gaps), peak=peak, gapMs=distribution(gaps),
                requestMs=distribution(q * MS for q, _, _ in waits),
                waitMs=distribution(w for _, w, _ in waits),
                excessMs=distribution(w - q * MS for q, w, _ in waits),
                outsideWaitMs=distribution(g - w for _, w, g in waits),
                shorterThanRequest=sum(w < q * MS for q, w, _ in waits),
                excessAtLeast30ms=long_calls,
                fixedResidualOnly=[cap_sensitivity(waits, cap) for cap in (40, 30, 27)])


def compare_window(suite, window, events, occupancy):
    rows = []
    excluded = []
    thread = window['threadId']
    require(suite['safetyWorkerOsThreadId'] == thread, '温控线程不相符')
    for i, timing in enumerate(suite['safetyCheckTimings'], 1):
        start, end = timing['waitCallStartedTimestamp'], timing['waitCallReturnedTimestamp']
        if start is None or timing['decisionTimestamp'] is None or not window['fromQpc'] <= start <= end <= window['toQpc']:
            continue
        current = dict(window, waitStartQpc=start, waitEndQpc=end)
        chain = analyze.target_events(current, events)
        result = analyze.correlate(current, chain)
        if result['status'] != 'matched' or len(result['segments']) != 1:
            excluded.append(i)
            continue
        segment = result['segments'][0]
        switch, = [e['payload'] for e in events if e['selectedCategory'] == 'cswitch'
                   and int(e['timeStampQpc']) == segment['inQpc'] and e['payload']['newThreadId'] == thread]
        request = timing['waitRequestMilliseconds']
        ready, resumed = segment['readyQpc'], segment['inQpc']
        rows.append(dict(sample=i, outgoingPid=switch['oldLibraryProcessId'],
                         outgoing=switch['oldThreadPriority'], incoming=switch['newThreadPriority'],
                         requestMs=request, waitMs=(end - start) / MS,
                         beforeReadyExcessMs=(ready - start - request * MS) / MS,
                         queueMs=(resumed - ready) / MS, afterSwitchMs=(end - resumed) / MS,
                         readyQpc=ready, resumedQpc=resumed))
    target, = [row for row in rows if row['sample'] == window['sampleIndex']]
    bounds = occupancy['window']
    require((target['readyQpc'], target['resumedQpc'], target['outgoingPid']) ==
            (bounds['Start'], bounds['End'], bounds['Process']), '调度与渲染时段不一致')
    peers = [row for row in rows if row != target and all(row[k] == target[k]
             for k in ('outgoingPid', 'outgoing', 'incoming'))]
    fractions = [cpu['Render'] / (bounds['End'] - bounds['Start']) for cpu in occupancy['cpus']]
    return dict(suite=suite['index'], threadId=thread, target=target, matched=len(rows),
                excludedSamples=excluded, sameProcessAndPriorities=peers,
                logicalCpuCount=len(fractions), minRenderSharePct=round(100 * min(fractions), 4),
                allCpuRenderSharePct=round(100 * sum(fractions) / len(fractions), 4))


def compare():
    inputs, runs = {}, []
    for run_id in (FIELD, DIAGNOSTIC):
        report = analyze.field_report(UUID(run_id))
        inputs.update(report['inputs'])
        manifest, = [name for name in report['inputs'] if name.endswith('/blender-open-data-manifest.json')]
        raw = (ROOT / manifest).read_bytes()
        require(hashlib.sha256(raw).hexdigest() == inputs[manifest], '采集清单与已核验的文件不同')
        trace = json.loads(raw)['captureTrace']
        metrics = summarize(trace)
        runs.append(dict(runId=run_id, captureId=trace['captureId'], **metrics))
        if run_id == DIAGNOSTIC:
            diagnostic, captured = report, trace

    acceptance = WD / 'acceptance'
    index = (acceptance / 'artifact-index.json').read_bytes()
    digest = hashlib.sha256(index).hexdigest()
    require(digest == json.loads((acceptance / 'verification.json').read_bytes())['artifactIndexSha256'].lower(),
            '诊断索引与验收记录不符')
    inputs[(acceptance / 'artifact-index.json').relative_to(ROOT).as_posix()] = digest
    files = json.loads(index)['files']

    def read(path):
        name = path.relative_to(ROOT).as_posix()
        raw = path.read_bytes()
        actual = hashlib.sha256(raw).hexdigest()
        require(actual == files[name]['sha256'].lower(), f'导出资料摘要不符 {name}')
        inputs[name] = actual
        return raw

    occupancy = json.loads(read(acceptance / 'occupancy.json'))['results']
    checks = json.loads(read(acceptance / 'occupancy-check.json'))
    require(checks['rawEqualsMerged'] and [[r['window']['Suite'], r['window']['Sample']] for r in occupancy]
            == runs[1]['excessAtLeast30ms'], '逐处理器记录未覆盖筛选出的全部长等待')
    suites = {s['index']: s for s in captured['suites']}
    windows = []
    for span in occupancy:
        key = span['window']
        number, sample = key['Suite'], key['Sample']
        main = diagnostic['target']
        folder = WD / ('review' if (number, sample) == (main['index'], main['sampleIndex'])
                       else f'extra/{number}-{sample}')
        saved = json.loads(read(folder / 'report.json'))
        window = saved['target']
        suite = suites[number]
        timing = suite['safetyCheckTimings'][sample - 1]
        require(saved['runId'] == DIAGNOSTIC and saved['captureId'] == captured['captureId']
                and saved['manifestSha256'] == diagnostic['manifestSha256']
                and (window['processId'], window['index'], window['sampleIndex']) == (captured['processId'], number, sample)
                and window['waitStartQpc'] == timing['waitCallStartedTimestamp']
                and window['waitEndQpc'] == timing['waitCallReturnedTimestamp'], '导出窗口与清单不符')
        events = []

        def read_export(name):
            raw = read(folder / name)
            if name == 'analysis/export-merged/events.ndjson':
                events.extend(json.loads(row) for row in raw.splitlines()[1:])
            return raw

        require(analyze.replay(saved, read_export) == saved['scheduling'], '无法重现原事件配对')
        windows.append(compare_window(suite, window, events, span))
    return dict(limitMs=100, periodMs=50, runs=runs, diagnosticWindows=windows, inputs=inputs,
                fieldQueueMs=None, scoreImpact=None, formalEligible=False,
                interpretation='逐次固定其余耗时的算术对照不预测实测。排队已包含在等待内。')


if __name__ == '__main__':
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--save', metavar='NAME', help='在 outputs/cpu-wait 内独占新建报告')
    args = parser.parse_args()
    text = json.dumps(compare(), ensure_ascii=False, indent=2, allow_nan=False)
    print(analyze.save_report(ROOT / 'outputs/cpu-wait', args.save, text) if args.save else text)
