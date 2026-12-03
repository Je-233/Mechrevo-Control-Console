"""Replay the saved Cycles summaries, plus a simulated score marker, using only local files."""
import hashlib
import json
import math
import re
from pathlib import Path

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[2]
PREVIOUS = HERE.parent / "cpu-stage-telemetry-window-audit-2026-12-02/audit.json"
REV = "fbe6228777e7d9afefcd61a413844e790ae75db7"
BLOB = "a7eb263cfa0beae4bbd191269e74b2953d6dd421"
MARK = "PT_SCORE_WINDOW_V1"
SUMMARY = re.compile(r"\|\s*Rendered (\d+) samples in ([0-9]+\.[0-9]{6}) seconds\s*$")
BATCH = re.compile(r"Rendered (\d+) samples in ([0-9.]+) seconds \([^)]*\), occupancy:")
MARKER = re.compile(r"PT_SCORE_WINDOW_V1 samples=(\d+) start_s=(\S+) end_s=(\S+)")


def check(condition, message):
    if not condition:
        raise ValueError(message)


def unique_qpc_tick(seconds, frequency):
    # This inverse is conditional on the verified MSVC 10 MHz branch (100 ns per QPC tick).
    if frequency != 10_000_000 or not math.isfinite(seconds) or seconds < 0:
        return None
    tick = round(seconds * frequency)
    neighbors = [n for n in (tick - 1, tick, tick + 1)
                 if n >= 0 and float(n * 100) / 1_000_000_000 == seconds]
    return tick if neighbors == [tick] else None


def decode(lines, expected_samples, expected_seconds):
    # Input is one full invocation, already associated with its scene; the launcher also logs a warm-up.
    candidates = [(i, x) for i, x in enumerate(lines) if MARK in x]
    if not candidates:
        return None
    check(len(candidates) == 1, "ambiguous score markers")
    i, line = candidates[0]
    m = MARKER.fullmatch(line.split("|")[-1].strip())
    summary = SUMMARY.search(lines[i - 1]) if i else None
    check(m and summary, "marker and score summary are not paired")
    check([j for j, entry in enumerate(lines) if SUMMARY.search(entry)] == [i - 1],
          "more than one final score summary in the invocation")
    count, start, end = int(m[1]), float(m[2]), float(m[3])
    check(count == int(summary[1]) == expected_samples and float(summary[2]) == expected_seconds,
          "summary disagrees with the selected scene")
    check(math.isfinite(start) and math.isfinite(end) and 0 < start < end, "invalid clock endpoints")
    check(f"{end - start:.6f}" == summary[2], "endpoints do not reproduce Cycles' six-decimal duration")
    return start, end


def check_patch():
    source = (ROOT / ".build/csb-src/render_scheduler.cpp").read_bytes()
    blob = hashlib.sha1(f"blob {len(source)}\0".encode() + source).hexdigest()
    check(blob == BLOB, "obtain the pinned render_scheduler.cpp stated in README.md")
    lines = source.decode().splitlines()
    hunk = (HERE / "cycles-score-window.patch").read_text(encoding="utf-8").splitlines()
    header = re.fullmatch(r"@@ -(\d+),(\d+) \+(\d+),(\d+) @@", hunk[2])
    check(header and hunk[0] == "--- a/intern/cycles/integrator/render_scheduler.cpp" and
          hunk[1] == "+++ b/intern/cycles/integrator/render_scheduler.cpp", "unexpected upstream patch target")
    start, count, new_start, new_count = map(int, header.groups())
    check(all(row.startswith((" ", "+")) for row in hunk[3:]), "patch may only append diagnostic output")
    context = [row[1:] for row in hunk[3:] if row.startswith(" ")]
    replacement = [row[1:] for row in hunk[3:]]
    check(start == new_start and len(context) == count and len(replacement) == new_count and
          lines[start-1:start-1+count] == context, "patch context differs from the pinned source")
    lines[start-1:start-1+count] = replacement
    patched = "\n".join(lines) + "\n"
    check(patched.count(MARK) == 1 and 'state_.end_render_time - state_.start_render_time' in patched,
          "unexpected diagnostic output site")
    output = re.search(r'num_rendered_samples, render_wall_time\);\s*result \+= string_printf\(\s*'
                       r'("PT_SCORE_WINDOW_V1 [^"]+"),([^;()]+)\);', patched)
    check(output, "score marker must follow the original final score")
    return (hashlib.sha256(patched.encode()).hexdigest(), json.loads(output[1]),
            [argument.strip() for argument in output[2].split(",")])


