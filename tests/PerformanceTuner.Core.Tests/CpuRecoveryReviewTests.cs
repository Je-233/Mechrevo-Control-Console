using System.Text.Json;
using PerformanceTuner.App;

namespace PerformanceTuner.Core.Tests;

internal static class CpuRecoveryReviewTests
{
    public static IReadOnlyList<(string Name, Action Body)> Cases { get; } =
    [
        (nameof(RecoveryReviewPreservesFailureAndAllowsVerifiedHistory), ControllerFixture.Case(RecoveryReviewPreservesFailureAndAllowsVerifiedHistory)),
        (nameof(RecoveryReviewReadsPageFirmwarePageWithoutWrites), RecoveryReviewReadsPageFirmwarePageWithoutWrites),
        (nameof(RecoveryReviewRejectsWrongValuesWindowFailureAndCancellation), RecoveryReviewRejectsWrongValuesWindowFailureAndCancellation),
        (nameof(RecoveryReviewChangedOriginalsInvalidateReceipt), ControllerFixture.Case(RecoveryReviewChangedOriginalsInvalidateReceipt)),
        (nameof(RecoveryReviewChangedCpuStillShowsOriginalFailure), ControllerFixture.Case(RecoveryReviewChangedCpuStillShowsOriginalFailure)),
        (nameof(RecoveryReviewRejectsDamagedOrForeignReceipt), ControllerFixture.Case(RecoveryReviewRejectsDamagedOrForeignReceipt)),
        (nameof(RecoveryReviewDoesNotClearAnotherRun), ControllerFixture.Case(RecoveryReviewDoesNotClearAnotherRun)),
        (nameof(RecoveryReviewRejectsIneligibleOrMismatchedOriginals), ControllerFixture.Case(RecoveryReviewRejectsIneligibleOrMismatchedOriginals)),
        (nameof(RecoveryReviewReportsUnwritableAttemptDirectory), ControllerFixture.Case(RecoveryReviewReportsUnwritableAttemptDirectory)),
        (nameof(RecoveryReviewUacDenialRecordedAsCancellation), ControllerFixture.Case(RecoveryReviewUacDenialRecordedAsCancellation)),
        (nameof(RecoveryReviewCancellationAndSaveFailureKeepBlock), ControllerFixture.Case(RecoveryReviewCancellationAndSaveFailureKeepBlock)),
        (nameof(RecoveryReviewSourceChangesDuringReadPreventReceipt), ControllerFixture.Case(RecoveryReviewSourceChangesDuringReadPreventReceipt)),
        (nameof(RecoveryReviewFailedAttemptCannotUseOlderReceipt), ControllerFixture.Case(RecoveryReviewFailedAttemptCannotUseOlderReceipt))
    ];

    private static void RecoveryReviewReadsPageFirmwarePageWithoutWrites()
    {
        var order = new List<string>();
        var request = new CpuRecoveryReviewRequest(Guid.NewGuid(), Guid.NewGuid(), new('A', 64), new('B', 64), new(80, 80, 165));
        var attempt = CpuRecoveryReview.Capture(request,
            () => { order.Add("page"); return new("Profile-1-controls", new(80, 80, 165)); },
            () => { order.Add("firmware"); return new(80, 80, 165); }, CancellationToken.None);
        TestAssert.True(order.SequenceEqual(["page", "firmware", "page"]) && CpuRecoveryReview.Passed(attempt));
    }

