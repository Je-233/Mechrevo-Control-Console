"""在工程 .build/cld 中离线编译。不会调用记录入口。"""
import os
from pathlib import Path
import subprocess

HERE = Path(__file__).resolve().parent
ROOT = HERE.parents[1]
BUILD = ROOT / '.build/cld'
DOTNET = ROOT / '.tools/dotnet/dotnet.exe'


def environment(folder):
    env = os.environ.copy()
    for key in ('TEMP TMP APPDATA LOCALAPPDATA USERPROFILE DOTNET_CLI_HOME NUGET_PACKAGES '
                'NUGET_HTTP_CACHE_PATH NUGET_PLUGINS_CACHE_PATH NUGET_SCRATCH XDG_CONFIG_HOME '
                'XDG_CACHE_HOME MSBuildUserExtensionsPath MSBUILDDEBUGPATH DOTNET_BUNDLE_EXTRACT_BASE_DIR').split():
        path = folder / key
        path.mkdir(parents=True, exist_ok=True)
        env[key] = str(path)
    env.update(DOTNET_ROOT=str(DOTNET.parent), DOTNET_ROOT_X64=str(DOTNET.parent),
               DOTNET_SKIP_FIRST_TIME_EXPERIENCE='1', DOTNET_CLI_TELEMETRY_OPTOUT='1',
               DOTNET_GENERATE_ASPNET_CERTIFICATE='false', DOTNET_CLI_WORKLOAD_UPDATE_NOTIFY_DISABLE='true',
               DOTNET_MULTILEVEL_LOOKUP='0', DOTNET_NOLOGO='1', DOTNET_EnableDiagnostics='0',
               DOTNET_ADD_GLOBAL_TOOLS_TO_PATH='false', DOTNET_CLI_USE_MSBUILD_SERVER='0',
               MSBUILDDISABLENODEREUSE='1', NUGET_CERT_REVOCATION_MODE='offline')
    return env


if __name__ == '__main__':
    if BUILD.resolve() != BUILD:
        raise SystemExit('构建路径包含重定向')
    env = environment(BUILD / 'env')
    project = HERE / 'CpuLimitObserver.csproj'
    opts = ['-p:DirectoryBuildPropsPath=' + str(HERE / 'Build.props'), '-p:Configuration=Release', '-p:NuGetAudit=false',
            '-p:RestorePackagesPath=' + env['NUGET_PACKAGES'], '-p:UseSharedCompilation=false',
            '-p:BuildInParallel=false', '-nodeReuse:false', '-m:1', '--tl:off']
    for mode, flags in [('restore', ['--configfile', ROOT / '.tools/build-environment/NuGet.Offline.Config',
                                     '--source', ROOT / '.packages', '--disable-parallel']),
                        ('build', ['--no-restore', '-c', 'Release'])]:
        subprocess.run([DOTNET, mode, project, *opts, *flags], cwd=ROOT, env=env, check=True)
