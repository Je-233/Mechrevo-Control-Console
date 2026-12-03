import argparse
import ctypes
import json
import os
from pathlib import Path
import shutil
import subprocess
import time
from datetime import datetime, timezone
from uuid import UUID

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
WATCHER = HERE.parents[1] / 'spc-minimized-restore/watch-no-load.mjs'


def parse_binding(frame, window_id):
    parts = window_id.split(':', 4)
    if len(parts) != 5:
        raise ValueError('Incomplete official window identity')
    pid, started, saved_frame, child = int(parts[0]), int(parts[1], 16), int(parts[2], 16), int(parts[3], 16)
    if min(pid, started, saved_frame, child) <= 0 or saved_frame != frame or child == frame:
        raise ValueError('Original frame/content identity mismatch')
    return frame, child, pid, started


class Once:
    def __init__(self, directory, window_id, binding, snapshot, minimize, now):
        self.directory, self.window_id, self.binding = Path(directory), window_id, binding
        self.snapshot, self.minimize, self.now = snapshot, minimize, now
        self.consumed = False

    def ready(self):
        self.original = self.snapshot(*self.binding)
        self.existing = set(self.directory.glob('game-pl1-*.jsonl'))
        self.ready_at = self.now()

    def apply(self, signal):
        if self.consumed:
            raise ValueError('This operator has already consumed its one signal')
        self.consumed = True
        if not isinstance(signal, dict) or signal.get('status') != 'applied' or signal.get('windowId') != self.window_id:
            raise ValueError('Signal does not match the bound window')
        run = UUID(signal['runId'])
        journal = self.directory / ('game-pl1-' + run.hex + '.jsonl')
        if journal in self.existing or journal.with_suffix('.json').exists():
            raise ValueError('Run was already present or has ended')
        if self.snapshot(*self.binding) != self.original:
            raise ValueError('Original window process identity changed')
        rows = [json.loads(line) for line in journal.read_text(encoding='utf-8').split('\n')[:-1] if line.strip()]
        if not rows or rows[0].get('runId') != str(run) or rows[0].get('withBlender') is not False or rows[0].get('captureId') is not None:
            raise ValueError('Not the expected no-load run')
        if any(row.get('Phase') in ('before-restore', 'restored') or 'Recovery' in row for row in rows):
            raise ValueError('Recovery has already started')
        before = next((row for row in rows if row.get('Phase') == 'before'), {})
        applied = next((row for row in reversed(rows) if row.get('Phase') == 'applied'), {})
        for observation, watts in ((before, 80), (applied, 75)):
            values = {'Pl1': watts, 'Pl2': 80, 'Pl4': 165}
            window = observation.get('Window') or {}
            if observation.get('ReadError') is not None or window.get('Id') != self.window_id or window.get('Values') != values or observation.get('Firmware') != values:
                raise ValueError('Journal does not confirm both readings for the bound window')
        if applied.get('FirmwareReadTiming', {}).get('EndUtc') != signal.get('confirmedAtUtc'):
            raise ValueError('Signal and journal confirmation times differ')
        confirmed = datetime.fromisoformat(signal['confirmedAtUtc'])
        now = self.now()
        if confirmed < self.ready_at or not 0 <= (now - confirmed).total_seconds() <= 5:
            raise ValueError('Confirmation is before readiness, in the future, or over five seconds old')
        started = time.perf_counter()
        accepted = self.minimize(self.binding[0], 6)
        return {'status': 'MINIMIZE_REQUESTED' if accepted else 'MINIMIZE_REJECTED',
                'runId': str(run), 'frame': self.binding[0], 'utc': now.isoformat(),
                'confirmationAgeMs': (now - confirmed).total_seconds() * 1000,
                'callElapsedMs': (time.perf_counter() - started) * 1000}


def watch_once(gate, emit):
    gate.ready()
    process = subprocess.Popen([shutil.which('node') or 'node', str(WATCHER), str(gate.directory)],
                               stdout=subprocess.PIPE, stderr=subprocess.PIPE, text=True, encoding='utf-8',
                               creationflags=subprocess.CREATE_NO_WINDOW if os.name == 'nt' else 0)
    try:
        for line in process.stdout:
            if line.strip() == 'READY':
                emit({'status': 'READY', 'utc': gate.ready_at.isoformat(), 'frame': gate.binding[0]})
            elif line.strip():
                emit(gate.apply(json.loads(line)))
                return
        raise ValueError(process.stderr.read().strip() or 'Watcher ended without a signal')
    finally:
        if process.poll() is None:
            process.terminate()
        process.communicate(timeout=5)


