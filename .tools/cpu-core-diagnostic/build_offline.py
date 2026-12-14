"""Use the existing workspace-only .NET environment. No measurement entry point."""
from pathlib import Path
import subprocess
import sys

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'cpu-limit-diagnostic'))
from build import DOTNET, ROOT, environment

BUILD = ROOT / '.build/ccd'
DLL = BUILD / 'bin/CpuCoreDiagnostic/Release/net10.0/CpuCoreDiagnostic.dll'

if __name__ == '__main__':
    if BUILD.resolve() != BUILD:
        raise SystemExit('构建目录被重定向')
    env = environment(BUILD / 'env')
    opts = ['-p:DirectoryBuildPropsPath=' + str(HERE / 'Build.props'), '-p:Configuration=Release',
            '-p:RestorePackagesPath=' + env['NUGET_PACKAGES'], '-p:NuGetAudit=false',
            '-p:UseSharedCompilation=false', '-p:BuildInParallel=false', '-nodeReuse:false', '-m:1', '--tl:off']
    for mode, flags in [('restore', ['--configfile', ROOT / '.tools/build-environment/NuGet.Offline.Config',
                                     '--source', ROOT / '.packages', '--disable-parallel']),
                        ('build', ['--no-restore', '-c', 'Release'])]:
        subprocess.run([DOTNET, mode, HERE / 'CpuCoreDiagnostic.csproj', *opts, *flags],
                       cwd=ROOT, env=env, check=True)
