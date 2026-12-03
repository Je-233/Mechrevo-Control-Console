# 本地离线 CLI 源码

这是独立启动器 `3.3.0+b52.offline1` 的必要源码。恢复来源为工程 `Archive/Old-20261201/Old.zip` 中的 `Old/.tools/blender/cpu-render-telemetry-2026-11-29/launcher-source/`；逐文件恢复路径见 [recovered-files.json](../recovered-files.json)。只含 CLI 与其依赖的内部包，没有 GUI 和网站源码，也没有下载依赖。原许可证保存在 [LICENSE](LICENSE)。

## 行为

- `GetMetaData` 只读取 `os.Executable()` 所在目录的 `metadata.json`，先校验固定 SHA256，再沿用 `ResponseEnvelope` 解析。文件缺失、字节改变或格式不符直接报错，没有 HTTP 后备或新增开关。
- 摘要常量由本包实文件程序化生成。历史官方原件已与归档逐字节比对；其 Windows x64 `5.2.0`、脚本 `3.1.2`、monster/junkshop/classroom 和官方 `3.3.0` launcher 基线均在测试中核对。
- `GetBlenderVersion`、`GetBenchmarkScript`、`GetScene` 沿用 `FindValid*` 与 `valid.launcher`、唯一文件匹配规则。失败包含资产名与缓存路径，不删除、不下载、不解包。
- `benchmark --blender-executable`、`--benchmark-script`、场景选择、结果计分及渲染调用保持原逻辑。CLI `--submit` 与 RPC 提交仍拒绝本地版本，交互提交也在读取 token/连接认证之前拒绝。
- 原 `blender download`、`scenes download` 命令名和进度文案保留，其行为现在仅检查既有本地缓存。独立 `authenticate` 命令及未被准备/benchmark 调用的底层网络工具仍是上游遗留代码，不属于产品离线运行入口；本次没有运行它们。

## 目录

- `cmd/benchmark-launcher-cli/`：CLI 主入口。
- `internal/cli/`：命令、参数和离线入口回归。
- `internal/config/`：上游版本配置及本地版本标识。
- `internal/core/`：原渲染、输出解析和平台逻辑，本次未修改。
- `internal/rpc/`：固定 metadata 读取、缓存查询和禁止提交的回归。
- `go.mod`、`go.sum`：恢复的依赖清单，本次未修改。

## 验证与产物

改前 47 个文件保存在 [before-go](../before-go/)，摘要见 [before-go-hashes.json](../before-go-hashes.json)。测试仅使用普通文件、合成缓存及阻断 HTTP/WebSocket 的测试替身，没有启动 Blender 或访问硬件。

完整 `go test -count=1 -v ./...` 已记录 RED→GREEN，最终 17 个顶层测试和 43 个子用例通过；`go mod verify` 通过。新 EXE 已离线构建，未运行。命令、退出码与输出摘要见 [verification/go](../verification/go/)，结论见 [go-report.md](../go-report.md)。

构建统一通过 [Invoke-Go.ps1](../go/Invoke-Go.ps1) 设置环境：网络依赖解析关闭，CGO 关闭，模块只读，工具链固定为工程 `.tools/go/`，所有 Go 缓存和临时/用户目录放在本包 `go/`。在明确的 D 盘工程根目录执行该脚本，例如：

```powershell
& '.tools/blender/offline-runtime-20261201/go/Invoke-Go.ps1' -LogName 'new-test-run' -GoArguments @('test', '-count=1', '-v', './...')
```

正式构建参数为 `go build -trimpath -buildvcs=false -ldflags '-X git.blender.org/blender-open-data/launcher/internal/config.Version=3.3.0' -o <新发布目录>/benchmark-launcher-cli.exe ./cmd/benchmark-launcher-cli`。保留上游版本 `3.3.0` 用于识别官方基线，本地输出身份为 `3.3.0+b52.offline1`。

产物与配套 metadata 在 [local-launcher-offline-v1](../../local-launcher-offline-v1/README.md)。C# 接线、根文档和整合验证由主线程负责，本报告不代表实机渲染已验收。
