using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Security.Cryptography;
using System.Text.Json;
using System.Text.Json.Serialization;
using CpuCoreDiagnostic;

namespace CpuCoreStages;

internal sealed record PhaseEvidenceEnvelope(
    int SchemaVersion,
    string Kind,
    Guid RunId,
    Guid PackageId,
    string PackageSha256,
    int TargetPowerW,
    int Sequence,
    Guid PhaseId,
    Guid CaptureId,
    string RequestSha256,
    bool WorkerStarted,
    bool WorkersSettled,
    bool CleanupConfirmed,
    bool Cancelled,
    string? StopReason,
    bool MeasurementCompleted,
    IReadOnlyList<string> Errors,
    PhaseCapture? Capture);

internal sealed record TransitionSample(TemperatureObservation Temperature, bool OnAc);

internal sealed record PhaseEvidenceControl(
    Guid PackageId, string PackageSha256, long QpcFrequency, ControlCapture Timeline,
    bool PreflightPassed, bool ObserverElevated, bool RequiredSensorsOpened,
    SimulatedPowerObservation AfterApply, SimulatedPowerObservation BeforeRestore,
    SimulatedPowerObservation AfterRestore, int ApplyAttemptCount, int RestoreAttemptCount,
    bool RestoreResponseLost, bool SensorsClosed, bool FinalEvidenceWritten, bool HistoryReviewPassed,
    IReadOnlyList<TransitionSample> Transitions);

internal sealed record PhaseRequestIdentity(Guid PhaseId, Guid CaptureId, string RequestSha256);

internal sealed record PhaseEvidenceBinding(
    Guid RunId, Guid PackageId, string PackageSha256, int TargetPowerW, string WorkHash,
    int Units, int Threads, long QpcFrequency, IReadOnlyList<CoreBinding> Topology,
    IReadOnlyList<PhaseRequestIdentity> Requests);

internal sealed record PhaseReceipt(PhaseEvidenceEnvelope Result, string ResultSha256);
internal sealed record PhaseEvidenceArchive(int SchemaVersion, string Kind, string Source,
    PhaseEvidenceControl Control, string ControlSha256, IReadOnlyList<PhaseReceipt> Phases);
internal sealed record PackagedThreePhaseCapture(PhaseEvidenceArchive Evidence, ThreePhaseFlowResult Flow,
    ThreePhaseCapture? Capture);

// The expected requests come from the plan, never from the receipts being replayed.
internal sealed class PhaseEvidenceProtocol
{
    public const int SchemaVersion = 2;
    // Kind identifies the simulated workload, independently of the evidence format.
    public const string Kind = "cpu_core_three_phase_v1";
    private static readonly string[] PhaseNames = ["before", "applied", "restored"];
    private readonly PhaseEvidenceBinding _binding;
    private readonly List<byte[]> _accepted = [];
    private bool _closed;
    private bool _interrupted;

    public PhaseEvidenceProtocol(PhaseEvidenceBinding binding)
    {
        if (binding.TargetPowerW is not (60 or 75))
            throw new ArgumentOutOfRangeException(nameof(binding), "Only one 60 W or 75 W target is supported.");
        if (binding.RunId == Guid.Empty || binding.PackageId == Guid.Empty || !IsSha256(binding.PackageSha256) ||
            !IsSha256(binding.WorkHash) || binding.Units <= 0 || binding.Threads != GuardedWork.Threads ||
            binding.Units % binding.Threads != 0 || binding.QpcFrequency <= 0)
            throw new ArgumentException("The run, package, work or clock contract is invalid.", nameof(binding));
        var requests = binding.Requests;
        if (requests is not { Count: 3 } || requests.Any(r => r is null || r.PhaseId == Guid.Empty ||
                r.CaptureId == Guid.Empty || !IsSha256(r.RequestSha256)) ||
            requests.Select(r => r.PhaseId).Distinct().Count() != 3 ||
            requests.Select(r => r.CaptureId).Distinct().Count() != 3 ||
            requests.Select(r => r.RequestSha256).Distinct(StringComparer.OrdinalIgnoreCase).Count() != 3)
            throw new ArgumentException("Three unique phase requests and captures are required.", nameof(binding));
        _binding = binding with { Topology = PhasePlan.Normalize(binding.Topology), Requests = requests.ToArray() };
    }

