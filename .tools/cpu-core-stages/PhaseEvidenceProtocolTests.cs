using System;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text;

namespace CpuCoreStages;

internal static class PhaseEvidenceProtocolTests
{
    private static readonly Guid RunId = Guid.Parse("22222222-2222-4222-8222-222222222222");
    private static readonly Guid PackageId = Guid.Parse("33333333-3333-4333-8333-333333333333");
    private static readonly Guid[] PhaseIds =
    [
        Guid.Parse("44444444-4444-4444-8444-444444444441"),
        Guid.Parse("44444444-4444-4444-8444-444444444442"),
        Guid.Parse("44444444-4444-4444-8444-444444444443")
    ];
    private static readonly string PackageSha256 = Digest("package");
    private static readonly string WorkHash = Digest("fixed-work-v1");

    public static void Run()
    {
        RoundTripsOnePhaseEnvelope();
        RejectsAmbiguousJson();
        ReplaysCompleteAndPartialRecords();
        RejectsInvalidArchiveVersions();
        ReplaysInterruptionsWithoutInventingWork();
        RejectsControlMismatches();
        ChecksTransitionDigestAndThermalLimitSeparately();
        StopsOnWriteError();
        CompletesOnlyAfterThreeBoundPhases();
        RejectsIdentityOrderAndDigestMismatches();
        RejectsCaptureContractMismatch();
        RejectsCrossPhaseWorkAndCaptureReuse();
        RetainsButTerminatesOnPartialPhase();
        RetainsNotStartedStageWithoutInventingCapture();
        SupportsTheOtherSingleTargetInANewBatch();
    }

    private static void RoundTripsOnePhaseEnvelope()
    {
        PhaseEvidenceEnvelope expected = Envelope(0, Capture(60).Phases[0]);
        byte[] bytes = PhaseEvidenceJson.Bytes(expected);
        var actual = PhaseEvidenceJson.Read<PhaseEvidenceEnvelope>(bytes);
        True(bytes.SequenceEqual(PhaseEvidenceJson.Bytes(actual)), "phase envelope roundtrip");
        Protocol(60).Add(actual);
    }

    private static void RejectsAmbiguousJson()
    {
        string json = Encoding.UTF8.GetString(PhaseEvidenceJson.Bytes(Envelope(0, Capture(60).Phases[0])));
        foreach (string invalid in new[]
        {
            "{\"sequence\":1," + json[1..], "{\"Sequence\":1," + json[1..],
            json.Replace("\"capture\":{", "\"capture\":{\"powerW\":75,"),
            json.Replace("\"cancelled\":false,", "")
        })
            Expect<JsonException>(() => PhaseEvidenceJson.Read<PhaseEvidenceEnvelope>(Encoding.UTF8.GetBytes(invalid)),
                "duplicate, unknown or missing JSON member");
    }

    private static void CompletesOnlyAfterThreeBoundPhases()
    {
        var synthetic = Capture(60);
        var protocol = Protocol(60);
        for (int index = 0; index < 3; index++)
            protocol.Add(Envelope(index, synthetic.Phases[index]));
        var result = protocol.Complete(Control(synthetic));
        Equal(PackageId, result.Evidence.Control.PackageId, "package identity");
        var completed = result.Capture ?? throw new InvalidOperationException("No comparison after three valid phases.");
        Equal(RunId.ToString("D"), completed.SessionId, "run identity");
        Equal(60, completed.PowerW, "single target");
        Equal(3, completed.Phases.Count, "three validated phases");
        Expect<InvalidOperationException>(() => protocol.Add(Envelope(2, synthetic.Phases[2])), "late receipt");
    }

