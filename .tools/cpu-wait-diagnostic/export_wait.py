"""只读已结束诊断的 ETL，导出温控等待窗口及同场景对照。"""

import argparse
import hashlib
import json
import os
import stat
import subprocess
import sys
from pathlib import Path
from uuid import UUID
from zipfile import BadZipFile, ZipFile

ROOT = Path(__file__).resolve().parents[2]
sys.path.insert(0, str(ROOT / '.tools/cpu-wait-analysis'))
import analyze
from analyze import require

WORK = ROOT / '.build/wde'
DIAGNOSTICS = ROOT / '.tools/wd'
DOTNET = ROOT / '.tools/dotnet/dotnet.exe'
ARCHIVE = ROOT / 'Archive/Old-20261201'
INVENTORY_SHA256 = 'a7a6d28c00530e5972cb7996e4919b2e4e655dff497fa1cd66528c26880072ff'
EXPORT_SOURCE = ('.tools/build-environment/logs/blender-diagnostic-bounded-export-2026-11-27/'
                 'round1-final-exporter-bin/Release/net10.0/')
COVERAGE_SOURCE = '.tools/blender/scheduler-retention-audit-2026-11-28/scanner-bin/'
LIBRARIES = (
    'Dia2Lib.dll', 'TraceReloggerLib.dll', 'Microsoft.Diagnostics.FastSerialization.dll',
    'Microsoft.Diagnostics.NETCore.Client.dll', 'Microsoft.Diagnostics.Tracing.TraceEvent.dll',
    'Microsoft.Extensions.DependencyInjection.Abstractions.dll', 'Microsoft.Extensions.Logging.Abstractions.dll',
)
ROLES = ('system', 'clr', 'merged')
MAX_BYTES = 32 * 1024**2
CLOCK_FILE = 'output/session-clocks.stdout.txt'
ETL_FILE = 'analysis/etl-inputs.json'
INPUT_ERRORS = (OSError, ValueError, KeyError, TypeError, AttributeError, OverflowError, BadZipFile, RuntimeError)


def digest(path):
    with path.open('rb') as stream:
        return hashlib.file_digest(stream, 'sha256').hexdigest()


def local(path):
    current = ROOT
    for part in path.relative_to(ROOT).parts:
        require(part != '..' and not os.path.isreserved(part), '路径包含无效名称')
        current /= part
        require(not current.lstat().st_file_attributes & stat.FILE_ATTRIBUTE_REPARSE_POINT,
                '输入或工具目录包含重解析点')
    return path


def prepare_tools():
    names = {name: EXPORT_SOURCE + name for name in LIBRARIES}
    for tool, prefix in (('EtlExport', EXPORT_SOURCE), ('EtlCoverage', COVERAGE_SOURCE)):
        for suffix in ('.dll', '.deps.json', '.runtimeconfig.json'):
            names[tool + suffix] = prefix + tool + suffix
    catalog = {}
    identity = hashlib.sha256()
    with local(ARCHIVE / 'inventory.ndjson').open('rb') as stream:
        for line in stream:
            identity.update(line)
            if b'round1-final-exporter-bin/' in line or b'scheduler-retention-audit-2026-11-28/scanner-bin/' in line:
                item = json.loads(line)
                if item['type'] == 'file' and item['rel'] in names.values():
                    catalog[item['rel']] = item
    require(identity.hexdigest() == INVENTORY_SHA256 and len(catalog) == len(names), '旧工具清单摘要或条目不符')
    local(WORK.parent)
    WORK.mkdir(exist_ok=True)
    binary = local(WORK) / 'bin'
    binary.mkdir(exist_ok=True)
    existing = {path.name for path in local(binary).iterdir()}
    require(existing <= names.keys(), '导出器目录含未核验的文件')
    if existing != names.keys():
        with ZipFile(local(ARCHIVE / 'Old.zip')) as bundle:
            for name in names.keys() - existing:
                entry = catalog[names[name]]
                member = bundle.getinfo('Old/' + entry['rel'])
                require(member.file_size == entry['length'], f'{name} 归档长度不符')
                raw = bundle.read(member)
                require(hashlib.sha256(raw).hexdigest() == entry['sha256'].lower(), f'{name} 归档摘要不符')
                with (binary / name).open('xb') as output:
                    output.write(raw)
    hashes = {}
    for name, source in names.items():
        path = local(binary / name)
        entry = catalog[source]
        require(path.stat().st_size == entry['length'] and digest(path) == entry['sha256'].lower(),
                f'{name} 依赖长度或摘要不符')
        hashes[name] = entry['sha256'].lower()
    hashes['dotnet.exe'] = digest(local(DOTNET))
    return hashes


