import hashlib
import json
import sys
import unittest
from pathlib import Path
from unittest.mock import patch

sys.path.insert(0, str(Path(__file__).resolve().parent))
import closeout


ROOT = Path(__file__).resolve().parents[2]
PLAN = dict(runId='bc690edf-4474-4db5-85ff-44c21b54a2ec', diagnosticId='offline-replay',
            packageSha256='C6FCB6B2E270CF9723637A3E26012CFA88967D70E88F7C9B6D673EF2C22B4C3E',
            baselinePackageId='9556dff2-f503-428b-b289-37ae15e75ee4',
            baselineSha256='21B69A3FC3216CE9F58A4223BB274B873D0B8C8C0C9205FC84348EC2498D0363')
CAPTURE = 'e339e93b-3c42-4bb1-a39a-f25b29802074'
CONTROL = ROOT / '.tools/gcu-pl1-control'
TOKEN = PLAN['runId'].replace('-', '')
LAUNCH = CONTROL / 'evidence/full-cpu-launch' / TOKEN
RESULT = CONTROL / 'results' / TOKEN
PACKAGE = CONTROL / 'packages' / TOKEN
BASELINE = CONTROL / 'packages' / PLAN['baselinePackageId'].replace('-', '')


def load(path):
    return json.loads(path.read_bytes())


def digest(data):
    return hashlib.sha256(data).hexdigest().upper()


