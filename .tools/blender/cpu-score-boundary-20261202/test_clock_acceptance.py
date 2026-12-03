"""Offline acceptance against copies of the observed single frame. No Blender process is launched."""
import io
import json
import tempfile
import unittest
from contextlib import redirect_stdout
from pathlib import Path
from unittest.mock import MagicMock, patch

import check_clock as clock

REPORTS = list(clock.HERE.glob("clock-run-*/clock-replay.json"))


class ClockAcceptance(unittest.TestCase):
    def setUp(self):
        if not REPORTS:
            self.skipTest("Local single-frame replay is unavailable")
        (report,) = REPORTS
        self.observed = report.parent
        self.archived = json.loads(report.read_bytes())
        evidence = self.archived["evidence"]
        render = evidence["render"]
        self.facts = dict(blenderPid=render["pid"], qpf=render["qpf"],
                          renderStartTicks=render["before"], renderEndTicks=render["after"],
                          scoreStartTicks=evidence["scoreStartTicks"], scoreEndTicks=evidence["scoreEndTicks"])
        fixture = tempfile.TemporaryDirectory(prefix="clock-fixture-", dir=clock.HERE.parents[2] / ".build")
        self.addCleanup(fixture.cleanup)
        self.run_dir = Path(fixture.name)
        self.raw = (self.observed / "blender.log").read_bytes()
        self.child = json.loads((self.observed / "result.json").read_bytes())
        self.collector = json.loads((self.observed / "collector-clock.json").read_bytes())
        self.collector.update(runDirectory=str(self.run_dir), logPath=str(self.run_dir / "blender.log"),
                              resultPath=str(self.run_dir / "result.json"))

    def save_reports(self):
        for name, report in (("result.json", self.child), ("collector-clock.json", self.collector)):
            (self.run_dir / name).write_text(json.dumps(report), encoding="utf-8")

    def test_original_and_successful_reports(self):
        archived = self.archived
        self.assertEqual(clock.replay(self.observed), archived)
        self.assertFalse(archived["originalLiveCheckerPassed"])
        self.assertEqual(archived["evidence"]["scoreElapsedTicks"], 55_765)
        self.child.update(passed=True, evidence=archived["evidence"])
        del self.child["error"]
        self.collector.update(passed=True, checkerExitCode=0, errors=[], evidence=self.facts.copy())
        (self.run_dir / "blender.log").write_bytes(self.raw)
        self.save_reports()
        self.assertTrue(clock.replay(self.run_dir)["passed"])
        # Keep the original success report and change only where its evidence appears in the log.
        del self.child["evidence"]["begin"]["line"]
        self.save_reports()
        (self.run_dir / "blender.log").write_bytes("普通提示\n".encode("gbk") + self.raw)
        self.assertEqual(clock.replay(self.run_dir)["evidence"]["scoreElapsedTicks"], 55_765)
        self.collector["evidence"]["scoreEndTicks"] = None
        self.save_reports()
        with self.assertRaisesRegex(ValueError, r"collector-clock\.json.*scoreEndTicks"):
            clock.replay(self.run_dir)

    def test_conflicts_name_report_and_field(self):
        (self.run_dir / "blender.log").write_bytes(self.raw)
        for source, report, field, nested in (
            ("result.json", self.child, "scoreStartTicks", None),
            ("result.json", self.child, "after", "render"),
            ("collector-clock.json", self.collector, "scoreEndTicks", None),
            ("collector-clock.json", self.collector, "renderStartTicks", None),
        ):
            with self.subTest(source=source, field=field):
                original = report.get("evidence")
                changed = dict(original or {})
                if nested:
                    changed[nested] = {field: 1}
                else:
                    changed[field] = 1
                with patch.dict(report, evidence=changed):
                    self.save_reports()
                    with self.assertRaisesRegex(ValueError, source + ".*" + field):
                        clock.replay(self.run_dir)

    def test_extra_collector_failure_stays_visible(self):
        self.collector["errors"].append("Render or score interval is outside its enclosing clock reads.")
        (self.run_dir / "blender.log").write_bytes(self.raw)
        self.save_reports()
        with self.assertRaisesRegex(ValueError, r"collector-clock\.json.*outside"):
            clock.replay(self.run_dir)

    def test_collector_brackets_have_integer_ticks(self):
        (self.run_dir / "blender.log").write_bytes(self.raw)
        for field, value in (("timestamp", self.collector["before"]["timestamp"] - 0.5), ("qpcBefore", -1)):
            with self.subTest(field=field), patch.dict(self.collector["before"], {field: value}):
                self.save_reports()
                with self.assertRaisesRegex(ValueError, r"collector-clock\.json.*before.*" + field):
                    clock.replay(self.run_dir)

    def test_other_live_errors_are_not_reclassified_as_clock_rounding(self):
        (self.run_dir / "blender.log").write_bytes(self.raw)
        for reason in ("Blender reported a different executable", "begin has no unique tick under the verified 10 MHz mapping"):
            with self.subTest(reason=reason):
                self.child["error"] = reason
                self.collector["errors"] = [f"Checker failed (exit 1). {reason}"]
                self.save_reports()
                with self.assertRaisesRegex(ValueError, r"result\.json.*" + reason):
                    clock.replay(self.run_dir)

    def test_cycles_actual_settings(self):
        for old, new, message in (
            (b"(1 threads) [CPU]", b"(8 threads) [CPU]", "Cycles.*thread"),
            (b"(CPU) (1 threads) [CPU]", b"(CUDA) [GPU]", "Cycles.*CPU"),
            (b"Resolution: 64x64", b"Resolution: 128x128", "Cycles.*[Rr]esolution"),
            (b"Resolution: 64x64", b"", "Cycles.*[Rr]esolution"),
            (b"Path tracing on:", b"Path info:", "Cycles.*CPU"),
            (b"Hardware Ray-Tracing: Off", b"Hardware Ray-Tracing: Off\n | Extra GPU (CUDA) [GPU]", "Cycles.*CPU"),
            (b"Rendered 4 samples in 0.005576", b"Rendered 3 samples in 0.005576", "sample|summary"),
            (b'"frame": 1', b'"frame": 2', "frame"),
        ):
            with self.subTest(change=(old, new)):
                self.assertEqual(self.raw.count(old), 1)
                with self.assertRaisesRegex(ValueError, message):
                    clock.evaluate(self.raw.replace(old, new).decode("utf-8"), self.child["pid"])
        self.assertIn(b"Fra: 1 |", self.raw)
        with self.assertRaisesRegex(ValueError, "frame"):
            clock.evaluate(self.raw.replace(b"Fra: 1 |", b"Fra: 2 |"), self.child["pid"])

    def test_missing_log(self):
        self.save_reports()
        with self.assertRaisesRegex(OSError, r"blender\.log"):
            clock.replay(self.run_dir)
        (self.run_dir / "blender.log").write_bytes(b"")
        with self.assertRaisesRegex(ValueError, r"blender\.log.*empty"):
            clock.replay(self.run_dir)

    def test_live_and_replay_read_the_same_mixed_encoding_log(self):
        note = "一般中文提示\n"
        report_heading = b"Full path tracing report:"
        self.assertEqual(self.raw.count(report_heading), 1)
        log_bytes = self.raw.replace(report_heading, report_heading + b"\n" + note.encode("gbk")) + note.encode("utf-8")

        def emit_recording(command, *, stdout, **kwargs):
            stdout.write(log_bytes)
            process = MagicMock(pid=self.child["pid"])
            process.wait.return_value = 0
            process.__enter__.return_value = process
            return process

        with (patch.object(clock.tempfile, "mkdtemp", return_value=str(self.run_dir)),
              patch.object(clock.subprocess, "Popen", side_effect=emit_recording), redirect_stdout(io.StringIO())):
            self.assertEqual(clock.run_live(Path(self.child["command"][0])), 0)
        self.child = json.loads((self.run_dir / "result.json").read_bytes())
        self.collector.update(passed=True, checkerExitCode=0, errors=[])
        self.collector["evidence"].update(self.facts)
        self.save_reports()
        checked = clock.replay(self.run_dir)
        self.assertEqual(checked["evidence"], self.child["evidence"])
        self.assertEqual(checked["evidence"]["scoreElapsedTicks"], 55_765)


if __name__ == "__main__":
    unittest.main()
