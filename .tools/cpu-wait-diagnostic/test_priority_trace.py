import copy
import json
from contextlib import redirect_stdout
from datetime import datetime, timedelta, timezone
import io
import os
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import Mock, patch
from uuid import UUID

sys.path.insert(0, str(Path(__file__).resolve().parent))
import priority_trace as t
import diagnostic as r
import export_wait


def approval(plan):
    return dict(variant=plan['variant'], diagnosticId=plan['diagnosticId'], runId=plan['runId'],
                wprInstance=plan['wprInstance'], planSha256='test', packageSha256=plan['packageSha256'],
                one60wRunWithSystemTrace=True, approvalByUser=True, conditionsConfirmed=True, maximumUacPrompts=2,
                trackBudgetSeconds=1500, systemWideWindowsTrace=True,
                serviceMaySaveOfficialProfileAndLogsOnSystemDrive=True, maximumMeasurementAttempts=1,
                retryAllowed=False, allow75W=False, allowGpu=False)


class PriorityTraceTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.plans = {v: t.build_plan(v, all_inputs=False, completed=True) for v in t.VARIANTS}

    def setUp(self):
        self.enterContext(patch.dict(os.environ))
        self.enterContext(redirect_stdout(io.StringIO()))
        self.cmd = self.enterContext(patch.object(r.subprocess, 'run', side_effect=AssertionError('no native command')))
        self.start = self.enterContext(patch.object(r.subprocess, 'Popen', side_effect=AssertionError('no process')))
        self.space = self.enterContext(patch.object(r.shutil, 'disk_usage', return_value=Mock(free=8 * t.GIB)))
        self.enterContext(patch.object(r.time, 'sleep'))
        for name in ('DIAG', 'RUN', 'WORK', 'LAUNCH', 'RESULT', 'PACKAGE', 'CPU', 'INSTANCE', 'SESSIONS',
                     'SECONDS', 'RAW_LIMIT', 'RESERVE'):
            self.enterContext(patch.object(r, name, getattr(r, name)))
        self.tmp = Path(self.enterContext(TemporaryDirectory(dir=t.ROOT / '.test-data')))
        self.choose('control')

    def choose(self, variant):
        self.plan = self.plans[variant]
        t.configure(self.plan)
        self.assertEqual(r.WORK.name, r.DIAG.hex)
        self.assertEqual(r.LAUNCH.name, r.RUN.hex)
        self.assertEqual(r.CPU.parent.name, variant)
        r.WORK = self.tmp / variant
        r.WORK.mkdir(exist_ok=True)
        r.LAUNCH = r.WORK / 'launch'
        r.RESULT = r.WORK / 'result'

    def test_two_plans_match_previous_verification_and_differ_in_identity(self):
        a, b = self.plans.values()
        for key in ('runId', 'packageSha256', 'baselinePackageId', 'diagnosticId', 'wprInstance', 'calibrationSha256'):
            self.assertNotEqual(a[key], b[key])
        for key in ('scope', 'trackSeconds', 'rawBudgetBytes', 'reserveBytes'):
            self.assertEqual(a[key], b[key])
        for v, plan in self.plans.items():
            stored = t.read(t.PAIR / (v + '-verified.json'))
            self.assertEqual(stored['packageId'], plan['runId'])
            self.assertEqual(stored['sha256'], plan['packageSha256'])
            self.assertEqual(plan['files'][Path(plan['calibration']).as_posix()], stored['calibrationSha256'])
            self.assertNotIn('.tools/gcu-pl1-control/full60-input-baseline.json', plan['files'])
            self.assertEqual(plan['measurementInputs'], 6532)

    def test_crossed_authorization_or_old_budget_cannot_start(self):
        ok = approval(self.plan)
        t.check_approval(self.plan, 'test', ok)
        for changed in [approval(self.plans['diagnostic']), dict(ok, approvalByUser=False), dict(ok, trackBudgetSeconds=600),
                        dict(ok, maximumMeasurementAttempts=True), dict(ok, conditionsConfirmed=False),
                        dict(ok, retryAllowed=True), dict(ok, planSha256='other')]:
            with self.assertRaises(ValueError):
                t.check_approval(self.plan, 'test', changed)

    def test_published_plan_round_trip_still_checks_raw_bytes_and_expected_content(self):
        for variant, plan in self.plans.items():
            folder = self.tmp / '.tools/wd' / UUID(plan['diagnosticId']).hex
            folder.mkdir(parents=True)
            path, marker = folder / 'plan.json', folder / 'plan.sha256'
            t.publish(path, plan)
            original = t.digest(path)
            marker.write_text(original, encoding='ascii')
            with patch.object(t, 'ROOT', self.tmp), patch.object(t, 'build_plan', return_value=plan):
                self.assertEqual(t.check_plan(variant), (plan, original))
                path.write_bytes(path.read_bytes().replace(b'\r\n', b'\n'))
                with self.assertRaises(ValueError):
                    t.check_plan(variant)
                marker.write_text(t.digest(path), encoding='ascii')
                self.assertEqual(t.check_plan(variant)[0], plan)
                path.write_bytes(path.read_bytes().replace(b'"trackSeconds": 1500', b'"trackSeconds": 600'))
                marker.write_text(t.digest(path), encoding='ascii')
                with self.assertRaises(ValueError):
                    t.check_plan(variant)

    def test_600_seconds_no_longer_ends_recording_and_real_limits_still_apply(self):
        for v in t.VARIANTS:
            self.choose(v)
            (r.WORK / 'raw').mkdir()
            self.space.return_value.free = 7 * t.GIB
            with patch.object(r.time, 'monotonic', return_value=600) as now:
                self.assertIsNone(r.budget_reason(r.SECONDS))
                now.return_value = 1499.9
                self.assertIsNone(r.budget_reason(r.SECONDS))
                self.space.return_value.free = 4 * t.GIB - 1
                self.assertEqual(r.budget_reason(r.SECONDS), 'space_low')
                now.return_value = 1500
                self.assertEqual(r.budget_reason(r.SECONDS), 'time_limit')
            self.assertEqual(r.RAW_LIMIT, 3 * t.GIB)
            self.assertEqual(r.RESERVE, 4 * t.GIB)

    def test_low_space_rejected_before_intent_or_history(self):
        self.space.return_value.free = 7 * t.GIB - 1
        with self.assertRaisesRegex(ValueError, '7 GiB'):
            t.run_once(self.plan, 'test', None)
        self.assertEqual(list(r.WORK.iterdir()), [])
        self.start.assert_not_called()

    def test_recorder_or_history_rejected_never_starts_measurement(self):
        with patch.object(r, 'history', side_effect=ValueError('blocked')):
            self.assertEqual(t.run_once(self.plan, 'test', None), 1)
        self.start.assert_not_called()
        self.choose('diagnostic')
        self.start.side_effect = [Mock(**{'poll.return_value': 1, 'wait.return_value': 1})]
        with patch.object(r, 'history'):
            self.assertEqual(t.run_once(self.plan, 'test', 49), 1)
        self.assertEqual(self.start.call_count, 1)
        self.assertIsNone(t.read(r.WORK / 'closeout.json')['wrapperExit'])

    def record_files(self, reason='frontend_stop'):
        sessions, files = [], []
        (r.WORK / 'raw').mkdir()
        (r.WORK / 'analysis').mkdir()
        (r.WORK / 'output').mkdir(exist_ok=True)
        for role, name in {**r.SESSIONS, 'merged': 'capture'}.items():
            f = r.WORK / ('output' if role == 'merged' else 'raw') / (name + '.etl')
            f.write_bytes(role.encode())
            files.append(dict(Role=role, Path=str(f), Size=f.stat().st_size, Sha256=t.digest(f)))
            if role != 'merged':
                sessions.append(dict(sessionName=name, requestedName=name, role=role, logFileName=str(f),
                                     ready=True, clock='qpc', clientContext=1, logFileMode=1, error=None, win32Result=0))
        t.publish(r.WORK / export_wait.CLOCK_FILE, dict(ready=True, runId=str(r.RUN), sessions=sessions,
                  runtimeVersion='10.0.15', timestampFrequency=10000000, timestampSource='System.Diagnostics.Stopwatch'))
        t.publish(r.WORK / 'ready.json', r.stamp(planSha256='test', clocksSha256=t.digest(r.WORK / export_wait.CLOCK_FILE)))
        t.publish(r.WORK / export_wait.ETL_FILE, dict(RunId=str(r.RUN), Files=files))
        t.publish(r.WORK / 'recorder.json', r.stamp(started=True, stopped=True, idle=True, reason=reason,
                                                    cancelAttempted=False, issues=[]))

    def test_trace_files_cannot_be_replaced_or_borrowed(self):
        self.record_files()
        self.assertEqual(t.trace_evidence(r.WORK, self.plan, 'test')['recorderReason'], 'frontend_stop')
        with self.assertRaises(ValueError):
            t.trace_evidence(r.WORK, self.plans['diagnostic'], 'test')
        (r.WORK / 'output/capture.etl').write_bytes(b'wrong!')
        with self.assertRaises(ValueError):
            t.trace_evidence(r.WORK, self.plan, 'test')

    def test_previously_saved_trace_can_be_verified_without_recording(self):
        old = t.ROOT / '.tools/wd/49ec55b3bc6d442688620058e508f0a2'
        result = t.trace_evidence(old, t.read(old / 'plan.json'), t.digest(old / 'plan.json'))
        original = t.read(old / 'closeout.json')
        self.assertEqual(result.pop('recorderReason'), 'time_limit')
        self.assertTrue(all(original[k] == v for k, v in result.items()))

    def test_duplicate_collector_or_wrong_clock_is_not_a_complete_recording(self):
        self.record_files()
        path = r.WORK / export_wait.CLOCK_FILE
        clocks = t.read(path)
        system, runtime = clocks['sessions']
        ready = r.WORK / 'ready.json'
        for sessions in ([system, system], [system, dict(runtime, clock='system_time')]):
            path.write_text(json.dumps(dict(clocks, sessions=sessions)), encoding='utf-8')
            ready.write_text(json.dumps(dict(t.read(ready), clocksSha256=t.digest(path))), encoding='utf-8')
            with self.assertRaisesRegex(ValueError, '会话'):
                t.trace_evidence(r.WORK, self.plan, 'test')

    def test_ready_receipt_pins_plan_and_original_clock_bytes(self):
        self.record_files()
        with self.assertRaisesRegex(ValueError, 'planSha256'):
            t.trace_evidence(r.WORK, self.plan, 'other')
        path = r.WORK / export_wait.CLOCK_FILE
        path.write_text(json.dumps(dict(t.read(path), timestampFrequency=9000000)), encoding='utf-8')
        with self.assertRaisesRegex(ValueError, 'clocksSha256'):
            t.trace_evidence(r.WORK, self.plan, 'test')

    def test_timed_out_or_depleted_recording_requests_cancel_once(self):
        for v, expected in zip(t.VARIANTS, ('time_limit', 'space_low')):
            self.choose(v)
            r.LAUNCH.mkdir()
            t.publish(r.LAUNCH / 'launch-intent.json', dict(packageId=str(r.RUN), variant=v,
                      sha256=self.plan['packageSha256'], applyPl1=60, measurementKind='cpu_gaming60_4w3s_v1'))
            self.space.return_value.free = 3 * t.GIB
            wrapper = Mock(**{'poll.side_effect': [None, None, 1]})
            with patch.object(r, 'send_cancel', wraps=r.send_cancel) as send:
                self.assertEqual(r.monitor(self.plan, Mock(**{'poll.return_value': None}), wrapper,
                                 0 if v == 'control' else float('inf')), (expected, True))
                self.assertEqual(send.call_count, 1)
            self.assertTrue((r.WORK / 'stop.request').exists())
            self.assertEqual((r.LAUNCH / 'cancel.request').read_bytes(), b'cancel')

    def test_each_frontend_hands_off_the_selected_package_only(self):
        def launch(args, **kwargs):
            v = self.plan['variant']
            if args[4] == t.HERE / 'Start-PriorityRecorder.ps1':
                self.assertEqual(args[5:], ['-Variant', v, '-ApprovedPlan', 'test'])
            else:
                self.assertEqual(args[4:], [t.FRONT, '-Variant', v, '-PackageId', str(r.RUN),
                                 '-ExpectedSha256', self.plan['packageSha256'], '-Start'])
                self.record_files()
                r.RESULT.mkdir()
                (r.RESULT / 'cpu-worker-result.json').touch()
            return Mock(**{'poll.return_value': None, 'wait.return_value': 0})

        self.start.side_effect = launch
        measured = dict(issues=[], variantConfirmed=True, measurementCompleted=True,
                        recoveryObserved=True, cleanupConfirmed=True, firstTemperatureC=52)
        for v in t.VARIANTS:
            self.choose(v)
            with patch.object(r, 'history') as history, patch.object(r, 'await_recorder', return_value=1500), \
                    patch.object(t, 'measurement_review', return_value=measured):
                self.assertEqual(t.run_once(self.plan, 'test', None if v == 'control' else 49), 0)
                self.assertEqual(history.call_count, 2)
            result = t.read(r.WORK / 'closeout.json')
            self.assertTrue(result['completed'])
            if v == 'diagnostic':
                self.assertTrue(result['initialTemperaturesComparable'])
            self.assertFalse(result['formalEligible'])
        self.assertEqual(self.start.call_count, 4)

    def test_priority_and_render_evidence_are_checked_on_every_suite(self):
        scene = dict(deviceType='CPU', systemCpuThreads=12, deviceCpuThreads=12)
        trace = dict(suites=[dict(scenes=[scene] * 3) for _ in range(7)])
        t.check_priority(trace, 'control')
        with self.assertRaises(ValueError):
            t.check_priority(trace, 'diagnostic')
        for suite in trace['suites']:
            suite['safetyPriority'] = dict(original='aboveNormal', requested='highest', applied='highest',
                                           restored='aboveNormal', applyError=None, restoreError=None)
        t.check_priority(trace, 'diagnostic')
        with self.assertRaises(ValueError):
            t.check_priority(trace, 'control')
        for changed in [dict(restored='highest'), dict(applied='aboveNormal'), dict(restoreError='failed')]:
            bad = copy.deepcopy(trace)
            bad['suites'][-1]['safetyPriority'].update(changed)
            with self.assertRaises(ValueError):
                t.check_priority(bad, 'diagnostic')
        scene['deviceCpuThreads'] = 11
        with self.assertRaises(ValueError):
            t.check_priority(trace, 'diagnostic')

    def test_second_version_requires_success_and_ten_minutes_from_exit(self):
        now = datetime.now(timezone.utc)
        def previous(exit_age):
            return dict(issues=[], cleanupConfirmed=True, recoveryObserved=True, variantConfirmed=True,
                        status='diagnostic_completed', measurementCompleted=True, firstTemperatureC=52,
                        exitUtc=(now - timedelta(seconds=exit_age)).isoformat())

        with patch.object(t, 'check_plan', return_value=(self.plan, 'test')), \
                patch.object(t, 'measurement_review') as review, patch.object(t, 'trace_evidence', return_value={}), \
                patch.object(t, 'read') as read:
            for age, ok in [(599.99, False), (600, True), (800, False)]:
                review.return_value = previous(age)
                summary = r.stamp(variant='control', planSha256='test', issues=[], wrapperExit=0, recorderExit=0,
                                  cancelRequested=age == 800, historyAllowedAfter=True, completed=True,
                                  recorderReason='frontend_stop', measurement=review.return_value)
                read.side_effect = [approval(self.plan), summary]
                if ok:
                    self.assertEqual(t.require_control(now), 52)
                else:
                    with self.assertRaises(ValueError):
                        t.require_control(now)


if __name__ == '__main__':
    unittest.main(verbosity=2)
