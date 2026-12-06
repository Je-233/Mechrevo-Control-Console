. (Join-Path $PSScriptRoot 'TestSupport.ps1')
function Invoke-NestedFixture {
    param([switch]$DefaultCallbacks)
    . (Join-Path $PSScriptRoot 'FieldSession.ps1')
    . (Join-Path $PSScriptRoot 'IdentityTestSupport.ps1')
    . (Join-Path $PSScriptRoot 'ProtocolTestSupport.ps1')
    . (Join-Path $PSScriptRoot 'FileFirmwareBoundary.ps1')
    $script:GcuEvidenceResults=Join-Path $PSScriptRoot ('evidence/nested-session-'+[Guid]::NewGuid().ToString('N'))
    $f=Identity-Fake;$transport=Fake-Transport;$ownState=@{tuple=$null}
    $transport.OwnEndpoint={if($null -eq $ownState.tuple){$ownState.tuple=Own-Connection $f};$ownState.tuple}
    $profile=Bytes (Profile)
    if($DefaultCallbacks){
        function Read-GcuBoundaryFileBytes {param($Path)if($Path.EndsWith('Mode1_Profile1.json')){return ,(Bytes (Profile $script:peer.pl1))};return ,(Bytes 'same')}
        function Invoke-GcuFirmwareRead {@{values=@($script:peer.pl1,80,165);closed=$true}}
        $files=New-GcuFileFirmwareBoundary
    } else {
        $files=New-GcuFileFirmwareBoundary -ReadBytes {param($path)if($path.EndsWith('Mode1_Profile1.json')){return ,(Bytes (Profile $script:peer.pl1))};return ,(Bytes 'same')} -ReadFirmware {@{values=@($script:peer.pl1,80,165);closed=$true}}
    }
    Invoke-GcuFieldSession -RunId ([Guid]::NewGuid()) -ConnectionBoundary $f.boundary -Transport $transport -Files $files
}
Check 'dependencies loaded inside launch function remain visible to delayed callbacks' {
    $r=Invoke-NestedFixture
    Assert ($r.result.status -ceq 'diagnostic_completed');Assert ($r.result.closed -and $r.result.restoreAttempted)
}
Check 'default file and firmware callbacks resolve local replacements in launch scope' {
    $r=Invoke-NestedFixture -DefaultCallbacks
    Assert ($r.result.status -ceq 'diagnostic_completed');Assert ($r.result.closed -and $r.result.restoreAttempted)
}
Finish-Tests
