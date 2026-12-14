"""仅使用模拟采样、临时文件和只读历史原件，无现场入口。"""
from contextlib import redirect_stdout
from copy import deepcopy
import io
import json
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import Mock, patch
from uuid import uuid4

sys.path.insert(0, str(Path(__file__).resolve().parent))
import limit
import analysis

SESSION = str(uuid4())
PLAN = dict(diagnosticId=SESSION, mode='watch', runId=str(uuid4()))
SHA = 'D' * 64


def fixture(mode='watch'):
    result = [dict(type='header', schema=1, session=SESSION, digest=SHA, mode=mode,
                   frequency=1000, periodMs=1000, openErrors={}, energyOpenError=None)]
    for i in range(6):
        t = 1000 * (i + 1)
        values = dict(frequencyMHz=2000 + i, busyPercent=i * 10, performancePercent=125,
                      limitFlags=0 if i < 3 else 4, limitPercent=100) if i else {}
        result.append(dict(type='sample', index=i, start=t, end=t+10,
                           pdh=dict(fileTime=t, errors={}, values=values), energyError=None,
                           energy=dict(energyPwh=i*5_000_000_000, deviceTime100Ns=t*10_000,
                                       readStartedTimestamp=t+2, readCompletedTimestamp=t+4)))
    result.append(dict(type='end', count=6, reason='stopped' if mode == 'watch' else 'probe_complete',
                       closeStatus=0, session=SESSION))
    return result


def parse(records, mode='watch'):
    return analysis.intervals([json.dumps(r) for r in records], dict(PLAN, mode=mode), SHA)