    // Keep the exact accepted bytes independent of mutable capture arrays and the output sink.
    public IReadOnlyList<PhaseReceipt> Accepted => _accepted.Select(bytes => new PhaseReceipt(
        PhaseEvidenceJson.Read<PhaseEvidenceEnvelope>(bytes), Convert.ToHexString(SHA256.HashData(bytes)))).ToArray();
    public bool IsTerminal => _closed || _accepted.Count == PhaseNames.Length;
    public bool IsComplete { get; private set; }

    public void Add(PhaseEvidenceEnvelope envelope, Action<string, byte[]>? save = null)
    {
        if (IsTerminal) throw new InvalidOperationException("The phase evidence sequence is closed.");
        _closed = true;
        int sequence = _accepted.Count;
        ValidateEnvelope(envelope, sequence);
        var bytes = PhaseEvidenceJson.Bytes(envelope);
        save?.Invoke($"{sequence + 1:D2}-{PhaseNames[sequence]}.json", bytes.ToArray());
        _accepted.Add(bytes);
        _interrupted = !envelope.MeasurementCompleted;
        _closed = _interrupted;
    }

    public PackagedThreePhaseCapture Complete(PhaseEvidenceControl control)
    {
        if (_closed || _accepted.Count != PhaseNames.Length)
            throw new InvalidOperationException("All three phase results must be complete.");
        return Finish(control);
    }

    internal PackagedThreePhaseCapture Finish(PhaseEvidenceControl control)
    {
        if (!_interrupted && (_closed || _accepted.Count != PhaseNames.Length))
            throw new InvalidDataException("Missing phase result or explicit reason for interruption.");
        _closed = true;
        _interrupted = false;
        var receipts = Accepted;
        var timeline = control.Timeline;
        if (control.PackageId != _binding.PackageId || !SameHash(control.PackageSha256, _binding.PackageSha256) ||
            control.QpcFrequency != _binding.QpcFrequency || timeline.SessionId != _binding.RunId.ToString("D") ||
            timeline.AppliedW != _binding.TargetPowerW || timeline.BaselineW != 80 || timeline.RestoredW != 80 ||
            control.ApplyAttemptCount is < 0 or > 1 || control.RestoreAttemptCount is < 0 or > 1 ||
            control.Transitions is null || !control.PreflightPassed || control.ObserverElevated || !control.RequiredSensorsOpened)
            throw new InvalidDataException("Control observations do not match the expected run and preflight.");

        SimulatedWorkResult Work(int i)
        {
            if (i >= receipts.Count) return new(false, false, false, false);
            var e = receipts[i].Result;
            return new(e.MeasurementCompleted, e.Cancelled, e.WorkersSettled, e.CleanupConfirmed);
        }
        var last = receipts[^1].Result;
        var stop = last.Cancelled ? SimulatedStopReason.Cancellation : SimulatedStopReason.SafetyStop;
        var flow = ThreePhaseFlow.Simulate(new(_binding.TargetPowerW, control.PreflightPassed, Work(0),
            control.ApplyAttemptCount == 1, control.AfterApply, Work(1), control.BeforeRestore, control.AfterRestore, Work(2))
        {
            StopBeforeBaseline = !last.WorkerStarted && last.Sequence == 0 ? stop : SimulatedStopReason.None,
            StopBeforeAppliedWork = !last.WorkerStarted && last.Sequence == 1 ? stop : SimulatedStopReason.None,
            NoAppliedWorkConfirmed = !last.WorkerStarted && last.WorkersSettled && last.CleanupConfirmed,
            StopBeforeRestoredWork = !last.WorkerStarted && last.Sequence == 2 ? stop : SimulatedStopReason.None,
            ObserverElevated = control.ObserverElevated, RequiredSensorsOpened = control.RequiredSensorsOpened,
            RestoreResponseLost = control.RestoreResponseLost, SensorsClosed = control.SensorsClosed,
            FinalEvidenceWritten = control.FinalEvidenceWritten, HistoryReviewPassed = control.HistoryReviewPassed
        });
        if (control.ApplyAttemptCount != (flow.ApplyAttempted ? 1 : 0) ||
            control.RestoreAttemptCount != (flow.RestoreAttempted ? 1 : 0) ||
            control.AfterApply != (flow.Apply.Readback ?? SimulatedPowerObservation.Unknown) ||
            control.BeforeRestore != (flow.Restore.BeforeRequest ?? SimulatedPowerObservation.Unknown) ||
            control.AfterRestore != (flow.Restore.Readback ?? SimulatedPowerObservation.Unknown) ||
            timeline.ApplyConfirmed != (flow.Apply.Readback == SimulatedPowerObservation.Target) ||
            timeline.RestoreConfirmed != (flow.Restore.Readback == SimulatedPowerObservation.Original) ||
            (control.RestoreResponseLost && !flow.RestoreAttempted))
            throw new InvalidDataException("Recorded requests or readbacks contradict the simulated flow.");
        var archive = new PhaseEvidenceArchive(SchemaVersion, Kind, "simulation", control,
            PhaseEvidenceJson.Digest(control), receipts);
        if (!last.MeasurementCompleted)
        {
            var stage = last.Sequence switch { 0 => flow.Before, 1 => flow.Applied, _ => flow.Restored };
            if (flow.Status == SimulatedFlowStatus.Completed || last.WorkerStarted != (stage.Work is not null) ||
                (last.Sequence >= 1 && !timeline.ApplyConfirmed) || (last.Sequence == 2 && !timeline.RestoreConfirmed))
                throw new InvalidDataException("Interrupted work does not match the reached control stage.");
            ValidateInterruptedTimeline(timeline, receipts, flow);
            return new(archive, flow, null);
        }
        if (flow.Status != SimulatedFlowStatus.Completed)
            throw new InvalidDataException("The simulated control flow or its final checks did not complete.");
        var capture = PhasePlan.Validate(timeline, receipts.Select(r => r.Result.Capture!).ToArray(), control.Transitions);
        IsComplete = true;
        return new(archive, flow, capture);
    }

