# GPU SDK/头文件/符号的归档目录侧任务（2026-11-16，补查完成）

## 当前结论

**首轮加本次补查，共覆盖 3 个官方磁盘归档、1 个准确内包的中央目录，合计 395 个条目；GPU 来源名称命中 0。** 没有获得 GPUInfoDLL/NVControlSetting 的同版本 `.h/.hpp/.lib/.pdb`、明确 GPU SDK 说明或新的 ABI/单位/初始化/解除/恢复/官方同步契约来源。到此停止，不据此启用真实锁频或双向同步。

用户已澄清：首轮列出的 `.zip/.appx/.appxsym` 是保守分工，**并非用户对 `.msixbundle` 的明确禁令**。首轮未覆盖主应用包只是本侧任务当时的保守范围选择，不代表资料不可检查。本次已按固定 hash、固定 outer/inner member 补查，原“主应用包未覆盖”不再是当前结论。阴性结果仍不等于“官方没有 SDK”。

## 1. 分工、依据和证据保留

- 工作区：`D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块`。首轮先读 README.md、AGENTS.md 和 `docs/gcu-native-lock-consumers-2026-11-16.md`；根文档长输出有显示截断，另读任务相关约束，用户消息同时完整提供本侧任务边界。`.tools`、`.tools/official-read-investigation`、`docs` 未发现 README.md。
- 补查先读已有 `gcu-plugin-package-index-2026-11-16.ps1/txt`，确认之前读取的官方路径、固定 outer SHA256、准确内包名称。**仅阅读旧脚本/输出，未执行旧脚本**，不复读旧脚本中的 manifest/SystrayComponent 正文步骤。
- 旧 index PS1 SHA256：`F653FFC5947D7BC4A1A5F004880A0DE7779EA18F9B1ED685407B3E1C4CF951E6`；TXT：`AB50032A42362D4882AA5DF28144A18E52969AE0E605C3A8EDEC53092E402D04`。
- 首轮 reader/result/run 和旧 delivery manifest 保持不变。更新本报告前，将首轮原报告逐字节保存为 `native-gpu-archive-report-v1-2026-11-16.md`，SHA256 仍为 `B3EC8EFEED9E61FB58C97136DEF3461D454057A95B1BD4B72260B944DA764891`。
- 旧 manifest SHA256 仍为 `F17522084F58D716778559D905BAB96335B7388E58676F2E01EF58DF5B504A5C`。其中原报告路径/哈希是**首轮历史记录**，不是更新后报告的当前哈希；该历史哈希现可与 v1 报告快照核对。未重写旧 manifest。
- 主代理负责工具查找/可能的小范围原生分析。本侧任务不查反汇编器、不反汇编、不解析旧失败 PDB/IL、不加载/执行官方目标，不扩任何其他包。

## 2. 真实中央目录覆盖

以下路径均相对 `C:\Program Files\OEM\机械革命电竞控制台`：

| 轮次 / 来源 | 容器字节 | 中央目录条目 | 其中目录条目 | GPU 来源名称命中 |
|---|---:|---:|---:|---:|
| 首轮 `PreinstallKit/GamingCenter3_Cross.UWP_3.17.42.0_x64.appxsym` | 28,339,550 | 1 | 0 | 0 |
| 首轮 `ZipFiles/UWACPIDriver.zip` | 28,035 | 4 | 1 | 0 |
| 补查 `PreinstallKit/GamingCenter3_Cross.UWP_3.17.42.0_x64.msixbundle` | 17,861,855 | 18 | 0 | 0 |
| 补查 outer 中准确 member `GamingCenter3_Cross.UWP_3.17.42.0_x64.msix` | 17,684,686 | 372 | 0 | 0 |
| 合计（3 个磁盘归档 + 1 个内存内包，不是 4 个独立磁盘文件） | — | **395** | **1** | **0** |

四份中央目录均成功读取、magic 为 `504B0304`（`PK 03 04`），安全路径名检查未发现无效名称。匹配规则在 basename 上分类，不扫描文件正文；零命中仅限本报告的名字规则及容器覆盖。

### 首轮历史

- 两个归档的读取前后 SHA256 分别一致：appxsym `B337CF9257E7649A55E805129193B8BB3DF8E6BC91539B26265AFF6AD729611A`；UWACPIDriver ZIP `AF153EC9769C887841EC1A2E4D7DF7F9FF29EC4E14EF6FDF4F5BD8300D3E90B5`。这些是首轮历史前后核对，本补查不重新读取它们。
- `.appxsym` 唯一条目为已知 `GamingCenter3_Cross.pdb`，中央目录声明 152,529,920 字节；未展开、未解析、未重跑旧跨块失败 reader，不是 GPUInfoDLL/NVControlSetting 符号来源。
- 首轮名称发现为 PreinstallKit/ZipFiles 的 23 个目录、40 个文件；12 个通用依赖 appx 未读。首轮内存展开 0 字节。补查没有扩大或重跑 discovery。

### 本次固定 bundle 补查

