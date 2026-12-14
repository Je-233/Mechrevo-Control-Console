"""在 .build/wde 下检查离线导出、证据不足和旧 ETL 回放。"""

import hashlib
import json
import shutil
import sys
import unittest
from pathlib import Path
from tempfile import TemporaryDirectory
from unittest.mock import patch
from uuid import UUID
from zipfile import ZipFile

sys.path.insert(0, str(Path(__file__).resolve().parent))
import export_wait as export


RUN = UUID('bc690edf-4474-4db5-85ff-44c21b54a2ec')
DIAGNOSTIC = UUID('0c1420b2-20db-4b2b-8198-bfa589daea1d')


@unittest.skipUnless((export.ROOT / '.tools/gcu-pl1-control/results' / RUN.hex).is_dir(), '缺少本地 60 W 原件')
class ReviewTests(unittest.TestCase):
    def setUp(self):
        export.local(export.WORK.parent)
        export.WORK.mkdir(exist_ok=True)
        base = Path(self.enterContext(TemporaryDirectory(dir=export.local(export.WORK))))
        self.enterContext(patch.object(export, 'DIAGNOSTICS', base))
        self.tools = self.enterContext(patch.object(export, 'prepare_tools', return_value={}))
        self.run_tool = self.enterContext(patch.object(export, 'run_tool'))
        self.directory = base / DIAGNOSTIC.hex
        self.folder = self.directory / 'review'
        for name in ('raw', 'analysis', 'output'):
            (self.directory / name).mkdir(parents=True)
        package = export.ROOT / '.tools/gcu-pl1-control/packages' / RUN.hex / 'package.json'
        self.plan = dict(runId=str(RUN), diagnosticId=str(DIAGNOSTIC), wprInstance='WD_' + DIAGNOSTIC.hex,
                         packageSha256=export.digest(package).upper())
        self.clocks = dict(runId=str(RUN), ready=True, timestampFrequency=10000000, sessions=[])
        self.sources = dict(RunId=str(RUN), Files=[])
        for role, label in [('system', 'WPR System Collector'), ('clr', 'Codex Wait CLR'), ('merged', '')]:
            name = f"WPR_initiated_{self.plan['wprInstance']}_{label}"
            path = self.directory / ('raw/' + name + '.etl' if label else 'output/capture.etl')
            path.write_bytes(role.encode())
            self.sources['Files'].append(dict(Role=role, Path=str(path), Size=len(role), Sha256=export.digest(path)))
            if label:
                self.clocks['sessions'].append(dict(role=role, sessionName=name, requestedName=name,
                    logFileName=str(path), ready=True, clientContext=1, clock='qpc', logFileMode=1))

    def review(self):
        for name, record in [('plan.json', self.plan), (export.ETL_FILE, self.sources), (export.CLOCK_FILE, self.clocks)]:
            export.save_json(self.directory / name, record)
        report = export.review(self.directory)
        self.assertEqual(report, json.loads((self.folder / 'report.json').read_bytes()))
        self.assertFalse(report['formalEligible'])
        return report

    def test_wrong_directory_and_no_overwrite(self):
        for path in (Path(DIAGNOSTIC.hex), self.directory / 'raw', self.directory / '..'):
            with self.assertRaises(ValueError):
                export.review(path)
        self.folder.mkdir()
        with self.assertRaises(FileExistsError):
            export.review(self.directory)
        self.assertEqual(list(self.folder.iterdir()), [])

    def test_different_diagnostic(self):
        self.plan['diagnosticId'] = str(RUN)
        self.assertIn('诊断目录', self.review()['scheduling']['reason'])
        self.tools.assert_not_called()

    def test_wrong_package(self):
        self.plan['packageSha256'] = '0' * 64
        self.assertIn('包摘要', self.review()['scheduling']['reason'])
        self.tools.assert_not_called()

    def test_other_run(self):
        self.sources['RunId'] = str(DIAGNOSTIC)
        self.assertIn('运行编号', self.review()['scheduling']['reason'])
        self.tools.assert_not_called()

    def test_same_length_tamper(self):
        (self.directory / 'output/capture.etl').write_bytes(b'change')
        report = self.review()
        self.assertFalse(report['etlVerified'])
        self.assertIn('merged ETL 摘要', report['scheduling']['reason'])
        self.assertIsNone(report['scheduling']['readyToRunMs'])
        self.assertEqual(report['controlStatus'], ['insufficient', 'insufficient'])
        self.assertEqual(report['target']['gapMs'], 120.5619)
        self.assertEqual(report['measurement']['status'], 'failed')
        self.assertTrue(report['measurement']['cleanupConfirmed'])
        self.run_tool.assert_not_called()

    def test_reject_misplaced_missing_and_duplicate_etls(self):
        system, clr, merged = self.sources['Files']
        for files in ([system, merged], [system, system, clr, merged], [system, dict(clr, Path=system['Path']), merged],
                      [system, clr, dict(merged, Path=clr['Path'])], [dict(system, Path=merged['Path']), clr, merged]):
            with self.assertRaises(ValueError):
                export.verified_etls(self.directory, dict(self.sources, Files=files), str(RUN), {})

    def test_unrelated_instance_cannot_be_used(self):
        self.clocks['sessions'][0]['sessionName'] = 'other'
        report = self.review()
        self.assertIn('会话', report['scheduling']['reason'])
        self.assertEqual(report['scheduling']['status'], 'insufficient')
        self.run_tool.assert_not_called()

    def test_closeout_must_refer_to_this_capture(self):
        export.save_json(self.directory / 'plan.json', self.plan)
        report = export.review(self.directory, measurement=dict(captureId=str(DIAGNOSTIC), manifestSha256='C' * 64))
        self.assertIn('采集编号或摘要不符', report['scheduling']['reason'])
        self.assertIsNone(report['scheduling']['readyToRunMs'])
        self.run_tool.assert_not_called()

    def test_no_complete_interval(self):
        field = export.analyze.field_report(RUN)
        field.update(target=None, controls=[], selection='no_interval', intervalCount=0, overLimitCount=0)
        with patch.object(export.analyze, 'field_report', return_value=field):
            report = self.review()
        self.assertEqual(report['observation'], '没有完整间隔')
        self.assertEqual(report['controlStatus'], ['unavailable', 'unavailable'])
        self.assertIsNone(report['scheduling']['readyToRunMs'])
        self.tools.assert_not_called()

    def test_no_reproduction_and_missing_first_control(self):
        field = export.analyze.field_report(RUN)
        field.update(target=field['controls'][1], controls=[None], selection='maximum', overLimitCount=0)
        self.run_tool.side_effect = RuntimeError('导出失败')
        with patch.object(export.analyze, 'field_report', return_value=field):
            report = self.review()
        self.assertEqual(report['observation'], '本次未复现')
        self.assertEqual(report['controlStatus'], ['unavailable', 'unavailable'])
        self.assertEqual(report['scheduling']['reason'], '导出失败')
        self.assertIsNone(report['scheduling']['readyToRunMs'])
        self.assertFalse((self.folder / 'controls').exists())

    def test_target_failure_preserves_usable_controls(self):
        def attach(current, folder):
            if folder == self.folder:
                raise ValueError('系统事件未覆盖目标窗口')
            current['scheduling'] = dict(status='matched', readyToRunMs=1.25)

        with patch.object(export.analyze, 'attach_events', side_effect=attach):
            report = self.review()
        self.assertIsNone(report['scheduling']['readyToRunMs'])
        self.assertEqual(report['controlStatus'], ['matched', 'matched'])
        self.assertEqual([row['scheduling']['readyToRunMs'] for row in report['controls']], [1.25, 1.25])

    def test_independent_control_failure(self):
        def attach(current, folder):
            if folder.name == '1':
                raise ValueError('有截断')
            current['scheduling'] = dict(status='matched' if folder.name == 'review' else 'kernel_only',
                                         readyToRunMs=1.5)

        with patch.object(export.analyze, 'attach_events', side_effect=attach):
            report = self.review()
        self.assertEqual(report['scheduling']['status'], 'matched')
        self.assertEqual(report['controlStatus'], ['insufficient', 'kernel_only'])
        self.assertIsNone(report['controls'][0]['scheduling']['readyToRunMs'])
        self.assertEqual(self.run_tool.call_count, 18)
        for suffix, thread, sample in [('', 19116, 1033), ('controls/1', 21376, 1040), ('controls/2', 7708, 1032)]:
            folder = self.folder / suffix
            selection = json.loads((folder / 'export-selection.json').read_bytes())
            self.assertEqual((selection['ProcessId'], selection['ThreadId'], selection['SampleIndex']),
                             (6328, thread, sample))
            self.assertEqual((selection['CaptureId'], selection['ManifestSha256']),
                             (report['captureId'], report['manifestSha256']))
            for name in (export.CLOCK_FILE, export.ETL_FILE):
                self.assertEqual(export.digest(folder / name), export.digest(self.directory / name))


