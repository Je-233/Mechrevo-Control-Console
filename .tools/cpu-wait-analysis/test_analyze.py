import hashlib
import copy
import json
from pathlib import Path
import subprocess
import sys
import unittest
from unittest.mock import patch
from uuid import UUID
from tempfile import TemporaryDirectory
from zipfile import ZipFile

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
RUN = '11111111-1111-4111-8111-111111111111'
FIELD_RUN = ROOT / '.test-data/cpu-wait/field-run.txt'
sys.path.insert(0, str(HERE))


def cli(*args):
    return subprocess.run([sys.executable, '-I', '-B', '-S', '-X', 'utf8',
                           str(HERE / 'analyze.py'), *args], cwd=ROOT,
                          capture_output=True, encoding='utf-8')


def suite(index=1):
    return dict(phase='warmup', index=index, timestampFrequency=1000,
                safetyWorkerOsThreadId=index * 10, startedTimestamp=0, endedTimestamp=200,
                temperatureChecks=[dict(ok=True, call=dict(beforeTimestamp=start,
                    afterTimestamp=start + 1, timestampFrequency=1000)) for start in (5, 103)],
                safetyCheckTimings=[dict(temperatureCheckIndex=1, decisionTimestamp=7),
                                    dict(temperatureCheckIndex=2, decisionTimestamp=105,
                                         waitStartedTimestamp=8, waitCallStartedTimestamp=9,
                                         waitCallReturnedTimestamp=102, waitSignaled=False,
                                         waitRequestMilliseconds=50)])


def trace(*suites):
    return dict(timestampFrequency=1000, timestampSource='TimeProvider.System (Stopwatch)',
                processId=18, suites=list(suites))


class SelectionTests(unittest.TestCase):
    def test_boundary_and_suite_isolation(self):
        import analyze
        second = suite(2)
        second['safetyCheckTimings'][-1]['decisionTimestamp'] = 106
        result = analyze.select_window(trace(suite(), second), {})
        self.assertEqual((result['intervalCount'], result['overLimitCount']), (2, 1))
        selected = result['target']
        self.assertEqual((selected['threadId'], selected['gapMs'], selected['waitMs']), (20, 101, 93))
        self.assertEqual((selected['fromQpc'], selected['toQpc']), (0, 200))
        self.assertEqual(selected['readMs'], 1)

    def test_no_wait_and_unfinished_last_check(self):
        import analyze
        data = suite()
        data['safetyCheckTimings'][1] = dict(temperatureCheckIndex=2, decisionTimestamp=105,
                                              waitStartedTimestamp=99)
        data['safetyCheckTimings'].append(dict(waitStartedTimestamp=106))
        result = analyze.select_window(trace(data), {})
        self.assertEqual(result['overLimitCount'], 0)
        self.assertEqual(result['intervalCount'], 1)
        self.assertIsNone(result['target']['waitMs'])
        self.assertEqual(result['target']['previousDecisionToWaitMs'], 92)
        self.assertEqual(result['suites'][0]['incompleteTail']['waitStartedTimestamp'], 106)

    def test_bad_index_or_clock_cannot_become_a_window(self):
        import analyze
        for key, value in [('temperatureCheckIndex', 1), ('decisionTimestamp', 102)]:
            changed = suite()
            changed['safetyCheckTimings'][1][key] = value
            with self.assertRaises(ValueError):
                analyze.select_window(trace(changed), {})
        changed = suite()
        changed['temperatureChecks'][-1]['call']['timestampFrequency'] = 10_000_000
        with self.assertRaises(ValueError):
            analyze.select_window(trace(changed), {})

    def test_incomplete_cannot_claim_a_measured_gap(self):
        import analyze
        data = suite()
        data['safetyCheckTimings'][-1]['decisionTimestamp'] = None
        result = analyze.select_window(trace(data), {})
        self.assertIsNone(result['target'])
        self.assertEqual(result['intervalCount'], 0)

    def test_field(self):
        if not FIELD_RUN.is_file():
            self.skipTest('本地现场原件缺失')
        command = cli('--run', str(UUID(FIELD_RUN.read_text(encoding='ascii').strip())))
        self.assertEqual(command.returncode, 0, command.stderr)
        result = json.loads(command.stdout)
        self.assertEqual((result['intervalCount'], result['waitCount'], result['overLimitCount']),
                         (7074, 7068, 1))
        target = result['target']
        identity = ','.join(str(target[k]) for k in ('processId', 'threadId', 'index', 'sampleIndex', 'fromQpc', 'toQpc'))
        self.assertEqual(hashlib.sha256(identity.encode()).hexdigest(),
                         'ab507072e7dd4c1c0f3534a90cdb63545c7a53370b9be46bd9a828865e4ac34c')
        self.assertEqual((target['gapMs'], target['waitMs'], target['requestMs']), (120.5619, 120.4858, 48))
        self.assertEqual([row['waitMs'] for row in result['controls']], [46.7541, 65.3362])
        self.assertEqual(target['marker']['scene'], 'junkshop')
        self.assertEqual(target['marker']['afterWaitStartMs'], 42.7057)
        self.assertEqual(result['scheduling']['status'], 'no_events')
        self.assertIsNone(result['scheduling']['readyToRunMs'])
        self.assertEqual(result['measurement']['status'], 'failed')
        self.assertTrue(result['measurement']['cleanupConfirmed'])

    def test_null_worker_digest_cannot_bypass_verification(self):
        import analyze
        run_id = UUID(RUN)
        binding = dict(path=f'.tools/gcu-pl1-control/results/{run_id.hex}/cpu-worker-result.json', sha256=None)
        completion = dict(runId=RUN, stage='Finished', value=dict(work=dict(workerResult=binding)))
        with patch.object(Path, 'read_bytes', side_effect=[json.dumps(completion).encode(), b'{}']):
            with self.assertRaisesRegex(ValueError, '摘要'):
                analyze.field_report(run_id)


