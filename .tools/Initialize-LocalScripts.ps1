#Requires -Version 7.5
# Generate the workspace-bound entry points only. Never invoke the generated scripts.
$ErrorActionPreference = 'Stop'
$root = [IO.Path]::GetDirectoryName($PSScriptRoot)
$literalRoot = [Management.Automation.Language.CodeGeneration]::EscapeSingleQuotedStringContent($root)
$templates = @{
    'gcu-pl1-control' = @(
        'FileFirmwareBoundary', 'Invoke-GcuCpuDiagnostic', 'Invoke-GcuFullCpuMeasurement',
        'Invoke-GcuIndependentRecovery', 'Invoke-GcuMonsterProbe', 'Invoke-GcuPl1Diagnostic',
        'RecoveryPackage', 'RecoverySource', 'Start-GcuFullCpuMeasurement', 'Start-GcuMonsterProbe', 'Verify'
    )
    'gcu-readonly-state' = @('Invoke-GcuReadOnlyState', 'Verify')
}

$pending = @{}
foreach ($folder in $templates.Keys) {
    $directory = Join-Path $PSScriptRoot $folder
    foreach ($path in @($PSScriptRoot, $directory)) {
        if ([IO.File]::GetAttributes($path).HasFlag([IO.FileAttributes]::ReparsePoint)) {
            throw 'Refusing to generate scripts in a linked directory.'
        }
    }
    foreach ($name in $templates[$folder]) {
        $target = Join-Path $directory "$name.ps1"
        $content = [IO.File]::ReadAllText("$target.in").Replace('@@WORKSPACE@@', $literalRoot)
        $bytes = [Text.Encoding]::UTF8.GetBytes($content)
        if (Test-Path -LiteralPath $target) {
            if ([IO.File]::GetAttributes($target).HasFlag([IO.FileAttributes]::ReparsePoint) -or
                -not [Linq.Enumerable]::SequenceEqual([IO.File]::ReadAllBytes($target), $bytes)) {
                throw "Existing $folder/$name.ps1 differs. Review the local file before continuing."
            }
            continue
        }
        $pending[$target] = $bytes
    }
}

foreach ($target in $pending.Keys) {
    $output = [IO.File]::Open($target, [IO.FileMode]::CreateNew, [IO.FileAccess]::Write, [IO.FileShare]::None)
    try { $output.Write($pending[$target]) } finally { $output.Dispose() }
}
Write-Output "Generated $($pending.Count) local scripts."
