# 从源码体验性能增强模块

[项目首页](../README.md) · [源码导航](project-map.md) · [测量方法](measurement.md) · [工具目录](../.tools/README.md)

## 先运行一次模拟

在 64 位 Windows 上安装 [.NET 10 开发工具包](https://dotnet.microsoft.com/download/dotnet/10.0)，克隆仓库，在根目录打开 PowerShell。下面的命令依次准备项目、运行自测、模拟用户在 60 W 阶段取消。它们只用合成数据，无需管理员权限、Blender 或设备驱动。

```powershell
$project = '.\.tools\cpu-core-stages\CpuCoreStages.csproj'
dotnet restore $project --configfile .\.tools\build-environment\NuGet.Offline.Config
dotnet run --project $project -c Release --no-restore -- --self-test
dotnet run --project $project -c Release --no-build -- --simulate-calibration-flow 60 target-cancelled
```

自测应显示 9 组通过。取消示例中，`flow.status` 为 `cancelled`，`flow.recovery` 为 `originalConfirmed`，`calibration.acceptedUnits` 为空。这表示模拟流程观察到了原配置，但取消的校准不会产生可用工作量。[查看全部场景和回放方式](../.tools/cpu-core-stages/README.md)

## 构建桌面应用

应用使用 C# 和 WinUI 3，目标系统为 Windows 10 版本 2004（内部版本 19041）及以上的 x64 系统。构建需要能提供 `Microsoft.WindowsAppSDK` 2.6.5 及相关依赖的 NuGet 包源。建议使用较短的检出路径，过长的依赖路径可能引发界面编译错误 `WMC1006`。

```powershell
dotnet build .\src\PerformanceTuner.App\PerformanceTuner.App.csproj -c Release
```

默认输出位于 `.build/bin/PerformanceTuner.App/Release/net10.0-windows10.0.19041.0/win-x64/`。请保留 `.tools/` 下的源码。程序将文件写入范围绑定到编译时的工程目录，移动工程后需要重新构建。

## 单独验证文件读写

测试项目里也包含真实负载和本地历史回放。用 `--filter` 指定一项测试。以下示例只检查设置与报告的保存、读回。

```powershell
dotnet run --project .\tests\PerformanceTuner.Core.Tests\PerformanceTuner.Core.Tests.csproj -c Release -- --filter CurrentWorkspaceSettingsAndReportsRoundTrip
```

## 可选的控制脚本

以上步骤均可跳过脚本初始化。需要开发控制流程时，在全新检出的仓库中用 PowerShell 7.5 或更新版本运行下面的命令。第一行在临时测试目录验证生成器，第二行在两个控制工具目录生成 13 份本机脚本。两行都不会启动测量。

```powershell
& .\.tools\Test-LocalScripts.ps1
& .\.tools\Initialize-LocalScripts.ps1
```

生成器从 `.ps1.in` 模板填入当前目录。内容相同的文件会跳过，有冲突时停止，请先核对本地修改。独立恢复工具要求显式指定来源记录 `SourceRunId` 并通过原件校验。旧测量包及其单次许可不能复用。

## 本地数据与隐私

仓库不提供 Blender 程序、场景缓存、本机配置、测量包或个人历史记录。需要这些输入的回放和现场流程无法仅靠克隆仓库完成。部分工具的构建脚本也依赖单独准备的本地工具链。

编译产物、调试符号、生成的脚本、测试数据和运行记录可能包含本机路径或设备信息。请将它们留在本机。反馈问题时可提供脱敏后的复现步骤、软件版本和错误信息。
