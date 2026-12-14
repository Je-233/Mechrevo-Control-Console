"""只读核对单次完整 CPU 前台原件。恢复观察仅覆盖该次保存的记录。"""

import hashlib
import json
import re
from datetime import datetime
from pathlib import Path
from uuid import UUID


SCENES = ['monster', 'junkshop', 'classroom']


def _require(condition, issue):
    if not condition:
        raise ValueError(issue)


def measurement_kind(power):
    _require(type(power) is int and power in (60, 75), '完整 CPU 测量只支持 60 W 或 75 W')
    return f'cpu_gaming{power}_4w3s_v1'


def _unique(pairs):
    result = dict(pairs)
    _require(len(result) == len(pairs), 'JSON 字段重复')
    return result


def _expect(record, source, **fields):
    _require(isinstance(record, dict), f'{source} 记录缺失或格式不符')
    for key, value in fields.items():
        _require(key in record and type(record[key]) is type(value) and record[key] == value,
                 f'{source} 的 {key} 缺失或不符')


def _guid(value):
    parsed = UUID(value)
    _require(parsed.int and str(parsed) == value.lower(), '运行、基准或采集编号无效')
    return str(parsed)


def _sha(data):
    return hashlib.sha256(data).hexdigest().upper()


def _cleanup(trace):
    facts = trace['cleanup']
    _expect(facts, '采集收尾', captureReturned=True)
    for opened, closed in [('nativeLibraryLoadAttempted', 'nativeLibraryReleased'),
                           ('emiOpenAttempted', 'emiClosed')]:
        _require(facts[opened] is False or facts[closed] is True, f'{closed} 未确认')
    _require(trace['emiCloseError'] is None, 'EMI 关闭失败')
    counters = ((trace.get('renderTelemetry') or {}).get('counters') or {}).get('closeResult')
    for key, receipt in [('temperatureOpenAttempted', trace['temperatureClose']),
                         ('countersOpenAttempted', counters)]:
        if facts[key] is not False or receipt is not None:
            _expect(receipt, key, ok=True)
    initial = (trace['temperatureOpen'] or {}).get('cleanup')
    if initial is not None:
        _expect(initial, '测温初始化清理', ok=True)
    for session in trace['preparation'] + trace['suites']:
        cleanup = session['cleanup']
        if cleanup['startAttempted'] is not False:
            _expect(cleanup, '负载清理', startReturned=True, completionObserved=True, sessionDisposed=True)
            _expect(session, '负载清理', activeProcessCount=0)
            _require(cleanup['terminationAttempted'] is False or cleanup['terminationSucceeded'] is True,
                     '负载停止未确认')
    for suite in trace['suites']:
        _expect(suite, '温控线程', workerJoined=True)
        _require(suite['renderPipeStartAttempted'] is False or suite['renderPipeClosed'] is True,
                 '渲染管道关闭未确认')
        energy = suite.get('fullEnergy')
        if energy is not None or suite['cleanup']['startAttempted']:
            _expect(energy, '周期采样', samplingJoined=True, runId=trace['stageContext']['runId'],
                    captureId=trace['captureId'], phase=suite['phase'], index=suite['index'])


