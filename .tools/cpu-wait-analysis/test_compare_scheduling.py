import sys
from pathlib import Path
import unittest

sys.path.insert(0, str(Path(__file__).resolve().parent))
import compare_scheduling as study


def sample_suite():
    return dict(index=1, phase='warmup', confirmedProfile='游戏', acChecks=[{}, dict(timestamp=100)],
                temperatureChecks=[dict(call=dict(beforeTimestamp=t)) for t in (10, 110, 1_000_105)],
                safetyCheckTimings=[dict(decisionTimestamp=100),
                    dict(decisionTimestamp=120, waitRequestMilliseconds=None),
                    dict(waitStartedTimestamp=130, waitRequestMilliseconds=50, waitCallStartedTimestamp=150,
                         waitCallReturnedTimestamp=1_000_090, waitReturnedTimestamp=1_000_100,
                         decisionTimestamp=1_000_110),
                    dict(waitStartedTimestamp=1_000_111, waitRequestMilliseconds=50, waitSignaled=True,
                         waitReturnedTimestamp=None, decisionTimestamp=None)])


class CadenceTests(unittest.TestCase):
    def test_real_boundary_is_previous_read_to_decision_and_cancel_is_separate(self):
        suite = sample_suite()
        trace = dict(timestampFrequency=10_000_000, suites=[suite])
        report = study.summarize(trace)
        self.assertEqual((report['intervalCount'], report['waitCount'], report['cancelledTails']), (2, 1, 1))
        self.assertEqual((report['peak']['gapMs'], report['overLimitCount']), (100, 0))
        suite['safetyCheckTimings'][2]['decisionTimestamp'] += 1
        self.assertEqual(study.summarize(trace)['overLimitCount'], 1)

    def test_cannot_fit_same_grid_after_late_return(self):
        suite = sample_suite()
        suite['safetyCheckTimings'][-1]['waitRequestMilliseconds'] = 49
        with self.assertRaisesRegex(ValueError, '节拍'):
            study.cadence(suite)

    def test_return_just_before_deadline_can_leave_no_wait(self):
        suite = sample_suite()
        prior, next_check = suite['safetyCheckTimings'][2:]
        prior['waitReturnedTimestamp'] = 1_000_099
        next_check['waitRequestMilliseconds'] = None
        self.assertEqual(study.cadence(suite)['noWait'], 1)
        next_check['waitRequestMilliseconds'] = 1
        with self.assertRaisesRegex(ValueError, '节拍'):
            study.cadence(suite)

    def test_ceiling_and_early_return_reuse_same_target(self):
        suite = sample_suite()
        prior, next_check = suite['safetyCheckTimings'][2:]
        prior.update(waitCallReturnedTimestamp=492_000, waitReturnedTimestamp=492_010, decisionTimestamp=492_020)
        next_check.update(waitStartedTimestamp=492_100, waitRequestMilliseconds=1)
        self.assertEqual(study.cadence(suite)['possibleOriginTicks'], 1)

    def test_request_cap_keeps_outside_time_and_does_not_raise_short_requests(self):
        waits = [(48, 1_204_858, 1_205_619), (12, 160_674, 161_646)]
        model = study.cap_sensitivity(waits, 30)
        self.assertEqual(model['requestsAffected'], 1)
        self.assertEqual(model['maxGapIfOnlyRequestChangesMs'], 102.5619)
        self.assertEqual(model['overLimitIfOnlyRequestChanges'], 1)


@unittest.skipUnless((study.WD / 'acceptance/verification.json').is_file(), '需要两轮本地记录')
class RecordedWindows(unittest.TestCase):
    def test_local_evidence_and_same_process_controls(self):
        result = study.compare()
        self.assertIsNone(result['fieldQueueMs'])
        field, diagnostic = result['runs']
        self.assertEqual([r['intervalCount'] for r in (field, diagnostic)], [7074, 10097])
        self.assertEqual((field['peak']['marginMs'], diagnostic['peak']['marginMs']), (-20.5619, 12.7028))
        windows = result['diagnosticWindows']
        self.assertEqual(sum(len(w['excludedSamples']) for w in windows), 15)
        self.assertEqual(sum(w['matched'] for w in windows), 46)
        controls = [r for w in windows for r in w['sameProcessAndPriorities']]
        self.assertEqual(len(controls), 22)
        self.assertEqual(max(r['queueMs'] for r in controls), 0.1067)
        for window in windows:
            t = window['target']
            self.assertAlmostEqual(t['requestMs'] + t['beforeReadyExcessMs'] + t['queueMs'] + t['afterSwitchMs'],
                                   t['waitMs'])
            self.assertGreater(t['queueMs'], 25)
            self.assertTrue(window['sameProcessAndPriorities'])
            for peer in window['sameProcessAndPriorities']:
                self.assertNotEqual(t['sample'], peer['sample'])
                self.assertEqual((peer['outgoingPid'], peer['outgoing'], peer['incoming']), (t['outgoingPid'], 8, 9))


if __name__ == '__main__':
    unittest.main()
