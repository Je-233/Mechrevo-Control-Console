"""Offline only. Compare count deltas by Windows processor address, never by row order."""
from collections import defaultdict
from fractions import Fraction
import math
from pathlib import Path
from statistics import median
from uuid import UUID

ROOT = Path(__file__).resolve().parents[2]
PHASES = ('before', 'applied', 'restored')
# The archived within-window spreads were <=0.094 or >=1.875. This is a descriptive split only.
GAP = 1.0


def require(ok, reason):
    if not ok:
        raise ValueError(reason)


def integer(n, minimum=0):
    return type(n) is int and n >= minimum


def processors(rows):
    result = {}
    for row in rows:
        g, n = row['group'], row['number']
        require(integer(g) and g <= 65535 and integer(n) and n < 64, 'invalid_processor_address')
        key = (g, n)
        require(key not in result, 'duplicate_processor_address')
        result[key] = row
    return result


def cycles(first, last):
    a = last['aperf'] - first['aperf']
    m = last['mperf'] - first['mperf']
    require(a > 0 and m > 0, 'non_increasing_counter')
    return dict(aperfDelta=a, mperfDelta=m, ratio=a / m)


def pooled(rows):
    return sum(row['aperfDelta'] for row in rows) / sum(row['mperfDelta'] for row in rows)


def phase_data(phase, topology, hz, lower, upper, previous):
    start, end = phase['startQpc'], phase['endQpc']
    require(integer(start) and integer(end) and lower <= start < end <= upper, 'work_outside_phase')
    first, last = processors(phase['first']), processors(phase['last'])
    require(first.keys() == last.keys() == topology.keys(), 'processor_set_mismatch')
    for scan, lo, hi in [(first, lower, start), (last, end, upper)]:
        for row in scan.values():
            times = [row[k] for k in ('aperfStartQpc', 'aperfEndQpc', 'mperfStartQpc', 'mperfEndQpc')]
            require(all(integer(t) for t in times) and lo <= times[0] <= times[1] <= times[2] <= times[3] <= hi,
                    'counter_outside_phase')
            require(all(integer(row[k]) and row[k] < 2**64 for k in ('aperf', 'mperf')), 'invalid_counter')
    logical, grouped = [], defaultdict(list)
    for address, binding in sorted(topology.items()):
        left, right = first[address], last[address]
        if previous:
            require(all(previous[address][k] <= left[k] for k in ('aperf', 'mperf')), 'counter_rollback')
        counts = cycles(left, right)
        row = dict(group=address[0], number=address[1], core=binding['core'], **counts,
                   extraMs=(right['mperfEndQpc'] - left['aperfStartQpc'] - end + start) * 1000 / hz)
        logical.append(row)
        grouped[binding['core']].append(row)
    cores = [dict(core=core, ratio=pooled(rows), logicalCount=len(rows)) for core, rows in sorted(grouped.items())]
    return dict(name=phase['name'], startQpc=start, endQpc=end, durationMs=(end - start) * 1000 / hz,
                ratio=pooled(logical), firstC=phase['firstC'], lastC=phase['lastC'], onAc=phase['onAc'],
                logical=logical, cores=cores), last


def attach_activity(phase, data, topology):
    start, end = phase['startQpc'], phase['endQpc']
    activity = phase.get('activity')
    readings = {}
    if activity and activity['hasWindow'] is True:
        a, b = activity['start'], activity['end']
        require(a and a['queryError'] is None and b['queryError'] is None and
                integer(a['fileTime'], 1) and integer(b['fileTime'], 1) and a['fileTime'] < b['fileTime'] and
                all(integer(t) for t in (a['startQpc'], a['endQpc'], b['startQpc'], b['endQpc'])) and
                max(r['mperfEndQpc'] for r in phase['first']) <= a['startQpc'] <= a['endQpc'] <= start and
                end <= b['startQpc'] <= b['endQpc'] <= min(r['aperfStartQpc'] for r in phase['last']),
                'activity_outside_phase')
        bindings = [row['binding'] for row in activity['readings']]
        require(processors(bindings) == topology, 'activity_processor_mismatch')
        readings = {(r['binding']['group'], r['binding']['number']): r for r in activity['readings']}
        data['activityExtraQpc'] = b['endQpc'] - a['startQpc'] - (end - start)
    scheduled = {}
    evidence = phase.get('scheduling')
    if evidence is not None:
        require(evidence['sessionId'] == phase['sessionId'] and evidence['startQpc'] == start and
                evidence['endQpc'] == end and evidence['qpcFrequency'] == phase['qpcFrequency'],
                'scheduling_window_mismatch')
        require(integer(evidence['eventsLost']), 'invalid_event_count')
        if evidence['eventsLost'] == 0:
            scheduled = processors(evidence['rows'])
            require(scheduled.keys() == topology.keys(), 'scheduling_processor_mismatch')
    for row in data['logical']:
        key = row['group'], row['number']
        sample = readings.get(key)
        for field, error in [('busyPercent', 'busyError'), ('limitPercent', 'limitError'), ('limitFlags', 'flagsError')]:
            v = sample[field] if sample and sample[error] is None else None
            if v is not None:
                require(type(v) in (int, float) and math.isfinite(v) and v >= 0, 'invalid_activity')
                if field == 'busyPercent':
                    require(v <= 100, 'invalid_busy_time')
                if field == 'limitFlags':
                    require(integer(v) and v < 2**32, 'invalid_flags')
            row[field] = v
        row['schedulingPercent'] = None
        if key in scheduled:
            parts = {k: scheduled[key][k] for k in ('work', 'other', 'idle', 'unknown')}
            require(all(integer(v) for v in parts.values()) and sum(parts.values()) == end - start,
                    'incomplete_scheduling_coverage')
            row['schedulingPercent'] = {k: v * 100 / (end - start) for k, v in parts.items()}


