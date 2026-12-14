"""仅使用已收尾的完整游戏模式 CPU 原件和可选的独立采样记录。"""
import hashlib
import json
import math
from pathlib import Path
from statistics import median
import sys
from uuid import UUID

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / '.tools/cpu-wait-diagnostic'))
import closeout
from closeout import _require as require

CONTROL = ROOT / '.tools/gcu-pl1-control'
METRICS = ('frequencyMHz', 'busyPercent', 'performancePercent', 'utilityPercent', 'limitPercent', 'limitFlags')


def document(path):
    require(path.resolve() == path and path.is_relative_to(ROOT), '原件路径超出工程或经过重定向')
    return json.loads(path.read_bytes(), object_pairs_hook=closeout._unique)


def energy_delta(a, b, freq=None):
    if not a or not b:
        return None
    ticks = b['deviceTime100Ns'] - a['deviceTime100Ns']
    delta = b['energyPwh'] - a['energyPwh']
    if ticks <= 0 or delta <= 0:
        return None
    if freq:
        # 沿用 EmiCpuPowerWindow.MatchesLocalDuration 的两端包络比较，容差 5 毫秒。
        shortest = b['readStartedTimestamp'] - a['readCompletedTimestamp']
        longest = b['readCompletedTimestamp'] - a['readStartedTimestamp']
        if max(abs(ticks * freq - span * 10_000_000) for span in (shortest, longest)) > 50_000 * freq:
            return None
    return delta, ticks


def intervals(lines, plan, digest, *, preview=False):
    """预览用于启动前确认采样能力，最终分析必须有结束回执。"""
    records = [json.loads(line, object_pairs_hook=closeout._unique) for line in lines]
    require(len(records) >= 4, '缺少首样本、后续读数或结束回执')
    header, *samples = records
    closeout._expect(header, '采样头', type='header', schema=1, session=plan['diagnosticId'],
                     digest=digest, mode=plan['mode'], periodMs=1000)
    if not preview:
        footer = samples.pop()
        closeout._expect(footer, '采样结束', type='end', session=plan['diagnosticId'], count=len(samples),
                         reason='probe_complete' if plan['mode'] == 'probe' else 'stopped', closeStatus=0)
    freq = header['frequency']
    require(type(freq) is int and freq > 0, '采样时钟频率无效')
    require(len(samples) == 6 if plan['mode'] == 'probe' else len(samples) <= 2101, '样本数量异常')
    output = []
    gaps = []
    unavailable = []
    for i, row in enumerate(samples):
        closeout._expect(row, '样本', type='sample', index=i)
        require(type(row['start']) is int and type(row['end']) is int
                and 0 < row['start'] <= row['end'], '样本时间无效')
        energy = row['energy']
        if energy is not None:
            require(not row['energyError'] and not header['energyOpenError']
                    and row['start'] <= energy['readStartedTimestamp'] <= energy['readCompletedTimestamp'] <= row['end']
                    and all(type(energy[k]) is int and energy[k] >= 0 for k in ('energyPwh', 'deviceTime100Ns')),
                    '能量来源或读取时间矛盾')
        if not i:
            continue
        prev = samples[i - 1]
        require(prev['end'] < row['start'], '采样时间倒退或重叠')
        if row['end'] - prev['start'] > 2 * freq:
            gaps.append(i)
            continue
        values = {}
        pdh = row['pdh']
        prior = prev['pdh']
        if (prior['fileTime'] and pdh['fileTime'] and pdh['fileTime'] > prior['fileTime']
                and 'query' not in header['openErrors'] and 'query' not in pdh['errors']
                and 'query' not in prior['errors']):
            for key, value in pdh['values'].items():
                require(key in METRICS and key not in pdh['errors'] and key not in header['openErrors']
                        and type(value) in (int, float) and math.isfinite(value) and value >= 0,
                        '计数器数值与状态矛盾')
                if key == 'limitFlags':
                    require(int(value) == value and value <= 0xffffffff, '限制标志无效')
                values[key] = value
        pair = energy_delta(prev['energy'], energy, freq)
        if pair is None:
            unavailable.append(i)
        output.append(dict(index=i, start=prev['start'], end=row['end'], values=values, energy=pair))
    return dict(frequency=freq, session=header['session'], openErrors=header['openErrors'], energyOpenError=header['energyOpenError'],
                gaps=gaps, unavailableEnergyIndices=unavailable, rows=output,
                first=samples[0]['start'], last=samples[-1]['end'])


