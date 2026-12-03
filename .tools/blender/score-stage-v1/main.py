import json
import os
from pathlib import Path
from types import ModuleType

import bpy


def main():
    entry = Path(__file__).resolve().parents[1] / 'rt1' / 'main.py'
    rt1 = ModuleType('pt_rt1_main')
    rt1.__file__ = str(entry)
    # Execute the verified script bytes with Blender's original sys.argv.
    exec(compile(entry.read_bytes(), str(entry), 'exec'), vars(rt1))
    benchmark = rt1._benchmark

    def marked_benchmark(render_type, requested_device):
        if render_type != rt1.RenderType.full:
            return benchmark(render_type, requested_device)

        pipe = os.environ.get('PERFORMANCE_TUNER_RENDER_PIPE')
        if not pipe:
            raise ValueError('Full score-clock call requires PERFORMANCE_TUNER_RENDER_PIPE')
        identity = json.dumps({'pipe': pipe, 'pid': os.getpid(), 'scenePath': bpy.data.filepath},
                              separators=(',', ':'))
        print('PT_SCORE_CALL_BEGIN_V1 ' + identity, flush=True)
        result = benchmark(render_type, requested_device)
        print('PT_SCORE_CALL_END_V1 ' + identity, flush=True)
        return result

    rt1._benchmark = marked_benchmark
    rt1.main()


if __name__ == '__main__':
    main()