    private static void ValidateInterruptedTimeline(ControlCapture time, IReadOnlyList<PhaseReceipt> receipts,
        ThreePhaseFlowResult flow)
    {
        if (time.BeginQpc < 0 || time.EndQpc <= time.BeginQpc ||
            time.ApplyRequestQpc.HasValue != flow.ApplyAttempted || time.ApplyObservedQpc.HasValue != time.ApplyConfirmed ||
            time.RestoreRequestQpc.HasValue != flow.RestoreAttempted || time.RestoreObservedQpc.HasValue != time.RestoreConfirmed)
            throw new InvalidDataException("A stopped run has missing or unobserved transition timestamps.");

        long previous = time.BeginQpc;
        foreach (long? tick in new[] { time.ApplyRequestQpc, time.ApplyObservedQpc, time.RestoreRequestQpc, time.RestoreObservedQpc })
        {
            if (tick is not long value) continue;
            if (value <= previous || value >= time.EndQpc)
                throw new InvalidDataException("Control transitions are out of order in the stopped run.");
            previous = value;
        }

        foreach (var receipt in receipts)
        {
            var phase = receipt.Result;
            if (phase.Capture is not { } capture) continue;
            var start = phase.Sequence switch { 0 => time.BeginQpc, 1 => time.ApplyObservedQpc, _ => time.RestoreObservedQpc };
            var end = phase.Sequence switch { 0 => time.ApplyRequestQpc, 1 => time.RestoreRequestQpc, _ => time.EndQpc };
            if (start is null || capture.StartQpc < start || capture.EndQpc < capture.StartQpc ||
                capture.EndQpc > (end ?? time.EndQpc))
                throw new InvalidDataException("An interrupted capture crosses its observed control boundaries.");
        }
    }

