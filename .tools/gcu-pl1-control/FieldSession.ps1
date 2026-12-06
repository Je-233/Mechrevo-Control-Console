#Requires -Version 7.5
. (Join-Path $PSScriptRoot 'ConnectionIdentity.ps1')
. (Join-Path $PSScriptRoot 'SessionRunner.ps1')

function Invoke-GcuFieldSession {
    param([Parameter(Mandatory)][Guid]$RunId,[Parameter(Mandatory)][hashtable]$ConnectionBoundary,
        [Parameter(Mandatory)][hashtable]$Files,[Parameter(Mandatory)][hashtable]$Transport,[scriptblock]$CpuWork,[ValidateSet(60,75)][int]$ApplyPl1=75)
    $fieldContext=New-GcuConnectionContext -Boundary $ConnectionBoundary
    try {
        $readIdentity={Read-GcuConnectionIdentity -Context $fieldContext -OwnEndpoint (& $Transport.OwnEndpoint)}
        return Invoke-GcuSessionRun -Transport $Transport -RunId $RunId -ClientId $fieldContext.clientId -Username $fieldContext.username -Password $fieldContext.password -ReadIdentity $readIdentity -ReadSnapshot $Files.ReadSnapshot -ReadFirmware $Files.ReadFirmware -InputKind field_diagnostic -CpuWork $CpuWork -ApplyPl1 $ApplyPl1
    } finally {$fieldContext.username=$null;$fieldContext.password=$null}
}