def run_tool(tool, source, destination, window):
    environment = dict(SystemRoot=os.environ['SystemRoot'], WINDIR=os.environ['SystemRoot'],
                       DOTNET_ROOT=str(DOTNET.parent), DOTNET_MULTILEVEL_LOOKUP='0',
                       DOTNET_CLI_TELEMETRY_OPTOUT='1', DOTNET_EnableDiagnostics='0',
                       DOTNET_NOLOGO='1', DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='1')
    for key in ('TEMP', 'TMP', 'TMPDIR', 'DOTNET_CLI_HOME', 'LOCALAPPDATA', 'APPDATA', 'USERPROFILE'):
        environment[key] = str(WORK)
    bounds = [str(window[key]) for key in ('processId', 'threadId', 'fromQpc', 'toQpc')]
    command = [DOTNET, WORK / 'bin' / (tool + '.dll'), '--workspace', ROOT, '--input', source,
               '--output', destination, '--scheduler-window', *bounds]
    result = subprocess.run(command, cwd=WORK, env=environment, stdin=subprocess.DEVNULL,
                            stdout=subprocess.DEVNULL, stderr=subprocess.PIPE)
    if result.returncode:
        detail = result.stderr[:512].decode('utf-8', errors='replace').strip()
        raise RuntimeError(f'{destination.name} 退出码 {result.returncode}，{detail}')


def read_metadata(directory, name, hashes):
    path = local(directory / name)
    require(path.is_file() and path.stat().st_size <= MAX_BYTES, f'{name} 不是有效的元数据文件')
    raw = path.read_bytes()
    hashes[path.relative_to(ROOT).as_posix()] = hashlib.sha256(raw).hexdigest()
    return raw


def verified_etls(directory, sources, run_id, hashes):
    require(sources['RunId'] == run_id, 'ETL 清单运行编号不符')
    files = {entry['Role']: entry for entry in sources['Files']}
    require(len(files) == len(sources['Files']) and set(ROLES) <= files.keys() <= {*ROLES, 'internal'},
            'ETL 角色缺失、重复或未知')
    paths = {}
    for role, entry in files.items():
        path = Path(entry['Path'])
        if role == 'merged':
            require(path == directory / 'output/capture.etl', '合并 ETL 路径不符')
        else:
            require(path.parent == directory / 'raw' and path.suffix.lower() == '.etl', '原始 ETL 路径不符')
        require(path not in paths.values() and local(path).is_file(), f'{role} 路径重复或不是文件')
        require(type(entry['Size']) is int and path.stat().st_size == entry['Size'] > 0, f'{role} 长度不符')
        actual = digest(path)
        require(actual == entry['Sha256'].lower(), f'{role} ETL 摘要不符')
        hashes[path.relative_to(ROOT).as_posix()] = actual
        paths[role] = path
    return paths


def save_json(path, value):
    raw = json.dumps(value, ensure_ascii=False, indent=2, allow_nan=False).encode('utf-8')
    require(len(raw) <= MAX_BYTES, f'{path.name} 超过 32 MiB')
    with path.open('xb') as output:
        output.write(raw)


def export_window(folder, report, window, paths, metadata):
    selection = dict(RunId=report['runId'], CaptureId=report['captureId'],
                     ManifestSha256=report['manifestSha256'], PackageSha256=report['packageSha256'],
                     DiagnosticId=report['diagnosticId'], WprInstance=report['wprInstance'],
                     Phase=window['phase'], SuiteIndex=window['index'], SampleIndex=window['sampleIndex'],
                     ProcessId=window['processId'], ThreadId=window['threadId'],
                     TimestampFrequency=window['timestampFrequency'],
                     PreviousReadStartQpc=str(window['previousReadQpc']), DecisionQpc=str(window['decisionQpc']),
                     WaitCallStartedQpc=str(window['waitStartQpc']), WaitCallReturnedQpc=str(window['waitEndQpc']),
                     WaitRequestedMilliseconds=window['requestMs'], FromQpc=str(window['fromQpc']),
                     ToQpc=str(window['toQpc']), MaxRowsPerFile=25000, MaxBytesPerFile=MAX_BYTES)
    for name, raw in metadata.items():
        path = folder / name
        path.parent.mkdir(parents=True)
        with path.open('xb') as output:
            output.write(raw)
    save_json(folder / 'export-selection.json', selection)
    for role in ROLES:
        run_tool('EtlExport', paths[role], folder / f'analysis/export-{role}', window)
        run_tool('EtlCoverage', paths[role], folder / f'analysis/coverage-{role}', window)
    current = dict(report, target=window, controls=[])
    analyze.attach_events(current, folder)
    return current['scheduling']


