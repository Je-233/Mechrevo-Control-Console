import io
import json
import os
from contextlib import redirect_stdout
from pathlib import Path
import sys
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import Mock, patch
from uuid import UUID

sys.path.insert(0, str(Path(__file__).resolve().parent))
import highest_trace as h


class HighestTraceTests(unittest.TestCase):
    def setUp(self):
        self.tmp = Path(self.enterContext(TemporaryDirectory(dir=h.ROOT / '.test-data')))
        self.ids, real = h.identity()
        self.work = self.tmp / real.name
        self.work.mkdir()
        self.enterContext(patch.dict(os.environ))
        self.enterContext(redirect_stdout(io.StringIO()))
        self.enterContext(patch.object(h, 'identity', return_value=(self.ids, self.work)))
        self.enterContext(patch.object(h, 'SOLO', self.tmp))
        self.enterContext(patch.object(h.trace, 'CONTROL', self.tmp / 'control'))
        for module, names in [(h.trace, ('HERE', 'FRONT')), (h.recorder, (
                'DIAG', 'RUN', 'WORK', 'LAUNCH', 'RESULT', 'PACKAGE', 'CPU', 'INSTANCE', 'SESSIONS',
                'SECONDS', 'RAW_LIMIT', 'RESERVE'))]:
            for name in names:
                self.enterContext(patch.object(module, name, getattr(module, name)))
        self.enterContext(patch.object(h.recorder.subprocess, 'run', side_effect=AssertionError('no native command')))
        self.start = self.enterContext(patch.object(h.recorder.subprocess, 'Popen', side_effect=AssertionError('no child')))
        self.enterContext(patch.object(h.ctypes, 'windll', Mock()))
        h.ctypes.windll.shell32.IsUserAnAdmin.return_value = 0
        self.enterContext(patch.object(h.trace, 'require_control', side_effect=AssertionError('old pair')))
        self.enterContext(patch.object(h.trace, 'run_once', side_effect=AssertionError('no live run')))
        self.enterContext(patch.object(h.recorder, 'record', side_effect=AssertionError('no live trace')))
        self.enterContext(patch.object(h.recorder.time, 'sleep'))
        self.scope = dict(kind='cpu_gaming60_4w3s_v1', applyPl1=60, restorePl1=80, operatingMode=1,
                          profileIndex=0, load=True, warmups=4, scoring=3,
                          scenes=['monster', 'junkshop', 'classroom'], formalEligible=False)
        files = [dict(path=str(f.relative_to(h.ROOT)), sha256=h.digest(f)) for f in
                 (h.FRONT, h.HERE / 'PriorityPackage.ps1', h.IDS_FILE, h.CPU)]
        hashes = {}
        for role in ('baseline', 'candidate'):
            code = self.ids[role]
            folder = h.trace.CONTROL / 'packages' / UUID(code).hex
            folder.mkdir(parents=True)
            h.publish(folder / 'package.json', dict(schemaVersion=4, inputKind='field_diagnostic',
                      packageId=code, status='prepared', executed=False, files=files, scope=self.scope, runtime={}))
            hashes[role] = h.digest(folder / 'package.json')
        self.proof = self.tmp / 'diagnostic-verified.json'
        h.publish(self.proof, dict(schemaVersion=1, executed=False, status='verified', variant='diagnostic',
                  calibration=str(h.CPU.relative_to(h.ROOT)), calibrationSha256=h.digest(h.CPU),
                  packageId=self.ids['candidate'], baselinePackageId=self.ids['baseline'], inputCount=len(files),
                  applyPl1=60, measurementKind=self.scope['kind'], sha256=hashes['candidate'],
                  baselineSha256=hashes['baseline']))
        h.publish(self.tmp / 'diagnostic-baseline.json', dict(schemaVersion=1, packageId=self.ids['baseline'],
                  sha256=hashes['baseline']))

    def fixture_plan(self):
        plan = h.build_plan()
        h.publish(self.work / 'plan.json', plan)
        expected = h.digest(self.work / 'plan.json')
        (self.work / 'plan.sha256').write_text(expected, encoding='ascii')
        return plan, expected

    def test_plan_roundtrip_and_changed_budget_even_with_recomputed_digest(self):
        plan, expected = self.fixture_plan()
        self.assertEqual(h.check_plan(self.work, 'check'), (plan, expected))
        self.assertEqual(h.main([]), 0)
        self.start.assert_not_called()
        self.assertEqual(plan['purpose'], 'standalone_highest_60w')
        self.assertEqual((plan['trackSeconds'], plan['rawBudgetBytes'], plan['reserveBytes']),
                         (1500, 3 * 1024**3, 4 * 1024**3))
        for name in ('highest_trace.py', 'Invoke-Priority60.ps1', 'Start-PriorityRecorder.ps1', 'PriorityPackage.ps1'):
            self.assertIn('.tools/cpu-highest-60/' + name, plan['files'])
        path = self.work / 'plan.json'
        path.write_text(json.dumps(dict(plan, trackSeconds=600), ensure_ascii=False, indent=2), encoding='utf-8')
        with self.assertRaisesRegex(ValueError, '摘要'):
            h.check_plan(self.work, 'check')
        (self.work / 'plan.sha256').write_text(h.digest(path), encoding='ascii')
        with self.assertRaisesRegex(ValueError, '预算'):
            h.check_plan(self.work, 'check')

    def test_old_candidate_or_ordinary_build_does_not_qualify(self):
        verified = h.read(self.proof)
        old = h.read(h.ROOT / 'outputs/cpu-priority/pair-20261212/diagnostic-verified.json')
        ordinary = h.read(h.ROOT / 'outputs/cpu-priority/pair-20261212/control-verified.json')
        for bad in (old, dict(verified, calibration=ordinary['calibration']),
                    dict(verified, calibrationSha256=ordinary['calibrationSha256']), dict(verified, applyPl1=75)):
            self.proof.write_text(json.dumps(bad), encoding='utf-8')
            with self.assertRaises(ValueError):
                h.build_plan()

    def test_reuse_rejected_for_baseline_candidate_and_recorder(self):
        for role in ('baseline', 'candidate'):
            marker = h.trace.CONTROL / 'packages' / UUID(self.ids[role]).hex / 'launch.once'
            marker.touch()
            with self.assertRaisesRegex(ValueError, '使用记录'):
                h.build_plan()
            marker.unlink()
        (self.work / 'recorder.once').touch()
        with self.assertRaisesRegex(ValueError, '残留'):
            h.build_plan()

    def test_missing_or_previous_approval_never_reaches_process_start(self):
        plan, expected = self.fixture_plan()
        args = ['run', '--approved-plan', expected]
        with self.assertRaises(FileNotFoundError):
            h.main(args)
        prior = h.read(h.ROOT / '.tools/wd/36450f122ce7576694a1ab6a3c72f4f6/authorization.json')
        h.publish(self.work / 'authorization.json', prior)
        with self.assertRaises(ValueError):
            h.main(args)
        self.assertNotEqual(prior['runId'], plan['runId'])
        self.start.assert_not_called()
        h.trace.run_once.assert_not_called()
        h.recorder.record.assert_not_called()

    def test_independent_handoff_selects_new_paths_and_keeps_highest_checks(self):
        plan, expected = self.fixture_plan()
        authorization = {k: plan[k] for k in ('variant', 'diagnosticId', 'runId', 'wprInstance', 'packageSha256', 'purpose')}
        authorization.update(planSha256=expected, one60wRunWithSystemTrace=True, approvalByUser=True,
                             conditionsConfirmed=True, maximumUacPrompts=2, trackBudgetSeconds=1500,
                             systemWideWindowsTrace=True, serviceMaySaveOfficialProfileAndLogsOnSystemDrive=True,
                             maximumMeasurementAttempts=1, retryAllowed=False, allow75W=False, allowGpu=False,
                             appliedPl1=60, restorePl1=80)
        h.publish(self.work / 'authorization.json', authorization)
        h.trace.run_once.side_effect = None
        h.trace.run_once.return_value = 0
        self.assertEqual(h.main(['run', '--approved-plan', expected]), 0)
        h.trace.run_once.assert_called_once_with(plan, expected, None)
        self.assertEqual(h.trace.FRONT, h.HERE / 'Invoke-Priority60.ps1')
        self.assertEqual(h.trace.HERE, h.HERE)
        self.assertEqual(h.recorder.CPU, h.CPU)
        self.assertEqual(h.recorder.WORK.name, self.work.name)
        self.assertEqual(h.recorder.LAUNCH.name, UUID(self.ids['candidate']).hex)
        self.assertEqual(h.recorder.INSTANCE, 'WD_' + self.work.name)
        with self.assertRaises(ValueError):
            h.trace.check_priority({'suites': [{'scenes': []}]}, plan['variant'])
        self.start.assert_not_called()

    def test_recorder_failure_waits_for_matching_intent_then_cancels_once(self):
        plan = h.build_plan()
        h.trace.configure(plan)
        h.recorder.WORK = self.work
        h.recorder.LAUNCH = self.tmp / 'foreground'
        h.recorder.RESULT = self.tmp / 'result'
        h.recorder.LAUNCH.mkdir()
        intent = h.recorder.LAUNCH / 'launch-intent.json'
        data = dict(packageId=plan['runId'], sha256=plan['packageSha256'], applyPl1=60,
                    measurementKind=self.scope['kind'], variant='diagnostic')
        def late_intent(_):
            if not intent.exists():
                h.publish(intent, data)
        h.recorder.time.sleep.side_effect = late_intent
        wrapper = Mock(**{'poll.side_effect': [None, None, None, 1]})
        with patch.object(h.recorder, 'send_cancel', wraps=h.recorder.send_cancel) as send:
            result = h.recorder.monitor(plan, Mock(**{'poll.return_value': 1}), wrapper, 0)
            self.assertEqual(result, ('recorder_ended', True))
            self.assertEqual(send.call_count, 2)
        self.assertTrue((self.work / 'stop.request').exists())
        self.assertEqual((h.recorder.LAUNCH / 'cancel.request').read_bytes(), b'cancel')
        self.assertFalse(h.recorder.RESULT.exists())

    def test_manual_cancel_rejects_other_run_and_closed_session(self):
        intent = self.work / 'intent.json'
        data = dict(diagnosticId=self.ids['diagnosticId'], runId=self.ids['candidate'], variant='diagnostic',
                    packageSha256=h.read(self.proof)['sha256'])
        h.publish(intent, dict(data, runId=self.ids['baseline']))
        with self.assertRaises(ValueError):
            h.main(['cancel'])
        intent.write_text(json.dumps(data), encoding='utf-8')
        (self.work / 'closeout.json').touch()
        with self.assertRaises(ValueError):
            h.main(['cancel'])
        self.assertFalse((self.work / 'cancel.request').exists())


if __name__ == '__main__':
    unittest.main(verbosity=2)
