"""Replay the previous review from original counter calls. No old scripts are executed."""
import hashlib
import json
from statistics import median
from uuid import UUID

from diagnose import GAP, ROOT, cycles, pooled, require

REVIEW = ROOT / 'outputs/cpu-limit/review-20261213'
INDEX_SHA = '64c4ffde162aa7d032513ae065fe634e1d6da0d2a3f7238a06a5cc1c23aaf2b1'


def checked_json(path, expected):
    raw = path.read_bytes()
    require(hashlib.sha256(raw).hexdigest() == expected.lower(), f'digest_mismatch: {path.name}')
    return json.loads(raw)


def snapshot(scan, hz, call):
    require(scan['ok'] and not scan['errors'] and scan['timestampFrequency'] == hz and
            scan.get('call') == call, 'invalid_historical_sweep')
    frames = {}
    for row in scan['processors']:
        addr = row['processor']
        n = addr['number']
        require(addr['group'] == 0 and n not in frames and not row['errors'], 'historical_address_mismatch')
        pair = {}
        for key, msr in [('aperf', 232), ('mperf', 231)]:
            read = row['frame'][key]
            require(read['msr'] == msr and read['ntStatus'] == 0 and read['returnedCount'] == 1 and
                    read['timestampFrequency'] == hz and scan['startedTimestamp'] <= read['beforeTimestamp']
                    <= read['afterTimestamp'] <= scan['endedTimestamp'], 'invalid_historical_read')
            pair[key] = read['rawValue']
        frames[n] = pair
    require(set(frames) == set(range(12)), 'incomplete_historical_sweep')
    return frames


def replay_run(info, trace, summary):
    ctx = trace['stageContext']
    require(ctx['runId'] == info['runId'] and ctx['requestedPowerLimitW'] == info['requestedW']
            and trace['status'] == info['captureStatus'], 'history_identity_mismatch')
    if 'captureId' in trace:
        require(trace['captureId'] == info['captureId'], 'history_capture_mismatch')
    else:
        require(info['legacyIdFromDirectory'] and info['manifest'].split('/')[-2] ==
                'blender-cpu-stage-' + UUID(info['captureId']).hex, 'missing_capture_id')
    windows = []
    all_counts = []
    for suite in trace['suites']:
        for w in suite['renderWindows']:
            if w['status'] != 'complete':
                continue
            call = w.get('call')
            if call:
                require((call['runId'], call['captureId'], call['phase'], call['index'], call['processId']) ==
                        (info['runId'], info['captureId'], suite['phase'], suite['index'], w['processId']),
                        'history_window_identity')
            first, last = w['start']['counters'], w['end']['counters']
            hz = w['timestampFrequency']
            require(w['renderSucceeded'] and hz == suite['timestampFrequency'] and
                    first['endedTimestamp'] <= w['startedTimestamp'] < w['endedTimestamp'] <= last['startedTimestamp'],
                    'invalid_render_boundaries')
            a, b = snapshot(first, hz, call), snapshot(last, hz, call)
            counts = [cycles(a[i], b[i]) for i in range(12)]
            ratios = [c['ratio'] for c in counts]
            all_counts.extend(counts)
            windows.append(dict(phase=suite['phase'], index=suite['index'], scene=w['scene'], ratios=ratios,
                                spread=max(ratios) - min(ratios), ratio=pooled(counts)))
    medians = [median(series) for series in zip(*(w['ratios'] for w in windows), strict=True)]
    separated = sum(w['spread'] >= GAP for w in windows)
    require(len(windows) == summary['count'] and separated == summary['windowsAtLeastOneUnitApart'] and
            medians == summary['logicalProcessorMedians'] and pooled(all_counts) == summary['combinedRatio'],
            'historical_replay_difference')
    return dict(manifest=info['manifest'], sha256=info['manifestSha256'], captureId=info['captureId'],
                captureIdFromDirectory=info['legacyIdFromDirectory'], logicalGroup=0, logicalMedians=medians,
                belowPeers=[i for i, v in enumerate(medians) if median(medians) - v >= GAP],
                combinedRatio=pooled(all_counts), separatedWindows=separated, windows=windows)


def history():
    files = checked_json(REVIEW / 'artifact-index.json', INDEX_SHA)['files']

    def source(name):
        path = REVIEW / name
        return checked_json(path, files[path.relative_to(ROOT).as_posix()]['sha256'])

    inventory = source('power/inventory.json')['runs']
    original = source('processor-crosscheck.json')
    scheduling = source('scheduling/summary.json')
    results, excluded = {}, []
    for short, info in inventory.items():
        item = dict(runId=info['runId'], powerW=info['requestedW'], status=info['status'], category=info['category'])
        if not info.get('fullRender', {}).get('count'):
            excluded.append(item)
            continue
        trace = checked_json(ROOT / info['manifest'], info['manifestSha256'])['captureTrace']
        item.update(replay_run(info, trace, original['runs'][short]))
        fragment = scheduling['results'].get(short)
        if fragment:
            require(fragment['runId'] == item['runId'] and fragment['captureId'] == item['captureId']
                    and fragment['eventsLost'] == 0, 'scheduling_source_mismatch')
        item.update(firstWarmupScheduling=fragment, physicalMapping=None, sameWorkBeforeAndRestored=None,
                    cause=None, formalEligible=False)
        results[short] = item
    require(results.keys() == original['runs'].keys(), 'history_run_set_mismatch')
    return dict(source='archived_manifests', reviewIndexSha256=INDEX_SHA, requests=len(inventory),
                runCount=len(results), windows=sum(len(r['windows']) for r in results.values()),
                descriptionGap=GAP, separatedWindows=sum(r['separatedWindows'] for r in results.values()),
                schedulingScope=scheduling['method'], runs=results, excluded=excluded, formalEligible=False)
