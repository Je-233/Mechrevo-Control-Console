"""Build the independent three-phase diagnostic in workspace-local paths only."""
from pathlib import Path
import subprocess
import sys

HERE = Path(__file__).resolve().parent
sys.path.insert(0, str(HERE.parent / 'cpu-limit-diagnostic'))
from build import DOTNET, ROOT, environment

BUILD = ROOT / '.build/cst'
DLL = BUILD / 'bin/CpuCoreStages/Release/net10.0/CpuCoreStages.dll'

if __name__ == '__main__':
    env = environment(BUILD / 'env')
    opts = ['-p:DirectoryBuildPropsPath=' + str(HERE / 'Build.props'), '-p:Configuration=Release',
            '-p:RestorePackagesPath=' + env['NUGET_PACKAGES'], '-p:NuGetAudit=false',
            '-p:UseSharedCompilation=false', '-p:BuildInParallel=false', '-nodeReuse:false', '-m:1', '--tl:off']
    for mode, flags in [('restore', ['--configfile', ROOT / '.tools/build-environment/NuGet.Offline.Config',
                                     '--source', ROOT / '.packages', '--disable-parallel']),
                        ('build', ['--no-restore', '-c', 'Release'])]:
        subprocess.run([DOTNET, mode, HERE / 'CpuCoreStages.csproj', *opts, *flags],
                       cwd=ROOT, env=env, check=True)
