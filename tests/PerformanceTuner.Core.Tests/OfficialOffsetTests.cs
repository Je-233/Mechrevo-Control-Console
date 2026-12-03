using System.Text.Json;
using PerformanceTuner.Core;

namespace PerformanceTuner.Core.Tests;

internal static class OfficialOffsetTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } = new (string, Action)[]
    {
        (nameof(UnknownOffsetDoesNotBecomeZero), UnknownOffsetDoesNotBecomeZero),
        (nameof(ZeroIsKnownOnlyWithEvidence), ZeroIsKnownOnlyWithEvidence),
        (nameof(EvidenceScopeRejectsWrongMode), EvidenceScopeRejectsWrongMode),
        (nameof(V1ReadableButIneligible), V1ReadableButIneligible),
        (nameof(V2RoundTripKeepsEvidence), V2RoundTripKeepsEvidence),
        (nameof(SameOffsetDifferentProfileRejected), SameOffsetDifferentProfileRejected),
        (nameof(OldSessionCannotAuthorizeWrite), () => OldSessionCannotAuthorizeWrite().GetAwaiter().GetResult()),
        (nameof(EvidenceRejectsUnknownIdentityAndUndefinedMode), EvidenceRejectsUnknownIdentityAndUndefinedMode),
        (nameof(EvidenceDoesNotGuessOffsetRange), EvidenceDoesNotGuessOffsetRange),
        (nameof(RequestRejectsEvidenceOffsetMismatch), RequestRejectsEvidenceOffsetMismatch),
        (nameof(SnapshotRequiresConfirmedRuntimeState), SnapshotRequiresConfirmedRuntimeState),
        (nameof(NonActiveSnapshotCanBeSavedWithoutModeSwitch), () => NonActiveSnapshotCanBeSavedWithoutModeSwitch().GetAwaiter().GetResult()),
        (nameof(MatchesChecksSourceProtocolModeAndOffset), MatchesChecksSourceProtocolModeAndOffset),
        (nameof(MatchesUsesNewRuntimeAuthorityNotHistoricalTokens), MatchesUsesNewRuntimeAuthorityNotHistoricalTokens),
        (nameof(V2WithoutEvidenceIsOnlyAnEmptyUnstartedOrFailedReport), V2WithoutEvidenceIsOnlyAnEmptyUnstartedOrFailedReport),
        (nameof(SuccessRequiresConfirmedSaveAndMatchingApplication), SuccessRequiresConfirmedSaveAndMatchingApplication),
        (nameof(ConfirmationRejectsContradictions), ConfirmationRejectsContradictions),
        (nameof(FailureRetainsConfirmedPartialSave), FailureRetainsConfirmedPartialSave),
        (nameof(FakeSaveChecksOperationTokenAndScopeAtBoundary), () => FakeSaveChecksOperationTokenAndScopeAtBoundary().GetAwaiter().GetResult()),
        (nameof(FakeReadHasNoWriteOrNotificationSideEffects), () => FakeReadHasNoWriteOrNotificationSideEffects().GetAwaiter().GetResult()),
        (nameof(FakeActiveSaveReportsConfirmedReadbackAndChange), () => FakeActiveSaveReportsConfirmedReadbackAndChange().GetAwaiter().GetResult()),
        (nameof(UnavailableNeverInventsOffsetOrSaveSuccess), () => UnavailableNeverInventsOffsetOrSaveSuccess().GetAwaiter().GetResult())
    };

    internal static OfficialOffsetEvidence Evidence(OperatingMode mode = OperatingMode.Office, int offset = 0,
        string profile = "fixture-only-profile-Office", string source = "fixture-only-source",
        string protocol = "fixture-only-protocol-v1") => new(mode, profile, source, protocol, offset);

    internal static OfficialOffsetSnapshot Snapshot(OperatingMode mode = OperatingMode.Office, int offset = 0) =>
        new(Evidence(mode, offset), mode, "fixture-only-session", "fixture-only-state", -200, 200, true, true);

    // Fixed pre-evidence format; intentionally not serialized from a new request/report constructor.
    internal const string LegacyV1Json = """
        {
          "FormatVersion":1,
          "Identity":{"MachineModel":"fixture-machine","CpuModel":"fixture-cpu","GpuModel":"fixture-gpu","OfficialDriverVersion":"fixture-driver-v1","HardwareInterfaceVersion":"fixture-interface-v1","CpuWorkloadVersion":"fixture-cpu-v1","GpuWorkloadVersion":"fixture-gpu-v1"},
          "Request":{"RunId":"11111111-1111-1111-1111-111111111111","Mode":0,"CpuPowerLimitsW":[45],"GpuLockedClocksMHz":[1200],"CoreOffsetMHz":0},
          "Measurements":[
            {"RunId":"11111111-1111-1111-1111-111111111111","Mode":0,"BenchmarkKind":0,"Setpoint":45,"CoreOffsetMHz":0,"Score":100,"ActualAveragePowerW":10,"ActualAverageClockMHz":3000,"MaxTemperatureC":70,"ErrorCount":0,"Validity":1,"InvalidReason":null,"WorkloadVersion":"fixture-cpu-v1"},
            {"RunId":"11111111-1111-1111-1111-111111111111","Mode":0,"BenchmarkKind":1,"Setpoint":1200,"CoreOffsetMHz":0,"Score":100,"ActualAveragePowerW":10,"ActualAverageClockMHz":3000,"MaxTemperatureC":70,"ErrorCount":0,"Validity":1,"InvalidReason":null,"WorkloadVersion":"fixture-gpu-v1"}
          ],
          "Retests":[
            {"RunId":"11111111-1111-1111-1111-111111111111","Mode":0,"BenchmarkKind":0,"Setpoint":45,"CoreOffsetMHz":0,"Score":100,"ActualAveragePowerW":10,"ActualAverageClockMHz":3000,"MaxTemperatureC":70,"ErrorCount":0,"Validity":1,"InvalidReason":null,"WorkloadVersion":"fixture-cpu-v1"},
            {"RunId":"11111111-1111-1111-1111-111111111111","Mode":0,"BenchmarkKind":1,"Setpoint":1200,"CoreOffsetMHz":0,"Score":100,"ActualAveragePowerW":10,"ActualAverageClockMHz":3000,"MaxTemperatureC":70,"ErrorCount":0,"Validity":1,"InvalidReason":null,"WorkloadVersion":"fixture-gpu-v1"}
          ],
          "Status":2,"RetestStatus":2,
          "CpuRecommendation":{"RunId":"11111111-1111-1111-1111-111111111111","Mode":0,"BenchmarkKind":0,"Setpoint":45,"CoreOffsetMHz":0,"Score":100,"ActualAveragePowerW":10,"ActualAverageClockMHz":3000,"MaxTemperatureC":70,"ErrorCount":0,"Validity":1,"InvalidReason":null,"WorkloadVersion":"fixture-cpu-v1"},
          "GpuRecommendation":{"RunId":"11111111-1111-1111-1111-111111111111","Mode":0,"BenchmarkKind":1,"Setpoint":1200,"CoreOffsetMHz":0,"Score":100,"ActualAveragePowerW":10,"ActualAverageClockMHz":3000,"MaxTemperatureC":70,"ErrorCount":0,"Validity":1,"InvalidReason":null,"WorkloadVersion":"fixture-gpu-v1"},
          "CombinationValidation":{"Status":2,
            "CpuMeasurement":{"RunId":"11111111-1111-1111-1111-111111111111","Mode":0,"BenchmarkKind":0,"Setpoint":45,"CoreOffsetMHz":0,"Score":100,"ActualAveragePowerW":10,"ActualAverageClockMHz":3000,"MaxTemperatureC":70,"ErrorCount":0,"Validity":1,"InvalidReason":null,"WorkloadVersion":"fixture-cpu-v1"},
            "GpuMeasurement":{"RunId":"11111111-1111-1111-1111-111111111111","Mode":0,"BenchmarkKind":1,"Setpoint":1200,"CoreOffsetMHz":0,"Score":100,"ActualAveragePowerW":10,"ActualAverageClockMHz":3000,"MaxTemperatureC":70,"ErrorCount":0,"Validity":1,"InvalidReason":null,"WorkloadVersion":"fixture-gpu-v1"},"Reason":null},
          "Recovery":{"Status":2,"Reason":null},"StatusReason":null,"RetestReason":null
        }
        """;

    private static void Reject(EligibilityResult result) =>
        TestAssert.True(!result.IsEligible && !string.IsNullOrWhiteSpace(result.Reason));

    private static void UnknownOffsetDoesNotBecomeZero()
    {
        var request = new ScanRequest(Guid.NewGuid(), OperatingMode.Office, new[] { 45d }, new[] { 1200 });
        TestAssert.True(request.OfficialOffset is null);
        Reject(OfficialOffsetGuard.Validate(Snapshot() with { Evidence = null }, request.Mode));
    }

    private static void ZeroIsKnownOnlyWithEvidence()
    {
        var current = Snapshot();
        TestAssert.Equal(0, current.Evidence!.CoreOffsetMHz);
        TestAssert.True(OfficialOffsetGuard.Validate(current, OperatingMode.Office).IsEligible);
        Reject(OfficialOffsetGuard.Validate(current with { Evidence = null }, OperatingMode.Office));
    }

    private static void EvidenceScopeRejectsWrongMode()
    {
        var evidence = Evidence(OperatingMode.Gaming);
        TestAssert.Throws<ArgumentException>(() => new ScanRequest(Guid.NewGuid(), OperatingMode.Office,
            new[] { 45d }, new[] { 1200 }, 0, evidence));
        Reject(OfficialOffsetGuard.Validate(Snapshot(OperatingMode.Gaming), OperatingMode.Office));
    }

    private static void V1ReadableButIneligible()
    {
        var old = JsonSerializer.Deserialize<RunReport>(LegacyV1Json)!;
        TestAssert.Equal(1, old.FormatVersion);
        TestAssert.Equal(RunStatus.Completed, old.Status);
        TestAssert.True(old.CpuRecommendation is not null && old.GpuRecommendation is not null);
        TestAssert.True(old.Request.OfficialOffset is null);
        Reject(RecommendationEligibility.Validate(old, OperatingMode.Office, TestData.Identity, TestData.Versions, "fixture-interface-v1"));
        Reject(OfficialOffsetGuard.Matches(old, Snapshot()));
    }

    private static void V2RoundTripKeepsEvidence()
    {
        var report = TestData.Report();
        var json = JsonSerializer.Serialize(report);
        var loaded = JsonSerializer.Deserialize<RunReport>(json)!;
        TestAssert.Equal(2, RunReport.CurrentFormatVersion);
        TestAssert.Equal(2, loaded.FormatVersion);
        TestAssert.Equal(report.Request.OfficialOffset, loaded.Request.OfficialOffset);
        TestAssert.True(OfficialOffsetGuard.Matches(loaded, Snapshot()).IsEligible);
        TestAssert.True(!json.Contains("SessionId") && !json.Contains("StateToken"));
        foreach (var type in new[] { typeof(OfficialOffsetEvidence), typeof(OfficialOffsetWriteResult) })
            foreach (var property in type.GetProperties())
                TestAssert.True(property.SetMethod is null);
        var write = new OfficialOffsetWrite(Guid.NewGuid(), Snapshot(), 10);
        TestAssert.Equal(write, JsonSerializer.Deserialize<OfficialOffsetWrite>(JsonSerializer.Serialize(write))!);
    }

    private static void SameOffsetDifferentProfileRejected()
    {
        var current = Snapshot();
        Reject(OfficialOffsetGuard.Matches(TestData.Report(), current with { Evidence = Evidence(profile: "fixture-only-other-profile") }));
    }

    private static async Task OldSessionCannotAuthorizeWrite()
    {
        var old = Snapshot();
        await using var session = new FakeOfficialOffsetSession
        {
            Current = old with { SessionId = "fixture-new-session", StateToken = "fixture-new-state" }
        };
        TestAssert.True(OfficialOffsetGuard.Matches(TestData.Report(), session.Current).IsEligible);
        var result = await session.SaveAsync(new(Guid.NewGuid(), old, 10), default);
        TestAssert.Equal(ControlStatus.Conflict, result.Status);
        TestAssert.Equal(OffsetConfirmation.Unknown, result.Saved);
        TestAssert.Equal(0, session.Writes);
        TestAssert.Equal(0, session.Current.Evidence!.CoreOffsetMHz);
    }

    private static void EvidenceRejectsUnknownIdentityAndUndefinedMode()
    {
        TestAssert.Throws<ArgumentException>(() => Evidence((OperatingMode)999));
        foreach (var invalid in new string[] { null!, "", " ", "unknown", "UNKNOWN" })
        {
            TestAssert.Throws<ArgumentException>(() => Evidence(profile: invalid));
            TestAssert.Throws<ArgumentException>(() => Evidence(source: invalid));
            TestAssert.Throws<ArgumentException>(() => Evidence(protocol: invalid));
        }
    }

    private static void EvidenceDoesNotGuessOffsetRange()
    {
        foreach (var offset in new[] { int.MinValue, -500, 0, 500, int.MaxValue })
            TestAssert.Equal(offset, Evidence(offset: offset).CoreOffsetMHz);
        var large = Snapshot(offset: 500) with { MinimumMHz = 400, MaximumMHz = 600 };
        TestAssert.True(OfficialOffsetGuard.Validate(large, OperatingMode.Office).IsEligible);
    }

    private static void RequestRejectsEvidenceOffsetMismatch()
    {
        TestAssert.Throws<ArgumentException>(() => new ScanRequest(Guid.NewGuid(), OperatingMode.Office,
            new[] { 45d }, new[] { 1200 }, 10, Evidence(offset: 20)));
        var request = new ScanRequest(Guid.NewGuid(), OperatingMode.Office, new[] { 45d }, new[] { 1200 }, -50);
        TestAssert.Equal(-50, request.CoreOffsetMHz);
        TestAssert.True(request.OfficialOffset is null);
    }

    private static void SnapshotRequiresConfirmedRuntimeState()
    {
        var current = Snapshot();
        foreach (var invalid in new[]
        {
            current with { Evidence = null }, current with { ActualMode = null },
            current with { ActualMode = (OperatingMode)999 }, current with { SessionId = null },
            current with { SessionId = "" }, current with { SessionId = "unknown" },
            current with { StateToken = null }, current with { StateToken = " " },
            current with { StateToken = "UNKNOWN" }, current with { IsFresh = false },
            current with { ConcurrencyVerified = false }, current with { MinimumMHz = null },
            current with { MaximumMHz = null }, current with { MinimumMHz = 201 },
            current with { MinimumMHz = 1 }, current with { MaximumMHz = -1 }
        }) Reject(OfficialOffsetGuard.Validate(invalid, OperatingMode.Office));
        Reject(OfficialOffsetGuard.Validate(current, (OperatingMode)999));
        TestAssert.True(OfficialOffsetGuard.Validate(current with { MinimumMHz = 0, MaximumMHz = 0 }, OperatingMode.Office).IsEligible);
    }

    private static async Task NonActiveSnapshotCanBeSavedWithoutModeSwitch()
    {
        await using var session = new FakeOfficialOffsetSession { Current = Snapshot() with { ActualMode = OperatingMode.Turbo } };
        TestAssert.True(OfficialOffsetGuard.Validate(session.Current, OperatingMode.Office).IsEligible);
        var changes = new List<OfficialOffsetChange>();
        session.Changed += changes.Add;
        var result = await session.SaveAsync(new(Guid.NewGuid(), session.Current, 10), default);
        TestAssert.Equal(ControlStatus.Success, result.Status);
        TestAssert.Equal(OffsetConfirmation.Confirmed, result.Saved);
        TestAssert.Equal(OffsetConfirmation.NotApplicable, result.Applied);
        TestAssert.Equal(OperatingMode.Turbo, result.Readback!.ActualMode!.Value);
        TestAssert.Equal(10, result.Readback.Evidence!.CoreOffsetMHz);
        TestAssert.Equal(1, changes.Count);
        TestAssert.Equal(OffsetChangeImpact.NonActiveSavedOnly, changes[0].Impact);
    }

    private static void MatchesChecksSourceProtocolModeAndOffset()
    {
        var report = TestData.Report();
        foreach (var evidence in new[]
        {
            Evidence(source: "fixture-other-source"), Evidence(protocol: "fixture-other-protocol"),
            Evidence(OperatingMode.Gaming), Evidence(offset: 1)
        }) Reject(OfficialOffsetGuard.Matches(report, Snapshot() with { Evidence = evidence }));
        Reject(OfficialOffsetGuard.Matches(report, Snapshot() with { IsFresh = false }));
    }

    private static void MatchesUsesNewRuntimeAuthorityNotHistoricalTokens()
    {
        var current = Snapshot() with { SessionId = "fixture-later-session", StateToken = "fixture-later-token" };
        TestAssert.True(OfficialOffsetGuard.Matches(TestData.Report(), current).IsEligible);
        Reject(OfficialOffsetGuard.Matches(TestData.Report(), current with { StateToken = null }));
    }

    private static void V2WithoutEvidenceIsOnlyAnEmptyUnstartedOrFailedReport()
    {
        var request = new ScanRequest(Guid.NewGuid(), OperatingMode.Office, new[] { 45d }, new[] { 1200 });
        foreach (var status in new[] { RunStatus.NotStarted, RunStatus.Failed })
        {
            var report = new RunReport(2, TestData.Identity, request, Array.Empty<MeasurementPoint>(), Array.Empty<MeasurementPoint>(),
                status, VerificationStatus.NotRun, null, null, new(VerificationStatus.NotRun, null, null), new(RecoveryStatus.NotAttempted));
            TestAssert.Equal(status, JsonSerializer.Deserialize<RunReport>(JsonSerializer.Serialize(report))!.Status);
            Reject(RecommendationEligibility.Validate(report, request.Mode, TestData.Identity, TestData.Versions, "fixture-interface-v1"));
            foreach (var kind in Enum.GetValues<BenchmarkKind>())
                TestAssert.Throws<ArgumentException>(() => new RunReport(2, TestData.Identity, request,
                    Array.Empty<MeasurementPoint>(), Array.Empty<MeasurementPoint>(), status, VerificationStatus.NotRun,
                    kind == BenchmarkKind.Cpu ? TestData.Point(request.RunId, kind) : null,
                    kind == BenchmarkKind.Gpu ? TestData.Point(request.RunId, kind) : null,
                    new(VerificationStatus.NotRun, null, null), new(RecoveryStatus.NotAttempted)));
        }
        foreach (var status in Enum.GetValues<RunStatus>().Except(new[] { RunStatus.NotStarted, RunStatus.Failed }))
            TestAssert.Throws<ArgumentException>(() => new RunReport(2, TestData.Identity, request,
                Array.Empty<MeasurementPoint>(), Array.Empty<MeasurementPoint>(), status, VerificationStatus.NotRun,
                null, null, new(VerificationStatus.NotRun, null, null), new(RecoveryStatus.NotAttempted)));
    }

    private static void SuccessRequiresConfirmedSaveAndMatchingApplication()
    {
        var active = new OfficialOffsetWriteResult(ControlStatus.Success, OffsetConfirmation.Confirmed,
            OffsetConfirmation.Confirmed, Snapshot(), null);
        var nonActive = new OfficialOffsetWriteResult(ControlStatus.Success, OffsetConfirmation.Confirmed,
            OffsetConfirmation.NotApplicable, Snapshot() with { ActualMode = OperatingMode.Gaming }, null);
        TestAssert.Equal(ControlStatus.Success, active.Status);
        TestAssert.Equal(OffsetConfirmation.NotApplicable, nonActive.Applied);
        foreach (var result in new[] { active, nonActive })
        {
            var copy = JsonSerializer.Deserialize<OfficialOffsetWriteResult>(JsonSerializer.Serialize(result))!;
            TestAssert.Equal(result, copy);
        }
    }

    private static void ConfirmationRejectsContradictions()
    {
        var current = Snapshot();
        TestAssert.Throws<ArgumentException>(() => new OfficialOffsetWriteResult(ControlStatus.Failed,
            OffsetConfirmation.NotApplicable, OffsetConfirmation.Unknown, null, "fixture failed"));
        foreach (var saved in new[] { OffsetConfirmation.Unknown, OffsetConfirmation.NotApplicable })
            TestAssert.Throws<ArgumentException>(() => new OfficialOffsetWriteResult(ControlStatus.Success, saved,
                OffsetConfirmation.Confirmed, current, null));
        foreach (var applied in new[] { OffsetConfirmation.Unknown, OffsetConfirmation.NotApplicable })
            TestAssert.Throws<ArgumentException>(() => new OfficialOffsetWriteResult(ControlStatus.Success,
                OffsetConfirmation.Confirmed, applied, current, null));
        TestAssert.Throws<ArgumentException>(() => new OfficialOffsetWriteResult(ControlStatus.Success,
            OffsetConfirmation.Confirmed, OffsetConfirmation.Confirmed, current with { ActualMode = OperatingMode.Gaming }, null));
        foreach (var readback in new OfficialOffsetSnapshot?[] { null, current with { Evidence = null }, current with { IsFresh = false } })
            TestAssert.Throws<ArgumentException>(() => new OfficialOffsetWriteResult(ControlStatus.Success,
                OffsetConfirmation.Confirmed, OffsetConfirmation.Confirmed, readback, null));
        TestAssert.Throws<ArgumentException>(() => new OfficialOffsetWriteResult(ControlStatus.Success,
            OffsetConfirmation.Confirmed, OffsetConfirmation.Confirmed, current, "fixture contradiction"));
        foreach (var readback in new OfficialOffsetSnapshot?[] { null, current, current with { ActualMode = null }, current with { IsFresh = false } })
            TestAssert.Throws<ArgumentException>(() => new OfficialOffsetWriteResult(ControlStatus.Failed,
                OffsetConfirmation.Confirmed, OffsetConfirmation.NotApplicable, readback, "fixture failed"));
        TestAssert.Throws<ArgumentException>(() => new OfficialOffsetWriteResult((ControlStatus)999,
            OffsetConfirmation.Unknown, OffsetConfirmation.Unknown, null, "fixture invalid enum"));
        TestAssert.Throws<ArgumentException>(() => new OfficialOffsetWriteResult(ControlStatus.Failed,
            (OffsetConfirmation)999, OffsetConfirmation.Unknown, null, "fixture invalid enum"));
        TestAssert.Throws<ArgumentException>(() => new OfficialOffsetWriteResult(ControlStatus.Failed,
            OffsetConfirmation.Unknown, (OffsetConfirmation)999, null, "fixture invalid enum"));
    }

    private static void FailureRetainsConfirmedPartialSave()
    {
        var result = new OfficialOffsetWriteResult(ControlStatus.Failed, OffsetConfirmation.Confirmed,
            OffsetConfirmation.Unknown, null, "fixture saved; application confirmation failed");
        TestAssert.Equal(ControlStatus.Failed, result.Status);
        TestAssert.Equal(OffsetConfirmation.Confirmed, result.Saved);
        TestAssert.Equal(OffsetConfirmation.Unknown, result.Applied);
        TestAssert.True(result.Reason is not null);
        var nonActive = new OfficialOffsetWriteResult(ControlStatus.Failed, OffsetConfirmation.Confirmed,
            OffsetConfirmation.NotApplicable, Snapshot() with { ActualMode = OperatingMode.Turbo }, "fixture notification failed");
        TestAssert.Equal(OffsetConfirmation.Confirmed, nonActive.Saved);
    }

    private static async Task FakeSaveChecksOperationTokenAndScopeAtBoundary()
    {
        await using var session = new FakeOfficialOffsetSession();
        var current = session.Current;
        var missingId = await session.SaveAsync(new(Guid.Empty, current, 10), default);
        TestAssert.Equal(ControlStatus.Failed, missingId.Status);
        foreach (var expected in new[]
        {
            current with { StateToken = "fixture-old-token" }, current with { SessionId = "fixture-old-session" },
            current with { Evidence = Evidence(profile: "fixture-other-profile") },
            current with { Evidence = Evidence(source: "fixture-other-source") },
            current with { Evidence = Evidence(protocol: "fixture-other-protocol") },
            current with { Evidence = Evidence(OperatingMode.Gaming) }, current with { Evidence = Evidence(offset: 1) }
        })
        {
            var result = await session.SaveAsync(new(Guid.NewGuid(), expected, 10), default);
            TestAssert.Equal(ControlStatus.Conflict, result.Status);
            TestAssert.Equal(OffsetConfirmation.Unknown, result.Saved);
        }
        foreach (var offset in new[] { -201, 201 })
            TestAssert.Equal(ControlStatus.Failed, (await session.SaveAsync(new(Guid.NewGuid(), current, offset), default)).Status);
        TestAssert.Equal(0, session.Writes);
        TestAssert.Equal(current, session.Current);
    }

    private static async Task FakeReadHasNoWriteOrNotificationSideEffects()
    {
        await using var session = new FakeOfficialOffsetSession();
        var before = session.Current;
        var changes = 0;
        session.Changed += _ => changes++;
        for (var i = 0; i < 2; i++)
        {
            var read = await session.ReadAsync(OperatingMode.Office, default);
            TestAssert.Equal(ControlStatus.Success, read.Status);
            TestAssert.True(ReferenceEquals(before, read.Value));
        }
        var wrongMode = await session.ReadAsync(OperatingMode.Gaming, default);
        TestAssert.Equal(ControlStatus.Unavailable, wrongMode.Status);
        TestAssert.True(wrongMode.Value is null);
        TestAssert.True(ReferenceEquals(before, session.Current));
        TestAssert.Equal(0, session.Writes);
        TestAssert.Equal(0, changes);
    }

    private static async Task FakeActiveSaveReportsConfirmedReadbackAndChange()
    {
        await using var session = new FakeOfficialOffsetSession();
        var changes = new List<OfficialOffsetChange>();
        session.Changed += changes.Add;
        var read = await session.ReadAsync(OperatingMode.Office, default);
        TestAssert.Equal(ControlStatus.Success, read.Status);
        var result = await session.SaveAsync(new(Guid.NewGuid(), read.Value!, 10), default);
        TestAssert.Equal(ControlStatus.Success, result.Status);
        TestAssert.Equal(OffsetConfirmation.Confirmed, result.Saved);
        TestAssert.Equal(OffsetConfirmation.Confirmed, result.Applied);
        TestAssert.Equal(10, result.Readback!.Evidence!.CoreOffsetMHz);
        TestAssert.True(result.Readback.StateToken != read.Value!.StateToken);
        TestAssert.Equal(1, session.Writes);
        TestAssert.Equal(1, changes.Count);
        TestAssert.Equal(OffsetChangeImpact.ActiveStateChanged, changes[0].Impact);
        TestAssert.Equal(OperatingMode.Office, changes[0].Mode!.Value);
        TestAssert.Equal(session.Current.SessionId, changes[0].SessionId);
        TestAssert.Equal(1L, changes[0].Sequence);
    }

    private static async Task UnavailableNeverInventsOffsetOrSaveSuccess()
    {
        await using IOfficialOffsetSession session = new UnavailableOfficialOffsetSession();
        var changes = 0;
        session.Changed += _ => changes++;
        foreach (var mode in Enum.GetValues<OperatingMode>())
        {
            var read = await session.ReadAsync(mode, default);
            TestAssert.Equal(ControlStatus.Unavailable, read.Status);
            TestAssert.True(read.Value is null && !string.IsNullOrWhiteSpace(read.Reason));
            var write = await session.SaveAsync(new(Guid.NewGuid(), Snapshot(mode), 10), default);
            TestAssert.Equal(ControlStatus.Unavailable, write.Status);
            TestAssert.Equal(OffsetConfirmation.Unknown, write.Saved);
            TestAssert.Equal(OffsetConfirmation.Unknown, write.Applied);
            TestAssert.True(write.Readback is null && !string.IsNullOrWhiteSpace(write.Reason));
        }
        TestAssert.Equal(0, changes);
    }
}