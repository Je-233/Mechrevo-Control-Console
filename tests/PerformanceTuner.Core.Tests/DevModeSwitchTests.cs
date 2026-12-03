using PerformanceTuner.App;

namespace PerformanceTuner.Core.Tests;

internal static class DevModeSwitchTests
{
    private const string OfficeResult = """{"schemaVersion":1,"code":"verified","requestSent":true,"serviceMode":0,"firmwareMode":0}""";

    internal static IEnumerable<(string Name, Action Body)> Cases => new (string, Action)[]
    {
        (nameof(DevModeSwitchVerifiedModesKeepOfficialNumbering), DevModeSwitchVerifiedModesKeepOfficialNumbering),
        (nameof(DevModeSwitchVerificationRequiresEveryConfirmation), DevModeSwitchVerificationRequiresEveryConfirmation),
        (nameof(DevModeSwitchRejectsInvalidShapes), DevModeSwitchRejectsInvalidShapes),
        (nameof(DevModeSwitchRejectsCoercedFields), DevModeSwitchRejectsCoercedFields),
        (nameof(DevModeSwitchRejectsFalseVerification), DevModeSwitchRejectsFalseVerification),
        (nameof(DevModeSwitchNonzeroExitCannotVerify), DevModeSwitchNonzeroExitCannotVerify),
        (nameof(DevModeSwitchKnownErrorsRemainUnverified), DevModeSwitchKnownErrorsRemainUnverified),
        (nameof(DevModeSwitchSecretTextIsNeverExposed), DevModeSwitchSecretTextIsNeverExposed),
        (nameof(DevModeSwitchArgumentsKeepModeAndPathsSeparate), DevModeSwitchArgumentsKeepModeAndPathsSeparate),
        (nameof(DevModeSwitchAcceptsInstalledPowerShellOutsideWorkspace), DevModeSwitchAcceptsInstalledPowerShellOutsideWorkspace),
        (nameof(DevModeSwitchInvalidPathsReturnUnconfigured), DevModeSwitchInvalidPathsReturnUnconfigured),
        (nameof(DevModeSwitchEnvironmentDistinguishesAbsentAndInvalid), DevModeSwitchEnvironmentDistinguishesAbsentAndInvalid),
        (nameof(DevModeSwitchTimeoutRemainsUnconfirmed), DevModeSwitchTimeoutRemainsUnconfirmed),
        (nameof(DevModeSwitchRequiresOneJsonLine), DevModeSwitchRequiresOneJsonLine),
        (nameof(DevModeSwitchFailureDoesNotReuseSuccess), DevModeSwitchFailureDoesNotReuseSuccess),
        (nameof(DevModeSwitchMissingFilesRemainUnconfigured), DevModeSwitchMissingFilesRemainUnconfigured)
    };

    private static void DevModeSwitchVerifiedModesKeepOfficialNumbering()
    {
        var cases = new[] { (0, OperatingMode.Office), (1, OperatingMode.Gaming), (2, OperatingMode.Turbo) };
        foreach (var (number, mode) in cases)
        {
            var json = OfficeResult.Replace("\"serviceMode\":0", $"\"serviceMode\":{number}")
                .Replace("\"firmwareMode\":0", $"\"firmwareMode\":{number}");
            var result = DevModeSwitchClient.ParseResult(json, 0, mode);
            TestAssert.Equal("verified", result.Code);
            TestAssert.Equal<OperatingMode?>(mode, result.ServiceMode);
            TestAssert.Equal<OperatingMode?>(mode, result.FirmwareMode);
            TestAssert.True(result.RequestSent && result.IsVerifiedFor(mode));
            TestAssert.True(!result.IsVerifiedFor(mode == OperatingMode.Office ? OperatingMode.Gaming : OperatingMode.Office));
        }
    }

    private static void DevModeSwitchVerificationRequiresEveryConfirmation()
    {
        var verified = new DevModeSwitchResult(true, OperatingMode.Office, OperatingMode.Office, "verified");
        TestAssert.True(verified.IsVerifiedFor(OperatingMode.Office));
        foreach (var result in new[]
        {
            verified with { RequestSent = false }, verified with { Code = "timeout" },
            verified with { ServiceMode = null }, verified with { FirmwareMode = null },
            verified with { ServiceMode = OperatingMode.Gaming }, verified with { FirmwareMode = OperatingMode.Turbo }
        }) TestAssert.True(!result.IsVerifiedFor(OperatingMode.Office));
    }

