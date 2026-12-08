using System.Globalization;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.Json.Serialization.Metadata;
using PerformanceTuner.App;
using PerformanceTuner.Core;

namespace PerformanceTuner.GpuCalibration;

internal sealed record GpuStageContext(Guid RunId, OperatingMode OperatingMode, int? RequestedClockMHz,
    string Stage, int MeasurementIndex)
{
    internal const string CaptureFlag = "--capture-gpu-stage";
    internal const string ReadFlag = "--read-gpu-stage";
    internal const string CaptureUsage = CaptureFlag + " --run-id <guid> --mode <Office|Gaming|Turbo>"
        + " --gpu-clock-mhz <positive-int> --stage <scan|candidate-retest|combined-validation|paired-measurement> --measurement-index <positive-int>";
    internal const string ReadUsage = ReadFlag + " --result <absolute-json> --output <absolute-markdown>";

    internal static GpuStageContext? Parse(string[] args)
    {
        if (args is not [CaptureFlag, "--run-id", var run, "--mode", var mode, "--gpu-clock-mhz", var clock,
            "--stage", var stage, "--measurement-index", var index]
            || !Guid.TryParseExact(run, "D", out var runId) || runId == Guid.Empty
            || mode is not (nameof(OperatingMode.Office) or nameof(OperatingMode.Gaming) or nameof(OperatingMode.Turbo))
            || !int.TryParse(clock, NumberStyles.None, CultureInfo.InvariantCulture, out var mhz) || mhz <= 0
            || !IsStage(stage)
            || !int.TryParse(index, NumberStyles.None, CultureInfo.InvariantCulture, out var measurementIndex)
            || measurementIndex <= 0)
            return null;

        return new(runId, Enum.Parse<OperatingMode>(mode), mhz, stage, measurementIndex);
    }

    internal static bool IsStage(string? stage) => stage is "scan" or "candidate-retest" or "combined-validation" or "paired-measurement";
}

internal sealed record GpuUnverifiedWindow(EmiCpuPowerWindow Cpu, NvmlGpuSample Gpu, int CompletedBatches, double ScoredSeconds);

internal sealed record GpuStageRecord(int FormatVersion, Guid CaptureId, GpuStageContext Context, bool Cancelled,
    CalibrationTrace Trace, bool ControlVerified, bool FormalEligible, double? ActualAverageClockMHz,
    [property: JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)] GpuUnverifiedWindow? UnverifiedWindow = null)
{
    internal const int CurrentFormatVersion = 2;

    [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
    public GpuClockWindowEvidence? ClockEvidence { get; init; }

    internal static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
        RespectRequiredConstructorParameters = true,
        AllowDuplicateProperties = false,
        RespectNullableAnnotations = true,
        TypeInfoResolver = new DefaultJsonTypeInfoResolver
        {
            Modifiers =
            {
                static info =>
                {
                    if (info.Type == typeof(EmiCpuEnergyReading))
                        foreach (var property in info.Properties)
                            property.IsRequired = true;
                }
            }
        },
        UnmappedMemberHandling = JsonUnmappedMemberHandling.Disallow,
        Converters = { new JsonStringEnumConverter<OperatingMode>(allowIntegerValues: false) }
    };

    internal static string CheckPath(string path)
    {
        string full = JsonStore.NormalizeWritableWorkspacePath(path);
        if (Path.GetRelativePath(JsonStore.AllowedWorkspaceRoot, full).Contains(':'))
            throw new IOException("阶段路径不能包含 NTFS 数据流。");

        for (string? part = full; part is not null; part = Path.GetDirectoryName(part))
        {
            try
            {
                if (File.GetAttributes(part).HasFlag(FileAttributes.ReparsePoint))
                    throw new IOException($"阶段路径不能经过重解析点：{part}");
            }
            catch (FileNotFoundException) { }
            catch (DirectoryNotFoundException) { }
        }

        return full;
    }
}