class SchedulingTests(unittest.TestCase):
    def setUp(self):
        self.window = dict(processId=18, threadId=10, timestampFrequency=1000,
                           waitStartQpc=5, waitEndQpc=105)
        self.events = [
            ('start', 6, 3), ('out', 9, 6), ('ready', 55, 0),
            ('in', 101, 4), ('stop', 103, 3),
        ]

    def test_clr_and_kernel_are_distinct(self):
        import analyze
        both = analyze.correlate(self.window, self.events)
        self.assertEqual((both['status'], both['readyToRunMs']), ('matched', 46))
        self.assertEqual(both['segments'][0]['inCpu'], 4)
        self.assertEqual(both['segments'][0]['outCpu'], 6)
        self.assertEqual(both['segments'][0]['blockedMs'], 46)
        self.assertEqual(both['afterSwitchInMs'], 4)
        kernel = analyze.correlate(self.window, self.events[1:4])
        self.assertEqual((kernel['status'], kernel['readyToRunMs']), ('kernel_only', 46))

    def test_missing_duplicate_or_inconsistent_events(self):
        import analyze
        for stream in (self.events[:2] + self.events[3:], self.events[:4] + self.events[3:],
                       self.events[:-1], self.events[:-1] + [('stop', 103, 7)],
                       self.events[:3] + [('in', 50, 4)] + self.events[-1:],
                       [('start', 2, 3)] + self.events[1:], []):
            with self.subTest(stream=stream):
                result = analyze.correlate(self.window, stream)
                self.assertEqual(result['status'], 'insufficient')
                self.assertIsNone(result['readyToRunMs'])

    def test_two_wait_cycles_are_not_joined(self):
        import analyze
        self.events[1:1] = [('out', 6, 1), ('ready', 7, 1), ('in', 8, 6)]
        result = analyze.correlate(self.window, self.events)
        self.assertEqual([part['readyToRunMs'] for part in result['segments']], [1, 46])
        self.assertEqual(result['readyToRunMs'], 47)

    def test_missing_switch_between_two_cycles(self):
        import analyze
        self.events[1:1] = [('out', 6, 1), ('ready', 7, 1), ('in', 8, 1)]
        result = analyze.correlate(self.window, self.events)
        self.assertEqual((result['status'], result['readyToRunMs']), ('insufficient', None))

    def test_payload_identity_not_dispatcher_and_version(self):
        import analyze
        ready = dict(selectedCategory='ready_thread', timeStampQpc='55', libraryThreadId=-1,
                     libraryProcessId=-1, libraryOpcode=50, eventDataLength=8, version=2,
                     libraryProviderGuid='9e814aad-3204-11d2-9a82-006008a86939', processorNumber=0,
                     libraryTaskGuid='3d6fa8d1-fe05-11d0-9dda-00c04fd7ba7c', libraryEventId=65535,
                     decodeStatus='library_fields',
                     payload=dict(awakenedLibraryProcessId=18, awakenedThreadId=10))
        self.assertEqual(analyze.target_events(self.window, [ready]), [('ready', 55, 0)])
        for field in ('awakenedThreadId', 'awakenedLibraryProcessId'):
            other = copy.deepcopy(ready)
            other.update(libraryProcessId=18, libraryThreadId=10)
            other['payload'][field] = 999
            self.assertEqual(analyze.target_events(self.window, [other]), [])
        with self.assertRaises(ValueError):
            analyze.target_events(self.window, [dict(ready, version=999)])

    def test_archive_cli(self):
        if not (ROOT / 'Archive/Old-20261201/Old.zip').is_file():
            self.skipTest('本地旧记录缺失')
        command = cli('--archive')
        self.assertEqual(command.returncode, 0, command.stderr)
        windows = json.loads(command.stdout)['windows']
        self.assertEqual([w['target']['sampleIndex'] for w in windows], [2355, 1229])
        self.assertEqual([w['target']['gapMs'] for w in windows], [108.112, 86.8901])
        self.assertEqual([w['scheduling']['readyToRunMs'] for w in windows], [59.3297, 36.0694])
        self.assertEqual([w['scheduling']['rawMatched'] for w in windows], [913, 733])
        self.assertTrue(all(w['scheduling']['status'] == 'matched' for w in windows))