    private static void DevModeSwitchRequiresOneJsonLine()
    {
        foreach (var json in new[] { OfficeResult, OfficeResult + "\n", OfficeResult + "\r\n",
            "  " + OfficeResult + "  \r\n",
            """{"firmwareMode":0,"requestSent":true,"code":"verified","serviceMode":0,"schemaVersion":1}""" })
            TestAssert.True(DevModeSwitchClient.ParseResult(json, 0, OperatingMode.Office).IsVerifiedFor(OperatingMode.Office));
        foreach (var json in new[] { "\n" + OfficeResult, OfficeResult + "\n\n", OfficeResult + "\n" + OfficeResult,
            OfficeResult.Replace(",", ",\n"), "diagnostic\n" + OfficeResult, OfficeResult + "\nerror" })
            TestAssert.Equal("protocol_error", DevModeSwitchClient.ParseResult(json, 0, OperatingMode.Office).Code);
    }

    private static void DevModeSwitchFailureDoesNotReuseSuccess()
    {
        TestAssert.True(DevModeSwitchClient.ParseResult(OfficeResult, 0, OperatingMode.Office).IsVerifiedFor(OperatingMode.Office));
        foreach (var result in new[]
        {
            DevModeSwitchClient.ParseResult("broken-json", 0, OperatingMode.Office),
            DevModeSwitchClient.ParseResult(OfficeResult, 1, OperatingMode.Office),
            DevModeSwitchClient.ParseResult(
                """{"schemaVersion":1,"code":"timeout","requestSent":true,"serviceMode":null,"firmwareMode":null}""", 1, OperatingMode.Office)
        })
        {
            TestAssert.True(result.RequestSent && !result.IsVerifiedFor(OperatingMode.Office));
            TestAssert.True(result.ServiceMode is null && result.FirmwareMode is null);
            TestAssert.True(result.Message.Contains("未确认", StringComparison.Ordinal));
        }
    }

    private static void DevModeSwitchMissingFilesRemainUnconfigured()
    {
        var root = TestData.WorkspacePath(Path.Combine(".test-data", "dev-mode-switch", Guid.NewGuid().ToString("N")));
        var executable = Path.Combine(root, ".tools", "pwsh.exe");
        var helper = Path.Combine(root, ".tools", "ui-check", "gcu-mode-switch", "Invoke-DevGcuMode.ps1");
        var result = new DevModeSwitchClient(executable, helper).SwitchAsync(OperatingMode.Office).GetAwaiter().GetResult();
        TestAssert.Equal("unconfigured", result.Code);
        TestAssert.True(!result.RequestSent && result.ServiceMode is null && result.FirmwareMode is null);
        TestAssert.True(!result.Message.Contains(root, StringComparison.Ordinal));
    }

    private static void DevModeSwitchRejectsInvalidShapes()
    {
        foreach (var json in new[]
        {
            "", " ", "{", "null", "[]", "true", "{}", OfficeResult + OfficeResult,
            OfficeResult.Replace("\"schemaVersion\":1,", ""),
            OfficeResult.Replace("\"code\":\"verified\",", ""),
            OfficeResult.Replace("\"requestSent\":true,", ""),
            OfficeResult.Replace("\"serviceMode\":0,", ""),
            OfficeResult.Replace(",\"firmwareMode\":0", ""),
            OfficeResult.Replace("}", ",\"extra\":0}"),
            OfficeResult.Replace("\"firmwareMode\":0", "\"serviceMode\":0"),
            OfficeResult.Replace("}", ",\"requestSent\":false}")
        }) TestAssert.Equal("protocol_error", DevModeSwitchClient.ParseResult(json, 0, OperatingMode.Office).Code);
    }

    private static void DevModeSwitchRejectsCoercedFields()
    {
        foreach (var (field, oldValue, invalidValues) in new[]
        {
            ("schemaVersion", "1", new[] { "true", "\"1\"", "1.0", "1e0", "0", "2", "null" }),
            ("code", "\"verified\"", new[] { "true", "0", "null", "{}", "\"VERIFIED\"", "\"unknown\"" }),
            ("requestSent", "true", new[] { "1", "0", "\"true\"", "null", "[]" }),
            ("serviceMode", "0", new[] { "true", "false", "\"0\"", "0.0", "0e0", "-1", "3", "2147483648", "{}" }),
            ("firmwareMode", "0", new[] { "true", "false", "\"0\"", "0.0", "0e0", "-1", "3", "2147483648", "[]" })
        })
        foreach (var value in invalidValues)
        {
            var json = OfficeResult.Replace($"\"{field}\":{oldValue}", $"\"{field}\":{value}");
            TestAssert.Equal("protocol_error", DevModeSwitchClient.ParseResult(json, 0, OperatingMode.Office).Code);
        }
    }