def verify():
    patched_hash, marker_format, marker_args = check_patch()
    old = json.loads(PREVIOUS.read_bytes())
    manifest = (ROOT / old["manifest"]).read_bytes()
    check(hashlib.sha256(manifest).hexdigest().upper() == old["fileHashes"][old["manifest"]]["beforeSha256"],
          "raw capture manifest changed")
    suites = json.loads(manifest)["captureTrace"]["suites"]
    raw_windows = {(s["phase"], s["index"], w["scene"]): w for s in suites for w in s["renderWindows"]}
    rows = []
    positive = 0
    for r in old["rounds"]:
        streams = [ROOT / r[key] for key in ("stdoutPath", "stderrPath")]
        for path in streams:
            expected = old["fileHashes"][path.relative_to(ROOT).as_posix()]["beforeSha256"]
            check(hashlib.sha256(path.read_bytes()).hexdigest().upper() == expected, f"changed input {path}")
        outputs = {x["scene"]["label"]: x for x in json.loads(streams[0].read_bytes())}
        stderr = streams[1].read_text(encoding="utf-8-sig").splitlines()
        for w in (w for w in old["windows"] if (w["phase"], w["index"]) == (r["phase"], r["index"])):
            out = outputs[w["scene"]]
            check(out["blender_version"]["build_hash"] == REV[:12], "wrong Blender build")
            args = w["stderrEvidence"]["argumentsLine"] - 1
            end = next((k for k in range(args + 1, len(stderr)) if "benchmark.go:154: arguments:" in stderr[k]), len(stderr))
            block = stderr[args:end]
            check(out["scene"]["checksum"] in block[0] and "--warm-up" not in block[0], "wrong invocation")
            pos = [j for j, line in enumerate(block) if SUMMARY.search(line)]
            headings = [j for j, line in enumerate(block) if "Render Scheduler Summary" in line]
            check(len(pos) == len(headings) == 1 and headings[0] < pos[0], "ambiguous final scheduler summary")
            j = pos[0]
            last_sample_line = max(k for k, line in enumerate(block)
                                   if re.search(r"Rendered \d+ samples in -?\d+(?:\.\d+)? seconds", line))
            check(last_sample_line == j, "launcher would take a later sample line")
            stats = out["stats"]
            n, seconds = stats["number_of_samples"], stats["time_for_samples"]
            m = SUMMARY.search(block[j])
            check(int(m[1]) == n and float(m[2]) == seconds and
                  60 / (seconds / n) == stats["samples_per_minute"], "score mismatch")
            check(decode(block, n, seconds) is None, "archived output unexpectedly contains a marker")

            # An artificial clock near the capture's magnitude; these ticks are never stored as scene evidence.
            first_tick = 400_000_000_000 + positive * 8_000_003
            last_tick = first_tick + round(seconds * 1_000_000) * 10
            begin, finish = (float(t * 100) / 1_000_000_000 for t in (first_tick, last_tick))
            values = {"num_rendered_samples": n, "state_.start_render_time": begin, "state_.end_render_time": finish}
            marker = "BLENDER: | " + (marker_format % tuple(values[arg] for arg in marker_args)).rstrip("\n")
            simulated = block[:j + 1] + [marker] + block[j + 1:]
            check(decode(simulated, n, seconds) == (begin, finish), "simulated marker did not round-trip")
            hz = w["renderWindow"]["timestampFrequency"]
            check((unique_qpc_tick(begin, hz), unique_qpc_tick(finish, hz)) == (first_tick, last_tick),
                  "simulated original QPC ticks were not recovered uniquely")
            positive += 1

            rw = raw_windows[r["phase"], r["index"], w["scene"]]
            check(rw == w["renderWindow"] and all(
                rw[k]["counters"]["ok"] and [(lp["processor"]["group"], lp["processor"]["number"])
                 for lp in rw[k]["counters"]["processors"]] == [(0, i) for i in range(12)]
                for k in ("start", "end")), "raw processor identities or capture windows disagree")
            guaranteed_start = max(lp["frame"][reg]["afterTimestamp"] for lp in rw["start"]["counters"]["processors"]
                                   for reg in ("aperf", "mperf"))
            guaranteed_end = min(lp["frame"][reg]["beforeTimestamp"] for lp in rw["end"]["counters"]["processors"]
                                 for reg in ("aperf", "mperf"))
            check(guaranteed_start < rw["startedTimestamp"] < rw["endedTimestamp"] < guaranteed_end,
                  "counter intervals do not all contain the render call")
            batches = [BATCH.search(line) for line in block[:j]]
            batch_times = [(int(b[1]), float(b[2])) for b in batches if b]
            check(batch_times and sum(count for count, _ in batch_times) == n, "sample-batch count mismatch")
            rows.append(dict(phase=r["phase"], round=r["index"], scene=w["scene"], samples=n,
                             scoreSeconds=seconds, scoreStartQpc=None, scoreEndQpc=None,
                             batchCount=len(batch_times), printedBatchSumSeconds=sum(t for _, t in batch_times),
                             schedulerSummaryLogLine=args+j+1, guaranteedStartQpc=guaranteed_start,
                             renderStartQpc=rw["startedTimestamp"], renderEndQpc=rw["endedTimestamp"],
                             guaranteedEndQpc=guaranteed_end, qpcFrequency=rw["timestampFrequency"]))
    check(len(rows) == 21 and sum(r["phase"] == "scoring" for r in rows) == 9, "missing archived windows")
    # These must fail even though a legitimate-looking summary precedes the marker.
    bad = [simulated + [marker], [marker], [block[j], marker, block[j]],
           [block[j], marker.replace(f"samples={n}", f"samples={n+1}")],
           [block[j], marker.split("end_s=")[0] + "end_s=0"],
           [block[j], marker.split("end_s=")[0] + "end_s=nan"],
           [block[j], marker.split("end_s=")[0] + f"end_s={finish+1:.17g}"]]
    for fixture in bad:
        try:
            decode(fixture, n, seconds)
        except ValueError:
            continue
        raise ValueError("invalid simulated marker was accepted")
    for seconds, hz in ((1024.00000005, 10_000_000), (float(2**32), 10_000_000), (1024.0, 24_000_000)):
        check(unique_qpc_tick(seconds, hz) is None, "unrepresentable, ambiguous or unverified clock mapping accepted")
    return dict(blenderCommit=REV, schedulerSourceBlob=BLOB, patchedSourceSha256=patched_hash,
                compiledBlender=False, hardwareRuns=0, capturedEndpointPairs=0,
                fixturePairsPassed=positive, invalidFixturesRejected=len(bad), windows=rows)


if __name__ == "__main__":
    result = verify()
    content = json.dumps(result, indent=2, ensure_ascii=False) + "\n"
    path = HERE / "verification.json"
    if path.exists():
        check(path.read_bytes() == content.encode(), "existing verification.json differs")
    else:
        with path.open("xb") as stream:
            stream.write(content.encode())
    print(f"{len(result['windows'])} archived summaries, {result['fixturePairsPassed']} simulated endpoint pairs "
          f"mapped to their original ticks, {result['invalidFixturesRejected']} invalid markers and 3 unsuitable clock mappings rejected.")