class StreamTests(unittest.TestCase):
    def test_probe_ignores_first_frame_and_keeps_uncapped_values_and_flags(self):
        stream = parse(fixture('probe'), 'probe')
        s = analysis.summary(stream['rows'], stream['first'], stream['last'])
        self.assertEqual(5, s['intervalCount'])
        self.assertEqual(125, s['performancePercent']['median'])
        self.assertEqual(['0x00000000', '0x00000004'], s['limitFlags'])
        self.assertIsNone(s['effectiveClockMHz'])
        self.assertAlmostEqual(18, s['observedPackageW'])
        self.assertFalse(analysis.missing_signals(stream))

    def test_interval_crossing_apply_does_not_leak_into_window(self):
        rows = parse(fixture())['rows']
        self.assertEqual(0, analysis.summary(rows, 1001, 3009)['intervalCount'])
        s = analysis.summary(rows, 2000, 3010)
        self.assertEqual(1, s['intervalCount'])
        self.assertEqual(20, s['busyPercent']['median'])

    def test_energy_weighted_by_device_duration(self):
        rows = [dict(start=1, end=2, values={}, energy=(500_000_000, 1_000_000)),
                dict(start=3, end=4, values={}, energy=(3_000_000_000, 3_000_000))]
        self.assertAlmostEqual(31.5, analysis.summary(rows, 1, 4)['observedPackageW'])

    def test_missing_counters_and_emi_are_not_zero(self):
        data = fixture()
        data[0].update(openErrors={'query': 1}, energyOpenError='access denied')
        for row in data[1:-1]:
            row.update(energy=None, pdh=dict(values={}, fileTime=None, errors={}))
        stream = parse(data)
        self.assertEqual({'frequencyMHz', 'busyPercent', 'observedPackageW'}, set(analysis.missing_signals(stream)))
        report = analysis.summary(stream['rows'], 0, 9000)
        for key in ['limitFlags', 'busyPercent', 'observedPackageW']:
            self.assertIsNone(report[key])

    def test_counter_error_and_energy_reset(self):
        data = fixture()
        data[2]['pdh']['values'].pop('busyPercent')
        data[2]['pdh']['errors']['busyPercent'] = 1
        data[2]['energy']['deviceTime100Ns'] = data[1]['energy']['deviceTime100Ns']
        first = analysis.summary(parse(data)['rows'], 1000, 2010)
        self.assertIsNone(first['busyPercent'])
        self.assertIsNone(first['observedPackageW'])
        self.assertEqual(2001, first['frequencyMHz']['median'])

    def test_duplicate_pdh_time_and_missing_samples(self):
        data = fixture()
        data[2]['pdh']['fileTime'] = data[1]['pdh']['fileTime']
        self.assertEqual({}, parse(data)['rows'][0]['values'])
        data[-2].update(start=8100, end=8110, energy=None, energyError='unavailable')
        stream = parse(data)
        self.assertEqual([5], stream['gaps'])
        self.assertEqual(4, len(stream['rows']))

    def test_intermittent_stream_is_not_ready(self):
        data = fixture('probe')
        for sample in data[3:6]:
            sample['pdh']['values'].pop('frequencyMHz')
        result = parse(data, 'probe')
        self.assertEqual(['consecutiveJointSamples'], analysis.missing_signals(result))

    def test_device_elapsed_three_seconds_for_one_local_second(self):
        data = fixture()
        data[2]['energy']['deviceTime100Ns'] += 20_000_000
        result = parse(data)
        self.assertEqual([1, 2], result['unavailableEnergyIndices'])
        section = analysis.summary(result['rows'], 1000, 2010)
        self.assertIsNone(section['observedPackageW'])
        self.assertEqual(2001, section['frequencyMHz']['median'])

    def test_truncated_foreign_and_failed_recordings_are_rejected(self):
        for index, change in [(0, {'digest': 'B'*64}), (-1, {'session': str(uuid4())}),
                              (-1, {'reason': 'budget'}), (-1, {'closeStatus': 1}),
                              (2, {'index': 0}), (1, {'end': 900}), (0, {'frequency': 0})]:
            data = fixture()
            data[index].update(change)
            with self.subTest(change=change), self.assertRaises(ValueError):
                parse(data)
        with self.assertRaises(ValueError):
            parse(fixture()[:-1])

    def test_nonfinite_and_inconsistent_counter_values(self):
        for key, value in [('limitFlags', 1.2), ('busyPercent', float('nan')), ('frequencyMHz', -1)]:
            data = fixture()
            data[2]['pdh']['values'][key] = value
            with self.assertRaises(ValueError):
                parse(data)

    def test_windows_bound_to_same_clock_and_session(self):
        stages = dict(Baseline=2050, BeforeApply=2100, Applied=2200, BeforeRestore=4200,
                      Restored=4300, Finished=4350)
        trace = dict(timestampFrequency=1000, renderTelemetry={'script': {'files': []}},
                     suites=[dict(startedTimestamp=2400, endedTimestamp=4100,
                                                           renderWindows=[], scenes=[], phase='warmup', index=1)])
        with patch.object(analysis, 'load_run', return_value=({}, stages, trace, {})):
            stream = parse(fixture())
            checks = [[1000, 2040], [4500, 6010]]
            result = analysis.analyze(PLAN['runId'], PLAN, stream, checks)
            self.assertEqual(10, result['phases']['beforeFileCheck']['busyPercent']['median'])
            self.assertEqual(50, result['phases']['afterFileCheck']['busyPercent']['median'])
            self.assertIsNone(result['phases']['appliedBeforeWarmup']['observedPackageW'])
            self.assertEqual('partial', result['observer'])
            self.assertIn('appliedBeforeWarmup', result['missingJointCoverage'])
            self.assertEqual(30, result['phases']['firstWarmup']['busyPercent']['median'])
            for row in stream['rows'][2:]:
                row['values'].clear()
            incomplete = analysis.analyze(PLAN['runId'], PLAN, stream, checks)
            self.assertIn('afterFileCheck', incomplete['missingJointCoverage'])
            self.assertIn('firstWarmup', incomplete['missingJointCoverage'])
            for change in ({'session': str(uuid4())}, {'frequency': 999}, {'first': 2200}):
                with self.assertRaises(ValueError):
                    analysis.analyze(PLAN['runId'], PLAN, dict(stream, **change), checks)
            with self.assertRaises(ValueError):
                analysis.analyze(PLAN['runId'], PLAN, stream, [[1000, 2200], checks[1]])