def _recovery(final, stages, raw, applied_power):
    restored = final['recovery'] == 'observed_original'
    _require(restored or final['recovery'] == 'observed_original_without_restore', '未观察到恢复原值')
    _expect(final, '恢复记录', applyAttempted=True, restoreAttempted=restored, hardwareVerified=False,
            recoveryConfirmed=False, FormalEligible=False, ConcurrencyVerified=False, requestCorrelated=False,
            serviceFreshnessConfirmed=False, fullServiceMemoryRecovery='unconfirmed')
    powers = {'Baseline': 80, 'Applied': applied_power, 'BeforeRestore': applied_power if restored else 80}
    order = ['Baseline', 'BeforeApply', 'Applied', 'BeforeRestore']
    if restored:
        powers['Restored'] = 80
        order.extend(['BeforeRestoreRequest', 'Restored'])
        _expect(stages['BeforeRestoreRequest']['value'], '恢复请求', PL1='80')
    _expect(stages['BeforeApply']['value'], '设置请求', PL1=str(applied_power))
    order.extend(['Protocol', 'Finished'])
    observations = final['observations']
    _require([name for name in stages if not re.fullmatch(r'Wait\d+', name)] == order
             and set(observations) == set(stages) - {'BeforeApply', 'BeforeRestoreRequest', 'Protocol', 'Finished'},
             '恢复阶段顺序或观察记录不完整')
    baseline = observations['Baseline']
    origin = baseline['before']
    _expect(origin, '原始服务记录', OperatingMode=1, GamingProfileIndex=0, ProfileName='Mode1_Profile1',
            CPU_PL1=80, CPU_PL2=80, CPU_PL4=165)
    identity = baseline['identity']
    _require(isinstance(identity, str) and identity, '缺少服务身份')
    for name, observation in observations.items():
        _require(stages[name]['value'] == observation, f'{name} 阶段原件与收尾观察不一致')
        _expect(observation, name, valid=True, identity=identity)
        power = powers.get(name, applied_power)
        expected = dict(origin, CPU_PL1=power)
        states = observation['observedStates']
        _require(states and all(state == expected for state in states), f'{name} 服务字段变化')
        if name not in powers:
            _expect(observation, name, serviceOnly=True)
            continue
        _expect(observation, name, before=expected, after=expected, identityBefore=identity,
                identityAfter=identity, firmware=[power, 80, 165], requestCorrelated=False,
                serviceFreshnessConfirmed=False)
        _require(observation.get('serviceOnly', False) is False, f'{name} 缺少完整观察')

    for index, (name, power) in enumerate(powers.items(), 1):
        snapshot = observations[name]['snapshot']
        prefix = f'{list(stages).index(name) + 1:06}-{name}-{index:04}'
        profile_file, main_file = prefix + '-profile.bin', prefix + '-mainOption.bin'
        profile_bytes, main = raw[profile_file], raw[main_file]
        profile = json.loads(profile_bytes, object_pairs_hook=_unique)
        state = observations[name]['before']
        _expect(snapshot, name, profileFile=profile_file, mainOptionFile=main_file,
                profileSha256=_sha(profile_bytes), mainOptionSha256=_sha(main), name=origin['ProfileName'],
                activated=profile['Activated'], pl1=power, pl2=80, pl4=165,
                amdSpl=state['CPU_AmdSPL'], amdSppt=state['CPU_AmdSPPT'])
        _expect(profile, name, Name=origin['ProfileName'], Activated=True)
        _expect(profile['CPU'], name, PL1=power, PL2=80, PL4=165,
                AmdSPL=snapshot['amdSpl'], AmdSPPT=snapshot['amdSppt'])
        profile['CPU']['PL1'] = 80
        normalized = json.dumps(profile, sort_keys=True)
        if name == 'Baseline':
            original, original_main, original_fields = profile_bytes, main, normalized
        _require(main == original_main, f'{name} MainOption 原始字节不符')
        _require(normalized == original_fields, f'{name} profile 非 PL1 字段变化')
        _require(power != 80 or profile_bytes == original, f'{name} profile 原始字节不符')


