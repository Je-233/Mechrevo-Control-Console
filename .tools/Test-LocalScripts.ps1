#Requires -Version 7.5
# Exercise only the generator, in a fresh fixture with spaces and an apostrophe.
$ErrorActionPreference = 'Stop'
$project = Split-Path -Parent $PSScriptRoot
$fixture = Join-Path $project (".test-data/local-scripts/dev's copy " + [guid]::NewGuid().ToString('N'))
$tools = Join-Path $fixture '.tools'
$files = foreach ($group in 'gcu-pl1-control', 'gcu-readonly-state') {
    $copy = [IO.Directory]::CreateDirectory((Join-Path $tools $group))
    foreach ($template in Get-ChildItem -LiteralPath (Join-Path $PSScriptRoot $group) -Filter '*.ps1.in' -File) {
        Copy-Item -LiteralPath $template.FullName -Destination $copy.FullName
        Join-Path $copy.FullName $template.BaseName
    }
}
$generate = Join-Path $tools 'Initialize-LocalScripts.ps1'
Copy-Item -LiteralPath (Join-Path $PSScriptRoot 'Initialize-LocalScripts.ps1') -Destination $generate
& $generate
foreach ($file in $files) {
    $errors = $null
    $tokens = $null
    $null = [Management.Automation.Language.Parser]::ParseFile($file, [ref]$tokens, [ref]$errors)
    if ($errors.Count -or [IO.File]::ReadAllText($file).Contains('@@WORKSPACE@@')) { throw "Invalid script: $file" }
    if ([IO.File]::ReadAllText("$file.in").Contains('@@WORKSPACE@@') -and
        -not ($tokens | Where-Object { $_.Kind -eq 'StringLiteral' -and $_.Value.StartsWith($fixture) })) {
        throw "Workspace binding is missing: $file"
    }
}
if ((& $generate) -ne 'Generated 0 local scripts.') { throw 'Identical files should be left alone.' }

# A conflicting local edit must prevent even a missing peer from being written.
$saved = "$($files[0]).saved"
Move-Item -LiteralPath $files[0] -Destination $saved
[IO.File]::WriteAllText($files[-1], '# local changes')
try { & $generate; throw 'Generator accepted a modified local script.' }
catch { if ($_.Exception.Message -notlike 'Existing * differs.*') { throw } }
if ([IO.File]::Exists($files[0]) -or [IO.File]::ReadAllText($files[-1]) -ne '# local changes') {
    throw 'A conflicting generation changed local files.'
}
Write-Output 'PASS local script creation, path quoting, repeat and conflict'
