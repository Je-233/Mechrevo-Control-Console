#Requires -Version 7.5
param([Parameter(Mandatory)][ValidateSet('control','diagnostic',IgnoreCase=$false)][string]$Variant)

$ErrorActionPreference = 'Stop'
if (-not $IsWindows -or -not [Environment]::Is64BitProcess) { throw 'Windows x64 required.' }
$script:priorityTools = $PSScriptRoot
$script:controlTools = [IO.Path]::GetFullPath((Join-Path $PSScriptRoot '../gcu-pl1-control'))
. (Join-Path $script:controlTools 'CpuPackage.ps1')
if ($script:GcuEvidenceWorkspace -cne 'D:\Tools\Codex\Codex Project\Control Panel-Enhanced​​\Performance Measurement-Module​​') {
    throw 'Unexpected measurement workspace.'
}
$script:pairRoot = Join-Path $script:GcuEvidenceWorkspace 'outputs/cpu-priority/pair-20261212'
$script:priorityVariant = $Variant
$script:priorityDirectory = Join-Path $script:GcuEvidenceWorkspace ".build/pri60/pair-20261212/$Variant"
$script:GcuFull60BaselinePath = Join-Path $script:pairRoot "$Variant-baseline.json"
$script:pairIdsPath = Join-Path $script:pairRoot 'ids.json'
$script:buildProof = Join-Path $script:GcuEvidenceWorkspace 'outputs/cpu-priority/20261212/verification.json'
foreach ($file in $script:pairIdsPath, $script:buildProof, $script:priorityDirectory) { Assert-GcuEvidencePath $file }
if ((Get-FileHash -LiteralPath $script:pairIdsPath).Hash -cne '14B9AB8BC092F81E50936B375F19FDBD719DBB6D644B41B6BEA13660D8706EB4' -or
    (Get-FileHash -LiteralPath $script:buildProof).Hash -cne '1345F61D6B45514FC0C8AEBCA461237E7839513E08A6BBB9B3F7837D40117B98') {
    throw 'Unexpected pair IDs or build verification record.'
}
$script:priorityIds = (Get-Content -LiteralPath $script:pairIdsPath -Raw | ConvertFrom-Json).$Variant
$script:priorityFiles = (Get-Content -LiteralPath $script:buildProof -Raw | ConvertFrom-Json).builds.$Variant.filesSha256

# Scope both lookups to this entry. The existing package, history and worker functions share the same resolver.
$script:historyInputs = (Get-Item Function:Get-GcuHistoryPackageFiles).ScriptBlock
function Get-GcuHistoryPackageFiles {
    & $script:historyInputs
    foreach ($file in $script:pairIdsPath, $script:buildProof, (Join-Path $script:priorityTools 'PriorityPackage.ps1'),
            (Join-Path $script:priorityTools 'Invoke-Priority60.ps1')) {
        Assert-GcuEvidencePath $file
        [pscustomobject]@{path=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$file);sha256=(Get-FileHash -LiteralPath $file).Hash}
    }
}

function Get-GcuCpuCalibrationPath {
    $names = @('CpuCalibration.dll','PerformanceTuner.Core.dll','CpuCalibration.deps.json','CpuCalibration.runtimeconfig.json')
    $entries = @(Get-ChildItem -LiteralPath $script:priorityDirectory -Force)
    if ($entries.Count -ne $names.Count) { throw 'Unexpected priority runtime file set.' }
    foreach ($item in $entries) {
        Assert-GcuEvidencePath $item.FullName
        if ($item.PSIsContainer -or $item.Name -cnotin $names -or
            (Get-FileHash -LiteralPath $item.FullName).Hash -ne $script:priorityFiles.($item.Name)) {
            throw "Priority runtime mismatch in $script:priorityVariant for $($item.Name)."
        }
    }
    return Join-Path $script:priorityDirectory 'CpuCalibration.dll'
}

function Test-Priority60Candidate([Guid]$Id, [string]$Hash) {
    if ($Id.ToString('D') -cne $script:priorityIds.candidate) { throw 'Candidate does not belong to this version.' }
    $receipt = Test-GcuCpuAppBaseline $Id $Hash -FullMeasurement -Gaming60
    if ($receipt.baselinePackageId -cne $script:priorityIds.baseline) { throw 'Baseline does not belong to this version.' }
    $receipt | Add-Member -NotePropertyMembers @{
        variant = $script:priorityVariant
        calibration = [IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,(Get-GcuCpuCalibrationPath))
        calibrationSha256 = $script:priorityFiles.'CpuCalibration.dll'.ToUpperInvariant()
    }
    return $receipt
}

function Assert-Priority60Receipt($Current, $Verified) {
    # PowerShell scalar comparison coerces strings and numbers to the left operand's type.
    foreach ($key in $Current.PSObject.Properties.Name) {
        if ((ConvertTo-Json -InputObject $Current.$key -Compress) -cne (ConvertTo-Json -InputObject $Verified.$key -Compress)) {
            throw "Foreground verification changed for $key"
        }
    }
}

function Get-Priority60LaunchDirectory([Guid]$Id) {
    $path = Join-Path $script:controlTools ('evidence/full-cpu-launch/' + $Id.ToString('N'))
    Assert-GcuEvidencePath $path
    return $path
}

function Assert-Priority60Unused([Guid]$Id) {
    $token = $Id.ToString('N')
    foreach ($path in (Get-Priority60LaunchDirectory $Id), (Join-Path $script:GcuEvidenceResults $token),
            (Join-Path $script:GcuEvidenceWorkspace "outputs/cpu-gpu/$Id.json"),
            (Join-Path $script:GcuEvidenceWorkspace "outputs/cpu-gpu/staging/$token"),
            (Join-Path $script:GcuCpuPackageRoot "$token/launch.once"),
            (Join-Path $script:GcuCpuPackageRoot "$token/launch-completion.json")) {
        Assert-GcuEvidencePath $path
        if (Test-Path -LiteralPath $path) { throw "Existing use evidence for $Id" }
    }
}

function Write-Priority60Json($Path, $Value) {
    Write-GcuEvidenceFile $Path ([Text.Encoding]::UTF8.GetBytes((ConvertTo-Json -InputObject $Value -Depth 10)))
}

function Set-Priority60Environment($Directory) {
    Assert-GcuEvidencePath $Directory
    foreach ($name in 'TEMP','TMP','APPDATA','LOCALAPPDATA','USERPROFILE','DOTNET_CLI_HOME','XDG_CACHE_HOME','XDG_CONFIG_HOME') {
        $target = Join-Path $Directory $name
        Assert-GcuEvidencePath $target
        [Environment]::SetEnvironmentVariable($name, [IO.Directory]::CreateDirectory($target).FullName, 'Process')
    }
    $env:PSModuleAnalysisCachePath = Join-Path $Directory 'module.cache'
    $env:POWERSHELL_TELEMETRY_OPTOUT = '1'
    $env:POWERSHELL_UPDATECHECK = 'Off'
    $env:DOTNET_CLI_TELEMETRY_OPTOUT = '1'
    $env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE = '1'
    $env:DOTNET_MULTILEVEL_LOOKUP = '0'
    $env:DOTNET_ROOT = Join-Path $script:GcuEvidenceWorkspace '.tools/dotnet'
    $env:DOTNET_ROOT_X64 = $env:DOTNET_ROOT
}