    private static void ReplaysCompleteAndPartialRecords()
    {
        foreach (int power in new[] { 60, 75 })
        {
            var saved = new Dictionary<string, byte[]>();
            var example = Example(power, saved.Add);
            byte[] bytes = PhaseEvidenceJson.Bytes(example.Evidence);
            var replay = PhaseEvidenceJson.Replay(bytes, Binding(power));
            Equal(SimulatedFlowStatus.Completed, replay.Flow.Status, "replayed control flow");
            Equal(2, replay.Evidence.SchemaVersion, "package evidence schema");
            Equal("cpu_core_three_phase_v1", replay.Evidence.Kind, "simulation kind");
            True(bytes.SequenceEqual(PhaseEvidenceJson.Bytes(replay.Evidence)), "stable archive roundtrip");
            foreach (var receipt in replay.Evidence.Phases)
            {
                var phase = receipt.Result;
                Equal(replay.Evidence.SchemaVersion, phase.SchemaVersion, "phase result schema");
                Equal(replay.Evidence.Kind, phase.Kind, "phase result kind");
                string name = $"{phase.Sequence + 1:D2}-{phase.Capture!.Name}.json";
                Equal(receipt.ResultSha256, Convert.ToHexString(SHA256.HashData(saved[name])), "saved result digest");
                Equal(Request(phase.Sequence, power).RequestSha256, phase.RequestSha256, "bound request digest");
            }
            Expect<InvalidDataException>(() => PhaseEvidenceJson.Replay(bytes, Binding(power == 60 ? 75 : 60)), "other target");
            var receipts = replay.Evidence.Phases.ToArray();
            receipts[1] = receipts[1] with { ResultSha256 = Digest("other result") };
            Expect<InvalidDataException>(() => PhaseEvidenceJson.Replay(
                PhaseEvidenceJson.Bytes(replay.Evidence with { Phases = receipts }), Binding(power)), "changed result digest");
        }

        var capture = Capture(60);
        foreach (bool cancelled in new[] { true, false })
        {
            var protocol = Protocol(60);
            var saved = new Dictionary<string, byte[]>();
            protocol.Add(Envelope(0, capture.Phases[0]), saved.Add);
            protocol.Add(Envelope(1, capture.Phases[1] with { UnitsCompleted = 12 }) with
            {
                MeasurementCompleted = false, Cancelled = cancelled, StopReason = cancelled ? "user_cancel" : "read_failed"
            }, saved.Add);
            var replay = Protocol(60);
            foreach (string name in new[] { "01-before.json", "02-applied.json" })
                replay.Add(PhaseEvidenceJson.Read<PhaseEvidenceEnvelope>(saved[name]));
            True(replay.IsTerminal && !replay.IsComplete, "replayed partial receipt closes sequence");
            Equal(cancelled, replay.Accepted[1].Result.Cancelled, "cancellation retained");
            Equal(12, replay.Accepted[1].Result.Capture!.UnitsCompleted, "partial count retained");
            Expect<InvalidOperationException>(() => replay.Add(Envelope(2, capture.Phases[2])), "partial replay continuation");
            var stopped = replay.Finish(Control(capture));
            var restored = PhaseEvidenceJson.Replay(PhaseEvidenceJson.Bytes(stopped.Evidence), Binding(60));
            Equal(cancelled ? SimulatedFlowStatus.Cancelled : SimulatedFlowStatus.Failed, restored.Flow.Status,
                "stopping reason survives the archive");
            Equal(SimulatedRecoveryStatus.OriginalConfirmed, restored.Flow.Recovery, "separate recovery observation");
            True(restored.Capture is null && restored.Flow.Restored.Work is null && !replay.IsComplete,
                "a stopped diagnostic must never produce a comparison or start new work");
        }
    }

    private static void RejectsInvalidArchiveVersions()
    {
        var archive = Example(60).Evidence;
        var expected = Binding(60);
        var legacyPhases = archive.Phases.Select(receipt =>
        {
            var result = receipt.Result with { SchemaVersion = 1 };
            return new PhaseReceipt(result, PhaseEvidenceJson.Digest(result));
        }).ToArray();
        var legacy = archive with { SchemaVersion = 1, Phases = legacyPhases };
        var withoutDigest = new { legacy.SchemaVersion, legacy.Kind, legacy.Source, legacy.Control, legacy.Phases };
        foreach (byte[] bytes in new[] { PhaseEvidenceJson.Bytes(withoutDigest), PhaseEvidenceJson.Bytes(legacy) })
        {
            var error = Expect<InvalidDataException>(() => PhaseEvidenceJson.Replay(bytes, expected), "v1 archive");
            True(error.Message.Contains("legacy", StringComparison.OrdinalIgnoreCase), "v1 archive diagnostic");
        }

        var mixed = archive with { Phases = [archive.Phases[0], legacyPhases[1], archive.Phases[2]] };
        Expect<InvalidDataException>(() => PhaseEvidenceJson.Replay(PhaseEvidenceJson.Bytes(mixed), expected),
            "v1 phase with a valid digest in a v2 archive");

        var unknown = archive with { SchemaVersion = 3 };
        var missing = new { archive.Kind, archive.Source, archive.Control, archive.ControlSha256, archive.Phases };
        Expect<InvalidDataException>(() => PhaseEvidenceJson.Replay(PhaseEvidenceJson.Bytes(unknown), expected), "unknown schema");
        Expect<InvalidDataException>(() => PhaseEvidenceJson.Replay(PhaseEvidenceJson.Bytes(missing), expected), "missing schema");

        string json = Encoding.UTF8.GetString(PhaseEvidenceJson.Bytes(archive));
        foreach (string duplicate in new[] { "{\"schemaVersion\":1," + json[1..], json[..^1] + ",\"schemaVersion\":1}" })
            Expect<JsonException>(() => PhaseEvidenceJson.Replay(Encoding.UTF8.GetBytes(duplicate), expected),
                "duplicate archive schema");
    }