- outer 固定 SHA256：`42129E493891A6972061AE9214D8443769CB23E14D8F6A2E912F366447A5B087`；本次实际读取前后均匹配。hash 未匹配时 reader 会在中央目录/内包读取前停止。
- 准确 inner member：`GamingCenter3_Cross.UWP_3.17.42.0_x64.msix`；仅这一项以元数据精确名称定位，要求唯一且安全，未使用宽匹配猜内包。
- inner 中央目录声明大小及实际内存读取均为 **17,684,686 字节**；outer 中该 member 的压缩字节也为 17,684,686，CRC32 为 `1703B826`。inner SHA256：`8BBE627F0260D85797173B451FF98EE07DE02E43FC89BC4FA2571BA5845E1AB7`；仅记录身份，不以其代替同版本 GPU 后端/PDB 匹配。
- outer 中 14 个名字具有包扩展；只打开固定 inner **1 个**，其余 **13 个**包条目未打开或读取其中央目录。inner 中进一步嵌套包名称数为 0。
- inner 有 5 个 `.dll`、1 个 `.html` 名称；`.h/.hpp/.lib/.pdb` 名称数为 0，明确 GPU SDK 文件名命中 0。对 3 个安全身份/其他受阻名称只做目录名过滤，不展开、不输出正文或相关名称。不读取这 5 个 DLL、HTML 或其他 member 的正文。

## 3. reader 与安全边界

使用用户指定已安装 Python 标准库 `zipfile.ZipFile`，参数 `-I -B -X utf8`；不安装、修改 PATH、联网或执行官方组件。

- 补查脚本固定 outer 路径/hash、inner 全名；outer 最大 **32 MiB**、inner 最大 **128 MiB**、仅一层、仅两个中央目录，每份最多 50000 条目。没有来源目录发现、任意包搜索或其他 member 展开。
- 复用首轮自写 reader 的 `safe_name/classify/BLOCK`；先核对 helper SHA256 `5BD0D809C540A51556C978E517F8B240D272E32DE914704F90842027A7D42388`，用非 `__main__` 名载入定义，**未调用首轮 main/discovery/inspect_archive**。helper 读取后 hash 再核对，保持不变。
- 路径名拒绝绝对/盘符/冒号路径、点/父目录段、NUL/控制字符、重复分隔符及过长名称；输出/workspace/source reparse 检查。准确 inner 拒绝目录、加密、非 stored/deflate 压缩和超限大小；展开后核对长度、CRC 和 magic。
- 精确 stem（casefold）GPUInfoDLL/NVControlSetting，扩展 `.h/.hpp/.lib/.pdb/.dll`；另限定明确 GPU/NvAPI 系列头文件/库/符号名字及同时含 GPU/NVIDIA/NvAPI 与 SDK/API/guide/manual/reference/contract/readme/说明/文档的说明文件名。匹配只是名称线索，若命中仍不自动升级为 SDK/同版本证据。
- CPU/Intel、通用依赖、安全身份/凭据相关名字不展开。只读取中央目录元数据和固定内包容器字节；**未读取任何内包 `.h/PDB/用户文本/HTML/DLL` 条目正文**。归档全字节 SHA256/内包容器身份计算不是任意字符串扫描。
- 没有磁盘解压，补查内存展开总量为 17,684,686 字节，进一步嵌套展开 0；不把这个容器大小当作 member 实际展开总量或硬件测量。

## 4. 未覆盖与结论限制

1. outer 其他 13 个包条目的内部中央目录/正文；12 个通用依赖 appx；任何其他归档、安装位置或外部符号/SDK服务。
2. 所有 `.h/.hpp/.lib/.pdb/文档/用户文本/二进制` member 正文；PDB GUID/age 匹配、GPU DLL 导入导出/反汇编/IL、运行状态、硬件支持和参数单位等。
3. 以不明确文件名出现的 GPU SDK 说明、别名、源码/符号嵌入在普通二进制里的情况；零名字命中不能排除这些来源。
4. 包名带 `3.17.42.0`、outer hash 与旧 index 一致只核实本次来源身份，不能证明 GPUInfoDLL/NVControlSetting 同版本 ABI、初始化顺序、解除值或官方保存同步契约。

## 5. 实际执行、验证与交付

- 首轮 reader 执行 1 次、退出 0（历史）；bundle reader 本次执行 **1 次、退出 0**，errors 为空，stdout 汇总为中央目录 `[18, 372]`、名字命中 0、内存展开 17,684,686 字节。未执行旧 index、失败 PDB/IL reader 或首轮 main。
- 新 run TXT 保存解释器/参数、reader hash、起止时间、退出码及一次计数。v2 交付清单保存 JSON/log/reader hash、固定 outer hash 和首轮证据未改的核对结果；不是宿主测试或产品测试。各源码 helper 的未运行安全分支不宣称单测覆盖或硬件验证。
- 仅写工作区内 `native-gpu-archive-*` 和本报告；未改根 README/AGENTS、产品/UI/测试/三个 Unavailable/null store。**124 产品测试未运行**。未目标加载/执行、硬件、连接、GUI、进程/注册表查询、凭据读取、网络、安装、构建、工作树、提交/推送或工作区外写入；不宣称全宿主零写入审计。
- 旧 manifest 保留；独立 `native-gpu-archive-delivery-v2-hashes-2026-11-16.json` 列出当前全部交付绝对路径/hash（不含自哈希，自哈希见最终回复）。首轮原报告的历史 hash 可用 v1 快照核对。

本次 Changed paths（6 项；其他首轮交付不变）：

```text
.tools/official-read-investigation/native-gpu-archive-bundle-reader-2026-11-16.py
.tools/official-read-investigation/native-gpu-archive-bundle-result-2026-11-16.json
.tools/official-read-investigation/native-gpu-archive-bundle-run-2026-11-16.txt
.tools/official-read-investigation/native-gpu-archive-report-v1-2026-11-16.md
.tools/official-read-investigation/native-gpu-archive-delivery-v2-hashes-2026-11-16.json
docs/gcu-native-gpu-archive-sources-2026-11-16.md
```

没有新 GPU 契约来源，到此停止，不展开其余包，不猜 ABI 或硬件参数；根文档同步由主代理负责。