def review(root: Path, plan: dict, wrapper_exit: int, *, power=60) -> dict:
    """核对原前台记录，保留失败状态。diagnosticId 仅来自调用方计划。"""
    issues = []
    report = dict(status='unknown', captureId=None, recoveryObserved=False, cleanupConfirmed=False,
                  measurementCompleted=False, hardwareVerified=False, recoveryConfirmed=False, issues=issues)
    source = 'plan'

    def read(path):
        nonlocal source
        source = path.relative_to(root).as_posix()
        _require(path.resolve() == path, '原件路径被重定向')
        return path.read_bytes()

    def document(path):
        return json.loads(read(path), object_pairs_hook=_unique)

    try:
        root = root.resolve()
        run, baseline = _guid(plan['runId']), _guid(plan['baselinePackageId'])
        _require(run != baseline and isinstance(plan['diagnosticId'], str) and plan['diagnosticId'].strip(),
                 '诊断标识为空或基准与候选相同')
        _require(all(isinstance(plan[key], str) for key in ('packageSha256', 'baselineSha256')),
                 '包摘要应为字符串')
        digest, base_digest = plan['packageSha256'].upper(), plan['baselineSha256'].upper()
        report.update(runId=run, diagnosticId=plan['diagnosticId'], packageSha256=digest)
        control = root / '.tools/gcu-pl1-control'
        token = UUID(run).hex
        launch = control / 'evidence/full-cpu-launch' / token
        candidate = control / 'packages' / token
        results = control / 'results' / token
        kind = measurement_kind(power)
        receipt = dict(packageId=run, sha256=digest, applyPl1=power, measurementKind=kind)
        exit_record = document(launch / 'exit.json')
        _require(type(wrapper_exit) is int, '前台退出码无效')
        _expect(exit_record, source, **receipt, exitCode=wrapper_exit, cancellationForwardingFailed=False)
        if exit_record['status'] in ('cancelled_before_elevation', 'launch_unconfirmed'):
            report['status'] = exit_record['status']
            issues.append('前台未确认进入测量 ' + report['status'])
            _expect(exit_record, source, nativeExitCode=None,
                    exitCode=1 if report['status'] == 'cancelled_before_elevation' else 2)
            return report
        _expect(exit_record, source, status='exited', nativeExitCode=wrapper_exit)
        intent = document(launch / 'launch-intent.json')
        _expect(intent, source, **receipt)
        verified = document(launch / 'verification.json')
        _expect(verified, source, **receipt, schemaVersion=1, executed=False, status='verified',
                baselinePackageId=baseline, baselineSha256=base_digest)
        packages = []
        for package_id, expected in [(run, digest), (baseline, base_digest)]:
            data = read(control / 'packages' / UUID(package_id).hex / 'package.json')
            _require(_sha(data) == expected, '包 SHA-256 不符')
            package = json.loads(data, object_pairs_hook=_unique)
            _expect(package, source, packageId=package_id, schemaVersion=4, status='prepared',
                    inputKind='field_diagnostic', executed=False)
            packages.append(package)
        current, original = packages
        _expect(current['scope'], '候选范围', kind=kind, applyPl1=power, restorePl1=80, operatingMode=1,
                profileIndex=0, load=True, warmups=4, scoring=3, scenes=SCENES, formalEligible=False)
        _expect(current, '输入基准', scope=original['scope'], runtime=original['runtime'], files=original['files'])
        _require(isinstance(current['files'], list) and current['files'], '包未列出输入')
        _expect(verified, 'verification.json', inputCount=len(current['files']))
        claimed = read(candidate / 'launch.once').decode('utf-8-sig')
        reply = document(candidate / 'launch-completion.json')
        _expect(reply, source, packageId=run)
        status = reply['status']
        _require(status in ('diagnostic_completed', 'failed', 'rejected', 'cancelled', 'conflict', 'launch_failed'),
                 '无法识别原始终态')
        report['status'] = status
        if status != 'diagnostic_completed':
            issues.append(f'原始终态 {status}，前台退出码 {wrapper_exit}')
        _require(wrapper_exit == (0 if status == 'diagnostic_completed' else 1), '退出码与原始终态矛盾')
        _require(document(launch / 'run.stdout.json') == reply, '与 launch-completion.json 不一致')
        _require(not read(launch / 'run.stderr.txt').strip(), '前台错误输出非空')
        source = 'launch-completion.json'
        _require(reply['runPath'] and Path(reply['runPath']) == results, '无本轮运行目录')

        summary = document(results / 'cpu-diagnostic.json')
        _expect(summary, source, kind='gcu_cpu_diagnostic', formalEligible=False, status=status, runId=run)
        files = {}
        for item in summary['files']:
            name = item['path'].replace('\\', '/').split('/')[-1]
            _require(re.fullmatch(r'[A-Za-z0-9-]+\.(json|bin)|started\.once', name)
                     and name != 'cpu-diagnostic.json' and name not in files
                     and item['path'].replace('\\', '/') == (results / name).relative_to(root).as_posix(),
                     '结果清单路径越界、重复或自引用')
            files[name] = item['sha256']
        raw = {}
        for name, expected in files.items():
            raw[name] = read(results / name)
            _require(_sha(raw[name]) == expected, '结果原件 SHA-256 不符')
        actual = {entry.name for entry in results.iterdir() if entry.name != 'cpu-diagnostic.json'
                  and (entry.suffix in ('.json', '.bin') or entry.name == 'started.once')}
        _require(actual == files.keys(), 'cpu-diagnostic.json 未完整列出原件')
        _require(raw['started.once'].decode('utf-8-sig') == run, 'started.once 身份不符')
        records, stages = {}, {}
        for name in sorted(raw):
            if name.endswith('.json'):
                source = name
                record = records[name] = json.loads(raw[name], object_pairs_hook=_unique)
                _expect(record, name, runId=run)
                if name[0].isdigit():
                    stage = record['stage']
                    _require(stage not in stages and name == f'{len(stages) + 1:06}-{stage}.json',
                             '阶段编号、名称或顺序不符')
                    stages[stage] = record
        source = 'completion.json'
        completion = records[source]
        final = completion['value']
        _expect(completion, source, stage='Finished')
        _require(stages['Finished']['value'] == final, '与 Finished 阶段不一致')
        _expect(final, source, inputKind='field_diagnostic', status=status, closed=True, evidenceComplete=True)
        _require(isinstance(final['recovery'], str), '缺少恢复状态')
        _expect(summary, 'cpu-diagnostic.json', closed=True, evidenceComplete=True, recovery=final['recovery'])
        report['recovery'] = final['recovery']
        _require('work' in final and summary['captureId'] is not None, '无工作进程或采集记录')
        work = final['work']
        request, worker = records['cpu-request.json'], records['cpu-worker-result.json']
        capture = _guid(request['captureId'])
        _require(capture != run, '采集编号与运行编号相同')
        for label, record in [('cpu-request', request), ('cpu-worker-result', worker), ('cpu-diagnostic', summary)]:
            _expect(record, label, schemaVersion=3, captureId=capture, runId=run, packageSha256=digest,
                    inputKind='field_diagnostic', measurementKind=kind)
        applied = f"{list(stages).index('Applied') + 1:06}-Applied.json"
        _require(Path(request['appliedPath']) == (results / applied).relative_to(root)
                 and request['appliedSha256'] == files[applied], 'cpu-request 未绑定本轮 Applied')
        _require(Path(work['workerResult']['path']) == (results / 'cpu-worker-result.json').relative_to(root)
                 and work['workerResult']['sha256'] == files['cpu-worker-result.json'], 'worker 回执不符')
        _expect(worker, 'cpu-worker-result', requestSha256=files['cpu-request.json'])
        _expect(document(results / 'cpu-worker-started.once'), 'cpu-worker-started.once', schemaVersion=1,
                runId=run, captureId=capture, requestSha256=files['cpu-request.json'])
        manifest_path = Path('.tools/blender/results') / ('blender-cpu-stage-' + UUID(capture).hex) / 'blender-open-data-manifest.json'
        _require(Path(worker['manifestPath']) == manifest_path, '采集清单路径不符')
        data = read(root / manifest_path)
        _require(_sha(data) == worker['manifestSha256'], '采集清单 SHA-256 不符')
        trace = json.loads(data, object_pairs_hook=_unique)['captureTrace']
        _expect(trace, source, captureId=capture)
        context = trace['stageContext']
        _expect(context, source, runId=run, measurementKind=kind, mode='gaming', requestedPowerLimitW=power,
                stage='scan', measurementIndex=1, scoreClock=True, controlVerified=False, formalEligible=False,
                workloadId=f'blender-cpu-5.2.0-full-{power}w-4w3s-v1')
        _expect(context['diagnosticSource'], source, kind='gcu_service_diagnostic', runId=run,
                evidenceRelativePath=request['appliedPath'], evidenceSha256=files[applied])
        _require(trace['status'] in ('capture_completed', 'capture_incomplete'), '未知采集状态')
        report.update(captureId=capture, manifestSha256=worker['manifestSha256'], captureStatus=trace['status'])

        source = '回执时间'
        stamps = [datetime.fromisoformat(value) for value in (
            intent['atUtc'], verified['atUtc'], claimed, stages['Applied']['recordedAtUtc'],
            trace['startedUtc'], trace['endedUtc'], completion['recordedAtUtc'], exit_record['atUtc'])]
        _require(all(stamp.tzinfo for stamp in stamps) and stamps == sorted(stamps) and stamps[4] < stamps[5],
                 '前台、采集或控制收尾时间不符')
        if 'BeforeRestore' in stages:
            _require(stamps[5] <= datetime.fromisoformat(stages['BeforeRestore']['recordedAtUtc']) <= stamps[6],
                     '恢复前观察时间不符')
        source = '清理'
        _expect(work, source, started=True, settled=True, cleanupConfirmed=True)
        _expect(summary, 'cpu-diagnostic.json', cleanupConfirmed=True)
        _expect(worker, 'cpu-worker-result', cleanupConfirmed=True, cleanupErrors=[])
        _require('worker:close_failed' not in work['errors'] and 'work:cleanup_unconfirmed' not in final['errors'],
                 '清理标志与错误记录矛盾')
        _cleanup(trace)
        report['cleanupConfirmed'] = True

        source = '恢复'
        protocol = stages['Protocol']['value']
        sent = [event['packetId'] for event in protocol if event['kind'] == 'publish']
        received = [event['packetId'] for event in protocol if event['kind'] == 'receive_Pubcomp']
        _require(sent and sent == received, 'Protocol 发布与完成回执不符')
        _recovery(final, stages, raw, power)
        report['recoveryObserved'] = True

        source = '测量'
        measured = work['measurementCompleted']
        _require(type(measured) is bool and summary['measurementCompleted'] is measured,
                 '测量完成标志与总结矛盾')
        _require(type(worker['measurementCompleted']) is bool and type(worker['cancelled']) is bool
                 and type(work['cancelled']) is bool and (not worker['cancelled'] or work['cancelled']),
                 '工作进程完成或取消标志矛盾')
        if status == 'diagnostic_completed':
            _expect(final, source, errors=[], sessionError=None)
            for record in (work, worker, trace):
                _expect(record, source, cancelled=False, errors=[])
            _require(measured and worker['measurementCompleted'] is True and trace['status'] == 'capture_completed',
                     '成功终态缺少完整采集回执')
            expected = [(phase, index + 1) for phase, count in [('warmup', 4), ('scoring', 3)] for index in range(count)]
            _require([(suite['phase'], suite['index']) for suite in trace['suites']] == expected, '未完成四套预热和三套计分')
            for suite in trace['suites']:
                _expect(suite, source, status='complete', exitCode=0, activeProcessCount=0, error=None, thermalStop=None)
                _require([scene['scene'] for scene in suite['scenes']] == SCENES
                         and suite['totalSamplesPerMinute'] > 0
                         and all(type(scene['samplesPerMinute']) in (int, float) and scene['samplesPerMinute'] > 0
                                 for scene in suite['scenes']), '场景成绩不完整')
            report['measurementCompleted'] = True
    except (OSError, ValueError, KeyError, TypeError, AttributeError, RecursionError) as error:
        issues.append(f'{source} 核对失败 ({type(error).__name__}) {error}')
    return report