    private static void ReplaysInterruptionsWithoutInventingWork()
    {
        var capture = Capture(60);
        var control = Control(capture);
        var example = Example(60).Evidence;
        Expect<InvalidDataException>(() => PhaseEvidenceJson.Replay(PhaseEvidenceJson.Bytes(example with
            { Phases = example.Phases.Take(2).ToArray() }), Binding(60)), "truncation is not a stop record");

        for (int stopped = 0; stopped < 3; stopped++)
        {
            var protocol = Protocol(60);
            for (int i = 0; i < stopped; i++) protocol.Add(Envelope(i, capture.Phases[i]));
            protocol.Add(Envelope(stopped, null) with
                { WorkerStarted = false, MeasurementCompleted = false, Cancelled = true, StopReason = "user_cancel" });
            var state = stopped == 0 ? control with
            {
                ApplyAttemptCount = 0, RestoreAttemptCount = 0,
                AfterApply = SimulatedPowerObservation.Unknown, BeforeRestore = SimulatedPowerObservation.Unknown,
                AfterRestore = SimulatedPowerObservation.Unknown,
                Timeline = control.Timeline with { ApplyRequestQpc = null, ApplyObservedQpc = null,
                    RestoreRequestQpc = null, RestoreObservedQpc = null, ApplyConfirmed = false, RestoreConfirmed = false }
            } : control;
            var archive = protocol.Finish(state).Evidence;
            var replay = PhaseEvidenceJson.Replay(PhaseEvidenceJson.Bytes(archive), Binding(60));
            Equal(SimulatedFlowStatus.Cancelled, replay.Flow.Status, "cancel before worker start");
            Equal(stopped, new[] { replay.Flow.Before, replay.Flow.Applied, replay.Flow.Restored }.Count(s => s.Work != null),
                "only earlier workers ran");
            True(replay.Capture is null && replay.Flow.ApplyAttempted == (stopped != 0) &&
                replay.Flow.RestoreAttempted == (stopped != 0), "conditional recovery only after apply");
            if (stopped == 0)
                Expect<InvalidDataException>(() => ReplayControl(archive, state with
                    { Timeline = state.Timeline with { ApplyRequestQpc = 1 } }),
                    "undispatched request must not acquire a timestamp");
        }
    }

    private static void RejectsControlMismatches()
    {
        var archive = Example(60).Evidence;
        var control = archive.Control;
        foreach (var invalid in new[]
        {
            control with { PackageId = Guid.NewGuid() }, control with { PackageSha256 = Digest("other") },
            control with { QpcFrequency = control.QpcFrequency + 1 },
            control with { Timeline = control.Timeline with { SessionId = Guid.NewGuid().ToString("D") } },
            control with { Timeline = control.Timeline with { ApplyObservedQpc = archive.Phases[1].Result.Capture!.StartQpc } },
            control with { PreflightPassed = false }, control with { ObserverElevated = true },
            control with { RequiredSensorsOpened = false }, control with { SensorsClosed = false },
            control with { HistoryReviewPassed = false }, control with { FinalEvidenceWritten = false },
            control with { ApplyAttemptCount = 0 }, control with { RestoreAttemptCount = 2 },
            control with { AfterApply = SimulatedPowerObservation.Unknown },
            control with { BeforeRestore = SimulatedPowerObservation.Conflict },
            control with { AfterRestore = SimulatedPowerObservation.Target }, control with { Transitions = [] }
        })
            Expect<InvalidDataException>(() => ReplayControl(archive, invalid), "contradictory control evidence");
    }

