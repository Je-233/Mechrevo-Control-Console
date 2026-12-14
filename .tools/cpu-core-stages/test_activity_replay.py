"""Replay five accepted activity windows inside explicitly synthetic stages."""

import copy
import hashlib
import importlib.util
import json
from pathlib import Path
import unittest


ROOT = Path(__file__).resolve().parents[2]
ACCEPTANCE = ROOT / "outputs/cpu-core/acceptance-9be09b56"
CHECK = ROOT / "outputs/cpu-core/checks/9be09b5681d94716b445696b509904e8"
OFFLINE = ROOT / "outputs/cpu-core/offline-20261213"
DIAGNOSE = ROOT / ".tools/cpu-core-diagnostic/diagnose.py"
SESSION = "9be09b56-81d9-4716-b445-696b509904e8"

# These hashes pin the old acceptance, analyzer, and synthetic input used by this replay.
ACCEPTANCE_INDEX_SHA256 = "A3A685CAB4C65B1FCC4C62D421FA4DE44A89EB50D005B061B699E5FBD04EA8E0"
OFFLINE_INDEX_SHA256 = "2302421AB8601FDDDA7846D2599CACA59A0DF3FC2F1D1C6856326FEF066BB8D6"
SAMPLE_SHA256 = "CE38A37A736FF57D6CAA7AF199236D8A4B75A693F98311A273322D0EB0577A1F"
DIAGNOSE_SHA256 = "B100769A5FFD077148BCCE56E2E9FBD2B3630BF3F6CA6AB7F062EA981DD1FAFA"
SIMULATION_SHA256 = "B1C2AE6A54C4C0AE8968A2439C4D64C4B49FE883E8C7E74B7DD58C728635115B"


def checked_bytes(path, expected_sha256):
    raw = path.read_bytes()
    actual = hashlib.sha256(raw).hexdigest().upper()
    if actual != expected_sha256:
        raise AssertionError(f"Pinned SHA-256 mismatch: {path.relative_to(ROOT)}")
    return raw


def checked_index_entry(index, relative_path, path):
    entry = index["files"][relative_path]
    raw = path.read_bytes()
    if len(raw) != entry["bytes"] or hashlib.sha256(raw).hexdigest().upper() != entry["sha256"]:
        raise AssertionError(f"Artifact index mismatch: {relative_path}")
    return raw


def load_analyzer():
    spec = importlib.util.spec_from_file_location("cpu_core_pinned_diagnose", DIAGNOSE)
    if spec is None or spec.loader is None:
        raise AssertionError("Cannot load the pinned CPU core analyzer.")
    module = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(module)
    return module


def activity_reading(frame, group, number):
    matches = [
        reading for reading in frame["readings"]
        if reading["binding"]["group"] == group and reading["binding"]["number"] == number
    ]
    if len(matches) != 1:
        raise AssertionError(f"Expected one activity reading for processor {group}:{number}.")
    return matches[0]