class ArchiveTests(unittest.TestCase):
    @unittest.skipUnless((export.ARCHIVE / 'Old.zip').is_file(), '缺少本地旧归档')
    def test_reexport_raw_etls(self):
        hashes = export.prepare_tools()
        self.assertEqual(len(hashes), 14)
        inventory = {}
        with (export.ARCHIVE / 'inventory.ndjson').open('rb') as stream:
            for line in stream:
                if b'.tools/wpr-short-0' in line or b'2026-11-29/' in line:
                    item = json.loads(line)
                    if item['type'] == 'file':
                        inventory[item['rel']] = item
        cases = [('render-wait-filemode-2026-11-29', '04', 913, 59.3297),
                 ('safety-priority-2026-11-29', '05', 733, 36.0694)]
        reports = export.analyze.archive_report()['windows']
        with ZipFile(export.ARCHIVE / 'Old.zip') as archive:
            for (case, raw_id, expected_count, expected_wait), reference in zip(cases, reports, strict=True):
                with self.subTest(case=case), TemporaryDirectory(dir=export.WORK) as temp:
                    directory = Path(temp) / UUID(reference['runId']).hex
                    directory.mkdir()
                    prefix = f'.tools/blender/{case}/'

                    def read(name):
                        raw = archive.read('Old/' + prefix + name)
                        self.assertEqual(hashlib.sha256(raw).hexdigest(), reference['inputs'][prefix + name])
                        return json.loads(raw)

                    selection = read('export-selection.json')
                    sources = read(export.ETL_FILE)
                    clocks = read(export.CLOCK_FILE)
                    sources['Files'] = [item for item in sources['Files'] if item['Role'] in export.ROLES]
                    for item in sources['Files']:
                        name = Path(item['Path']).name
                        role = item['Role']
                        path = directory / ('output' if role == 'merged' else 'raw') / name
                        original = (prefix + 'output/' if role == 'merged' else f'.tools/wpr-short-{raw_id}/') + name
                        entry = inventory[original]
                        self.assertEqual((entry['sha256'], entry['length']), (item['Sha256'], item['Size']))
                        path.parent.mkdir(exist_ok=True)
                        with archive.open('Old/' + original) as stream, path.open('xb') as output:
                            shutil.copyfileobj(stream, output)
                        item['Path'] = str(path)
                        for session in clocks['sessions']:
                            if session['role'] == role:
                                session['logFileName'] = str(path)
                    paths = export.verified_etls(directory, sources, reference['runId'], {})
                    metadata = {export.CLOCK_FILE: json.dumps(clocks).encode(),
                                export.ETL_FILE: json.dumps(sources).encode()}
                    report = dict(runId=reference['runId'], inputs={}, diagnosticId=case,
                                  captureId=reference['runId'], wprInstance=selection['WprInstance'],
                                  manifestSha256=next(value for name, value in reference['inputs'].items()
                                                      if name.endswith('/blender-open-data-manifest.json')),
                                  packageSha256='0' * 64)
                    folder = directory / 'review/controls/2'
                    self.assertGreaterEqual(len(str(paths['system'])), 208)
                    self.assertGreaterEqual(len(str(folder / 'analysis/coverage-system/summary.pending.json')), 193)
                    result = export.export_window(folder, report, reference['target'], paths, metadata)
                    self.assertEqual((result['status'], result['rawMatched'], result['readyToRunMs']),
                                     ('matched', expected_count, expected_wait))
                    for role in export.ROLES:
                        relative = f'analysis/export-{role}/events.ndjson'
                        self.assertEqual((folder / relative).stat().st_size, inventory[prefix + relative]['length'])
                        self.assertEqual(export.digest(folder / relative), reference['inputs'][prefix + relative])
                    self.assertEqual(result['segments'], reference['scheduling']['segments'])


if __name__ == '__main__':
    unittest.main(verbosity=2)