    private static void DevModeSwitchRejectsFalseVerification()
    {
        foreach (var json in new[]
        {
            OfficeResult.Replace("true", "false"),
            OfficeResult.Replace("\"serviceMode\":0", "\"serviceMode\":1"),
            OfficeResult.Replace("\"firmwareMode\":0", "\"firmwareMode\":2"),
            OfficeResult.Replace("\"serviceMode\":0", "\"serviceMode\":null"),
            OfficeResult.Replace("\"firmwareMode\":0", "\"firmwareMode\":null")
        })
        {
            var result = DevModeSwitchClient.ParseResult(json, 0, OperatingMode.Office);
            TestAssert.Equal("state_mismatch", result.Code);
            TestAssert.True(!result.IsVerifiedFor(OperatingMode.Office));
        }
        TestAssert.Equal("state_mismatch", DevModeSwitchClient.ParseResult(OfficeResult, 0, OperatingMode.Gaming).Code);
    }

    private static void DevModeSwitchNonzeroExitCannotVerify()
    {
        foreach (var exitCode in new[] { 1, -1, 5 })
        {
            var result = DevModeSwitchClient.ParseResult(OfficeResult, exitCode, OperatingMode.Office);
            TestAssert.Equal("protocol_error", result.Code);
            TestAssert.True(result.RequestSent && !result.IsVerifiedFor(OperatingMode.Office));
        }
        var denied = DevModeSwitchClient.ParseResult(
            """{"schemaVersion":1,"code":"requires_admin","requestSent":false,"serviceMode":null,"firmwareMode":null}""", 1, OperatingMode.Office);
        TestAssert.Equal("requires_admin", denied.Code);
        TestAssert.True(!denied.RequestSent);
    }

    private static void DevModeSwitchKnownErrorsRemainUnverified()
    {
        foreach (var code in new[]
        {
            "unconfigured", "requires_admin", "official_ui_open", "client_conflict", "source_mismatch", "branch_mismatch",
            "service_unavailable", "authentication_failed", "protocol_error", "timeout", "hardware_read_failed", "state_mismatch", "unexpected_error"
        })
        {
            var result = DevModeSwitchClient.ParseResult(OfficeResult.Replace("verified", code), 0, OperatingMode.Office);
            TestAssert.Equal(code, result.Code);
            TestAssert.True(!result.IsVerifiedFor(OperatingMode.Office));
            TestAssert.True(!string.IsNullOrWhiteSpace(result.Message));
        }
    }

    private static void DevModeSwitchSecretTextIsNeverExposed()
    {
        const string secret = "sensitive-test-marker";
        foreach (var json in new[]
        {
            secret, OfficeResult + secret, OfficeResult.Replace("verified", secret),
            OfficeResult.Replace("}", $",\"message\":\"{secret}\"}}"),
            OfficeResult.Replace("\"serviceMode\":0", $"\"serviceMode\":\"{secret}\"")
        })
        {
            var result = DevModeSwitchClient.ParseResult(json, 0, OperatingMode.Office);
            TestAssert.Equal("protocol_error", result.Code);
            TestAssert.True(!result.ToString().Contains(secret, StringComparison.Ordinal));
            TestAssert.True(!result.Message.Contains(secret, StringComparison.Ordinal));
            TestAssert.True(result.ServiceMode is null && result.FirmwareMode is null);
        }
        TestAssert.True(!new DevModeSwitchResult(true, null, null, secret).Message.Contains(secret, StringComparison.Ordinal));
    }

    private static void DevModeSwitchArgumentsKeepModeAndPathsSeparate()
    {
        var root = TestData.WorkspacePath(".");
        var executable = Path.Combine(root, ".tools", "PowerShell path", "pwsh.exe");
        var helper = Path.Combine(root, ".tools", "ui-check", "gcu-mode-switch", "Invoke;Dev 模式.ps1");
        var client = new DevModeSwitchClient(executable, helper);
        foreach (var (mode, argument) in new[] { (OperatingMode.Office, "Office"), (OperatingMode.Gaming, "Gaming"), (OperatingMode.Turbo, "Turbo") })
        {
            var info = client.CreateStartInfo(mode);
            TestAssert.True(info is not null);
            TestAssert.Equal(executable, info!.FileName);
            TestAssert.Equal(root, info.WorkingDirectory);
            TestAssert.True(!info.UseShellExecute && info.CreateNoWindow && info.RedirectStandardOutput && info.RedirectStandardError);
            TestAssert.Equal("", info.Arguments);
            TestAssert.True(info.ArgumentList.SequenceEqual(new[] { "-NoLogo", "-NoProfile", "-NonInteractive", "-File", helper, "-Mode", argument }));
        }
    }

