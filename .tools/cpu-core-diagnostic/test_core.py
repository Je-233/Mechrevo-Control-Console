"""Exercise the offline executable and parser together using fake counters only."""
import json
from pathlib import Path
import subprocess
import sys
from tempfile import TemporaryDirectory
import unittest
from uuid import UUID

sys.path.insert(0, str(Path(__file__).resolve().parent))
from build_offline import BUILD, DLL, DOTNET, ROOT, environment
from diagnose import compare
from history import checked_json
from check import finish_check, save, summarize


class ShortCheckTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.raw = subprocess.check_output([DOTNET, DLL, '--simulate-check'], cwd=ROOT, env=environment(BUILD / 'env'))

    def setUp(self):
        self.data = json.loads(self.raw)

    def test_six_frames_with_one_baseline(self):
        r = summarize(self.data)
        self.assertEqual((r['physicalCores'], r['logicalProcessors']), (6, 12))
        self.assertTrue(r['completeBusyCoverage'])
        self.assertEqual([v['number'] for v in r['validReadings'] if v['core'] == 2], [2, 8])
        self.assertTrue(all(v['limitFlags'] == 5 for v in r['validReadings']))

    def test_missing_inputs_do_not_become_zero(self):
        self.data['frames'][1]['readings'][4]['busyError'] = 17
        self.data['frames'][2]['hasWindow'] = False
        r = summarize(self.data)
        self.assertFalse(r['completeBusyCoverage'])
        self.assertEqual(r['validReadings'][4]['busyPercent'], 3)
        self.assertEqual(r['validReadings'][5]['busyPercent'], 4)

    def test_broken_frame_link(self):
        self.data['frames'][4]['start']['fileTime'] += 1
        with self.assertRaisesRegex(ValueError, '帧不连续'):
            summarize(self.data)

    def test_close_failure(self):
        self.data['closeStatus'] = 19
        with self.assertRaisesRegex(ValueError, '关闭未完成'):
            summarize(self.data)

    def test_no_joint_interval_preserves_failed_report(self):
        for i, frame in enumerate(self.data['frames'][1:]):
            frame['readings'][i]['busyPercent'] = None
        uid = UUID(int=1)
        with TemporaryDirectory(dir=BUILD) as temp:
            folder = Path(temp)
            identity = dict(session=str(uid), digest='simulated')
            save(folder / 'attempt.once', identity)
            save(folder / 'samples.json', dict(**identity, data=self.data))
            with self.assertRaisesRegex(ValueError, '没有同时覆盖'):
                finish_check(folder, uid, 'simulated')
            result = json.loads((folder / 'report.json').read_bytes())
            self.assertEqual(result['jointBusyIntervals'], 0)
            self.assertTrue(all(v['busyPercent'] > 0 for v in result['validReadings']))


class ComparisonTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        cls.fixture = subprocess.check_output([DOTNET, DLL, '--simulate'], cwd=ROOT, env=environment(BUILD / 'env'))

    def setUp(self):
        self.doc = json.loads(self.fixture)
        self.before, self.applied, self.restored = self.doc['phases']

    def ratios(self, phase, numbers, ratio):
        # Move the later absolute readings too, so the counter never runs backwards between phases.
        for i in numbers:
            left, right = phase['first'][i], phase['last'][i]
            delta = round((right['mperf'] - left['mperf']) * ratio) - (right['aperf'] - left['aperf'])
            right['aperf'] += delta
            for later in self.doc['phases'][self.doc['phases'].index(phase) + 1:]:
                for edge in ('first', 'last'):
                    later[edge][i]['aperf'] += delta

    def test_non_adjacent_siblings_recover(self):
        self.applied['last'].reverse()
        r = compare(self.doc)
        self.assertEqual(r['dropScope'], 'some')
        low = [x for x in r['logicalChanges'] if x['dropFromBefore']]
        self.assertEqual([x['number'] for x in low], [2, 8])
        self.assertTrue(all(x['core'] == 2 and not x['stillLowerAfterRestore'] for x in low))
        self.assertEqual(r['phases'][1]['cores'][2]['ratio'], 3.25)
        self.assertEqual(r['phases'][1]['logical'][8]['busyPercent'], 99)
        self.assertEqual(r['missing'], [])
        self.assertFalse(r['formalEligible'])
        self.assertIsNone(r['hardwareCause'])

    def test_stable_run(self):
        self.ratios(self.applied, [2, 8], 5.125)
        r = compare(self.doc)
        self.assertEqual(r['dropScope'], 'none')
        self.assertTrue(all(x['spread'] == 0 for x in r['phases']))

    def test_all_drop_without_peer_split(self):
        self.ratios(self.applied, range(12), 3)
        r = compare(self.doc)
        self.assertEqual(r['dropScope'], 'all')
        self.assertEqual(r['phases'][1]['spread'], 0)
        self.assertTrue(all(x['belowPeers'] == [False] * 3 for x in r['logicalChanges']))

    def test_already_low_before(self):
        self.ratios(self.before, [2, 8], 3.25)
        r = compare(self.doc)
        self.assertEqual(r['alreadyBelowPeers'], ['0:2', '0:8'])
        self.assertEqual(r['dropScope'], 'none')

    def test_persists_after_restore(self):
        self.ratios(self.restored, [2, 8], 3.25)
        r = compare(self.doc)
        self.assertEqual([v['number'] for v in r['logicalChanges'] if v['stillLowerAfterRestore']], [2, 8])
        self.assertFalse(r['hardwareRecoveryConfirmed'])

    def test_reference_weighted_core_ratio(self):
        self.before['last'][8]['mperf'] //= 2
        r = compare(self.doc)
        self.assertAlmostEqual(r['phases'][0]['cores'][2]['ratio'], 16.4 / 2.4)

    def test_missing_signals_stay_unknown(self):
        self.applied.pop('policy')
        self.applied.pop('activity')
        self.applied['scheduling']['eventsLost'] = 1
        r = compare(self.doc)
        self.assertEqual(len(r['missing']), 5)
        v = r['phases'][1]['logical'][0]
        self.assertIsNone(v['limitFlags'])
        self.assertIsNone(v['busyPercent'])
        self.assertIsNone(v['schedulingPercent'])

    def test_busy_does_not_identify_work(self):
        self.applied['activity']['readings'][1]['flagsError'] = 17
        self.applied['scheduling'].update(rows=[dict(r, other=r['work'] + r['other'], work=0)
                                                for r in self.applied['scheduling']['rows']])
        row = compare(self.doc)['phases'][1]['logical'][1]
        self.assertEqual(row['busyPercent'], 99)
        self.assertEqual(row['schedulingPercent']['work'], 0)
        self.assertIsNone(row['limitFlags'])

    def test_mixed_identity(self):
        for key, value in [('sessionId', 'other'), ('powerW', 60), ('qpcFrequency', 1)]:
            with self.subTest(key=key):
                doc = json.loads(self.fixture)
                doc['phases'][1][key] = value
                with self.assertRaisesRegex(ValueError, 'mixed_session'):
                    compare(doc)

    def test_mismatched_work(self):
        for key, value in [('sha256', '1' * 64), ('units', 5), ('threads', 4)]:
            with self.subTest(key=key):
                doc = json.loads(self.fixture)
                doc['phases'][2]['work'][key] = value
                with self.assertRaisesRegex(ValueError, 'different_or_incomplete_work'):
                    compare(doc)
        self.restored['unitsCompleted'] -= 1
        with self.assertRaisesRegex(ValueError, 'different_or_incomplete_work'):
            compare(self.doc)

    def test_missing_phase(self):
        self.doc['phases'].pop()
        with self.assertRaisesRegex(ValueError, 'three_phases_required'):
            compare(self.doc)

    def test_missing_and_duplicate_address(self):
        old = self.applied['last'].pop()
        with self.assertRaisesRegex(ValueError, 'processor_set_mismatch'):
            compare(self.doc)
        old['number'] = 0
        self.applied['last'].append(old)
        with self.assertRaisesRegex(ValueError, 'duplicate_processor'):
            compare(self.doc)

    def test_crossing_control_boundary(self):
        self.applied['first'][0]['aperfStartQpc'] = self.doc['control']['applyRequest']
        with self.assertRaisesRegex(ValueError, 'counter_outside_phase'):
            compare(self.doc)

    def test_failed_recovery(self):
        self.doc['control']['restoredW'] = 75
        with self.assertRaisesRegex(ValueError, 'control_not_complete'):
            compare(self.doc)

    def test_zero_reference(self):
        self.before['last'][4]['mperf'] = 0
        with self.assertRaisesRegex(ValueError, 'non_increasing_counter'):
            compare(self.doc)

    def test_different_scheduling_window(self):
        self.before['scheduling']['endQpc'] += 1
        with self.assertRaisesRegex(ValueError, 'scheduling_window_mismatch'):
            compare(self.doc)

    def test_activity_crosses_setting(self):
        self.before['activity']['end']['endQpc'] = self.doc['control']['applyObserved']
        with self.assertRaisesRegex(ValueError, 'activity_outside_phase'):
            compare(self.doc)

    def test_wrong_historical_digest(self):
        with self.assertRaisesRegex(ValueError, 'digest_mismatch'):
            checked_json(Path(__file__), '0' * 64)

    def test_rollback_between_phases(self):
        for counter in ('aperf', 'mperf'):
            with self.subTest(counter=counter):
                doc = json.loads(self.fixture)
                doc['phases'][1]['last'][2][counter] += 3_000_000_000
                with self.assertRaisesRegex(ValueError, 'counter_rollback'):
                    compare(doc)

    def test_drop_only_after_restore(self):
        self.ratios(self.restored, [0], 3.25)
        row = compare(self.doc)['logicalChanges'][0]
        self.assertFalse(row['stillLowerAfterRestore'])
        self.assertLess(row['restoredMinusBefore'], -1)

    def test_activity_cannot_overlap_sweep(self):
        self.applied['activity']['start'].update(startQpc=self.applied['first'][0]['aperfStartQpc'],
                                               endQpc=self.applied['first'][0]['aperfEndQpc'])
        with self.assertRaisesRegex(ValueError, 'activity_outside_phase'):
            compare(self.doc)

    def test_unattributed_schedule_is_not_complete(self):
        self.applied['scheduling']['rows'][2].update(work=0, other=0, idle=0,
                                                    unknown=self.applied['endQpc'] - self.applied['startQpc'])
        r = compare(self.doc)
        self.assertIn('applied:partialScheduling', r['missing'])
        self.assertEqual(r['phases'][1]['logical'][2]['schedulingPercent']['unknown'], 100)

    def test_exact_one_unit_difference(self):
        self.ratios(self.before, range(12), 4.1)
        self.ratios(self.applied, range(12), 4.1)
        self.ratios(self.applied, [2, 8], 3.1)
        self.assertEqual(self.before['last'][2]['aperf'], 6_560_000_000)
        self.assertEqual(self.applied['last'][2]['aperf'] - self.applied['first'][2]['aperf'], 4_960_000_000)
        r = compare(self.doc)
        self.assertEqual(r['dropScope'], 'some')
        self.assertTrue(r['phases'][1]['logical'][2]['belowPeers'])
        self.before['last'][2]['aperf'] -= 1
        self.assertFalse(compare(self.doc)['logicalChanges'][2]['dropFromBefore'])


if __name__ == '__main__':
    unittest.main(verbosity=2)