    private static void ChecksTransitionDigestAndThermalLimitSeparately()
    {
        var archive = Example(60).Evidence;
        var samples = archive.Control.Transitions.ToArray();
        int index = Array.FindIndex(samples, row => row.Temperature.Qpc == archive.Control.Timeline.ApplyRequestQpc);
        samples[index] = samples[index] with { Temperature = samples[index].Temperature with { TemperatureC = 95 } };
        var hot = archive.Control with { Transitions = samples };
        Expect<InvalidDataException>(() => ReplayControl(archive, hot), "95 C with a valid digest");

        var removed = hot with { Transitions = samples.Where((_, i) => i != index).ToArray() };
        var stale = archive with { Control = removed, ControlSha256 = PhaseEvidenceJson.Digest(hot) };
        Expect<InvalidDataException>(() => PhaseEvidenceJson.Replay(PhaseEvidenceJson.Bytes(stale), Binding(60)),
            "missing hot sample despite otherwise valid 100 ms gap");
        ReplayControl(archive, removed);
    }

    private static void ReplayControl(PhaseEvidenceArchive archive, PhaseEvidenceControl control)
    {
        var bytes = PhaseEvidenceJson.Bytes(archive with { Control = control, ControlSha256 = PhaseEvidenceJson.Digest(control) });
        PhaseEvidenceJson.Replay(bytes, Binding(60));
    }

    private static void StopsOnWriteError()
    {
        var capture = Capture(60);
        var protocol = Protocol(60);
        var saved = new Dictionary<string, byte[]>();
        protocol.Add(Envelope(0, capture.Phases[0]), saved.Add);
        protocol.Add(Envelope(1, capture.Phases[1]), saved.Add);
        var last = Envelope(2, capture.Phases[2]);
        Expect<IOException>(() => protocol.Add(last, (_, _) => throw new IOException("write failed")), "final write");
        True(protocol.IsTerminal && !protocol.IsComplete && saved.Count == 2 && protocol.Accepted.Count == 2,
            "write failure must retain only successfully saved results");
        Expect<InvalidOperationException>(() => protocol.Add(last), "write retry");
        Expect<InvalidOperationException>(() => protocol.Complete(Control(capture)), "completion after write error");
    }

    private static void RejectsIdentityOrderAndDigestMismatches()
    {
        ThreePhaseCapture synthetic = Capture(60);
        Expect<InvalidDataException>(() => Protocol(60).Add(Envelope(1, synthetic.Phases[1])),
            "phase order");
        Expect<InvalidDataException>(() => Protocol(60).Add(Envelope(0, synthetic.Phases[0]) with
            { RunId = Guid.NewGuid() }), "run identity");
        Expect<InvalidDataException>(() => Protocol(60).Add(Envelope(0, synthetic.Phases[0]) with
            { PackageSha256 = Digest("other package") }), "package digest");
        Expect<InvalidDataException>(() => Protocol(60).Add(Envelope(0, synthetic.Phases[0]) with
            { RequestSha256 = "bad" }), "request digest");

        Expect<InvalidDataException>(() => Protocol(60).Add(Envelope(0, synthetic.Phases[0]) with
            { RequestSha256 = Digest("well-formed but unrelated") }), "request substitution");
        Expect<InvalidDataException>(() => Protocol(60).Add(Envelope(0, synthetic.Phases[0]) with
            { CaptureId = Guid.NewGuid() }), "capture substitution");
        PhaseEvidenceProtocol duplicate = Protocol(60);
        duplicate.Add(Envelope(0, synthetic.Phases[0]));
        Expect<InvalidDataException>(() => duplicate.Add(Envelope(1, synthetic.Phases[1]) with
            { PhaseId = PhaseIds[0] }), "duplicate phase id");
        Expect<ArgumentOutOfRangeException>(() => Protocol(65), "unsupported target");
    }