class ActivityReplayTests(unittest.TestCase):
    @classmethod
    def setUpClass(cls):
        acceptance_index = json.loads(
            checked_bytes(ACCEPTANCE / "artifact-index.json", ACCEPTANCE_INDEX_SHA256)
        )

        sample_raw = checked_index_entry(
            acceptance_index,
            "outputs/cpu-core/checks/9be09b5681d94716b445696b509904e8/samples.json",
            CHECK / "samples.json",
        )
        if hashlib.sha256(sample_raw).hexdigest().upper() != SAMPLE_SHA256:
            raise AssertionError("Pinned five-second sample SHA-256 mismatch.")

        plan_raw = checked_index_entry(
            acceptance_index,
            "outputs/cpu-core/checks/9be09b5681d94716b445696b509904e8/plan.json",
            CHECK / "plan.json",
        )
        report_raw = checked_index_entry(
            acceptance_index,
            "outputs/cpu-core/checks/9be09b5681d94716b445696b509904e8/report.json",
            CHECK / "report.json",
        )
        attempt_raw = checked_index_entry(
            acceptance_index,
            "outputs/cpu-core/checks/9be09b5681d94716b445696b509904e8/attempt.once",
            CHECK / "attempt.once",
        )
        exit_raw = checked_index_entry(
            acceptance_index,
            "outputs/cpu-core/checks/9be09b5681d94716b445696b509904e8/exit.json",
            CHECK / "exit.json",
        )
        analysis_raw = checked_index_entry(
            acceptance_index,
            "outputs/cpu-core/acceptance-9be09b56/analysis.json",
            ACCEPTANCE / "analysis.json",
        )
        verification_raw = checked_index_entry(
            acceptance_index,
            "outputs/cpu-core/acceptance-9be09b56/verification.json",
            ACCEPTANCE / "verification.json",
        )

        cls.plan = json.loads(plan_raw)
        cls.samples = json.loads(sample_raw)
        cls.report = json.loads(report_raw)
        cls.attempt = json.loads(attempt_raw)
        cls.exit = json.loads(exit_raw)
        cls.analysis = json.loads(analysis_raw)
        cls.verification = json.loads(verification_raw)
        cls.data = cls.samples["data"]
        cls.frames = cls.data["frames"]

        if cls.plan["session"] != SESSION or cls.samples["session"] != SESSION:
            raise AssertionError("Plan and sample session identities differ.")
        if cls.attempt["session"] != SESSION:
            raise AssertionError("One-time attempt has a foreign session.")
        plan_sha256 = hashlib.sha256(plan_raw).hexdigest().upper()
        if cls.samples["digest"] != plan_sha256 or cls.attempt["digest"] != plan_sha256:
            raise AssertionError("Raw samples are not bound to the indexed plan.")
        if cls.analysis["planSha256"] != plan_sha256 or cls.analysis["samplesSha256"] != SAMPLE_SHA256:
            raise AssertionError("Acceptance analysis identity or sample digest differs.")
        if cls.verification["session"] != SESSION or cls.exit["exitCode"] != 0:
            raise AssertionError("Accepted check identity or exit status differs.")
        if cls.report["session"] != SESSION or cls.report["jointBusyIntervals"] != 4:
            raise AssertionError("Check report does not describe the accepted session.")
        if (cls.data["openStatus"] != 0 or cls.data["closeStatus"] != 0 or
                len(cls.frames) != 6 or cls.verification["queryClosed"] is not True):
            raise AssertionError("The accepted query lifecycle is incomplete.")

        checked_bytes(DIAGNOSE, DIAGNOSE_SHA256)
        offline_index = json.loads(
            checked_bytes(OFFLINE / "artifact-index.json", OFFLINE_INDEX_SHA256)
        )
        simulation_raw = checked_index_entry(
            offline_index,
            "outputs/cpu-core/offline-20261213/simulated-03.json",
            OFFLINE / "simulated-03.json",
        )
        if hashlib.sha256(simulation_raw).hexdigest().upper() != SIMULATION_SHA256:
            raise AssertionError("Pinned synthetic three-stage fixture SHA-256 mismatch.")
        analyzer_entry = offline_index["files"][".tools/cpu-core-diagnostic/diagnose.py"]
        if analyzer_entry["sha256"] != DIAGNOSE_SHA256:
            raise AssertionError("The analyzer hash differs from its offline acceptance index.")
        cls.simulation = json.loads(simulation_raw)
        cls.diagnose = load_analyzer()

        if cls.simulation["source"] != "simulation" or cls.simulation["schema"] != "cpu-core-v1":
            raise AssertionError("The three-stage base must be an explicitly synthetic cpu-core-v1 fixture.")

        cls.topology = copy.deepcopy(cls.data["topology"])
        cls.real_windows = cls.frames[1:]
        if len(cls.real_windows) != 5:
            raise AssertionError("The accepted check must contain five activity intervals.")
        if any(not frame["hasWindow"] for frame in cls.real_windows):
            raise AssertionError("All five accepted intervals must retain valid query windows.")
        for left, right in zip(cls.real_windows, cls.real_windows[1:]):
            if left["end"] != right["start"]:
                raise AssertionError("Adjacent accepted intervals do not share their sample boundary.")

        missing = activity_reading(cls.real_windows[3], 0, 8)
        recovered_zero = activity_reading(cls.real_windows[4], 0, 8)
        if (missing["busyPercent"] is not None or missing["busyError"] != 0x800007D6 or
                recovered_zero["busyPercent"] != 0 or recovered_zero["busyError"] is not None):
            raise AssertionError("The actual 8th logical processor gap and following zero differ from acceptance.")
        errors = cls.verification["counterErrors"]
        if errors != [dict(interval=4, logical=8, core=4, field="busyPercent", code="0x800007D6")]:
            raise AssertionError("The indexed verification summary does not bind the 8th-processor error.")

    @staticmethod
    def synthetic_activity(anchor, topology):
        # This activity and every stage counter/control value are deliberately synthetic.
        readings = [
            dict(binding=copy.deepcopy(binding), busyPercent=25.0, limitPercent=100.0,
                 limitFlags=0, busyError=None, limitError=None, flagsError=None)
            for binding in topology
        ]
        return dict(
            hasWindow=True,
            start=dict(startQpc=anchor, endQpc=anchor + 1000, fileTime=anchor, queryError=None),
            end=dict(startQpc=anchor + 10_000_000, endQpc=anchor + 10_001_000,
                     fileTime=anchor + 10_000_000, queryError=None),
            readings=readings,
            testProvenance="synthetic_activity_window",
        )

    def replay(self, interval_number):
        doc = copy.deepcopy(self.simulation)
        doc["source"] = "simulation"
        doc["topology"] = copy.deepcopy(self.topology)
        doc["testProvenance"] = dict(
            stageCounters="synthetic_fixture_outputs/cpu-core/offline-20261213/simulated-03.json",
            control="synthetic_stage_boundaries",
            onlyRealInput=f"accepted_activity_interval_{interval_number}",
        )
        target_phase = (interval_number - 1) % len(self.diagnose.PHASES)
        target_frame = self.real_windows[interval_number - 1]
        target_start = target_frame["start"]["startQpc"]

        for phase_index, phase in enumerate(doc["phases"]):
            if phase_index == target_phase:
                activity = copy.deepcopy(target_frame)
                activity["testProvenance"] = f"actual_samples_json_interval_{interval_number}"
            else:
                anchor = target_start + (phase_index - target_phase) * 50_000_000
                activity = self.synthetic_activity(anchor, doc["topology"])
            phase["activity"] = activity

            first_scan = activity["start"]["startQpc"] - 4
            last_scan = activity["end"]["endQpc"] + 1
            phase["startQpc"] = activity["start"]["endQpc"] + 500
            phase["endQpc"] = activity["end"]["startQpc"] - 500
            for row in phase["first"]:
                row.update(aperfStartQpc=first_scan, aperfEndQpc=first_scan + 1,
                           mperfStartQpc=first_scan + 2, mperfEndQpc=first_scan + 3)
            for row in phase["last"]:
                row.update(aperfStartQpc=last_scan, aperfEndQpc=last_scan + 1,
                           mperfStartQpc=last_scan + 2, mperfEndQpc=last_scan + 3)
            phase["scheduling"].update(
                startQpc=phase["startQpc"], endQpc=phase["endQpc"],
                qpcFrequency=doc["qpcFrequency"], eventsLost=1,
            )

        before, applied, restored = doc["phases"]
        doc["control"].update(
            begin=before["first"][0]["aperfStartQpc"] - 100,
            applyRequest=before["last"][0]["mperfEndQpc"] + 100,
            applyObserved=applied["first"][0]["aperfStartQpc"] - 100,
            restoreRequest=applied["last"][0]["mperfEndQpc"] + 100,
            restoreObserved=restored["first"][0]["aperfStartQpc"] - 100,
            end=restored["last"][0]["mperfEndQpc"] + 100,
        )
        return doc, target_phase

    def test_each_actual_interval_is_attached_to_a_synthetic_three_stage_comparison(self):
        for interval_number in range(1, 6):
            with self.subTest(actual_interval=interval_number):
                doc, target_phase = self.replay(interval_number)
                result = self.diagnose.compare(doc)
                phase = doc["phases"][target_phase]
                target_result = result["phases"][target_phase]
                target_row = next(row for row in target_result["logical"] if row["number"] == 8)
                target_activity_reading = activity_reading(phase["activity"], 0, 8)
                self.assertEqual(doc["source"], "simulation")
                self.assertEqual(
                    phase["activity"]["testProvenance"],
                    f"actual_samples_json_interval_{interval_number}",
                )
                self.assertEqual(result["formalEligible"], False)
                self.assertEqual(result["hardwareCause"], None)
                self.assertEqual(target_row["limitPercent"], 100)
                self.assertEqual(target_row["limitFlags"], 0)
                synthetic_phases = [p for i, p in enumerate(doc["phases"]) if i != target_phase]
                self.assertTrue(all(
                    p["activity"]["testProvenance"] == "synthetic_activity_window"
                    for p in synthetic_phases
                ))

                if interval_number == 4:
                    self.assertEqual(target_activity_reading["busyError"], 0x800007D6)
                    self.assertIsNone(target_row["busyPercent"])
                    self.assertIn("applied:busyPercent" if target_phase == 1 else
                                  ("before:busyPercent" if target_phase == 0 else "restored:busyPercent"),
                                  result["missing"])
                elif interval_number == 5:
                    self.assertIsNone(target_activity_reading["busyError"])
                    self.assertEqual(target_row["busyPercent"], 0)
                    self.assertNotIn(
                        f"{phase['name']}:busyPercent", result["missing"]
                    )
                else:
                    self.assertIsNotNone(target_row["busyPercent"])

    def test_missing_eighth_reading_does_not_become_the_following_zero(self):
        missing_doc, missing_phase = self.replay(4)
        zero_doc, zero_phase = self.replay(5)
        missing = self.diagnose.compare(missing_doc)["phases"][missing_phase]
        zero = self.diagnose.compare(zero_doc)["phases"][zero_phase]
        missing_row = next(row for row in missing["logical"] if row["group"] == 0 and row["number"] == 8)
        zero_row = next(row for row in zero["logical"] if row["group"] == 0 and row["number"] == 8)
        self.assertIsNone(missing_row["busyPercent"])
        self.assertEqual(zero_row["busyPercent"], 0)
        self.assertNotEqual(missing_row["busyPercent"], zero_row["busyPercent"])

    def test_mismatched_processor_label_is_rejected(self):
        doc, target_phase = self.replay(4)
        activity_reading(doc["phases"][target_phase]["activity"], 0, 8)["binding"]["core"] = 99
        with self.assertRaisesRegex(ValueError, "activity_processor_mismatch"):
            self.diagnose.compare(doc)

    def test_activity_window_outside_stage_is_rejected(self):
        doc, target_phase = self.replay(4)
        activity = doc["phases"][target_phase]["activity"]
        activity["end"]["startQpc"] = doc["phases"][target_phase]["endQpc"] - 1
        with self.assertRaisesRegex(ValueError, "activity_outside_phase"):
            self.diagnose.compare(doc)


if __name__ == "__main__":
    unittest.main(verbosity=2)