def compare(doc):
    require(doc['schema'] == 'cpu-core-v1' and doc['source'] in ('simulation', 'offline_import'), 'unknown_format')
    session, watts, hz = doc['sessionId'], doc['powerW'], doc['qpcFrequency']
    require(str(UUID(session)) == session and watts in (60, 75) and integer(hz, 1), 'invalid_identity')
    topology = processors(doc['topology'])
    require(topology and all(integer(v['core']) for v in topology.values()), 'missing_topology')
    require(len({(v['core'], v['group']) for v in topology.values()}) ==
            len({v['core'] for v in topology.values()}), 'core_in_multiple_groups')
    control = doc['control']
    bounds = [control[k] for k in ('begin', 'applyRequest', 'applyObserved', 'restoreRequest', 'restoreObserved', 'end')]
    require(all(integer(t) for t in bounds) and all(x < y for x, y in zip(bounds, bounds[1:])), 'control_order')
    require(control['originalW'] == control['restoredW'] == 80 and control['appliedW'] == watts and
            control['cleanupConfirmed'] is True, 'control_not_complete')
    require([phase['name'] for phase in doc['phases']] == list(PHASES), 'three_phases_required')
    work = doc['phases'][0]['work']
    require(isinstance(work['sha256'], str) and len(work['sha256']) == 64 and len(bytes.fromhex(work['sha256'])) == 32
            and integer(work['units'], 1) and integer(work['threads'], 1) and work['threads'] == len(topology),
            'workload_not_specified')
    results, missing, previous = [], [], None
    for phase, lo, hi in zip(doc['phases'], bounds[::2], bounds[1::2], strict=True):
        require((phase['sessionId'], phase['powerW'], phase['qpcFrequency']) == (session, watts, hz), 'mixed_session')
        require(phase['work'] == work and phase['unitsCompleted'] == work['units']
                and integer(phase['unitsCompleted'], 1), 'different_or_incomplete_work')
        require(phase['onAc'] is True and all(type(phase[k]) is int and 0 <= phase[k] < 95
                for k in ('firstC', 'lastC')), 'missing_or_invalid_conditions')
        result, previous = phase_data(phase, topology, hz, lo, hi, previous)
        attach_activity(phase, result, topology)
        result['policy'] = phase.get('policy')
        if not result['policy']:
            missing.append(phase['name'] + ':policy')
        for key in ('busyPercent', 'limitPercent', 'limitFlags', 'schedulingPercent'):
            if any(row[key] is None for row in result['logical']):
                missing.append(phase['name'] + ':' + key)
        if any(r['schedulingPercent'] and r['schedulingPercent']['unknown'] for r in result['logical']):
            missing.append(phase['name'] + ':partialScheduling')
        ratios = [Fraction(r['aperfDelta'], r['mperfDelta']) for r in result['logical']]
        result['spread'] = float(max(ratios) - min(ratios))
        midpoint = median(ratios)
        for r, ratio in zip(result['logical'], ratios, strict=True):
            r['belowPeers'] = midpoint - ratio >= GAP
        results.append(result)

    changes = []
    for before, applied, restored in zip(*(p['logical'] for p in results), strict=True):
        a, b, c = (Fraction(r['aperfDelta'], r['mperfDelta']) for r in (before, applied, restored))
        drop = a - b >= GAP
        changes.append(dict(group=before['group'], number=before['number'], core=before['core'],
                            belowPeers=[r['belowPeers'] for r in (before, applied, restored)],
                            appliedMinusBefore=float(b - a), restoredMinusBefore=float(c - a),
                            dropFromBefore=drop, stillLowerAfterRestore=drop and a - c >= GAP))
    drops = sum(x['dropFromBefore'] for x in changes)
    return dict(source=doc['source'], sessionId=session, powerW=watts, qpcFrequency=hz, work=work,
                control=control, phases=results, logicalChanges=changes, descriptionGap=GAP,
                dropScope='all' if drops == len(changes) else 'some' if drops else 'none',
                alreadyBelowPeers=[f"{r['group']}:{r['number']}" for r in changes if r['belowPeers'][0]],
                missing=missing, hardwareCause=None, hardwareRecoveryConfirmed=False,
                effectiveMHz=None, exactScoreWindowW=None, formalEligible=False)