class ReportTests(unittest.TestCase):
    def test_report_name_and_overwrite(self):
        import analyze
        with TemporaryDirectory(dir=HERE) as folder:
            base = Path(folder)
            analyze.save_report(base, 'my-report', '{"value":12}')
            with self.assertRaises(FileExistsError):
                analyze.save_report(base, 'my-report', '{}')
            self.assertEqual(json.loads((base / 'my-report.json').read_bytes()), {'value': 12})
            for name in ('../sibling', 'other/dir', 'test:stream', 'NUL'):
                with self.assertRaises(ValueError):
                    analyze.save_report(base, name, '{}')

    def test_invalid_event_directory_cannot_silently_succeed(self):
        if not FIELD_RUN.is_file():
            self.skipTest('本地现场原件缺失')
        command = cli('--run', str(UUID(FIELD_RUN.read_text(encoding='ascii').strip())), '--events', '../invalid')
        self.assertNotEqual(command.returncode, 0)
        self.assertIn('工作区', command.stderr)


@unittest.skipUnless((ROOT / 'Archive/Old-20261201/Old.zip').exists(), '本地归档缺失')
class ExportTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        prefix = 'Old/.tools/blender/render-wait-filemode-2026-11-29/'
        with ZipFile(ROOT / 'Archive/Old-20261201/Old.zip') as archive:
            names = ['export-selection.json', 'output/session-clocks.stdout.txt', 'analysis/etl-inputs.json']
            for role in ('system', 'clr', 'merged'):
                names.extend([f'analysis/export-{role}/events.ndjson', f'analysis/export-{role}/summary.json',
                              f'analysis/coverage-{role}/summary.json'])
            cls.record = {name: archive.read(prefix + name) for name in names}
        source = json.loads(cls.record['export-selection.json'])
        cls.target = dict(processId=source['ProcessId'], threadId=source['ThreadId'],
                          timestampFrequency=source['TimestampFrequency'], sampleIndex=source['SampleIndex'],
                          previousReadQpc=int(source['PreviousReadStartQpc']), decisionQpc=int(source['DecisionQpc']),
                          waitStartQpc=int(source['WaitCallStartedQpc']), waitEndQpc=int(source['WaitCallReturnedQpc']),
                          requestMs=source['WaitRequestedMilliseconds'], fromQpc=int(source['FromQpc']), toQpc=int(source['ToQpc']))
        cls.report = dict(target=cls.target, runId=json.loads(cls.record['analysis/etl-inputs.json'])['RunId'])

    def test_wrong_clock_loss_truncation_coverage(self):
        import analyze
        for key, path, bad in [
            ('output/session-clocks.stdout.txt', ['timestampFrequency'], 1234),
            ('analysis/export-merged/summary.json', ['selectionStatus'], 'truncated'),
            ('analysis/export-system/summary.json', ['headers', 0, 'eventsLost'], 1),
            ('analysis/coverage-system/summary.json', ['coverage', 'window', 'threadId'], self.target['threadId'] + 1),
            ('analysis/coverage-system/summary.json', ['coverage', 'categories', 'cswitch', 'all', 'range', 'minQpc'], str(self.target['waitStartQpc'] + 486271)),
            ('analysis/coverage-system/summary.json', ['coverage', 'categories', 'ready_thread', 'targetWindow', 'maxQpc'], str(self.target['waitStartQpc'] + 486270)),
            ('analysis/etl-inputs.json', ['RunId'], RUN),
            ('export-selection.json', ['WaitCallReturnedQpc'], str(self.target['waitEndQpc'] + 1)),
            ('export-selection.json', ['WprInstance'], json.loads(self.record['export-selection.json'])['WprInstance'].split('_')[0]),
        ]:
            with self.subTest(source=key, field=path):
                data = json.loads(self.record[key])
                branch = data
                for field in path[:-1]:
                    branch = branch[field]
                branch[path[-1]] = bad
                records = {**self.record, key: json.dumps(data).encode()}
                with self.assertRaises(ValueError):
                    analyze.replay(self.report, records.__getitem__)

    def test_runtime_wait_spanning_both_edges_is_not_kernel_only(self):
        import analyze
        rows = [json.loads(line) for line in self.record['analysis/export-merged/events.ndjson'].splitlines()]
        for row in rows:
            if row['timeStampQpc'] == str(self.target['waitStartQpc'] + 72):
                row['timeStampQpc'] = str(self.target['waitStartQpc'] - 1)
            if row['timeStampQpc'] == str(self.target['waitEndQpc'] - 43):
                row['timeStampQpc'] = str(self.target['waitEndQpc'] + 1)
        result = analyze.correlate(self.target, analyze.target_events(self.target, rows))
        self.assertEqual((result['status'], result['readyToRunMs']), ('insufficient', None))

    def test_same_size_raw_merged_disagreement(self):
        import analyze
        key = 'analysis/export-merged/events.ndjson'
        tick = self.target['waitStartQpc'] + 486271
        changed = self.record[key].replace(str(tick).encode(), str(tick + 1).encode())
        self.assertNotEqual(changed, self.record[key])
        with self.assertRaises(ValueError):
            analyze.replay(self.report, {**self.record, key: changed}.__getitem__)

    def test_export_directory_must_match_capture(self):
        import analyze
        report = dict(self.report, captureId='22222222-2222-4222-8222-222222222222',
                      manifestSha256='A' * 64, inputs={}, controls=[])
        selection = json.loads(self.record['export-selection.json'])
        selection.update(CaptureId=report['captureId'], ManifestSha256=report['manifestSha256'])
        with TemporaryDirectory(dir=HERE) as folder:
            root = Path(folder)
            for path, data in self.record.items():
                (root / path).parent.mkdir(exist_ok=True, parents=True)
                (root / path).write_bytes(data)
            path = root / 'export-selection.json'
            path.write_text(json.dumps(selection), encoding='utf-8')
            analyze.attach_events(report, root)
            self.assertEqual(report['scheduling']['readyToRunMs'], 59.3297)
            for key, value in [('CaptureId', RUN), ('ManifestSha256', 'B' * 64)]:
                path.write_text(json.dumps({**selection, key: value}), encoding='utf-8')
                with self.assertRaises(ValueError):
                    analyze.attach_events(dict(report, inputs={}), root)


if __name__ == '__main__':
    unittest.main(verbosity=2)