    private static void RejectsCaptureContractMismatch()
    {
        ThreePhaseCapture synthetic = Capture(60);
        PhaseCapture wrongName = synthetic.Phases[0] with { Name = "applied", WorkHash = WorkHash };
        Expect<InvalidDataException>(() => Protocol(60).Add(Envelope(0, wrongName)), "phase name mismatch");
        PhaseCapture wrongPower = synthetic.Phases[0] with { PowerW = 75, WorkHash = WorkHash };
        Expect<InvalidDataException>(() => Protocol(60).Add(Envelope(0, wrongPower)), "phase power mismatch");
        PhaseCapture wrongWork = synthetic.Phases[0] with { WorkHash = Digest("other work") };
        Expect<InvalidDataException>(() => Protocol(60).Add(Envelope(0, wrongWork)), "package-bound work digest mismatch");
        PhaseCapture wrongClock = synthetic.Phases[0] with { QpcFrequency = synthetic.Phases[0].QpcFrequency + 1 };
        Expect<InvalidDataException>(() => Protocol(60).Add(Envelope(0, wrongClock)), "preflight-bound clock mismatch");
        PhaseCapture wrongTopology = synthetic.Phases[0] with
        {
            Topology = synthetic.Phases[0].Topology.Select(cpu => cpu.Number == 0 ? cpu with { Core = 1 } : cpu).ToArray()
        };
        Expect<InvalidDataException>(() => Protocol(60).Add(Envelope(0, wrongTopology)), "preflight-bound topology mismatch");

        PhaseEvidenceEnvelope falseCompletion = Envelope(0, synthetic.Phases[0] with { WorkHash = WorkHash }) with
        {
            WorkersSettled = false,
            CleanupConfirmed = false
        };
        Expect<InvalidDataException>(() => Protocol(60).Add(falseCompletion), "unsettled phase cannot claim completion");
    }

    private static void RetainsButTerminatesOnPartialPhase()
    {
        ThreePhaseCapture synthetic = Capture(60);
        PhaseEvidenceProtocol protocol = Protocol(60);
        PhaseCapture partial = synthetic.Phases[0] with { UnitsCompleted = 60 };
        PhaseEvidenceEnvelope failed = Envelope(0, partial) with
        {
            Cancelled = true,
            StopReason = "user_cancel",
            MeasurementCompleted = false,
            Errors = ["cancelled_after_settlement"]
        };
        protocol.Add(failed);

        True(protocol.IsTerminal && !protocol.IsComplete, "partial evidence must close the sequence");
        Equal(60, protocol.Accepted.Single().Result.Capture!.UnitsCompleted, "partial phase must be retained");
        Expect<InvalidOperationException>(() => protocol.Add(Envelope(1, synthetic.Phases[1])),
            "no next phase after incomplete work");
        Expect<InvalidOperationException>(() => protocol.Complete(Control(synthetic)), "partial sequence cannot be compared");
    }

    private static void RejectsCrossPhaseWorkAndCaptureReuse()
    {
        ThreePhaseCapture synthetic = Capture(60);
        PhaseEvidenceProtocol mixedWork = Protocol(60);
        mixedWork.Add(Envelope(0, synthetic.Phases[0]));
        Expect<InvalidDataException>(() => mixedWork.Add(Envelope(1, synthetic.Phases[1] with
            { WorkHash = Digest("different work") })), "mixed work hash rejected before accepting next phase");

        PhaseEvidenceProtocol duplicateCapture = Protocol(60);
        duplicateCapture.Add(Envelope(0, synthetic.Phases[0]));
        Expect<InvalidDataException>(() => duplicateCapture.Add(Envelope(1, synthetic.Phases[1]) with
            { CaptureId = duplicateCapture.Accepted[0].Result.CaptureId }), "capture identity reuse");

        var binding = Binding(60);
        Expect<ArgumentException>(() => new PhaseEvidenceProtocol(binding with
            { Requests = [binding.Requests[0], binding.Requests[0], binding.Requests[2]] }), "duplicate plan request");
    }