    private static async Task RecoveryReviewPreservesFailureAndAllowsVerifiedHistory()
    {
        var f = await Fixture.Create();
        var combined = await File.ReadAllBytesAsync(f.Runner.ResultPath(f.Id));
        var cpu = await File.ReadAllBytesAsync(f.Cpu.Record!.ResultPath);
        TestAssert.True(await f.Runner.CheckRecoveryHistoryAsync(CancellationToken.None) is not null);
        var reviewed = await f.Runner.ReviewRecoveryAsync(f.Id, CancellationToken.None);
        TestAssert.True(reviewed.Passed && reviewed.CheckId != Guid.Empty && File.Exists(reviewed.ReceiptPath));
        var combinedAfter = await File.ReadAllBytesAsync(f.Runner.ResultPath(f.Id));
        var cpuAfter = await File.ReadAllBytesAsync(f.Cpu.Record.ResultPath);
        TestAssert.True(combined.SequenceEqual(combinedAfter));
        TestAssert.True(cpu.SequenceEqual(cpuAfter));
        var reopened = f.NewRunner();
        TestAssert.True(await reopened.CheckRecoveryHistoryAsync(CancellationToken.None) is null);
        var result = await reopened.ReadAsync(f.Id);
        TestAssert.True(result.Status == "failed" && result.Cpu!.Recovery.Status == RecoveryStatus.Failed && result.RecoveryBlocked);
        TestAssert.True(CpuGpuMeasurementText.Describe(result, reopened.ResultPath(f.Id)).Contains("复核"));
    }

    private static void RecoveryReviewRejectsWrongValuesWindowFailureAndCancellation()
    {
        foreach (string fault in new[] { "low-power", "ui", "firmware", "controls", "read-failure", "cancel-before", "cancel-firmware" })
        {
            var request = new CpuRecoveryReviewRequest(Guid.NewGuid(), Guid.NewGuid(), new('A', 64), new('B', 64), new(80, 80, 165));
            using var stop = new CancellationTokenSource();
            if (fault == "cancel-before") stop.Cancel();
            int pages = 0, firmware = 0;
            var attempt = CpuRecoveryReview.Capture(request, () =>
            {
                pages++;
                if (fault == "low-power") throw new InvalidOperationException("无法唯一识别游戏模式 - Profile-1");
                return new(fault == "controls" && pages == 2 ? "replaced-controls" : "Profile-1-controls", fault == "ui" ? new(75, 80, 165) : new(80, 80, 165));
            }, () =>
            {
                firmware++;
                if (fault == "read-failure") throw new IOException("firmware read/close failed");
                if (fault == "cancel-firmware") stop.Cancel();
                return fault == "firmware" ? new(75, 80, 165) : new(80, 80, 165);
            }, stop.Token);
            TestAssert.True(!CpuRecoveryReview.Passed(attempt));
            if (fault == "cancel-before") TestAssert.True(pages == 0 && firmware == 0 && attempt.Cancelled);
            if (fault == "cancel-firmware") TestAssert.True(pages == 1 && firmware == 1 && attempt.Cancelled);
            if (fault == "low-power") TestAssert.Equal(0, firmware);
        }
    }

    private static async Task RecoveryReviewChangedOriginalsInvalidateReceipt()
    {
        foreach (bool changeCpu in new[] { false, true })
        {
            var f = await Fixture.Create();
            TestAssert.True((await f.Runner.ReviewRecoveryAsync(f.Id, CancellationToken.None)).Passed);
            string path = changeCpu ? f.Cpu.Record!.ResultPath : f.Runner.ResultPath(f.Id);
            await File.AppendAllTextAsync(path, " ");
            TestAssert.True(await f.NewRunner().CheckRecoveryHistoryAsync(CancellationToken.None) is not null);
            TestAssert.True((await f.NewRunner().ReadAsync(f.Id)).RecoveryReview is null);
        }
    }

    private static async Task RecoveryReviewChangedCpuStillShowsOriginalFailure()
    {
        var f = await Fixture.Create();
        var original = await File.ReadAllTextAsync(f.Runner.ResultPath(f.Id));
        TestAssert.True((await f.Runner.ReviewRecoveryAsync(f.Id, CancellationToken.None)).Passed);
        await File.WriteAllTextAsync(f.Cpu.Record!.ResultPath, JsonSerializer.Serialize(f.Cpu with { Error = "changed CPU record" }));

        var reopened = f.NewRunner();
        var result = await reopened.ReadAsync(f.Id);
        TestAssert.True(result.Status == "failed" && result.RecoveryBlocked && result.RecoveryReview is null);
        TestAssert.Equal(f.Cpu.Error, result.Cpu?.Error);
        TestAssert.True((await reopened.CheckRecoveryHistoryAsync(CancellationToken.None))?.Contains(f.Id.ToString("D")) == true);
        TestAssert.Equal(original, await File.ReadAllTextAsync(reopened.ResultPath(f.Id)));
    }

