"""Run one Blender 5.2 CPU clock diagnostic, or test the evidence rules entirely in memory."""
import sys
sys.dont_write_bytecode = True

import argparse
from bisect import bisect_left
import hashlib
import json
import os
from pathlib import Path
import re
import subprocess
import tempfile

from clock_scene import PY_MARK, SAMPLES, SIZE
from verify import MARK, REV, SUMMARY, check, decode, unique_qpc_tick

HERE = Path(__file__).resolve().parent
CLOCK = "PT_SCORE_CLOCK_V1"
ANCHOR = re.compile(r"phase=(begin|end) pid=([0-9]+) qpf=([0-9]+) before=([0-9]+) "
                    r"now_s=(\S+) after=([0-9]+)")


def mapped_tick(seconds, qpf, label):
    check(qpf == 10_000_000, f"{label} uses an unverified QPC frequency")
    # The linked MSVC time_dt() multiplies integer nanoseconds by binary64 1e-9 (/fp:fast).
    def emitted(tick):
        return float(tick * 100) * 1e-9

    ticks = range((2**63 - 1) // 100 + 1)
    tick = bisect_left(ticks, seconds, key=emitted)
    check(tick < len(ticks) and emitted(tick) == seconds and
          (tick == ticks[-1] or emitted(tick + 1) != seconds),
          f"{label} has no unique tick under this build's 10 MHz mapping")
    return tick


def evaluate(output, child_pid):
    check(output, "blender.log is empty")
    if isinstance(output, bytes):
        # Preserve the raw log on disk; unrelated console messages can use the Windows code page.
        output = output.decode("utf-8", errors="replace")
    # Raw report lines and Blender's prefixed lines share the existing decoder's '|' delimiter.
    lines = ["| " + line for line in output.splitlines()]
    reports = [line.partition(PY_MARK + " ")[2] for line in lines if PY_MARK in line]
    check(len(reports) == 1, "expected exactly one Python render record")
    render = json.loads(reports[0])
    check(isinstance(render, dict) and all(type(render.get(k)) is int
          for k in ("pid", "qpf", "before", "after")), "invalid Python pid or QPC/QPF evidence")
    check(render["pid"] == child_pid and child_pid > 0, "Python pid differs from launched Blender")
    check(render.get("version") == [5, 2, 0] and render.get("buildHash") == REV[:12],
          "Blender version or source commit differs from the pinned diagnostic build")
    check(render.get("status") == ["FINISHED"] and
          (render.get("device"), render.get("threads"), render.get("samples"), render.get("size")) ==
          ("CPU", 1, SAMPLES, [SIZE, SIZE]), "wrong render status, version or scene settings")
    check(render.get("frame") == 1, "expected frame 1 in the factory scene")
    frames = set(re.findall(r"(?m)^[^|\r\n]*\brender[ \t]*\|[ \t]*Fra:[ \t]*(-?\d+)[ \t]*\|", output))
    check(frames == {"1"}, f"blender.log render progress must describe frame 1, got {sorted(frames)}")
    qpf = render["qpf"]
    check(0 <= render["before"] < render["after"] and qpf > 0, "invalid Python render interval")

    details = [line.rsplit("|", 1)[-1].strip() for line in lines]
    headings = [i for i, line in enumerate(details) if line == "Render Scheduler Summary"]
    summaries = [(i, m) for i, line in enumerate(lines) if (m := SUMMARY.search(line))]
    check(len(headings) == len(summaries) == 1, "expected one final scheduler report and sample summary")
    summary_index, summary = summaries[0]
    reports = [i for i, line in enumerate(details) if line == "Full path tracing report:"]
    check(len(reports) == 1 and reports[0] < headings[0] < summary_index,
          "expected one Cycles device report before the scheduler summary")
    # Only the first device has the label; additional devices have the same '(type) [id]' suffix.
    devices = [line for line in details[reports[0] + 1:headings[0]]
               if line.startswith("Path tracing on:") or re.search(r"\) \[[^\[\]]+\]$", line)]
    cpu_thread = r"Path tracing on: .+ \(CPU\)(?: \(display\))? \(1 threads\) \[CPU\]"
    check(len(devices) == 1 and re.fullmatch(cpu_thread, devices[0]),
          f"Cycles must report one CPU with 1 thread, got {devices}")
    resolutions = [line for line in details[headings[0] + 1:summary_index] if line.startswith("Resolution:")]
    check(resolutions == [f"Resolution: {SIZE}x{SIZE}"],
          f"Cycles resolution must be {SIZE}x{SIZE}, got {resolutions}")
    check(output.count(MARK) == 1, "expected exactly one score window in the invocation")
    endpoints = decode(lines, SAMPLES, float(summary[2]))
    check(endpoints is not None, "missing score window")
    start = mapped_tick(endpoints[0], qpf, "score start")
    end = mapped_tick(endpoints[1], qpf, "score end")

    check("PT_SCORE_CLOCK_ERROR" not in output, "native clock read failed in this invocation")
    native = [(i, line.partition(CLOCK + " ")[2].strip()) for i, line in enumerate(lines) if CLOCK in line]
    check(len(native) == 2 and output.count(CLOCK) == 2, "expected exactly two native clock anchors")
    window_index = summary_index + 1
    check(native[0][0] < headings[0] < summary_index and window_index < native[1][0],
          "expected begin, scheduler report, summary, score window, then end")
    anchors = {}
    for (i, payload), phase in zip(native, ("begin", "end")):
        match = ANCHOR.fullmatch(payload)
        check(match and match[1] == phase, f"missing or invalid {phase} anchor at line {i + 1}")
        pid, hz, before, after = map(int, (match[2], match[3], match[4], match[6]))
        check(pid == child_pid and hz == qpf, f"{phase} pid or QPF differs from Python")
        tick = mapped_tick(float(match[5]), hz, phase)
        check(render["before"] <= before <= tick <= after <= render["after"],
              f"{phase} independent QPC bracket or Python render boundary failed")
        anchors[phase] = dict(line=i + 1, pid=pid, qpf=hz, before=before, nowSeconds=match[5],
                              nowTicks=tick, after=after)
    check(anchors["begin"]["after"] <= start < end <= anchors["end"]["before"],
          "score endpoints fall outside the two native anchors")
    return dict(render=render, renderElapsedSeconds=(render["after"] - render["before"]) / qpf,
                begin=anchors["begin"], end=anchors["end"], summaryLine=summary_index + 1,
                windowLine=window_index + 1, samples=SAMPLES, summarySeconds=summary[2],
                scoreStartSeconds=endpoints[0], scoreEndSeconds=endpoints[1],
                scoreStartTicks=start, scoreEndTicks=end, scoreElapsedTicks=end - start)


def run_live(binary):
    binary = binary.resolve(strict=True)
    check(os.name == "nt" and HERE.drive.upper() == "D:" and binary.is_file(),
          "expected Windows, a D: diagnostic directory and an explicit Blender executable")
    run = Path(tempfile.mkdtemp(dir=HERE, prefix="clock-run-"))
    print(f"Diagnostic directory beside check_clock.py: {run.name}", flush=True)
    env = {k: v for k, v in os.environ.items() if not k.upper().startswith("PYTHON")}
    paths = {"TEMP": "tmp", "TMP": "tmp", "TMPDIR": "tmp", "USERPROFILE": "profile",
             "APPDATA": "roaming", "LOCALAPPDATA": "local", "XDG_CACHE_HOME": "cache",
             "BLENDER_USER_RESOURCES": "user", "BLENDER_USER_CONFIG": "user/config",
             "BLENDER_USER_SCRIPTS": "user/scripts", "BLENDER_USER_DATAFILES": "user/datafiles",
             "BLENDER_USER_EXTENSIONS": "user/extensions", "PYTHONPYCACHEPREFIX": "cache/python"}
    for variable, relative in paths.items():
        target = run / relative
        target.mkdir(parents=True, exist_ok=True)
        env[variable] = str(target)
    env.update(PYTHONDONTWRITEBYTECODE="1", PYTHONNOUSERSITE="1")
    command = [str(binary), "--background", "--factory-startup", "--offline-mode", "--disable-autoexec",
               "-noaudio", "--threads", "1", "--debug-cycles", "--log", "cycles,render", "--log-level",
               "debug", "--engine", "CYCLES", "--python-use-system-env", "--python-exit-code", "7", "--python",
               str(HERE / "clock_scene.py"), "--", "--cycles-device", "CPU"]
    report = dict(scope="Blender 5.2 factory CPU clock diagnostic", formalEligible=False,
                  passed=False, command=command)
    log = run / "blender.log"
    try:
        with binary.open("rb") as stream:
            report["binarySha256"] = hashlib.file_digest(stream, "sha256").hexdigest()
        with log.open("xb") as stream, subprocess.Popen(
                command, cwd=run, env=env, stdin=subprocess.DEVNULL,
                stdout=stream, stderr=subprocess.STDOUT) as process:
            report["pid"] = process.pid
            report["exitCode"] = process.wait()
        check(report["exitCode"] == 0, f"Blender exited with code {report['exitCode']}")
        evidence = evaluate(log.read_bytes(), report["pid"])
        check(Path(evidence["render"]["binary"]) == binary, "Blender reported a different executable")
        report.update(evidence=evidence, passed=True)
    except (OSError, ValueError, TypeError, KeyError, OverflowError) as error:
        report["error"] = str(error)
    with (run / "result.json").open("x", encoding="utf-8") as stream:
        json.dump(report, stream, indent=2, ensure_ascii=False)
        stream.write("\n")
    print("Diagnostic passed" if report["passed"] else "Diagnostic failed: " + report["error"])
    return 0 if report["passed"] else 1


def check_saved_fields(saved, observed, path, required):
    # A failed live check can leave missing values. Every value it did record must agree.
    if saved is None and not required:
        return
    check(isinstance(saved, dict), f"{path} is missing or invalid")
    for key, expected in observed.items():
        # Console messages can shift source line numbers without changing the recorded measurement.
        if key in ("line", "summaryLine", "windowLine"):
            continue
        value = saved.get(key)
        if value is None and not required:
            continue
        field = f"{path}.{key}"
        if isinstance(expected, dict):
            check_saved_fields(value, expected, field, required)
        else:
            check(type(value) is type(expected) and value == expected,
                  f"{field} recorded {value!r}, raw log gives {expected!r}")


def replay(run):
    run = run.resolve(strict=True)
    paths = [run / name for name in ("blender.log", "result.json", "collector-clock.json")]
    raw, child_data, collector_data = (path.read_bytes() for path in paths)
    child, collector = json.loads(child_data), json.loads(collector_data)
    binary = Path(child["command"][0]).resolve(strict=True)
    with binary.open("rb") as stream:
        digest = hashlib.file_digest(stream, "sha256").hexdigest()
    check(child["exitCode"] == 0 and digest == child["binarySha256"] and
          Path(collector["binary"]).resolve() == binary and
          Path(collector["resultPath"]).resolve() == paths[1] and Path(collector["logPath"]).resolve() == paths[0],
          "saved artifacts or current binary do not match the launched process")
    evidence = evaluate(raw, child["pid"])
    render = evidence["render"]
    check(Path(render["binary"]).resolve() == binary and collector["evidence"]["blenderPid"] == render["pid"],
          "collector and renderer describe different processes")
    check_saved_fields(child.get("evidence"), evidence, "result.json.evidence", child["passed"])
    collector_facts = dict(blenderPid=render["pid"], qpf=render["qpf"],
                           renderStartTicks=render["before"], renderEndTicks=render["after"],
                           scoreStartTicks=evidence["scoreStartTicks"], scoreEndTicks=evidence["scoreEndTicks"])
    check_saved_fields(collector["evidence"], collector_facts, "collector-clock.json.evidence", collector["passed"])
    checker_exit = collector["checkerExitCode"]
    forwarded_errors = [] if child["passed"] else [f"Checker failed (exit {checker_exit}). {child.get('error')}"]
    check(type(child["passed"]) is bool and collector["passed"] is child["passed"] and
          type(checker_exit) is int and (checker_exit == 0) == child["passed"] and
          collector["errors"] == forwarded_errors,
          f"collector-clock.json reports a separate failure or inconsistent status: {collector['errors']}")
    if not child["passed"]:
        # Reproduce the first failed conversion in the original checker's evaluation order.
        readings = (("score start", evidence["scoreStartSeconds"]), ("score end", evidence["scoreEndSeconds"]),
                    ("begin", float(evidence["begin"]["nowSeconds"])), ("end", float(evidence["end"]["nowSeconds"])))
        failed = next((label for label, value in readings if unique_qpc_tick(value, render["qpf"]) is None), None)
        check(failed is not None and child.get("error") == f"{failed} has no unique tick under the verified 10 MHz mapping",
              f"result.json live failure is not explained by the old clock conversion: {child.get('error')}")
    before, after = collector["before"], collector["after"]
    check(collector["clock"] == "TimeProvider.System", "unexpected clock in collector-clock.json")
    for phase, sample in (("before", before), ("after", after)):
        path = f"collector-clock.json.{phase}"
        check(isinstance(sample, dict), f"{path} is missing or invalid")
        for field in ("qpcBefore", "timestamp", "qpcAfter", "timestampFrequency", "qpf"):
            value = sample.get(field)
            check(type(value) is int and value >= 0, f"{path}.{field} must be a nonnegative integer")
        check(sample["timestampFrequency"] == sample["qpf"] == render["qpf"], f"{path} frequency differs from Blender's QPF")
        check(sample["qpcBefore"] <= sample["timestamp"] <= sample["qpcAfter"], f"{path}.timestamp falls outside its QPC bracket")
    check(before["qpcAfter"] <= render["before"] < render["after"] <= after["qpcBefore"],
          "render falls outside this collector interval")
    return dict(passed=True, mode="offline replay of one observed render", formalEligible=False,
                originalLiveCheckerPassed=child["passed"], originalLiveError=child.get("error"),
                binarySha256=digest, collectorPid=collector["collectorPid"],
                collectorBefore=before, collectorAfter=after, evidence=evidence,
                inputSha256={p.name: hashlib.sha256(data).hexdigest()
                             for p, data in zip(paths, (raw, child_data, collector_data))})


def self_test():
    check(mapped_tick(85756.286948100009, 10_000_000, "synthetic end anchor") == 857562869481,
          "the synthetic end anchor must recover the native tick")
    for unsuitable in (85756.286948099994, float(2**32), float('nan')):
        try:
            mapped_tick(unsuitable, 10_000_000, "unrepresentable or ambiguous")
        except ValueError:
            continue
        raise AssertionError("accepted a value that has no unique tick in the compiled mapping")
    render = dict(pid=73, qpf=10000000, before=9999990, after=10100010, status=["FINISHED"], frame=1,
                  version=[5, 2, 0], buildHash=REV[:12], device="CPU", threads=1, samples=4, size=[64, 64])
    rows = [
        "00:00.123  render | Fra: 1 | Sample 0/4\n"
        "00:00.123  cycles | PT_SCORE_CLOCK_V1 phase=begin pid=73 qpf=10000000 before=9999999 now_s=1 after=10000000",
        "    | Full path tracing report:\n    | Path tracing on: Test CPU (CPU) (1 threads) [CPU]\n"
        "    | Render Scheduler Summary\n    | Resolution: 64x64",
        "    | Rendered 4 samples in 0.010000 seconds",
        "    | PT_SCORE_WINDOW_V1 samples=4 start_s=1 end_s=1.01",
        "    | Average time per sample: 0.002500 seconds",
        "    | PT_SCORE_CLOCK_V1 phase=end pid=73 qpf=10000000 before=10100000 now_s=1.0100001 after=10100002",
        PY_MARK + " " + json.dumps(render),
    ]
    source = "\n".join(rows)
    sample = evaluate(source, 73)
    check((sample["scoreStartTicks"], sample["scoreEndTicks"], sample["begin"]["nowTicks"],
           sample["end"]["nowTicks"]) == (10000000, 10100000, 10000000, 10100001),
          "synthetic ticks disagree")
    bad = [source.replace(row, "") for row in (rows[0], rows[1], rows[2], rows[3], rows[5], rows[6])]
    bad += [source + "\n" + row for row in (rows[0], rows[1], rows[2], rows[3], rows[5], rows[6])]
    bad += [source.replace(REV[:12], "000000000000"), source.replace("[5, 2, 0]", "[5, 2, 1]")]
    bad.append(source + "\n    | PT_SCORE_CLOCK_ERROR phase=end")
    bad.append(source.replace("qpf=10000000", "qpf=24000000").replace('"qpf": 10000000', '"qpf": 24000000'))
    for old, new in (("phase=end", "phase=begin"), ("pid=73", "pid=74"), ("qpf=10000000", "qpf=1"),
                     ("phase=end pid=73", "phase=end pid=74"), ("now_s=1 ", "now_s=1.00000005 "),
                     ("now_s=1 ", "now_s=0.9999998 "), ("now_s=1.0100001", "now_s=1.0100003"),
                     ("before=9999999", "before=9999989"), ("after=10100002", "after=10100011"),
                     ("after=10000000", "after=10000001"), ("before=10100000", "before=10099999"),
                     ("start_s=1 ", "start_s=1.00000005 "), ("0.010000 seconds", "0.020000 seconds"),
                     ("samples=4", "samples=3"), ('"pid": 73', '"pid": 74'), ("FINISHED", "CANCELLED")):
        bad.append(source.replace(old, new))
    bad += ["\n".join(rows[i] for i in order) for order in
            ((1, 0, 2, 3, 4, 5, 6), (0, 1, 2, 4, 3, 5, 6), (0, 1, 5, 2, 3, 4, 6))]
    for index, fixture in enumerate(bad, 1):
        try:
            evaluate(fixture, 73)
        except ValueError:
            continue
        raise AssertionError(f"invalid synthetic fixture {index} accepted")
    print(f"Simulation only: 1 matching fixture, {len(bad)} invalid fixtures rejected, 0 Blender runs.")


if __name__ == "__main__":
    parser = argparse.ArgumentParser(description=__doc__)
    modes = parser.add_mutually_exclusive_group(required=True)
    modes.add_argument("--blender", type=Path, metavar="EXE", help="run the supplied diagnostic blender.exe once")
    modes.add_argument("--self-test", action="store_true", help="check synthetic data without starting Blender")
    modes.add_argument("--replay", type=Path, metavar="RUN", help="validate one saved render and its collector clocks")
    args = parser.parse_args()
    if args.self_test:
        self_test()
    elif args.replay:
        print(json.dumps(replay(args.replay), indent=2))
    else:
        try:
            sys.exit(run_live(args.blender))
        except (OSError, ValueError) as error:
            parser.exit(1, f"{error}\n")