    private static void RetainsNotStartedStageWithoutInventingCapture()
    {
        PhaseEvidenceProtocol protocol = Protocol(60);
        PhaseEvidenceEnvelope notStarted = Envelope(0, null) with
        {
            WorkerStarted = false,
            WorkersSettled = true,
            CleanupConfirmed = true,
            Cancelled = true,
            StopReason = "user_cancel_before_stage",
            MeasurementCompleted = false,
            Errors = ["preflight_cancelled"]
        };
        Expect<InvalidDataException>(() => Protocol(60).Add(notStarted with
            { Cancelled = false, StopReason = null, Errors = [] }), "missing reason before start");
        protocol.Add(notStarted);
        True(protocol.IsTerminal && protocol.Accepted.Single().Result.Capture is null,
            "a stage cancelled before worker start must not invent a capture");
    }

    private static void SupportsTheOtherSingleTargetInANewBatch()
    {
        ThreePhaseCapture synthetic = Capture(75);
        PhaseEvidenceProtocol protocol = Protocol(75);
        for (int index = 0; index < 3; index++)
            protocol.Add(Envelope(index, synthetic.Phases[index], 75));
        Equal(75, protocol.Complete(Control(synthetic)).Capture?.PowerW, "75 W target");
    }

    internal static PackagedThreePhaseCapture Example(int targetPowerW, Action<string, byte[]>? save = null)
    {
        var capture = Capture(targetPowerW);
        var protocol = Protocol(targetPowerW);
        for (int i = 0; i < 3; i++) protocol.Add(Envelope(i, capture.Phases[i], targetPowerW), save);
        return protocol.Complete(Control(capture));
    }

    private static PhaseEvidenceControl Control(ThreePhaseCapture capture) => new(
        PackageId, PackageSha256, capture.QpcFrequency, capture.Control, true, false, true,
        SimulatedPowerObservation.Target, SimulatedPowerObservation.Target, SimulatedPowerObservation.Original,
        1, 1, false, true, true, true, TransitionReplayTests.Transitions(capture));

    private static ThreePhaseCapture Capture(int targetPowerW)
    {
        ThreePhaseCapture source = PhasePlanTests.Build(targetPowerW);
        string session = RunId.ToString("D");
        PhaseCapture[] phases = source.Phases.Select(phase => phase with { SessionId = session, WorkHash = WorkHash }).ToArray();
        return source with
        {
            SessionId = session,
            Control = source.Control with { SessionId = session },
            Phases = phases
        };
    }

    private static PhaseEvidenceProtocol Protocol(int powerW) => new(Binding(powerW));

    internal static PhaseEvidenceBinding Binding(int powerW)
    {
        var before = Capture(powerW).Phases[0];
        return new(RunId, PackageId, PackageSha256, powerW, WorkHash, before.Units, before.Threads,
            before.QpcFrequency, before.Topology, Enumerable.Range(0, 3).Select(i => Request(i, powerW)).ToArray());
    }

    private static PhaseRequestIdentity Request(int sequence, int targetPowerW)
    {
        var phaseId = PhaseIds[sequence];
        var captureId = Guid.Parse($"55555555-5555-4555-8555-55555555555{sequence + 1}");
        byte[] request = PhaseEvidenceJson.Bytes(new { RunId, PackageId, PackageSha256, targetPowerW,
            sequence, phaseId, captureId, WorkHash });
        return new(phaseId, captureId, Convert.ToHexString(SHA256.HashData(request)));
    }

    private static PhaseEvidenceEnvelope Envelope(int sequence, PhaseCapture? capture, int targetPowerW = 60)
    {
        var request = Request(sequence, targetPowerW);
        return new(PhaseEvidenceProtocol.SchemaVersion, PhaseEvidenceProtocol.Kind, RunId, PackageId, PackageSha256,
            targetPowerW, sequence, request.PhaseId, request.CaptureId, request.RequestSha256,
            true, true, true, false, null, true, [], capture);
    }

    private static string Digest(string value) => Convert.ToHexString(SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(value)));

    private static T Expect<T>(Action action, string label) where T : Exception
    {
        try { action(); }
        catch (T error) { return error; }
        throw new InvalidOperationException($"Expected {typeof(T).Name}: {label}.");
    }

    private static void Equal<T>(T expected, T actual, string label)
    {
        if (!Equals(expected, actual))
            throw new InvalidOperationException($"{label}: expected {expected}, actual {actual}.");
    }

    private static void True(bool value, string label)
    {
        if (!value) throw new InvalidOperationException(label);
    }
}