    private static async Task RecoveryReviewRejectsDamagedOrForeignReceipt()
    {
        foreach (string fault in new[] { "corrupt", "run", "hash", "failed-attempt", "missing-attempt", "request" })
        {
            var f = await Fixture.Create();
            var reviewed = await f.Runner.ReviewRecoveryAsync(f.Id, CancellationToken.None);
            TestAssert.True(reviewed.Passed);
            if (fault == "corrupt") await File.WriteAllTextAsync(reviewed.ReceiptPath!, "{");
            else if (fault == "missing-attempt") File.Move(f.AttemptPath(reviewed.CheckId), f.AttemptPath(reviewed.CheckId) + ".saved");
            else if (fault == "request") await File.AppendAllTextAsync(Path.Combine(Path.GetDirectoryName(f.AttemptPath(reviewed.CheckId))!, "request.json"), " ");
            else
            {
                string path = fault == "failed-attempt" ? f.AttemptPath(reviewed.CheckId) : reviewed.ReceiptPath!;
                var json = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(path))!;
                if (fault == "run") json["Request"]!["RunId"] = Guid.NewGuid();
                if (fault == "hash") json["Request"]!["CpuSha256"] = new string('0', 64);
                if (fault == "failed-attempt") json["Error"] = "read failed";
                await File.WriteAllTextAsync(path, json.ToJsonString());
            }
            TestAssert.True(await f.NewRunner().CheckRecoveryHistoryAsync(CancellationToken.None) is not null);
        }
    }

    private static async Task RecoveryReviewDoesNotClearAnotherRun()
    {
        var f = await Fixture.Create();
        var second = Guid.NewGuid();
        var otherCpu = f.Cpu with { Record = f.Cpu.Record! with { RunId = second, ResultPath = Path.Combine(f.Root, $"game-pl1-{second:N}.json") } };
        var other = new CpuGpuMeasurementRunner((_, _) => Task.FromResult(otherCpu), (_, _) => throw new Exception(), f.Root);
        await other.RunAsync(second, _ => { }, CancellationToken.None);
        TestAssert.True((await f.Runner.ReviewRecoveryAsync(f.Id, CancellationToken.None)).Passed);
        TestAssert.True((await f.NewRunner().CheckRecoveryHistoryAsync(CancellationToken.None))!.Contains(second.ToString("D")));
    }

    private static async Task RecoveryReviewRejectsIneligibleOrMismatchedOriginals()
    {
        foreach (string fault in new[] { "running", "no-write", "before", "cpu-mismatch", "missing-run" })
        {
            var f = await Fixture.Create();
            int calls = 0;
            f.Review = (_, _) => { calls++; return Task.CompletedTask; };
            var json = System.Text.Json.Nodes.JsonNode.Parse(await File.ReadAllTextAsync(f.Runner.ResultPath(f.Id)))!;
            if (fault == "running") json["Result"]!["Status"] = "running";
            if (fault == "no-write") json["Result"]!["Cpu"]!["WriteAttempted"] = false;
            if (fault == "before") json["Result"]!["Cpu"]!["Record"]!["Observations"]![0]!["Firmware"]!["Pl1"] = 75;
            if (fault == "cpu-mismatch") await File.AppendAllTextAsync(f.Cpu.Record!.ResultPath, "broken");
            else await File.WriteAllTextAsync(f.Runner.ResultPath(f.Id), json.ToJsonString());
            var id = fault == "missing-run" ? Guid.NewGuid() : f.Id;
            string original = await File.ReadAllTextAsync(f.Runner.ResultPath(f.Id));
            string cpu = await File.ReadAllTextAsync(f.Cpu.Record!.ResultPath);
            var result = await f.Runner.ReviewRecoveryAsync(id, CancellationToken.None);
            TestAssert.True(!result.Passed && !result.Cancelled && result.ReceiptPath is null && !string.IsNullOrWhiteSpace(result.Error));
            TestAssert.True(result.RunId == id && result.CheckId != Guid.Empty && calls == 0);
            TestAssert.True(File.Exists(f.CompletionPath(result.CheckId)));
            TestAssert.Equal(result, JsonSerializer.Deserialize<CpuRecoveryReviewResult>(await File.ReadAllTextAsync(f.CompletionPath(result.CheckId))));
            TestAssert.True(!File.Exists(Path.Combine(f.Root, "outputs", "cpu-gpu", "recovery", $"{id:D}.json")));
            TestAssert.Equal(original, await File.ReadAllTextAsync(f.Runner.ResultPath(f.Id)));
            TestAssert.Equal(cpu, await File.ReadAllTextAsync(f.Cpu.Record.ResultPath));
        }
    }

    private static async Task RecoveryReviewReportsUnwritableAttemptDirectory()
    {
        var f = await Fixture.Create();
        int calls = 0;
        f.Review = (_, _) => { calls++; return Task.CompletedTask; };
        string occupied = Path.Combine(f.Root, "outputs", "cpu-gpu", "recovery-attempts");
        await File.WriteAllTextAsync(occupied, "existing file");
        var result = await f.Runner.ReviewRecoveryAsync(f.Id, CancellationToken.None);
        TestAssert.True(!result.Passed && result.ReceiptPath is null && result.CheckId != Guid.Empty && calls == 0);
        TestAssert.True(result.Error?.Contains("保存") == true);
        TestAssert.Equal("existing file", await File.ReadAllTextAsync(occupied));
        TestAssert.True(!File.Exists(Path.Combine(f.Root, "outputs", "cpu-gpu", "recovery", $"{f.Id:D}.json")));
    }

    private static async Task RecoveryReviewUacDenialRecordedAsCancellation()
    {
        var f = await Fixture.Create();
        f.Review = (_, _) => throw new System.ComponentModel.Win32Exception(1223, "simulated Windows error");
        var result = await f.Runner.ReviewRecoveryAsync(f.Id, CancellationToken.None);
        TestAssert.True(result.Cancelled && !result.Passed && result.ReceiptPath is null);
        TestAssert.True(result.Error?.Contains("取消") == true && result.Error.Contains("权限"));
        TestAssert.Equal(result, JsonSerializer.Deserialize<CpuRecoveryReviewResult>(await File.ReadAllTextAsync(f.CompletionPath(result.CheckId))));
        TestAssert.True((await f.NewRunner().CheckRecoveryHistoryAsync(CancellationToken.None))?.Contains(f.Id.ToString("D")) == true);
    }

    private static async Task RecoveryReviewCancellationAndSaveFailureKeepBlock()
    {
        foreach (string fault in new[] { "cancel", "helper-failure", "save" })
        {
            var f = await Fixture.Create();
            using var stop = new CancellationTokenSource();
            var review = f.Review!;
            f.Review = async (request, token) =>
            {
                if (fault == "helper-failure") throw new InvalidOperationException("UAC cancelled");
                await review(request, token);
                if (fault == "cancel") stop.Cancel();
                if (fault == "save") Directory.CreateDirectory(Path.Combine(f.Root, "outputs", "cpu-gpu", "recovery", $"{f.Id:D}.json"));
            };
            var result = await f.Runner.ReviewRecoveryAsync(f.Id, stop.Token);
            TestAssert.True(!result.Passed && result.ReceiptPath is null);
            TestAssert.Equal(fault == "cancel", result.Cancelled);
            TestAssert.True(await f.NewRunner().CheckRecoveryHistoryAsync(CancellationToken.None) is not null);
            TestAssert.Equal(result, JsonSerializer.Deserialize<CpuRecoveryReviewResult>(await File.ReadAllTextAsync(f.CompletionPath(result.CheckId))));
        }
    }

    private static async Task RecoveryReviewSourceChangesDuringReadPreventReceipt()
    {
        foreach (bool cpu in new[] { false, true })
        {
            var f = await Fixture.Create();
            var review = f.Review!;
            f.Review = async (request, token) =>
            {
                await review(request, token);
                await File.AppendAllTextAsync(cpu ? f.Cpu.Record!.ResultPath : f.Runner.ResultPath(f.Id), " ");
            };
            var result = await f.Runner.ReviewRecoveryAsync(f.Id, CancellationToken.None);
            TestAssert.True(!result.Passed && result.ReceiptPath is null);
            TestAssert.True(await f.NewRunner().CheckRecoveryHistoryAsync(CancellationToken.None) is not null);
        }
    }

    private static async Task RecoveryReviewFailedAttemptCannotUseOlderReceipt()
    {
        var f = await Fixture.Create();
        TestAssert.True((await f.Runner.ReviewRecoveryAsync(f.Id, CancellationToken.None)).Passed);
        f.Review = async (request, token) =>
        {
            var attempt = CpuRecoveryReview.Capture(request, () => new("new-controls", new(75, 80, 165)), () => new(75, 80, 165), token);
            await File.WriteAllTextAsync(f.AttemptPath(request.CheckId), JsonSerializer.Serialize(attempt));
        };
        TestAssert.True(!(await f.Runner.ReviewRecoveryAsync(f.Id, CancellationToken.None)).Passed);
        TestAssert.True(await f.NewRunner().CheckRecoveryHistoryAsync(CancellationToken.None) is not null);
    }

    internal sealed class Fixture
    {
        internal Guid Id = Guid.NewGuid();
        internal string Root = Directory.CreateDirectory(Path.Combine(JsonStore.AllowedWorkspaceRoot, ".build", "rre", "review-tests", Guid.NewGuid().ToString("N"))).FullName;
        internal GamePl1Result Cpu = null!;
        internal CpuGpuMeasurementRunner Runner = null!;
        internal Func<CpuRecoveryReviewRequest, CancellationToken, Task>? Review;
        internal CpuGpuMeasurementRunner NewRunner() => new((_, _) => Task.FromResult(Cpu),
            (_, _) => throw new Exception("review must never run GPU"), Root, (request, token) => Review!(request, token));
        internal string AttemptPath(Guid check) => Path.Combine(Root, "outputs", "cpu-gpu", "recovery-attempts", check.ToString("D"), "result.json");
        internal string CompletionPath(Guid check) => Path.Combine(Path.GetDirectoryName(AttemptPath(check))!, "completion.json");
        internal static async Task<Fixture> Create()
        {
            var f = new Fixture();
            var good = CpuGpuMeasurementTests.CompleteCpu(f.Id);
            f.Cpu = good with { Recovery = new(RecoveryStatus.Failed, "firmware unresolved"), Error = "old failure",
                Record = good.Record! with { ResultPath = Path.Combine(f.Root, $"game-pl1-{f.Id:N}.json") } };
            await File.WriteAllTextAsync(f.Cpu.Record!.ResultPath, JsonSerializer.Serialize(f.Cpu));
            f.Review = async (request, token) =>
            {
                var attempt = CpuRecoveryReview.Capture(request, () => new("new-Profile-1-controls", new(80, 80, 165)),
                    () => new(80, 80, 165), token);
                await File.WriteAllTextAsync(f.AttemptPath(request.CheckId), JsonSerializer.Serialize(attempt));
            };
            f.Runner = f.NewRunner();
            await f.Runner.RunAsync(f.Id, _ => { }, CancellationToken.None);
            return f;
        }
    }
}