class ComparisonTests(unittest.TestCase):
    def setUp(self):
        self.report = dict(runId='prior', measurement=dict(measurementCompleted=True, manifestSha256=SHA),
                           renderScript={'cacheKey': 'score-stage-v1', 'files': {'main.py': SHA}},
                           official=dict(stages={'Applied': {'pl1W': 60, 'profileSha256': SHA}}), scenes=[])
        for phase, n in [('warmup', 4), ('scoring', 3)]:
            for index in range(1, n + 1):
                for name, power, speed in [('monster', 54, 40), ('junkshop', 52, 32), ('classroom', 55, 21)]:
                    self.report['scenes'].append(dict(phase=phase, index=index, scene=name, usable=True,
                                                      workload={'threads': 12}, renderPackageW=power + index,
                                                      samplesPerMinute=speed + index))
        self.reference = deepcopy(analysis.comparison_data(self.report))
        self.report['runId'] = 'current'

    def test_cap_is_not_a_power_floor_and_one_signal_is_not_a_joint_drop(self):
        rows = self.report['scenes']
        rows[0]['renderPackageW'] = 18
        rows[1]['samplesPerMinute'] = 12
        result = analysis.compare_performance(self.report, self.reference)
        self.assertEqual(('no_joint_drop', 0), (result['status'], result['jointLowCount']))
        rows[14].update(renderPackageW=18, samplesPerMinute=15)
        result = analysis.compare_performance(self.report, self.reference)
        self.assertEqual(('some_below_reference', 1), (result['status'], result['jointLowCount']))
        self.assertEqual(dict(phase='scoring', index=1, scene='classroom'), result['firstJointLow'])

    def test_low_from_first_scene_is_diagnostic_only(self):
        for row in self.report['scenes']:
            row.update(renderPackageW=18, samplesPerMinute=12)
        result = analysis.compare_performance(self.report, self.reference)
        self.assertEqual('all_below_reference', result['status'])
        self.assertEqual(21, result['jointLowCount'])
        self.assertEqual('warmup', result['firstJointLow']['phase'])
        self.assertTrue(self.report['measurement']['measurementCompleted'])

    def test_incomplete_invalid_or_failed_data_cannot_mean_normal(self):
        rows = self.report['scenes']
        for case in [dict(scenes=rows[:-1]), dict(scenes=[rows[1], *rows[1:]]),
                     dict(measurement={'measurementCompleted': False}),
                     dict(scenes=[dict(rows[0], renderPackageW=None), *rows[1:]]),
                     dict(scenes=[dict(rows[0], usable=False), *rows[1:]])]:
            with self.subTest(keys=case.keys()):
                result = analysis.compare_performance(dict(self.report, **case), self.reference)
                self.assertEqual('insufficient_evidence', result['status'])
                self.assertIsNone(result['jointLowCount'])
        with patch.object(analysis, 'analyze', return_value=dict(self.report, scenes=[])), self.assertRaises(ValueError):
            analysis.reference_from_run('legacy')

    def test_different_workload_settings_and_same_run_are_not_compared(self):
        other_script = dict(self.report['renderScript'], files={'main.py': 'A' * 64})
        for changes, label in [(dict(runId='current'), 'same_run'), (dict(controls={}), 'different_settings'),
                               (dict(renderScript=other_script), 'different_workload')]:
            ref = dict(self.reference, **changes)
            self.assertEqual(label, analysis.compare_performance(self.report, ref)['status'])
        for row in self.report['scenes']:
            row['workload']['threads'] = 6
        self.assertEqual('different_workload', analysis.compare_performance(self.report, self.reference)['status'])


class EntryTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        limit.BUILD.mkdir(parents=True, exist_ok=True)

    def mock_runtime(self):
        folder = Path(self.enterContext(TemporaryDirectory(dir=limit.BUILD)))
        for name in ('python.exe', 'python313.dll', 'python3.dll', 'dotnet.exe',
                     'CpuLimitObserver.dll', 'PerformanceTuner.Core.dll',
                     'CpuLimitObserver.deps.json', 'CpuLimitObserver.runtimeconfig.json'):
            (folder / name).write_bytes(name.encode('ascii'))
        self.enterContext(patch.multiple(limit, PYTHON=folder / 'python.exe', DOTNET=folder / 'dotnet.exe',
                                         APP=folder / 'CpuLimitObserver.dll'))
        self.enterContext(patch.object(sys, 'executable', str(limit.PYTHON)))

    def test_plan_binds_candidate_to_its_own_power_and_baseline(self):
        self.mock_runtime()
        with TemporaryDirectory(dir=limit.BUILD) as tmp, patch.object(limit, 'CONTROL', Path(tmp)):
            root = Path(tmp)
            run, base = uuid4(), uuid4()
            scope = dict(kind='cpu_gaming75_4w3s_v1', applyPl1=75, restorePl1=80, operatingMode=1, profileIndex=0,
                         load=True, warmups=4, scoring=3, scenes=['monster', 'junkshop', 'classroom'], formalEligible=False)
            candidate = dict(packageId=str(run), schemaVersion=4, status='prepared', executed=False,
                             inputKind='field_diagnostic', scope=scope, runtime={},
                             files=[dict(path=str(root / 'Start-GcuFullCpuMeasurement.ps1'), sha256=SHA)])
            original = root / 'packages' / base.hex / 'package.json'
            path = root / 'packages' / run.hex / 'package.json'
            path.parent.mkdir(parents=True)
            original.parent.mkdir()
            for power in (60, 75):
                scope.update(kind=f'cpu_gaming{power}_4w3s_v1', applyPl1=power)
                original.write_text(json.dumps(dict(candidate, packageId=str(base))), encoding='utf8')
                path.write_text(json.dumps(candidate), encoding='utf8')
                pointer = dict(schemaVersion=1, packageId=str(base), sha256=limit.digest(original))
                (root / f'full{power}-input-baseline.json').write_text(json.dumps(pointer), encoding='utf8')
                plan = limit.make_plan(SESSION, str(run))
                self.assertEqual((power, scope['kind'], str(base)), (plan['applyPl1'], plan['measurementKind'], plan['baselinePackageId']))
            with patch.object(limit, 'reference_from_run', return_value={'controls': {'Applied': {'pl1W': 60}}}), \
                    self.assertRaisesRegex(ValueError, '相同功耗档位'):
                limit.make_plan(SESSION, str(run), str(uuid4()))
            for changes in [dict(kind='cpu_gaming60_4w3s_v1'), dict(applyPl1=80), dict(applyPl1=75.0)]:
                path.write_text(json.dumps(dict(candidate, scope=dict(scope, **changes))), encoding='utf8')
                with self.subTest(changes=changes), self.assertRaises(ValueError):
                    limit.make_plan(SESSION, str(run))

    def test_readiness_requires_recent_unbroken_joint_data_after_hashing(self):
        stream = parse(fixture())
        limit.check_ready(stream, 6100)
        with self.assertRaises(ValueError):
            limit.check_ready(stream, 8011)
        with self.assertRaises(ValueError):
            limit.check_ready(dict(stream, rows=stream['rows'][:-1]), 6100)
        stream['rows'][-2]['energy'] = None
        self.assertFalse(analysis.missing_signals(stream))
        with self.assertRaises(ValueError):
            limit.check_ready(stream, 6100)

    def test_watch_handoff_without_starting_any_process(self):
        for outcome in ['timeout', 'late', 'stale', 'budget', 'complete']:
            with self.subTest(outcome=outcome), TemporaryDirectory(dir=limit.BUILD) as temp:
                root = Path(temp)
                token = PLAN['runId'].replace('-', '')
                pkg = root / 'packages' / token / 'package.json'
                pkg.parent.mkdir(parents=True)
                pkg.write_text(json.dumps(dict(files=[])), encoding='utf8')
                plan = dict(PLAN, applyPl1=75, seconds=1700 if outcome == 'budget' else 2100, packageSha256=limit.digest(pkg))
                (root / 'samples.jsonl').write_text(''.join(json.dumps(x) + '\n' for x in fixture()[:-1]), encoding='utf8')
                front = root / 'evidence/full-cpu-launch' / token
                ticks = iter([1500, 5900, 6030, 8100 if outcome == 'stale' else 6100, 8000, 9000])

                def clock(ptr):
                    ptr._obj.value = next(ticks)
                    return 1

                def start_after_ready(seconds):
                    if seconds == .25 and outcome in ('late', 'complete'):
                        self.assertTrue((root / 'before.json').is_file())
                        front.mkdir(parents=True)
                        (front / 'launch-intent.json').write_text('{}', encoding='utf8')
                        (front / 'exit.json').write_text('{"exitCode":0}', encoding='utf8')

                observed = dict(measurementCompleted=True, recoveryObserved=True, issues=[])
                with patch.object(limit, 'CONTROL', root), patch.object(limit.ctypes, 'WinDLL', create=True) as win, \
                        patch.object(limit, 'time') as timer, patch.object(limit.closeout, 'review', return_value=observed) as review, \
                        redirect_stdout(io.StringIO()) as output:
                    win.return_value.QueryPerformanceCounter.side_effect = clock
                    stop = {'complete': 10.25, 'stale': 13}.get(outcome, 130.01)
                    timer.monotonic.side_effect = [0, 1, 10, 10, stop]
                    timer.sleep.side_effect = start_after_ready
                    proc = Mock()
                    proc.poll.return_value = None
                    if outcome == 'complete':
                        limit.watch(plan, proc, root, SHA)
                        self.assertIn('75 W 候选 ' + PLAN['runId'], output.getvalue())
                        review.assert_called_once_with(limit.ROOT, plan, 0, power=75)
                        self.assertEqual([8000, 9000], limit.document(root / 'after.json'))
                    else:
                        error = {'budget': '剩余记录时间', 'stale': '过期'}.get(outcome, '启动意图')
                        with self.assertRaisesRegex(ValueError, error):
                            limit.watch(plan, proc, root, SHA)
                        self.assertFalse((root / 'after.json').exists())
                        self.assertEqual(outcome != 'budget', '已记录设置前' in output.getvalue())

    def test_default_and_prepare_are_file_only(self):
        self.mock_runtime()
        with TemporaryDirectory(dir=limit.BUILD) as tmp, patch.object(limit, 'WORK', Path(tmp)), \
                patch.object(limit.subprocess, 'Popen', side_effect=AssertionError('process started')):
            output = io.StringIO()
            with redirect_stdout(output):
                limit.main([])
            self.assertEqual([], list(Path(tmp).iterdir()))
            output = io.StringIO()
            with redirect_stdout(output):
                limit.main(['prepare'])
            receipt = json.loads(output.getvalue())
            folder = Path(receipt['path']).parent
            self.assertEqual('probe', limit.check_session(folder, receipt['sha256'])['mode'])
            with self.assertRaises(ValueError):
                limit.check_session(folder, 'A'*64)
            limit.APP.write_bytes(b'changed')
            with self.assertRaisesRegex(ValueError, '已变化'):
                limit.check_session(folder, receipt['sha256'])
            (folder / 'attempt.once').touch()
            with self.assertRaisesRegex(ValueError, '已使用'):
                limit.check_session(folder, receipt['sha256'])

    def test_file_comparison_rejects_changed_inputs_and_escape(self):
        ticks = iter([100, 200, 300])
        item = dict(path='.tools/cpu-limit-diagnostic/limit.py', sha256=limit.digest(limit.HERE / 'limit.py'))
        self.assertEqual([100, 200], limit.compare_files([item], ticks.__next__))
        with self.assertRaises(ValueError):
            limit.compare_files([dict(item, sha256='0'*64)], ticks.__next__)
        with self.assertRaises(ValueError):
            limit.local(limit.ROOT / '../outside')

    def test_any_use_marker_blocks_candidate(self):
        with TemporaryDirectory(dir=limit.BUILD) as tmp, patch.object(limit, 'CONTROL', Path(tmp)):
            run = uuid4()
            limit.unused(str(run))
            marker = Path(tmp) / 'evidence/full-cpu-launch' / run.hex
            marker.mkdir(parents=True)
            with self.assertRaises(ValueError):
                limit.unused(str(run))


if __name__ == '__main__':
    unittest.main(verbosity=2)
