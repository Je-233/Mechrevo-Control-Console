#Requires -Version 7.5
function Get-GcuCpuCalibrationPath {
    $project=Get-ChildItem -LiteralPath (Join-Path $script:GcuEvidenceWorkspace '.tools/main-measurement-2026-11-20/cpu-calibration') -Filter '*.csproj' -File
    if(@($project).Count -ne 1){throw 'Expected one CPU project.'}
    return Join-Path $script:GcuEvidenceWorkspace ('.build/g60/bin/'+$project.BaseName+'/Release/net10.0/'+$project.BaseName+'.dll')
}

function Get-GcuHistoryPackageFiles {
    $calibration=Get-GcuCpuCalibrationPath
    $paths=@((Join-Path $script:GcuEvidenceWorkspace '.tools/dotnet/dotnet.exe'))
    $paths+=@(Get-ChildItem -LiteralPath ([IO.Path]::GetDirectoryName($calibration)) -File|Where-Object {$_.Extension -in @('.dll','.json')}|ForEach-Object FullName)
    foreach($relative in @('.tools/dotnet/host/fxr','.tools/dotnet/shared/Microsoft.NETCore.App')){
        $paths+=@(Get-ChildItem -LiteralPath (Join-Path $script:GcuEvidenceWorkspace $relative) -Recurse -File|ForEach-Object FullName)
    }
    foreach($path in $paths|Sort-Object){
        Assert-GcuEvidencePath $path
        [pscustomobject]@{path=[IO.Path]::GetRelativePath($script:GcuEvidenceWorkspace,$path);sha256=(Get-FileHash -LiteralPath $path).Hash}
    }
}

function Test-GcuCpuHistory {
    $runtime=Join-Path $script:GcuEvidenceWorkspace ('.tools/gcu-pl1-control/evidence/history-'+[Guid]::NewGuid().ToString('N'))
    foreach($name in @('TEMP','TMP','APPDATA','LOCALAPPDATA','USERPROFILE','DOTNET_CLI_HOME','XDG_CACHE_HOME','XDG_CONFIG_HOME')){
        $directory=Join-Path $runtime $name;[void][IO.Directory]::CreateDirectory($directory)
        [Environment]::SetEnvironmentVariable($name,$directory,'Process')
    }
    $env:DOTNET_CLI_TELEMETRY_OPTOUT='1';$env:DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1';$env:DOTNET_MULTILEVEL_LOOKUP='0'
    $dotnet=Join-Path $script:GcuEvidenceWorkspace '.tools/dotnet/dotnet.exe'
    $calibration=Get-GcuCpuCalibrationPath
    $output=& $dotnet $calibration --check-measurement-history
    if($LASTEXITCODE -ne 0){throw 'Measurement history blocks diagnostic.'}
    $history=($output -join [Environment]::NewLine)|ConvertFrom-Json
    if($history.allowed -ne $true){throw 'History did not confirm availability.'}
}