def native_window_functions():
    from ctypes import wintypes as W
    user, kernel = ctypes.WinDLL('user32', use_last_error=True), ctypes.WinDLL('kernel32', use_last_error=True)
    user.GetWindowThreadProcessId.argtypes = [W.HWND, ctypes.POINTER(W.DWORD)]
    user.GetAncestor.argtypes, user.GetAncestor.restype = [W.HWND, W.UINT], W.HWND
    user.GetClassNameW.argtypes = [W.HWND, W.LPWSTR, ctypes.c_int]
    user.IsWindowVisible.argtypes = user.IsIconic.argtypes = [W.HWND]
    user.ShowWindowAsync.argtypes, user.ShowWindowAsync.restype = [W.HWND, ctypes.c_int], W.BOOL
    kernel.OpenProcess.argtypes, kernel.OpenProcess.restype = [W.DWORD, W.BOOL, W.DWORD], W.HANDLE
    kernel.GetProcessTimes.argtypes = [W.HANDLE] + [ctypes.POINTER(W.FILETIME)] * 4
    kernel.CloseHandle.argtypes = [W.HANDLE]

    def snapshot(frame, child, pid, started):
        if user.GetAncestor(child, 2) != frame or user.GetAncestor(frame, 2) != frame or user.IsIconic(frame) or not user.IsWindowVisible(frame):
            raise ValueError('Original window is not expanded and attached')
        result = {}
        for key, hwnd, expected_class in (('frame', frame, 'ApplicationFrameWindow'), ('child', child, 'Windows.UI.Core.CoreWindow')):
            name, owner = ctypes.create_unicode_buffer(256), W.DWORD()
            if not user.GetClassNameW(hwnd, name, len(name)) or name.value != expected_class or not user.GetWindowThreadProcessId(hwnd, ctypes.byref(owner)):
                raise ValueError('Window class or owner is unavailable')
            handle = kernel.OpenProcess(0x1000, False, owner.value)
            if not handle:
                raise ctypes.WinError(ctypes.get_last_error())
            try:
                times = [W.FILETIME() for _ in range(4)]
                if not kernel.GetProcessTimes(handle, *[ctypes.byref(t) for t in times]):
                    raise ctypes.WinError(ctypes.get_last_error())
                result[key] = {'pid': owner.value, 'started': (times[0].dwHighDateTime << 32) | times[0].dwLowDateTime}
            finally:
                kernel.CloseHandle(handle)
        if result['child'] != {'pid': pid, 'started': started}:
            raise ValueError('Official content process no longer matches the binding')
        return result

    return snapshot, user.ShowWindowAsync


def main():
    parser = argparse.ArgumentParser(description='One explicitly authorized native minimize after a fresh dual-confirmed no-load signal.')
    parser.add_argument('--live', action='store_true')
    parser.add_argument('--frame-hwnd', type=lambda value: int(value, 0), required=True)
    parser.add_argument('--child-id', required=True)
    parser.add_argument('--output-dir', type=Path, required=True)
    args = parser.parse_args()
    if not args.live:
        parser.error('--live requires separate explicit user authorization; omitted means no native API use')
    binding = parse_binding(args.frame_hwnd, args.child_id)
    output = args.output_dir.resolve()
    if not output.is_relative_to(ROOT) or output == ROOT:
        parser.error('Output must be a new directory inside the main project')
    output.mkdir(parents=True, exist_ok=False)
    with (output / 'events.jsonl').open('x', encoding='utf-8', buffering=1) as log:
        def emit(event):
            line = json.dumps(event, ensure_ascii=False)
            print(line, file=log)
            print(line, flush=True)
        try:
            snapshot, minimize = native_window_functions()
            gate = Once(ROOT / '.tools/blender/results', args.child_id, binding, snapshot, minimize,
                        lambda: datetime.now(timezone.utc))
            watch_once(gate, emit)
        except Exception as error:
            emit({'status': 'BLOCKED', 'utc': datetime.now(timezone.utc).isoformat(), 'error': str(error)})
            return 1
    return 0


if __name__ == '__main__':
    raise SystemExit(main())
