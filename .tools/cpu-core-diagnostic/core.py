"""Read saved measurements or a simulated three-phase comparison. Never launches a recorder."""
import argparse
import hashlib
import json
from pathlib import Path
import re
import sys

sys.path.insert(0, str(Path(__file__).resolve().parent))
from diagnose import ROOT, compare, require
from history import history


def main():
    parser = argparse.ArgumentParser(description='逐核心离线分析，仅处理已有文件。')
    inputs = parser.add_mutually_exclusive_group(required=True)
    inputs.add_argument('--input', type=Path, help='同一轮的三阶段 JSON 文件')
    inputs.add_argument('--history', action='store_true', help='按上轮验收索引复算历史渲染')
    parser.add_argument('--save', help='在 outputs/cpu-core 下新建同名 JSON，省略时写入标准输出')
    if len(sys.argv) == 1:
        parser.print_help()
        return
    args = parser.parse_args()
    if args.history:
        report = history()
    else:
        raw = args.input.read_bytes()
        report = compare(json.loads(raw))
        report['inputSha256'] = hashlib.sha256(raw).hexdigest()
    text = json.dumps(report, ensure_ascii=False, allow_nan=False, indent=2)
    if args.save is None:
        print(text)
        return
    folder = ROOT / 'outputs/cpu-core'
    require(re.fullmatch(r'[a-zA-Z0-9][a-zA-Z0-9_-]*', args.save) and folder.resolve() == folder, 'invalid_output_name')
    folder.mkdir(parents=True, exist_ok=True)
    path = folder / (args.save + '.json')
    with path.open('x', encoding='utf-8', newline='\n') as target:
        target.write(text + '\n')
    print(path.relative_to(ROOT))


if __name__ == '__main__':
    try:
        main()
    except (OSError, KeyError, TypeError, ValueError, AttributeError, OverflowError) as error:
        sys.exit(f'无法生成报告。{error}')
