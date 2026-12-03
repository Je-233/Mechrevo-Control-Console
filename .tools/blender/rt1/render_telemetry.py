import ctypes
from ctypes import wintypes
import json
import os


MAX_MESSAGE_BYTES = 4096


def _windows_api():
    api = ctypes.WinDLL('kernel32', use_last_error=True)
    for function in (api.QueryPerformanceCounter, api.QueryPerformanceFrequency):
        function.argtypes = [ctypes.POINTER(ctypes.c_longlong)]
        function.restype = wintypes.BOOL
    api.WaitNamedPipeW.argtypes = [wintypes.LPCWSTR, wintypes.DWORD]
    api.WaitNamedPipeW.restype = wintypes.BOOL
    return api


def _query(function):
    value = ctypes.c_longlong()
    if not function(ctypes.byref(value)):
        raise ctypes.WinError(ctypes.get_last_error())
    return value.value


def _exchange(pipe, message):
    payload = (json.dumps(message, ensure_ascii=False, separators=(',', ':')) + '\n').encode('utf-8')
    if len(payload) > MAX_MESSAGE_BYTES:
        raise ValueError('Render telemetry message exceeds 4096 bytes including LF')
    if pipe.write(payload) != len(payload):
        raise OSError('Incomplete render telemetry pipe write')
    response = pipe.readline(MAX_MESSAGE_BYTES + 1)
    if len(response) > MAX_MESSAGE_BYTES or not response.endswith(b'\n'):
        raise ValueError('Render telemetry ACK is missing LF or exceeds 4096 bytes')
    acknowledgement = json.loads(response.decode('utf-8'))
    if not isinstance(acknowledgement, dict) or acknowledgement.get('ok') is not True:
        raise ValueError('Render telemetry ACK must contain boolean ok=true')


def render(render_call, scene_path):
    pipe_name = os.environ.get('PERFORMANCE_TUNER_RENDER_PIPE')
    if not pipe_name:
        return render_call()
    if any(character in pipe_name for character in ('\\', '/', '\0')):
        raise ValueError('Render telemetry pipe must be a local pipe name')

    api = _windows_api()
    identity = {
        'pid': os.getpid(),
        'scenePath': os.path.abspath(scene_path),
        'frequency': _query(api.QueryPerformanceFrequency),
    }
    pipe_path = '\\\\.\\pipe\\' + pipe_name
    if not api.WaitNamedPipeW(pipe_path, 10000):
        raise ctypes.WinError(ctypes.get_last_error())

    render_error = None
    try:
        with open(pipe_path, 'r+b', buffering=0) as pipe:
            _exchange(pipe, {'kind': 'begin', **identity})
            started = _query(api.QueryPerformanceCounter)
            try:
                try:
                    result = render_call()
                except BaseException as error:
                    render_error = error
                    raise
            finally:
                ended = _query(api.QueryPerformanceCounter)
                _exchange(pipe, {
                    'kind': 'end', **identity,
                    'startedTimestamp': started,
                    'endedTimestamp': ended,
                    'succeeded': render_error is None,
                })
    except BaseException as error:
        # Keep the rendering failure primary even if reporting or closing also fails.
        if render_error is not None and error is not render_error:
            raise render_error from error
        raise
    return result
