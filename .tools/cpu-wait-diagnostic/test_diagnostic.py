import copy
from contextlib import redirect_stdout
import io
import json
import os
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory
import unittest
from unittest.mock import Mock, patch
import xml.etree.ElementTree as ET

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
import diagnostic as d
import closeout


class DiagnosticTests(unittest.TestCase):
    def setUp(self):
        temp = TemporaryDirectory(dir=HERE)
        self.addCleanup(temp.cleanup)
        base = Path(temp.name)
        self.enterContext(patch.multiple(d, WORK=base, LAUNCH=base / 'launch', RESULT=base / 'result'))
        self.enterContext(patch.dict(os.environ))
        self.enterContext(redirect_stdout(io.StringIO()))
        self.enterContext(patch.object(d.time, 'sleep'))
        self.enterContext(patch.object(d.shutil, 'disk_usage', return_value=Mock(free=9 * 1024**3)))
        self.execute = self.enterContext(patch.object(d.subprocess, 'run', side_effect=AssertionError('禁止真实命令')))
        self.start = self.enterContext(patch.object(d.subprocess, 'Popen', side_effect=AssertionError('禁止真实启动')))
        self.clocks = dict(runId=str(d.RUN), ready=True, timestampSource='System.Diagnostics.Stopwatch',
                           timestampFrequency=10000000, runtimeVersion='10.0.15', sessions=[
            dict(role=role, ready=True, sessionName=name, requestedName=name, win32Result=0, error=None,
                 clock='qpc', clientContext=1, logFileMode=0xa800081,
                 logFileName=str(base / 'raw' / (name + '.etl'))) for role, name in d.SESSIONS.items()])
        self.plan = dict(packageSha256='A' * 64)
        self.intent = dict(packageId=str(d.RUN), sha256=self.plan['packageSha256'], applyPl1=60,
                           measurementKind='cpu_gaming60_4w3s_v1')

    def test_clock_and_path_mismatch(self):
        for key, value in [('role', 'clr'), ('sessionName', 'other'), ('logFileMode', 3),
                           ('logFileMode', 1025), ('clientContext', 2), ('logFileName', 'other.etl')]:
            with self.subTest(key=key):
                bad = copy.deepcopy(self.clocks)
                bad['sessions'][0][key] = value
                with self.assertRaises(ValueError):
                    d.check_clocks(bad)

    def test_profile_keeps_two_sequential_streams_without_stacks(self):
        xml = ET.parse(d.PROFILE)
        self.assertEqual([p.get('LoggingMode') for p in xml.findall('.//Profile')], ['File'])
        self.assertEqual(xml.find('.//DeletePreMergedTraceFiles').get('Value'), 'false')
        self.assertEqual(xml.find('.//SkipMerge').get('Value'), 'false')
        self.assertEqual(xml.find('.//EventProvider/Keywords/Keyword').get('Value'), '0x40000000001')
        keywords = {e.get('Value') for e in xml.findall('.//SystemProvider/Keywords/Keyword')}
        self.assertEqual(keywords, {'ProcessThread', 'ReadyThread', 'CSwitch', 'Timer', 'Interrupt', 'DPC'})
        self.assertFalse(xml.findall('.//Stack'))

    def test_recorded_loss_or_foreign_session_not_ready(self):
        good = self.active()
        d.check_recording(good)
        for text in [good.replace('Events Lost : 0', 'Events Lost : 2'), good.replace(d.INSTANCE, 'other'),
                     good.replace('File', 'Memory'), good.replace('Events Lost : 0', '', 1),
                     good.replace('Dropped event : 0', 'Dropped event : 1')]:
            with self.assertRaises(ValueError):
                d.check_recording(text)

    @staticmethod
    def active():
        return 'WPR recording is in progress...\r\nDropped event : 0\r\nLogging mode : File\r\n' + ''.join(
            f'Collector Name : {name}\r\nEvents Lost : 0\r\n' for name in d.SESSIONS.values())

    def recorder_fixture(self, *, conflict=False, stop_error=False, remaining=None):
        (d.WORK / 'output').mkdir()
        d.publish(d.WORK / 'intent.json', d.stamp(planSha256='approved'))
        calls = []

        def fake(args, **kwargs):
            calls.append(args)
            value, code = '', 0
            if args[0] == d.DOTNET:
                value = json.dumps(self.clocks)
                for session in self.clocks['sessions']:
                    Path(session['logFileName']).write_bytes(b'raw')
            elif args[1] == '-status':
                value = self.active() if 'collectors' in args or conflict else 'WPR is not recording\r\n'
                if remaining and any(cmd[1] == '-stop' for cmd in calls) and not any(cmd[1] == '-cancel' for cmd in calls):
                    value = remaining
            elif args[1] == '-stop':
                if stop_error:
                    code = 1
                else:
                    Path(args[2]).write_bytes(b'merged')
            return subprocess.CompletedProcess(args, code, value.encode(), b'')

        self.execute.side_effect = fake
        d.time.sleep.side_effect = lambda _: (d.WORK / 'stop.request').touch()
        return calls

    def test_recorder_uses_only_its_instance_and_preserves_raw(self):
        calls = self.recorder_fixture()
        self.assertEqual(d.record('approved'), 0)
        self.assertEqual([args[1] for args in calls if args[1] in ('-start', '-stop', '-cancel')],
                         ['-start', '-stop'])
        for args in calls:
            if args[1] in ('-start', '-stop'):
                self.assertEqual(args[-2:], ['-instancename', d.INSTANCE])
        index = d.read(d.WORK / 'analysis/etl-inputs.json')
        self.assertEqual({entry['Role'] for entry in index['Files']}, {'system', 'clr', 'merged'})
        self.assertTrue(d.read(d.WORK / 'recorder.json')['idle'])
        with self.assertRaises(FileExistsError):
            d.record('approved')

    def test_conflict_does_not_stop_existing_trace(self):
        calls = self.recorder_fixture(conflict=True)
        self.assertEqual(d.record('approved'), 1)
        self.assertEqual([args[1] for args in calls], ['-status'])

    def test_bad_clock_stops_own_trace_without_ready(self):
        self.clocks['sessions'][0]['clock'] = 'system_time'
        calls = self.recorder_fixture()
        self.assertEqual(d.record('approved'), 1)
        self.assertFalse((d.WORK / 'ready.json').exists())
        self.assertEqual([args[1] for args in calls][-2:], ['-stop', '-status'])

    def test_unconfirmed_stop_keeps_failure(self):
        self.recorder_fixture(stop_error=True)
        self.assertEqual(d.record('approved'), 1)
        self.assertFalse(d.read(d.WORK / 'recorder.json')['stopped'])
        self.assertFalse((d.WORK / 'analysis/etl-inputs.json').exists())

    def test_remaining_own_trace_is_cancelled_once_and_still_failed(self):
        calls = self.recorder_fixture(stop_error=True, remaining=self.active())
        self.assertEqual(d.record('approved'), 1)
        self.assertEqual([args for args in calls if args[1] == '-cancel'],
                         [[d.WPR, '-cancel', '-instancename', d.INSTANCE]])
        state = d.read(d.WORK / 'recorder.json')
        self.assertTrue(state['idle'] and state['cancelAttempted'] and state['issues'])
        self.assertFalse(state['stopped'])

    def test_remaining_foreign_trace_is_not_cancelled(self):
        calls = self.recorder_fixture(stop_error=True, remaining=self.active().replace(d.INSTANCE, 'other'))
        self.assertEqual(d.record('approved'), 1)
        self.assertNotIn('-cancel', [args[1] for args in calls])
        self.assertFalse(d.read(d.WORK / 'recorder.json')['idle'])

    def test_budget_waits_for_intent_and_sends_once(self):
        d.LAUNCH.mkdir()
        wrapper = Mock()
        wrapper.poll.side_effect = [None, None, None, 1]
        with patch.object(d, 'send_cancel', wraps=d.send_cancel) as send:
            d.time.sleep.side_effect = lambda _: (d.publish(d.LAUNCH / 'launch-intent.json', self.intent)
                                                  if not (d.LAUNCH / 'launch-intent.json').exists() else None)
            reason, sent = d.monitor(self.plan, Mock(**{'poll.return_value': None}), wrapper, 0)
        self.assertEqual((reason, sent, send.call_count), ('time_limit', True, 2))
        self.assertEqual((d.LAUNCH / 'cancel.request').read_bytes(), b'cancel')
        self.assertFalse(d.RESULT.exists())

    def test_failed_recorder_requests_cancel(self):
        d.LAUNCH.mkdir()
        d.publish(d.LAUNCH / 'launch-intent.json', self.intent)
        wrapper = Mock(**{'poll.side_effect': [None, None, 1]})
        self.assertEqual(d.monitor(self.plan, Mock(**{'poll.return_value': 1}), wrapper, 1),
                         ('recorder_ended', True))

    def test_no_cancel_for_another_run(self):
        d.LAUNCH.mkdir()
        d.publish(d.LAUNCH / 'launch-intent.json', dict(self.intent, applyPl1=75))
        with self.assertRaises(ValueError):
            d.send_cancel(self.plan)
        self.assertFalse((d.LAUNCH / 'cancel.request').exists())

    def test_space_and_raw_limits(self):
        (d.WORK / 'raw').mkdir()
        (d.WORK / 'raw/a.etl').write_bytes(b'1234')
        with patch.object(d, 'RAW_LIMIT', 4):
            self.assertEqual(d.budget_reason(float('inf')), 'raw_limit')
        d.shutil.disk_usage.return_value.free = d.RESERVE - 1
        self.assertEqual(d.budget_reason(float('inf')), 'space_low')

    def simulate_start(self, args, **kwargs):
        if args[4] == d.HERE / 'Start-Recorder.ps1':
            path = d.WORK / 'output/session-clocks.stdout.txt'
            d.publish(path, self.clocks)
            d.publish(d.WORK / 'ready.json', d.stamp(planSha256='approved',
                      deadline=d.time.monotonic() + 500, clocksSha256=d.digest(path)))
            return Mock(**{'poll.return_value': None, 'wait.return_value': 0})
        self.assertEqual(args[4:], [d.CONTROL / 'Start-GcuFullCpuMeasurement.ps1',
                         '-PackageId', str(d.RUN), '-ExpectedSha256', 'A' * 64, '-AppliedPl1', '60'])
        d.RESULT.mkdir()
        (d.RESULT / 'cpu-worker-result.json').touch()
        (d.WORK / 'analysis').mkdir()
        d.publish(d.WORK / 'analysis/etl-inputs.json', dict(RunId=str(d.RUN)))
        d.publish(d.WORK / 'recorder.json', d.stamp(stopped=True, idle=True))
        return Mock(**{'poll.return_value': None, 'wait.return_value': 1})

    def test_wrapper_failure_preserved_even_with_clean_recovery(self):
        self.start.side_effect = self.simulate_start
        observed = dict(status='failed', cleanupConfirmed=True, recoveryObserved=True,
                        measurementCompleted=False, issues=['failed'])
        with patch.object(d, 'history') as check, patch.object(closeout, 'review', return_value=observed) as review:
            self.assertEqual(d.run_once(self.plan, 'approved'), 1)
            review.assert_called_once_with(d.ROOT, self.plan, 1)
            self.assertEqual(check.call_count, 2)
            with self.assertRaises(ValueError):
                d.run_once(self.plan, 'approved')
        self.assertEqual(self.start.call_count, 2)
        result = d.read(d.WORK / 'closeout.json')
        self.assertEqual((result['stopReason'], result['cancelRequested']), ('worker_returned', False))
        self.assertEqual(result['issues'], [])
        self.assertEqual(result['measurement'], observed)
        self.assertTrue((d.WORK / 'stop.request').exists())

    def test_post_history_failure_blocks_success_and_changed_trace_is_rejected(self):
        def success(args, **kwargs):
            proc = self.simulate_start(args, **kwargs)
            proc.wait.return_value = 0
            return proc

        self.start.side_effect = success
        observed = dict(status='diagnostic_completed', cleanupConfirmed=True, recoveryObserved=True,
                        measurementCompleted=True, issues=[], captureId='capture', manifestSha256='C' * 64)
        with patch.object(d, 'history', side_effect=[None, ValueError('history blocked')]), \
                patch.object(closeout, 'review', return_value=observed):
            self.assertEqual(d.run_once(self.plan, 'approved'), 1)
        self.assertIn('history blocked', d.read(d.WORK / 'closeout.json')['issues'])
        (d.WORK / 'analysis/etl-inputs.json').write_text('{}', encoding='utf-8')
        with self.assertRaisesRegex(ValueError, 'etl-inputs.json'):
            d.review_trace('approved')
        self.assertFalse((d.WORK / 'review').exists())

    def test_rejected_recorder_or_wrong_ready_never_starts_wrapper(self):
        self.start.side_effect = [Mock(**{'poll.return_value': 1, 'wait.return_value': 1})]
        with patch.object(d, 'history'):
            self.assertEqual(d.run_once(self.plan, 'approved'), 1)
        self.assertEqual(self.start.call_count, 1)
        self.assertIsNone(d.read(d.WORK / 'closeout.json')['wrapperExit'])

    def test_mismatched_clocks_after_ready(self):
        self.start.side_effect = self.simulate_start
        self.clocks['runId'] = str(d.DIAG)
        with patch.object(d, 'history'):
            self.assertEqual(d.run_once(self.plan, 'approved'), 1)
        self.assertEqual(self.start.call_count, 1)
        self.assertTrue((d.WORK / 'stop.request').exists())

    def test_history_blocks_both_elevations(self):
        self.execute.side_effect = [subprocess.CompletedProcess([], 0, b'{"allowed":false,"reasons":["pending"]}', b'')]
        with self.assertRaisesRegex(ValueError, '历史'):
            d.run_once(self.plan, 'approved')
        self.start.assert_not_called()


if __name__ == '__main__':
    unittest.main(verbosity=2)
