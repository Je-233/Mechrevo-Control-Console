import copy
import importlib.util
import json
import subprocess
import sys
import tempfile
import unittest
from datetime import datetime, timedelta, timezone
from pathlib import Path

HERE = Path(__file__).resolve().parent
SPEC = importlib.util.spec_from_file_location('once_minimize', HERE / 'once_minimize.py')
M = importlib.util.module_from_spec(SPEC)
SPEC.loader.exec_module(M)
ARCHIVE = HERE.parents[1] / 'blender/results/game-pl1-2c648a8f291045c69f464e2eb0a05769.jsonl'
ROWS = [json.loads(line) for line in ARCHIVE.read_text(encoding='utf-8').splitlines()]
WINDOW_ID = ROWS[1]['Window']['Id']
FRAME = 0x2603EE
NOW = datetime(2026, 12, 3, 7, 0, tzinfo=timezone.utc)


class OnceTests(unittest.TestCase):
    def setUp(self):
        self.temp = tempfile.TemporaryDirectory(prefix='offline-', dir=HERE)
        self.addCleanup(self.temp.cleanup)
        self.directory = Path(self.temp.name)
        self.actions = []
        self.snapshot = {'frame': {'pid': 18640, 'started': 123},
                         'child': {'pid': 18880, 'started': 134406370000000000}}
        self.gate = M.Once(self.directory, WINDOW_ID, M.parse_binding(FRAME, WINDOW_ID),
                           lambda *args: copy.deepcopy(self.snapshot),
                           lambda hwnd, command: self.actions.append((hwnd, command)) or True,
                           lambda: NOW)
        self.gate.ready()

    def journal(self, age=0, extra=()):
        rows = copy.deepcopy(ROWS[:3])
        stamp = (NOW - timedelta(seconds=age)).isoformat()
        rows[2]['FirmwareReadTiming']['EndUtc'] = stamp
        path = self.directory / ('game-pl1-' + rows[0]['runId'].replace('-', '') + '.jsonl')
        path.write_text('\n'.join(json.dumps(r) for r in [*rows, *extra]) + '\n', encoding='utf-8')
        return {'status': 'applied', 'runId': rows[0]['runId'],
                'windowId': WINDOW_ID, 'confirmedAtUtc': stamp}, path

    def test_signal_calls_only_bound_frame_once(self):
        signal, _ = self.journal()
        result = self.gate.apply(signal)
        self.assertEqual(self.actions, [(2491374, 6)])
        self.assertEqual(result['status'], 'MINIMIZE_REQUESTED')
        with self.assertRaises(ValueError):
            self.gate.apply(signal)
        self.assertEqual(len(self.actions), 1)

    def test_expired_or_before_ready_signal_never_acts(self):
        for age in (6, 0.1, -1):
            with self.subTest(age=age):
                self.setUp()
                signal, _ = self.journal(age)
                with self.assertRaises(ValueError):
                    self.gate.apply(signal)
                self.assertEqual(self.actions, [])

    def test_restore_start_or_result_never_acts(self):
        for row in (ROWS[3], {'Phase': 'restored'}, {'Recovery': None}):
            with self.subTest(row=row):
                self.setUp()
                signal, _ = self.journal(extra=[row])
                with self.assertRaises(ValueError):
                    self.gate.apply(signal)
                self.assertEqual(self.actions, [])

    def test_result_file_after_signal_never_acts(self):
        signal, path = self.journal()
        path.with_suffix('.json').write_text('{}', encoding='utf-8')
        with self.assertRaises(ValueError):
            self.gate.apply(signal)
        self.assertEqual(self.actions, [])

    def test_different_window_or_restarted_frame_never_acts(self):
        signal, _ = self.journal()
        signal['windowId'] = WINDOW_ID.replace('2603EE', '2603EF')
        with self.assertRaises(ValueError):
            self.gate.apply(signal)
        self.assertEqual(self.actions, [])
        self.setUp()
        signal, _ = self.journal()
        self.snapshot['frame']['started'] += 1
        with self.assertRaises(ValueError):
            self.gate.apply(signal)
        self.assertEqual(self.actions, [])

    def test_signal_from_other_epoch_never_acts(self):
        signal, path = self.journal()
        signal['confirmedAtUtc'] = (NOW - timedelta(seconds=1)).isoformat()
        with self.assertRaises(ValueError):
            self.gate.apply(signal)
        self.assertEqual(self.actions, [])
        other = M.Once(self.directory, WINDOW_ID, M.parse_binding(FRAME, WINDOW_ID),
                       lambda *args: self.snapshot, lambda *args: self.actions.append(args), lambda: NOW)
        other.ready()
        with self.assertRaises(ValueError):
            other.apply(json.loads(json.dumps({**signal, 'confirmedAtUtc': NOW.isoformat()})))
        self.assertEqual(self.actions, [])

    def test_bad_identity_or_signal_never_acts(self):
        for frame, identity in ((0, WINDOW_ID), (FRAME + 1, WINDOW_ID), (FRAME, 'bad'),
                                (FRAME, WINDOW_ID.replace('18880:', '-1:', 1))):
            with self.subTest(identity=identity):
                with self.assertRaises(ValueError):
                    M.parse_binding(frame, identity)
        for signal in ({}, {'status': 'restored'}, [], None):
            self.setUp()
            with self.assertRaises((ValueError, TypeError, KeyError)):
                self.gate.apply(signal)
            self.assertEqual(self.actions, [])

    def test_replays_original_watcher_without_ui(self):
        events = []
        def emit(event):
            events.append(event)
            if event['status'] == 'READY':
                rows = copy.deepcopy(ROWS[:3])
                rows[2]['FirmwareReadTiming']['EndUtc'] = datetime.now(timezone.utc).isoformat()
                path = self.directory / ('game-pl1-' + rows[0]['runId'].replace('-', '') + '.jsonl')
                path.write_text('\n'.join(json.dumps(r) for r in rows) + '\n', encoding='utf-8')
        gate = M.Once(self.directory, WINDOW_ID, M.parse_binding(FRAME, WINDOW_ID),
                      lambda *args: self.snapshot,
                      lambda hwnd, command: self.actions.append((hwnd, command)) or True,
                      lambda: datetime.now(timezone.utc))
        M.watch_once(gate, emit)
        self.assertEqual([e['status'] for e in events], ['READY', 'MINIMIZE_REQUESTED'])
        self.assertEqual(self.actions, [(2491374, 6)])
        print(json.dumps({'replayConfirmationAgeMs': events[-1]['confirmationAgeMs'],
                          'nativeCalls': 0, 'fakeMinimizeCalls': len(self.actions)}))

    def test_no_live_flag_exits_without_ui_or_output(self):
        out = self.directory / 'not-created'
        result = subprocess.run([sys.executable, '-B', str(HERE / 'once_minimize.py'),
                                 '--frame-hwnd', hex(FRAME), '--child-id', WINDOW_ID,
                                 '--output-dir', str(out)], capture_output=True, text=True)
        self.assertNotEqual(result.returncode, 0)
        self.assertFalse(out.exists())


if __name__ == '__main__':
    unittest.main(verbosity=2)