def summary(rows, left, right):
    # 只有前后两次读取都落在阶段内，才把整段差值归入该阶段。
    selected = [row for row in rows if left <= row['start'] and row['end'] <= right]
    result = dict(intervalCount=len(selected), effectiveClockMHz=None,
                  jointIntervals=sum(joint(row) for row in selected))
    energy = [row['energy'] for row in selected if row['energy'] is not None]
    result['energyIntervals'] = len(energy)
    result['observedPackageW'] = (sum(e for e, _ in energy) * .036 / sum(t for _, t in energy)
                                  if energy else None)
    for key in METRICS:
        points = [row['values'][key] for row in selected if key in row['values']]
        if key == 'limitFlags':
            result[key] = sorted({f'0x{int(x):08X}' for x in points}) or None
            result['limitFlagSamples'] = len(points)
        else:
            result[key] = dict(count=len(points), min=min(points), median=median(points), max=max(points)) if points else None
    return result


def joint(row):
    return (row['energy'] is not None and row['values'].get('frequencyMHz', 0) > 0
            and 'busyPercent' in row['values'])


def missing_signals(stream):
    """至少两个可对照的连续采样间隔，缺少可选限制标志不影响其他读数。"""
    rows = stream['rows']
    missing = [key for key in ('frequencyMHz', 'busyPercent')
               if sum(key in row['values'] for row in rows) < 2]
    if sum(row['energy'] is not None for row in rows) < 2:
        missing.append('observedPackageW')
    if not missing and not any(joint(a) and joint(b) and a['index'] + 1 == b['index']
                               for a, b in zip(rows, rows[1:])):
        missing.append('consecutiveJointSamples')
    return missing


def load_run(run_id, plan=None):
    uid = UUID(run_id).hex
    front = CONTROL / 'evidence/full-cpu-launch' / uid
    results = CONTROL / 'results' / uid
    if plan is None:
        receipt = document(front / 'verification.json')
        plan = dict(runId=run_id, diagnosticId='offline-' + uid, applyPl1=receipt['applyPl1'], packageSha256=receipt['sha256'],
                    baselinePackageId=receipt['baselinePackageId'], baselineSha256=receipt['baselineSha256'])
    require(plan['runId'] == run_id, '运行与计划不匹配')
    # 首版已封存的观察计划没有档位字段，只支持 60 W。
    review = closeout.review(ROOT, plan, document(front / 'exit.json')['exitCode'], power=plan.get('applyPl1', 60))
    require(review['cleanupConfirmed'] and review['recoveryObserved'] and
            (review['measurementCompleted'] or (review['status'] == 'failed' and len(review['issues']) == 1)),
            '原件验收未通过 ' + str(review['issues']))
    capture = UUID(review['captureId']).hex
    path = ROOT / '.tools/blender/results' / ('blender-cpu-stage-' + capture) / 'blender-open-data-manifest.json'
    raw = path.read_bytes()
    require(hashlib.sha256(raw).hexdigest().upper() == review['manifestSha256'], '采集清单已变化')
    trace = json.loads(raw, object_pairs_hook=closeout._unique)['captureTrace']
    stages, controls = {}, {}
    for item in document(results / 'cpu-diagnostic.json')['files']:
        name = Path(item['path']).name
        if name[0].isdigit() and name.endswith('.json'):
            raw = (results / name).read_bytes()
            require(hashlib.sha256(raw).hexdigest().upper() == item['sha256'], '控制阶段摘要变化')
            stage = json.loads(raw, object_pairs_hook=closeout._unique)
            stages[stage['stage']] = stage['monotonicTick']
            if stage['stage'] in ('Baseline', 'Applied', 'BeforeRestore', 'Restored'):
                value = stage['value']
                state = value['before']
                controls[stage['stage']] = dict(operatingMode=state['OperatingMode'], profile=state['ProfileName'],
                                                gamingProfileIndex=state['GamingProfileIndex'], pl1W=state['CPU_PL1'],
                                                profileSha256=value['snapshot']['profileSha256'])
    require(review['recovery'] == 'observed_original' and 'Restored' in stages, '无本轮恢复边界')
    return review, stages, trace, controls