    private static void DevModeSwitchAcceptsInstalledPowerShellOutsideWorkspace()
    {
        const string executable = @"C:\Program Files\PowerShell\7\pwsh.exe";
        var root = TestData.WorkspacePath(".");
        var helper = Path.Combine(root, ".tools", "ui-check", "gcu-mode-switch", "Invoke-DevGcuMode.ps1");
        var info = new DevModeSwitchClient(executable, helper).CreateStartInfo(OperatingMode.Office);
        TestAssert.True(info is not null);
        TestAssert.Equal(executable, info!.FileName);
        TestAssert.Equal(root, info.WorkingDirectory);
        TestAssert.True(!info.UseShellExecute && info.CreateNoWindow);
        TestAssert.True(info.ArgumentList.SequenceEqual(new[] { "-NoLogo", "-NoProfile", "-NonInteractive", "-File", helper, "-Mode", "Office" }));
    }

    private static void DevModeSwitchInvalidPathsReturnUnconfigured()
    {
        var root = TestData.WorkspacePath(".");
        var executable = Path.Combine(root, ".tools", "pwsh.exe");
        var helper = Path.Combine(root, ".tools", "ui-check", "gcu-mode-switch", "Invoke-DevGcuMode.ps1");
        foreach (var (powerShell, script) in new[]
        {
            ("", helper), (executable, ""), ("pwsh.exe", helper), (executable, "helper.ps1"),
            (executable + "\0", helper), (executable, helper + "\0"),
            (executable, Path.Combine(root, "helper.ps1")), (executable, helper + ".txt"),
            (executable + ".txt", helper),
            (executable, Path.Combine(root, ".tools", "ui-check", "wrong-folder", "helper.ps1"))
        }) TestAssert.True(new DevModeSwitchClient(powerShell, script).CreateStartInfo(OperatingMode.Office) is null);
        TestAssert.True(new DevModeSwitchClient(executable, helper).CreateStartInfo((OperatingMode)99) is null);
        var unconfigured = new DevModeSwitchClient("", "").SwitchAsync(OperatingMode.Office).GetAwaiter().GetResult();
        TestAssert.Equal("unconfigured", unconfigured.Code);
        TestAssert.True(!unconfigured.RequestSent && !unconfigured.IsVerifiedFor(OperatingMode.Office));
    }

    private static void DevModeSwitchEnvironmentDistinguishesAbsentAndInvalid()
    {
        const string powerShellVariable = "PERFORMANCE_TUNER_GCU_POWERSHELL";
        const string helperVariable = "PERFORMANCE_TUNER_GCU_HELPER";
        var originalPowerShell = Environment.GetEnvironmentVariable(powerShellVariable);
        var originalHelper = Environment.GetEnvironmentVariable(helperVariable);
        try
        {
            Environment.SetEnvironmentVariable(powerShellVariable, null);
            Environment.SetEnvironmentVariable(helperVariable, null);
            TestAssert.True(DevModeSwitchClient.FromEnvironment() is null);
            Environment.SetEnvironmentVariable(helperVariable, "invalid-helper-path");
            TestAssert.True(DevModeSwitchClient.FromEnvironment() is not null);
            TestAssert.Equal("unconfigured", DevModeSwitchClient.FromEnvironment()!.SwitchAsync(OperatingMode.Office).GetAwaiter().GetResult().Code);
            Environment.SetEnvironmentVariable(helperVariable, null);
            Environment.SetEnvironmentVariable(powerShellVariable, "invalid-relative-path");
            var client = DevModeSwitchClient.FromEnvironment();
            TestAssert.True(client is not null);
            var result = client!.SwitchAsync(OperatingMode.Office).GetAwaiter().GetResult();
            TestAssert.Equal("unconfigured", result.Code);
            TestAssert.True(!result.RequestSent);
            Environment.SetEnvironmentVariable(helperVariable, "invalid-helper-path");
            TestAssert.Equal("unconfigured", DevModeSwitchClient.FromEnvironment()!.SwitchAsync(OperatingMode.Office).GetAwaiter().GetResult().Code);
        }
        finally
        {
            Environment.SetEnvironmentVariable(powerShellVariable, originalPowerShell);
            Environment.SetEnvironmentVariable(helperVariable, originalHelper);
        }
    }

    private static void DevModeSwitchTimeoutRemainsUnconfirmed()
    {
        var result = DevModeSwitchClient.ParseResult(
            """{"schemaVersion":1,"code":"timeout","requestSent":true,"serviceMode":null,"firmwareMode":null}""", 0, OperatingMode.Office);
        TestAssert.Equal("timeout", result.Code);
        TestAssert.True(result.RequestSent && result.ServiceMode is null && result.FirmwareMode is null);
        TestAssert.True(!result.IsVerifiedFor(OperatingMode.Office) && result.Message.Contains("未确认", StringComparison.Ordinal));
    }
}