    private void ValidateEnvelope(PhaseEvidenceEnvelope envelope, int sequence)
    {
        var expected = _binding.Requests[sequence];
        if (envelope.SchemaVersion != SchemaVersion || envelope.Kind != Kind || envelope.RunId != _binding.RunId ||
            envelope.PackageId != _binding.PackageId || !SameHash(envelope.PackageSha256, _binding.PackageSha256) ||
            envelope.TargetPowerW != _binding.TargetPowerW || envelope.Sequence != sequence ||
            envelope.PhaseId != expected.PhaseId || envelope.CaptureId != expected.CaptureId ||
            !SameHash(envelope.RequestSha256, expected.RequestSha256) ||
            envelope.Errors is null || envelope.Errors.Any(string.IsNullOrWhiteSpace))
            throw new InvalidDataException("Phase identity, order or request digest does not match the plan.");

        bool stopped = envelope.Cancelled || !string.IsNullOrWhiteSpace(envelope.StopReason) || envelope.Errors.Count > 0;
        if (envelope.MeasurementCompleted ? stopped : !stopped)
            throw new InvalidDataException("An incomplete phase needs a cause and a successful phase cannot have one.");
        if (!envelope.WorkerStarted && (envelope.Capture is not null || envelope.MeasurementCompleted ||
            !envelope.WorkersSettled || !envelope.CleanupConfirmed))
            throw new InvalidDataException("An unstarted worker cannot report a capture or leave pending work.");
        if (envelope.MeasurementCompleted && (!envelope.WorkersSettled || !envelope.CleanupConfirmed || envelope.Capture is null))
            throw new InvalidDataException("Completed work requires settled workers, clean resources and a phase capture.");
        if (envelope.Capture is not { } capture) return;
        if (capture.SessionId != _binding.RunId.ToString("D") || capture.Name != PhaseNames[sequence] ||
            capture.PowerW != (sequence == 1 ? _binding.TargetPowerW : 80) || capture.QpcFrequency != _binding.QpcFrequency ||
            capture.Units != _binding.Units || capture.Threads != _binding.Threads ||
            capture.UnitsCompleted < 0 || capture.UnitsCompleted > _binding.Units ||
            (envelope.MeasurementCompleted && capture.UnitsCompleted != _binding.Units) ||
            !SameHash(capture.WorkHash, _binding.WorkHash) || !PhasePlan.Normalize(capture.Topology).SequenceEqual(_binding.Topology))
            throw new InvalidDataException("The capture differs from its phase, workload, processor map or clock.");
    }

    private static bool IsSha256(string? value) => value is { Length: 64 } && value.All(Uri.IsHexDigit);
    private static bool SameHash(string actual, string expected) => string.Equals(actual, expected, StringComparison.OrdinalIgnoreCase);
}

internal static class PhaseEvidenceJson
{
    private static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        AllowDuplicateProperties = false,
        RespectRequiredConstructorParameters = true,
        RespectNullableAnnotations = true,
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase, allowIntegerValues: false) }
    };

    public static byte[] Bytes<T>(T value) => JsonSerializer.SerializeToUtf8Bytes(value, Options);
    public static string Digest<T>(T value) => Convert.ToHexString(SHA256.HashData(Bytes(value)));
    public static T Read<T>(ReadOnlySpan<byte> bytes) where T : class =>
        JsonSerializer.Deserialize<T>(bytes, Options) ?? throw new JsonException("Missing evidence.");

    public static PackagedThreePhaseCapture Replay(byte[] bytes, PhaseEvidenceBinding expected) =>
        Replay(new MemoryStream(bytes, writable: false), expected);

    public static PackagedThreePhaseCapture Replay(Stream input, PhaseEvidenceBinding expected)
    {
        // Inspect the version before binding fields that did not exist in early v1 archives.
        using var document = JsonDocument.Parse(input, new JsonDocumentOptions { AllowDuplicateProperties = false });
        var root = document.RootElement;
        if (root.ValueKind != JsonValueKind.Object || !root.TryGetProperty("schemaVersion", out var property) ||
            property.ValueKind != JsonValueKind.Number || !property.TryGetInt32(out int version))
            throw new InvalidDataException("Missing or invalid simulation archive schemaVersion.");
        if (version == 1)
            throw new InvalidDataException("Legacy simulation archive v1. Keep the original and generate a new v2 sample with --simulate-evidence.");
        if (version != PhaseEvidenceProtocol.SchemaVersion)
            throw new InvalidDataException($"Unsupported simulation archive version: {version}.");

        var archive = root.Deserialize<PhaseEvidenceArchive>(Options)!;
        if (archive.Kind != PhaseEvidenceProtocol.Kind || archive.Source != "simulation" || archive.Phases.Count is < 1 or > 3)
            throw new InvalidDataException("Expected a three-phase simulation archive.");
        if (archive.ControlSha256 != Digest(archive.Control))
            throw new InvalidDataException("The control or transition record differs from its saved digest.");
        var protocol = new PhaseEvidenceProtocol(expected);
        foreach (var receipt in archive.Phases)
        {
            if (receipt is null || receipt.ResultSha256 != Digest(receipt.Result))
                throw new InvalidDataException("A phase result differs from its saved digest.");
            protocol.Add(receipt.Result);
        }
        return protocol.Finish(archive.Control);
    }
}
