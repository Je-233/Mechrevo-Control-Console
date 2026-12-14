#Requires -Version 7.5
param([Parameter(Mandatory)][ValidateSet('control','diagnostic',IgnoreCase=$false)][string]$Variant)

. (Join-Path $PSScriptRoot 'PriorityPackage.ps1') -Variant $Variant
Set-Priority60Environment (Join-Path $script:pairRoot "env/$Variant")
$receiptFile = Join-Path $script:pairRoot "$Variant-prepared.json"
foreach ($path in $script:GcuFull60BaselinePath, $receiptFile) {
    if (Test-Path -LiteralPath $path) { throw 'A preparation receipt or baseline already exists.' }
}
foreach ($id in $script:priorityIds.baseline, $script:priorityIds.candidate) {
    Assert-Priority60Unused $id
    if (Test-Path -LiteralPath (Join-Path $script:GcuCpuPackageRoot ([Guid]$id).ToString('N'))) {
        throw "Package directory already exists for $id"
    }
}
$program = Get-GcuCpuCalibrationPath
$baseline = New-GcuCpuPackage -PackageId $script:priorityIds.baseline -FullMeasurement -Gaming60
$candidate = New-GcuCpuPackage -PackageId $script:priorityIds.candidate -FullMeasurement -Gaming60
$original = Read-GcuPreparedCpuPackage $baseline.packageId $baseline.sha256 -FullMeasurement -Gaming60
$prepared = Read-GcuPreparedCpuPackage $candidate.packageId $candidate.sha256 -FullMeasurement -Gaming60
Assert-GcuCpuPackageInputs $original.files $prepared.files
$relative = [IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace, $program)
$selected = @($prepared.files | Where-Object { $_.path -ceq $relative })
if ($selected.Count -ne 1 -or $selected[0].sha256 -ne $script:priorityFiles.'CpuCalibration.dll') {
    throw 'Prepared input does not match the verified program.'
}
Write-Priority60Json $script:GcuFull60BaselinePath ([ordered]@{
    schemaVersion=1; packageId=$baseline.packageId; sha256=$baseline.sha256
})
$summary = [ordered]@{variant=$Variant;baseline=$baseline;candidate=$candidate;calibration=$relative;
    calibrationSha256=$selected[0].sha256;inputCount=$prepared.files.Count;executed=$false}
Write-Priority60Json $receiptFile $summary
$summary | ConvertTo-Json -Depth 5
