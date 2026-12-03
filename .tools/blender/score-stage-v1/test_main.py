import contextlib
import enum
import io
import json
import os
from pathlib import Path
import sys
from types import SimpleNamespace
import unittest
from unittest.mock import patch


WRAPPER = Path(__file__).with_name('main.py')
SCENE = 'D:\\场景\\"monster"\\main.blend'
PIPE = 'PerformanceTuner.Render.test'
BEGIN = 'PT_SCORE_CALL_BEGIN_V1 '
END = 'PT_SCORE_CALL_END_V1 '


class DeviceType(enum.Enum):
    CPU = 'CPU'


class RenderType(enum.Enum):
    full = 'full'
    warmup = 'warmup'


class Output(io.StringIO):
    def __init__(self):
        super().__init__()
        self.flushes = []

    def flush(self):
        self.flushes.append(self.getvalue().splitlines()[-1])
        super().flush()


class ScoreStageTests(unittest.TestCase):
    def setUp(self):
        self.out = Output()

    def launch(self, args=(), pipe=PIPE, error=None, system_info=dict):
        argv = ['blender.exe', '--background', '--python', str(WRAPPER), '--', *args]
        original = argv.copy()
        bpy = SimpleNamespace(data=SimpleNamespace(filepath=SCENE))

        def render(kind, device):
            self.assertIs(sys.argv, argv)
            self.assertEqual(sys.argv, original)
            print(f'render {kind.value} {device.type.value} {device.name}')
            bpy.data.filepath = 'changed after begin'
            if error is not None:
                raise error
            return SimpleNamespace(type=device.type, devices=[], cpu_threads=1)

        modules = {
            'bpy': bpy,
            'render': SimpleNamespace(RenderType=RenderType, RequestedDevice=SimpleNamespace, render=render),
            'info': SimpleNamespace(DeviceType=DeviceType, _get_all_devices=lambda: [],
                                    get_blender_version=lambda: 'test', get_system_info=system_info),
        }
        with (patch.dict(sys.modules, modules), patch.object(sys, 'argv', argv),
              patch.object(sys, 'path', sys.path.copy()), patch.dict(os.environ),
              contextlib.redirect_stdout(self.out)):
            if pipe is None:
                os.environ.pop('PERFORMANCE_TUNER_RENDER_PIPE', None)
            else:
                os.environ['PERFORMANCE_TUNER_RENDER_PIPE'] = pipe
            # Blender executes the script as __main__ and keeps the executable in argv[0].
            exec(compile(WRAPPER.read_bytes(), str(WRAPPER), 'exec'),
                 {'__file__': str(WRAPPER), '__name__': '__main__'})
        return self.out.getvalue().splitlines()

    def test_full_flushes_same_identity_around_original_benchmark(self):
        lines = self.launch(['--device-type', 'CPU', '--device', 'Test CPU'])
        begin, end = [line for line in lines if line.startswith((BEGIN, END))]
        self.assertTrue(begin.startswith(BEGIN) and end.startswith(END))
        self.assertEqual(begin[len(BEGIN):], end[len(END):])
        self.assertEqual(json.loads(begin[len(BEGIN):]), {'pipe': PIPE, 'pid': os.getpid(), 'scenePath': SCENE})
        rendered = lines.index('render full CPU Test CPU')
        self.assertLess(lines.index(begin), rendered)
        self.assertLess(rendered, lines.index(end))
        self.assertTrue(any(line.startswith('Benchmark JSON Data: ') for line in lines))
        self.assertEqual(self.out.flushes, [begin, end])

    def test_warmup_and_device_list_delegate_without_markers_or_pipe(self):
        for flag, expected in (('--warm-up', 'render warmup CPU None'), ('-w', 'render warmup CPU None'),
                               ('--list-devices', 'Benchmark JSON Device List: []'),
                               ('-l', 'Benchmark JSON Device List: []')):
            with self.subTest(flag=flag):
                self.out = Output()
                lines = self.launch([flag], pipe=None)
                self.assertIn(expected, lines)
                self.assertFalse(any(line.startswith((BEGIN, END)) for line in lines))

    def test_failed_full_propagates_original_error_and_only_flushes_begin(self):
        error = RuntimeError('fixture render failure')
        with self.assertRaises(RuntimeError) as raised:
            self.launch(error=error)
        self.assertIs(raised.exception, error)
        self.assertEqual(len(self.out.flushes), 1)
        self.assertTrue(self.out.flushes[0].startswith(BEGIN))
        self.assertNotIn(END, self.out.getvalue())

    def test_full_report_failure_after_render_omits_end(self):
        def failed_info():
            raise RuntimeError('fixture metadata failure')

        with self.assertRaisesRegex(RuntimeError, 'fixture metadata failure'):
            self.launch(system_info=failed_info)
        self.assertIn('render full CPU None', self.out.getvalue())
        self.assertIn(BEGIN, self.out.getvalue())
        self.assertNotIn(END, self.out.getvalue())

    def test_full_requires_the_capture_pipe(self):
        for pipe in (None, ''):
            with self.subTest(pipe=pipe), self.assertRaisesRegex(ValueError, 'PERFORMANCE_TUNER_RENDER_PIPE'):
                self.launch(pipe=pipe)
        self.assertNotIn('render full', self.out.getvalue())
        self.assertNotIn(BEGIN, self.out.getvalue())

    def test_invalid_arguments_keep_rt1_error_without_a_marker(self):
        with contextlib.redirect_stderr(io.StringIO()), self.assertRaises(SystemExit) as raised:
            self.launch(['--device-type', 'not-a-device'])
        self.assertEqual(raised.exception.code, 2)
        self.assertNotIn(BEGIN, self.out.getvalue())


if __name__ == '__main__':
    unittest.main()
