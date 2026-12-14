"""默认只显示说明。prepare 只生成计划。record 只用于另行确认的 Windows 短检查。"""
import argparse
from datetime import datetime, timezone
import hashlib
import json
from pathlib import Path
import subprocess
import sys
from uuid import UUID, uuid4

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE))
from build_offline import BUILD, DLL, DOTNET, ROOT, environment
from diagnose import processors, require

CHECKS = ROOT / 'outputs/cpu-core/checks'
PYTHON = ROOT / '.tools/b52/5.2/python/bin/python.exe'


def digest(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()


def save(path, doc):
    with path.open('x', encoding='utf-8', newline='\n') as f:
        json.dump(doc, f, ensure_ascii=False, indent=2, allow_nan=False)
        f.write('\n')


def plan(uid):
    files = dict(entry=HERE / 'check.py', analysis=HERE / 'diagnose.py', build=HERE / 'build_offline.py',
                 environment=HERE.parent / 'cpu-limit-diagnostic/build.py', python=PYTHON,
                 pythonRuntime=PYTHON.with_name('python313.dll'), dotnet=DOTNET, dll=DLL,
                 runtime=DLL.with_suffix('.runtimeconfig.json'), deps=DLL.with_suffix('.deps.json'))
    return dict(session=str(uid), workspace=str(ROOT), mode='windows-activity-v1', frames=6, spacingMs=1000, admin=False,
                readTopology=True, readActivity=True, readMsr=False, changePower=False, load=False,
                launchMeasurement=False, formalEligible=False,
                paths={k: v.relative_to(ROOT).as_posix() for k, v in files.items()},
                files={k: digest(p) for k, p in files.items()})


def check_plan(folder, approved):
    require(folder.resolve() == folder and folder.parent == CHECKS, '目录不符合计划')
    require([p.name for p in folder.iterdir()] == ['plan.json'], '已有启动记录或其他文件')
    path = folder / 'plan.json'
    require(digest(path) == approved and json.loads(path.read_bytes()) == plan(UUID(folder.name)), '计划或输入已变')


def summarize(data):
    bindings = processors(data['topology'])
    frames = data['frames']
    require(bindings and len(frames) == 6 and data['timestampFrequency'] > 0 and
            data['openStatus'] == data['closeStatus'] == 0, '采样或关闭未完成')
    require(frames[0]['start'] is None and not frames[0]['hasWindow'], '缺少差分基线')
    counts = {addr: dict(busyPercent=0, limitPercent=0, limitFlags=0) for addr in bindings}
    joint_busy = 0
    for prior, frame in zip(frames, frames[1:]):
        require(frame['start'] == prior['end'], '帧不连续')
        if not frame['hasWindow']:
            continue
        require(processors([v['binding'] for v in frame['readings']]) == bindings, '编号与映射不符')
        joint_busy += all(row['busyError'] is None and row['busyPercent'] is not None for row in frame['readings'])
        for row in frame['readings']:
            values = counts[row['binding']['group'], row['binding']['number']]
            for key, error in [('busyPercent', 'busyError'), ('limitPercent', 'limitError'), ('limitFlags', 'flagsError')]:
                values[key] += row[error] is None and row[key] is not None
    return dict(logicalProcessors=len(bindings), physicalCores=len({b['core'] for b in bindings.values()}),
                jointBusyIntervals=joint_busy, completeBusyCoverage=joint_busy == 5,
                validReadings=[dict(**b, **counts[addr]) for addr, b in bindings.items()],
                hardwareCause=None, formalEligible=False)


def record(folder, uid, approved):
    check_plan(folder, approved)
    require(Path(sys.executable).resolve() == PYTHON and sys.flags.isolated and sys.flags.no_site
            and sys.dont_write_bytecode, '请用工程 Python 和 -I -B -S')
    with (folder / 'samples.json').open('xb') as output, (folder / 'stderr.txt').open('xb') as errors:
        cmd = [DOTNET, DLL, '--windows-check', str(uid), approved]
        rc = subprocess.run(cmd, cwd=ROOT, env=environment(folder / 'env'), stdout=output, stderr=errors,
                            timeout=20).returncode
    save(folder / 'exit.json', dict(exitCode=rc, endedUtc=datetime.now(timezone.utc).isoformat()))
    require(rc == 0 and not (folder / 'stderr.txt').stat().st_size, '短检查未正常退出')
    return finish_check(folder, uid, approved)


def finish_check(folder, uid, approved):
    raw = json.loads((folder / 'samples.json').read_bytes())
    for item in (raw, json.loads((folder / 'attempt.once').read_bytes())):
        require(item['session'] == str(uid) and item['digest'] == approved, '短检查编号或摘要不符')
    report = dict(session=str(uid), planSha256=approved, samplesSha256=digest(folder / 'samples.json'),
                  **summarize(raw['data']))
    save(folder / 'report.json', report)
    require(report['jointBusyIntervals'] > 0, '没有同时覆盖全部逻辑处理器的忙碌时间区间')
    return report


def main():
    parser = argparse.ArgumentParser(description=__doc__)
    commands = parser.add_subparsers(dest='command')
    commands.add_parser('prepare', help='只创建一次短检查的计划')
    commands.add_parser('simulate', help='使用假时钟和模拟数据')
    run = commands.add_parser('record', help='仅供已单独确认的五秒只读检查')
    run.add_argument('session', type=UUID)
    run.add_argument('--approved-plan', required=True)
    args = parser.parse_args()
    if args.command == 'prepare':
        uid = uuid4()
        folder = CHECKS / uid.hex
        require(folder.resolve() == folder, '计划目录被重定向')
        doc = plan(uid)
        folder.mkdir(parents=True)
        path = folder / 'plan.json'
        save(path, doc)
        result = dict(session=str(uid), path=path.relative_to(ROOT).as_posix(), sha256=digest(path), recorded=False)
    elif args.command == 'simulate':
        result = dict(source='simulation', **summarize(json.loads(subprocess.check_output(
            [DOTNET, DLL, '--simulate-check'], cwd=ROOT, env=environment(BUILD / 'env')))))
    elif args.command == 'record':
        result = record(CHECKS / args.session.hex, args.session, args.approved_plan.upper())
    else:
        parser.print_help()
        return
    print(json.dumps(result, indent=2, ensure_ascii=False))


if __name__ == '__main__':
    try:
        main()
    except (ValueError, OSError, TypeError, KeyError, subprocess.SubprocessError) as error:
        sys.exit(f'短检查未完成，已有记录保留。{error}')