class CloseoutTests(unittest.TestCase):
    def setUp(self):
        self.overlay = {}
        original_read = Path.read_bytes

        def read(path):
            if path not in self.overlay:
                return original_read(path)
            if self.overlay[path] is None:
                raise FileNotFoundError(path.name)
            return self.overlay[path]

        replacement = patch.object(Path, 'read_bytes', read)
        replacement.start()
        self.addCleanup(replacement.stop)

    def put(self, path, value):
        data = json.dumps(value).encode()
        self.overlay[path] = data
        return digest(data)

    def rebind(self, observation=None, **fields):
        for name in ['completion.json', '000008-Finished.json']:
            record = load(RESULT / name)
            final = record['value']
            final.update(fields)
            if observation:
                final['observations'][observation['stage']] = observation['value']
            final['work']['workerResult']['sha256'] = digest((RESULT / 'cpu-worker-result.json').read_bytes())
            self.put(RESULT / name, record)
        summary = load(RESULT / 'cpu-diagnostic.json')
        for entry in summary['files']:
            entry['sha256'] = digest((ROOT / entry['path']).read_bytes())
        self.put(RESULT / 'cpu-diagnostic.json', summary)

    def rejected(self, expected, code=1, plan=PLAN, **options):
        result = closeout.review(ROOT, plan, code, **options)
        self.assertFalse(result['measurementCompleted'])
        self.assertFalse(result['recoveryObserved'])
        self.assertIn(expected, ' '.join(result['issues']))
        return result

    def test_real_failed_run_preserves_recovery_and_cleanup(self):
        result = closeout.review(ROOT, PLAN, 1)
        self.assertEqual(json.loads(json.dumps(result)), result)
        self.assertEqual((result['status'], result['captureStatus'], result['captureId']),
                         ('failed', 'capture_incomplete', CAPTURE))
        self.assertTrue(result['recoveryObserved'] and result['cleanupConfirmed'], result['issues'])
        self.assertFalse(result['hardwareVerified'] or result['recoveryConfirmed'] or result['measurementCompleted'])
        self.assertEqual(len(result['issues']), 1)
        self.assertIn('failed', result['issues'][0])

    def test_wrapper_and_baseline_mismatch(self):
        self.rejected('exitCode', code=0)
        self.rejected('baselineSha256', plan=dict(PLAN, baselineSha256='0' * 64))
        self.rejected('sha256', plan=dict(PLAN, packageSha256='1' * 64))
        self.overlay[PACKAGE / 'package.json'] = b'{}'
        self.rejected('SHA-256')

    def test_cancelled_before_elevation(self):
        path = LAUNCH / 'exit.json'
        self.put(path, dict(load(path), status='cancelled_before_elevation', nativeExitCode=None))
        result = self.rejected('cancelled_before_elevation')
        self.assertIsNone(result['captureId'])
        self.assertFalse(result['cleanupConfirmed'])

    def test_missing_or_corrupt_receipts(self):
        for path in [LAUNCH / 'exit.json', PACKAGE / 'launch.once', RESULT / 'cpu-worker-started.once',
                     RESULT / 'completion.json', RESULT / '000006-Restored-0004-profile.bin']:
            with self.subTest(path=path.name):
                self.overlay = {path: None}
                self.rejected(path.name)
        self.overlay = {LAUNCH / 'exit.json': b'{'}
        self.rejected('JSONDecodeError')

    def test_no_untrusted_paths(self):
        self.rejected('plan', plan=dict(PLAN, runId='../other'))
        summary = load(RESULT / 'cpu-diagnostic.json')
        summary['files'][0]['path'] = '../other/profile.bin'
        self.put(RESULT / 'cpu-diagnostic.json', summary)
        self.rejected('路径')

    def test_worker_binding_and_identity(self):
        path = RESULT / 'cpu-worker-result.json'
        self.put(path, dict(load(path), captureId=PLAN['baselinePackageId']))
        self.rejected('SHA-256')
        self.rebind()
        self.assertFalse(self.rejected('captureId')['cleanupConfirmed'])

    def test_rebound_profile_main_option_and_non_pl1_change(self):
        for name, part, issue in [('000006-Restored', 'profile', 'profile 原始字节'),
                                  ('000004-BeforeRestore', 'mainOption', 'MainOption 原始字节'),
                                  ('000004-BeforeRestore', 'profile', '非 PL1')]:
            with self.subTest(issue=issue):
                self.overlay.clear()
                path = RESULT / (name + '.json')
                record = load(path)
                snapshot = record['value']['snapshot']
                binary = RESULT / snapshot[part + 'File']
                if issue == '非 PL1':
                    profile = load(binary)
                    profile['GPU']['CoreClockOffset'] += 1
                    self.put(binary, profile)
                else:
                    self.overlay[binary] = binary.read_bytes() + b' '
                snapshot[part + 'Sha256'] = digest(binary.read_bytes())
                self.put(path, record)
                self.rebind(record)
                self.assertTrue(self.rejected(issue)['cleanupConfirmed'])

    def test_false_hardware_claim(self):
        self.rebind(hardwareVerified=True)
        self.assertFalse(self.rejected('hardwareVerified')['hardwareVerified'])

    def test_missing_protocol_acknowledgement(self):
        path = RESULT / '000007-Protocol.json'
        record = load(path)
        record['value'] = [entry for entry in record['value'] if entry['kind'] != 'receive_Pubcomp']
        self.put(path, record)
        self.rebind()
        self.rejected('Protocol')

    def test_sampling_not_joined_despite_worker_success(self):
        worker = load(RESULT / 'cpu-worker-result.json')
        trace = load(ROOT / worker['manifestPath'])['captureTrace']
        trace['suites'][-1]['fullEnergy']['samplingJoined'] = False
        self.bind_trace(worker, trace)
        self.assertFalse(self.rejected('samplingJoined')['cleanupConfirmed'])

    def bind_trace(self, worker, trace, **fields):
        worker['manifestSha256'] = self.put(ROOT / worker['manifestPath'], dict(captureTrace=trace))
        self.put(RESULT / 'cpu-worker-result.json', worker)
        self.rebind(**fields)

    def completed_run(self):
        status = 'diagnostic_completed'
        path = LAUNCH / 'exit.json'
        self.put(path, dict(load(path), exitCode=0, nativeExitCode=0))
        for path in [PACKAGE / 'launch-completion.json', LAUNCH / 'run.stdout.json']:
            self.put(path, dict(load(path), status=status))
        summary = RESULT / 'cpu-diagnostic.json'
        self.put(summary, dict(load(summary), status=status, measurementCompleted=True))
        work = load(RESULT / 'completion.json')['value']['work']
        work.update(measurementCompleted=True, errors=[])
        path = RESULT / 'cpu-worker-result.json'
        worker = dict(load(path), measurementCompleted=True, errors=[])
        manifest = ROOT / worker['manifestPath']
        trace = load(manifest)['captureTrace']
        sample = trace['suites'][0]
        trace.update(errors=[], status='capture_completed', suites=[])
        for phase, count in [('warmup', 4), ('scoring', 3)]:
            for index in range(1, count + 1):
                energy = dict(sample['fullEnergy'], phase=phase, index=index, samples=[])
                trace['suites'].append(dict(sample, phase=phase, index=index, fullEnergy=energy,
                                            temperatureChecks=[], safetyCheckTimings=[], acChecks=[]))
        self.bind_trace(worker, trace, status=status, work=work, errors=[])

    def set_observed_power(self, name, power):
        path = RESULT / name
        record = load(path)
        observation = record['value']
        for state in [observation['before'], observation['after'], *observation['observedStates']]:
            state['CPU_PL1'] = power
        observation['firmware'][0] = power
        snapshot = observation['snapshot']
        profile_path = RESULT / snapshot['profileFile']
        profile = load(profile_path)
        profile['CPU']['PL1'] = power
        snapshot.update(pl1=power, profileSha256=self.put(profile_path, profile))
        self.put(path, record)
        return record

    def completed_75w(self):
        self.completed_run()
        kind = 'cpu_gaming75_4w3s_v1'
        plan = PLAN.copy()
        for folder, key in [(PACKAGE, 'packageSha256'), (BASELINE, 'baselineSha256')]:
            path = folder / 'package.json'
            package = load(path)
            package['scope'].update(kind=kind, applyPl1=75)
            plan[key] = self.put(path, package)
        for name in ['exit.json', 'launch-intent.json', 'verification.json']:
            path = LAUNCH / name
            receipt = load(path)
            receipt.update(applyPl1=75, measurementKind=kind, sha256=plan['packageSha256'])
            if name == 'verification.json':
                receipt['baselineSha256'] = plan['baselineSha256']
            self.put(path, receipt)

        path = RESULT / '000002-BeforeApply.json'
        self.put(path, dict(load(path), value={'PL1': '75'}))
        observations = load(RESULT / 'completion.json')['value']['observations']
        for name in ['000003-Applied.json', '000004-BeforeRestore.json']:
            record = self.set_observed_power(name, 75)
            observations[record['stage']] = record['value']

        # Applied 同时绑定到请求和采集清单，修改后按依赖顺序更新摘要。
        identity = dict(packageSha256=plan['packageSha256'], measurementKind=kind)
        path = RESULT / 'cpu-request.json'
        request = dict(load(path), **identity)
        applied_sha = digest((ROOT / request['appliedPath']).read_bytes())
        request_sha = self.put(path, dict(request, appliedSha256=applied_sha))
        path = RESULT / 'cpu-worker-started.once'
        self.put(path, dict(load(path), requestSha256=request_sha))
        path = RESULT / 'cpu-diagnostic.json'
        self.put(path, dict(load(path), **identity))
        worker = dict(load(RESULT / 'cpu-worker-result.json'), requestSha256=request_sha, **identity)
        trace = load(ROOT / worker['manifestPath'])['captureTrace']
        context = trace['stageContext']
        context.update(measurementKind=kind, requestedPowerLimitW=75, workloadId='blender-cpu-5.2.0-full-75w-4w3s-v1')
        context['diagnosticSource']['evidenceSha256'] = applied_sha
        self.bind_trace(worker, trace, observations=observations)
        return plan

    def test_completed_75w_requires_explicit_power(self):
        plan = self.completed_75w()
        result = closeout.review(ROOT, plan, 0, power=75)
        self.assertEqual(result['issues'], [])
        self.assertEqual((result['status'], result['captureStatus'], result['captureId']),
                         ('diagnostic_completed', 'capture_completed', CAPTURE))
        self.assertTrue(result['measurementCompleted'] and result['cleanupConfirmed'])
        self.assertEqual(result['recovery'], 'observed_original')
        self.assertTrue(result['recoveryObserved'])
        self.assertFalse(result['hardwareVerified'] or result['recoveryConfirmed'])
        self.rejected('applyPl1', 0, plan)

    def test_75w_rejects_mixed_capture_context(self):
        plan = self.completed_75w()
        worker = load(RESULT / 'cpu-worker-result.json')
        for field, value in [('measurementKind', 'cpu_gaming60_4w3s_v1'), ('requestedPowerLimitW', 60),
                             ('workloadId', 'blender-cpu-5.2.0-full-60w-4w3s-v1')]:
            with self.subTest(field=field), patch.dict(self.overlay):
                trace = load(ROOT / worker['manifestPath'])['captureTrace']
                trace['stageContext'][field] = value
                self.bind_trace(worker, trace)
                self.rejected(field, 0, plan, power=75)

    def test_75w_rejects_mixed_power_and_incorrect_restore(self):
        plan = self.completed_75w()
        for name, power, issue in [('000002-BeforeApply.json', '60', '设置请求 的 PL1'),
                                   ('000005-BeforeRestoreRequest.json', '75', '恢复请求 的 PL1')]:
            with self.subTest(stage=name), patch.dict(self.overlay):
                path = RESULT / name
                self.put(path, dict(load(path), value={'PL1': power}))
                self.rebind()
                result = self.rejected(issue, 0, plan, power=75)
                self.assertTrue(result['cleanupConfirmed'], result['issues'])
        for name, power, issue in [('000004-BeforeRestore.json', 60, 'BeforeRestore 服务字段变化'),
                                   ('000006-Restored.json', 75, 'Restored 服务字段变化')]:
            with self.subTest(stage=name), patch.dict(self.overlay):
                self.rebind(self.set_observed_power(name, power))
                result = self.rejected(issue, 0, plan, power=75)
                self.assertTrue(result['cleanupConfirmed'], result['issues'])

    def test_default_60w_rejects_75w_before_restore(self):
        self.completed_run()
        self.rejected('applyPl1', 0, power=75)
        self.rebind(self.set_observed_power('000004-BeforeRestore.json', 75))
        result = self.rejected('BeforeRestore 服务字段变化', 0)
        self.assertTrue(result['cleanupConfirmed'], result['issues'])

    def test_only_seven_complete_suites_can_match_success_receipts(self):
        self.completed_run()
        result = closeout.review(ROOT, PLAN, 0)
        self.assertEqual(result['issues'], [])
        self.assertTrue(result['cleanupConfirmed'] and result['recoveryObserved'] and result['measurementCompleted'])

        worker = load(RESULT / 'cpu-worker-result.json')
        trace = load(ROOT / worker['manifestPath'])['captureTrace']
        trace['suites'].pop()
        self.bind_trace(worker, trace)
        result = closeout.review(ROOT, PLAN, 0)
        self.assertTrue(result['cleanupConfirmed'] and result['recoveryObserved'], result['issues'])
        self.assertFalse(result['measurementCompleted'])
        self.assertIn('四套预热和三套计分', ' '.join(result['issues']))


if __name__ == '__main__':
    unittest.main()