def comparison_data(report):
    """仅比较完整的同场景渲染。设置值是上限，不能拿它做最低功耗要求。"""
    if not report['measurement']['measurementCompleted'] or not report['renderScript']:
        return None
    expected = [(phase, i + 1, scene) for phase, n in [('warmup', 4), ('scoring', 3)]
                for i in range(n) for scene in closeout.SCENES]
    scenes = report['scenes']
    if [(s['phase'], s['index'], s['scene']) for s in scenes] != expected:
        return None
    by_scene = {}
    for s in scenes:
        watts, speed = s['renderPackageW'], s['samplesPerMinute']
        if not s['usable'] or watts is None or not math.isfinite(speed) or min(watts, speed) <= 0:
            return None
        ref = by_scene.setdefault(s['scene'], dict(workload=s['workload'], minW=watts, minSamplesPerMinute=speed))
        if ref['workload'] != s['workload']:
            return None
        ref['minW'] = min(ref['minW'], watts)
        ref['minSamplesPerMinute'] = min(ref['minSamplesPerMinute'], speed)
    return dict(runId=report['runId'], manifestSha256=report['measurement']['manifestSha256'],
                controls=report['official']['stages'], renderScript=report['renderScript'], byScene=by_scene)


def reference_from_run(run_id):
    reference = comparison_data(analyze(run_id))
    require(reference is not None, '对照必须完整通过且 21 次渲染均有能量与成绩')
    return reference


def compare_performance(report, reference):
    result = dict(referenceRunId=reference['runId'], referenceManifestSha256=reference['manifestSha256'],
                  status='insufficient_evidence', firstJointLow=None, jointLowCount=None)
    current = comparison_data(report)
    if current is None:
        return result
    if current['runId'] == reference['runId']:
        return dict(result, status='same_run')
    if current['controls'] != reference['controls']:
        return dict(result, status='different_settings')
    baseline = reference['byScene']
    if (current['renderScript'] != reference['renderScript'] or
            any(s['workload'] != baseline[name]['workload'] for name, s in current['byScene'].items())):
        return dict(result, status='different_workload')
    count = 0
    for s in report['scenes']:
        ref = baseline[s['scene']]
        low = s['renderPackageW'] < ref['minW'] and s['samplesPerMinute'] < ref['minSamplesPerMinute']
        s['comparison'] = dict(referenceMinW=ref['minW'], referenceMinSamplesPerMinute=ref['minSamplesPerMinute'],
                               bothBelowReference=low)
        if low:
            if not count:
                result['firstJointLow'] = {k: s[k] for k in ('phase', 'index', 'scene')}
            count += 1
    result.update(jointLowCount=count, compared=len(report['scenes']),
                  status='all_below_reference' if count == len(report['scenes']) else
                         'some_below_reference' if count else 'no_joint_drop')
    return result