def insufficient(reason):
    return dict(status='insufficient', readyToRunMs=None, reason=str(reason)[:512])


def review(directory, *, measurement=None):
    require(directory.is_absolute() and directory.parent == DIAGNOSTICS and local(directory).is_dir(),
            '请指定工程 .tools/wd 下单个诊断目录的绝对路径')
    folder = directory / 'review'
    folder.mkdir()
    report = dict(inputs={}, target=None, controls=[], etlVerified=False, rootCauseResolved=False, formalEligible=False)
    try:
        plan = json.loads(read_metadata(directory, 'plan.json', report['inputs']))
        for key in ('runId', 'diagnosticId', 'wprInstance', 'packageSha256'):
            require(isinstance(plan[key], str) and plan[key].strip(), f'计划缺少有效的 {key}')
        require(plan['diagnosticId'] == directory.name or UUID(plan['diagnosticId']).hex == directory.name,
                '诊断目录与计划编号不符')
        run_id = UUID(plan['runId'])
        require(str(run_id) == plan['runId'], '计划运行编号格式不符')
        report.update({key: plan[key] for key in ('runId', 'diagnosticId', 'wprInstance', 'packageSha256')})
        field = analyze.field_report(run_id)
        if measurement is not None:
            require(measurement['captureId'] == field['captureId']
                    and measurement['manifestSha256'].upper() == field['manifestSha256'].upper(),
                    '测量清单与本次收尾确认的采集编号或摘要不符')
            report['closeoutSha256'] = digest(local(directory / 'closeout.json'))
        package = f'.tools/gcu-pl1-control/packages/{run_id.hex}/package.json'
        require(field['inputs'][package] == report['packageSha256'].lower(), '计划与实际测量包摘要不符')
        report['inputs'].update(field.pop('inputs'))
        report.update(field)
        target = report['target']
        report['observation'] = ('没有完整间隔' if target is None else
                                 '存在超限间隔' if report['overLimitCount'] else '本次未复现')
        metadata = {name: read_metadata(directory, name, report['inputs']) for name in (CLOCK_FILE, ETL_FILE)}
        clocks = json.loads(metadata[CLOCK_FILE])
        require(clocks['runId'] == report['runId'] and clocks['ready'] is True, '会话时钟未就绪或运行编号不符')
        paths = verified_etls(directory, json.loads(metadata[ETL_FILE]), report['runId'], report['inputs'])
        report['etlVerified'] = True
        sessions = clocks['sessions']
        expected = {'system': 'WPR System Collector', 'clr': 'Codex Wait CLR'}
        require(len(sessions) == 2 and {row['role'] for row in sessions} == expected.keys(), '会话角色不符')
        for row in sessions:
            role = row['role']
            name = f"WPR_initiated_{report['wprInstance']}_{expected[role]}"
            require(row['sessionName'] == row['requestedName'] == name and row['logFileName'] == str(paths[role]),
                    f'{role} 会话与本轮实例或原件不符')
        require(target is not None and target['waitStartQpc'] is not None, '没有可配对的等待调用')
        require(clocks['timestampFrequency'] == target['timestampFrequency'], '会话时钟频率与温控记录不符')
        report['tools'] = prepare_tools()
        for position, window in enumerate([target, *report['controls']]):
            if window is None:
                continue
            output = folder / 'controls' / str(position) if position else folder
            try:
                scheduling = export_window(output, report, window, paths, metadata)
            except INPUT_ERRORS as error:
                scheduling = insufficient(error)
            owner = window if position else report
            owner['scheduling'] = scheduling
    except INPUT_ERRORS as error:
        report['scheduling'] = insufficient(error)
        for control in report['controls']:
            if control is not None:
                control['scheduling'] = insufficient(error)
    report['controlStatus'] = [control['scheduling']['status'] if control else 'unavailable'
                               for control in report['controls']]
    report['controlStatus'].extend(['unavailable'] * (2 - len(report['controls'])))
    save_json(folder / 'report.json', report)
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    parser.add_argument('--directory', required=True, type=Path)
    args = parser.parse_args()
    try:
        report = review(args.directory)
    except (ValueError, OSError) as error:
        print(error, file=sys.stderr)
        return 1
    print(args.directory / 'review/report.json')
    scheduling = report['scheduling']
    if scheduling['status'] == 'insufficient':
        print(scheduling['reason'], file=sys.stderr)
        return 1
    return 0


if __name__ == '__main__':
    sys.exit(main())
