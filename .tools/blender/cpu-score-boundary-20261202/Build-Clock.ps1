param(
    [Parameter(Mandatory)][string]$MsvcRoot,
    [switch]$ConfigureOnly
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path -LiteralPath (Join-Path $PSScriptRoot '../../..')).Path
$work = Join-Path $root '.build/cb'
$src = Join-Path $work 's'
$lib = Join-Path $src 'lib/windows_x64'
$unit = 'intern/cycles/integrator/render_scheduler.cpp'
$expected = 'fbe6228777e7d9afefcd61a413844e790ae75db7'
if ((git -C $src rev-parse HEAD) -ne $expected -or
    (git -C $lib rev-parse HEAD) -ne '60d6e96b917568278d400a4024c98da0fb777338') {
    throw 'Prepare the two pinned source checkouts before building.'
}
if ((git -C $src hash-object $unit) -eq (git -C $src rev-parse "HEAD:$unit")) {
    foreach ($name in 'cycles-score-window.patch', 'cycles-score-clock.patch') {
        git -C $src apply (Join-Path $PSScriptRoot $name)
        if ($LASTEXITCODE) { throw "Could not apply $name to the source checkout." }
    }
}
if ((git -C $src hash-object $unit) -ne '8c0b5b168c44bdfce4e0db59eed7ec3b88def9fa') {
    throw 'The scheduler differs from the pinned source with both diagnostic patches.'
}

# The source path contains invisible Unicode characters. Some native build generators use ANSI paths.
if (Test-Path 'B:\') { throw 'The build cache uses B: as a temporary path. B: is already in use.' }
subst.exe B: $root
if ($LASTEXITCODE) { throw 'Could not map the project root to B:.' }
Push-Location -LiteralPath 'B:\'
try {
    $base = 'B:\.build\cb'
    $vc = Join-Path $MsvcRoot 'VC\Tools\MSVC\14.44.35207'
    $sdk = Join-Path $MsvcRoot 'Windows Kits\10'
    $sdkVersion = '10.0.26100.0'
    $vcBin = "$vc\bin\Hostx64\x64"
    $kitBin = "$sdk\bin\$sdkVersion\x64"
    $manifestTools = 'B:\.packages\microsoft.windows.sdk.buildtools\10.0.26100.4654\bin\10.0.26100.0\x64'
    $cmake = "$base\t4\cmake\data\bin\cmake.exe"
    foreach ($dir in 'tmp', 'profile', 'roaming', 'local') {
        [void][IO.Directory]::CreateDirectory("$base\$dir")
    }
    $env:TEMP = $env:TMP = "$base\tmp"
    $env:USERPROFILE = "$base\profile"
    $env:APPDATA = "$base\roaming"
    $env:LOCALAPPDATA = "$base\local"
    $env:PYTHONDONTWRITEBYTECODE = '1'
    $env:VSLANG = '1033'
    $env:VCToolsInstallDir = "$vc\"
    $env:WindowsSdkDir = "$sdk\"
    $env:WindowsSDKVersion = "$sdkVersion\"
    $env:INCLUDE = "$vc\include;$sdk\Include\$sdkVersion\ucrt;$sdk\Include\$sdkVersion\shared;$sdk\Include\$sdkVersion\um;$sdk\Include\$sdkVersion\winrt"
    $env:LIB = "$vc\lib\x64;$sdk\Lib\$sdkVersion\ucrt\x64;$sdk\Lib\$sdkVersion\um\x64"
    $env:PATH = "$vcBin;$kitBin;$manifestTools;$base\t;$base\t4\cmake\data\bin;$env:PATH"

    $options = @(
        '-G', 'Ninja', '-S', "$base\s", '-B', "$base\b",
        '-C', "$base\s\build_files\cmake\config\blender_lite.cmake",
        "-DCMAKE_C_COMPILER=$vcBin\cl.exe", "-DCMAKE_CXX_COMPILER=$vcBin\cl.exe",
        "-DCMAKE_LINKER=$vcBin\link.exe", "-DCMAKE_AR=$vcBin\lib.exe", "-DCMAKE_RC_COMPILER=$kitBin\rc.exe",
        "-DCMAKE_MAKE_PROGRAM=$base\t\ninja.exe", "-DCMAKE_MT=$manifestTools\mt.exe",
        "-DCMAKE_INSTALL_PREFIX=$base\install", '-DCMAKE_BUILD_TYPE=Release',
        '-DWITH_CYCLES=ON', '-DWITH_BUILDINFO=ON', '-DWITH_CYCLES_DEVICE_CUDA=OFF',
        '-DWITH_CYCLES_DEVICE_HIP=OFF', '-DWITH_VULKAN_BACKEND=OFF',
        '-DWITH_GPU_SHADER_CPP_COMPILATION=OFF', '-DWITH_WINDOWS_BUNDLE_CRT=OFF',
        '-DWITH_ASSERT_RELEASE=OFF'
    )
    $options = $options.Replace('\', '/')
    & $cmake @options
    if ($LASTEXITCODE) { throw "CMake configure failed ($LASTEXITCODE)." }
    if (!$ConfigureOnly) {
        & $cmake --build "$base\b" --parallel 4 --target install
        if ($LASTEXITCODE) { throw "Blender build or install failed ($LASTEXITCODE)." }
    }
}
finally {
    Pop-Location
    subst.exe B: /d
}