def analyze(run_id, plan=None, stream=None, checks=None, reference=None):
    review, stages, trace, controls = load_run(run_id, plan)
    freq = trace['timestampFrequency']
    rows = stream['rows'] if stream else []
    first = trace['suites'][0]
    start = stages['BeforeApply']
    applied = stages['Applied']
    restore = stages['BeforeRestore']
    restored = stages['Restored']
    require(stages['Baseline'] <= start < applied <= first['startedTimestamp'] < trace['suites'][-1]['endedTimestamp']
            <= restore < restored <= stages['Finished'], '控制和采集时间顺序不符')
    phases = {'preApply': (stream['first'] if stream else start, start),
              'appliedBeforeWarmup': (applied, first['startedTimestamp']),
              'firstWarmup': (first['startedTimestamp'], first['endedTimestamp']),
              'afterRestore': (restored, stream['last'] if stream else restored)}
    if stream:
        require(plan and plan['mode'] == 'watch' and stream['session'] == plan['diagnosticId'] and stream['frequency'] == freq
                and stream['first'] < start and stream['last'] > restored, '外部采样与现场时钟或范围不符')
        if checks:
            pre, post = checks
            require(stream['first'] <= pre[0] < pre[1] <= start and restored <= post[0] < post[1] <= stream['last'],
                    '文件核对没有完整落在设置前和恢复后')
            phases.update(beforeFileCheck=pre, afterFileCheck=post)
    scenes = []
    script = trace['renderTelemetry']['script']
    script_id = dict(cacheKey=script['cacheKey'], entryPoint=script['entryPoint'],
                     files={item['path']: item['sha256'] for item in script['files']}) if script['files'] else None
    for suite in trace['suites']:
        scores = {score['scene']: score for score in suite['scenes']}
        for window in suite['renderWindows']:
            left, right = window['startedTimestamp'], window['endedTimestamp']
            require(applied <= left < right <= restore and window['timestampFrequency'] == freq,
                    '渲染与控制时钟不匹配')
            raw = energy_delta(window['start']['energy'], window['end']['energy'])
            watts = raw[0] * .036 / raw[1] if raw else None
            if watts is not None:
                require(math.isclose(watts, window['averagePackagePowerW'], rel_tol=1e-9), '渲染能耗复算不符')
            score = scores.get(window['scene'])
            timing = (score.get('scoreTiming') if score else None) or {}
            issue = timing.get('issue') or (None if timing.get('interval') else '计分时间区间缺失')
            usable = (not issue and window['status'] == 'complete' and window['renderSucceeded']
                      and window['call']['sceneChecksum'] == score['sceneChecksum'] and score['deviceType'] == 'CPU')
            workload = None
            if usable:
                workload = dict(cpu=trace['host']['brand'], blender=suite['blenderSha256'],
                                launcher=suite['launcherSha256'],
                                checksum=score['sceneChecksum'], threads=score['deviceCpuThreads'],
                                timeLimitSeconds=score['timeLimitSeconds'], powerScope=window['powerScope'])
            scenes.append(dict(phase=suite['phase'], index=suite['index'], scene=window['scene'],
                               renderPackageW=watts, samplesPerMinute=score['samplesPerMinute'] if score else None,
                               usable=usable, timingIssue=issue, workload=workload, observer=summary(rows, left, right)))
    phase_results = {k: summary(rows, *bounds) for k, bounds in phases.items()}
    for key, (left, right) in phases.items():
        phase_results[key]['durationSeconds'] = (right - left) / freq if stream or left != right else None
    missing = [key for key, result in phase_results.items() if not result['jointIntervals']]
    missing.extend(f"{s['phase']}/{s['index']}/{s['scene']}" for s in scenes if not s['observer']['jointIntervals'])
    state = 'no_observer'
    if stream:
        state = 'partial' if missing or stream['gaps'] or any(not joint(r) for r in rows) else 'recorded'
    report = dict(runId=run_id, measurement=review, formalEligible=False, renderScript=script_id,
                  official=dict(stages=controls, serviceFreshnessConfirmed=False, hardwareVerified=False),
                  observer=state, missingJointCoverage=missing, scoreWindowPowerW=None,
                  hardwareLimitReason=None, frequency=freq, stageTicks=stages,
                  phases=phase_results, scenes=scenes,
                  limits='Service settings, render comparisons and system counters do not establish a hardware limit.')
    if reference:
        report['performanceComparison'] = compare_performance(report, reference)
    return report
