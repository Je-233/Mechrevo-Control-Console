"""Blender-side probe. check_clock.py supplies the factory scene and private runtime paths."""
import ctypes
from ctypes import wintypes
import json
import os
from pathlib import Path
import sys

SAMPLES = 4
SIZE = 64
PY_MARK = "PT_PY_RENDER_V1"


def read_counter(function):
    value = ctypes.c_longlong()
    if not function(ctypes.byref(value)):
        raise ctypes.WinError(ctypes.get_last_error())
    return value.value


def main():
    sys.dont_write_bytecode = True
    import bpy

    scene = bpy.context.scene
    render = scene.render
    directory = Path(__file__).resolve().parent
    if (directory.drive.upper() != "D:" or not bpy.app.tempdir or
            not Path(bpy.app.tempdir).resolve().is_relative_to(directory)):
        raise RuntimeError("Blender tempdir must be inside the D: diagnostic directory")
    if not bpy.app.background or bpy.app.version[:2] != (5, 2):
        raise RuntimeError("Expected Blender 5.2 in background mode")
    if (bpy.data.filepath or len(bpy.data.scenes) != 1 or not scene.camera or
            sorted(obj.type for obj in scene.objects) != ["CAMERA", "LIGHT", "MESH"] or
            len(scene.view_layers) != 1 or not scene.view_layers[0].use):
        raise RuntimeError("Expected the single factory scene, camera, light, cube and view layer")

    render.engine = "CYCLES"
    cycles = scene.cycles
    render.threads_mode = "FIXED"
    render.threads = 1
    render.resolution_x = render.resolution_y = SIZE
    render.resolution_percentage = 100
    render.use_multiview = False
    render.filepath = str(Path(bpy.app.tempdir) / "clock-render")
    cycles.device = "CPU"
    cycles.samples = SAMPLES
    cycles.time_limit = 0
    cycles.use_sample_subset = False
    cycles.use_auto_tile = False
    cycles.use_adaptive_sampling = False
    cycles.use_denoising = False

    kernel = ctypes.WinDLL("kernel32", use_last_error=True)
    for function in (kernel.QueryPerformanceCounter, kernel.QueryPerformanceFrequency):
        function.argtypes = [ctypes.POINTER(ctypes.c_longlong)]
        function.restype = wintypes.BOOL
    qpc = kernel.QueryPerformanceCounter
    evidence = dict(pid=os.getpid(), qpf=read_counter(kernel.QueryPerformanceFrequency),
                    version=list(bpy.app.version), buildHash=bpy.app.build_hash.decode("ascii"),
                    binary=bpy.app.binary_path, scene=scene.name, viewLayer=scene.view_layers[0].name,
                    frame=scene.frame_current, device=cycles.device, threads=render.threads,
                    samples=cycles.samples, size=[render.resolution_x, render.resolution_y])
    status = set()
    before = read_counter(qpc)
    try:
        status = bpy.ops.render.render()
    finally:
        after = read_counter(qpc)
        evidence.update(before=before, after=after, status=sorted(status))
        print(PY_MARK + " " + json.dumps(evidence), flush=True)
    if status != {"FINISHED"}:
        raise RuntimeError("Render operator did not finish")


if __name__ == "__main__":
    main()
