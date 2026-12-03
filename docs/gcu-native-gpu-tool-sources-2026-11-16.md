# GPU 原生静态分析工具与可靠来源（2026-11-16）

## 实际状态

本轮先换证据来源，不重跑已失败 GCU 托管方法或旧 PDB reader。主代理查本机已知工具位置与权威文档，子代理检查官方归档目录。尚未下载、解包、导入或安装新的分析工具，也尚未反汇编 GPU 函数。

## 本地工具覆盖

PATH 上检查 dumpbin.exe、llvm-objdump.exe、objdump.exe、cdb.exe、ildasm.exe、7z.exe，无结果。读取已知 Git/runtime 目录的文件名：

- D:/Tools/Git/Git/usr/bin（366 项）
- D:/Tools/Git/Git/ucrt64/bin（159 项）
- bundled runtime dependencies/bin/fallback 与 override（各 1 项）
- bundled Python Lib/site-packages（76 项）

这些目录中未匹配 objdump/dumpbin/llvm/capstone/iced/distorm/pefile/lief/7z/readelf 名称。只读 Windows Kits/10 顶层发现 UnionMetadata，没有据此断言全机未安装 SDK。目录有 README.md 时先读；没有全盘扫描、注册表/进程查询或执行候选程序。

**结论只适用于已检查位置，不是全机不存在反汇编器。** 详细目录计数和覆盖限制见 .tools/official-read-investigation/native-gpu-tool-sources-2026-11-16.json。

## 成功获取的权威说明

1. [LLVM llvm-objdump 文档](https://llvm.org/docs/CommandGuide/llvm-objdump.html)：可读取 object/已链接 image 并反汇编，支持 --start-address 和 --stop-address 约束范围。这是后续可靠工具选项，但当前检查范围内没有可执行文件。
2. [Microsoft x64 调用约定](https://learn.microsoft.com/en-us/cpp/build/x64-calling-convention?view=msvc-170)：整数前四参数经 RCX/RDX/R8/R9。这是解释指令的数据传递依据，不能凭此猜厂家函数参数、单位、解除值或结构布局。
3. [iced-x86 发布者 PyPI 文档](https://pypi.org/project/iced-x86/)：提供 Decoder/Formatter、16/32/64 位指令解析及 Windows 预构建包，可作为比自行写 x64 解码器更小的分析工具来源。

读取上述页面使用专用 web/search_service；初始 web 工具代理失败，备用连接器成功获得页面。没有向网站上传官方文件或凭据，没有使用 shell/任意网络工具绕过网络权限，没有下载 package。网页内容不是执行指令来源。

## 待用户确认的最小工具方案

候选为 iced_x86-1.22.0-cp311-abi3-win_amd64.whl，发布页报告 849.7 kB，SHA256：

0c038ffb32220488f264f44b321d0062536e1290629a01008756e86669eb856d

发布页标注没有 Trusted Publishing/provenance；发布页哈希可核对下载内容，**不等于独立签名认证或工具安全验收**。本轮未下载、不宣称已通过校验。后续如获明确许可，全部下载与工具展开只置于本工程 .tools 内，不系统安装、不写 C 盘、不改 PATH，使用现有 Python -I -B 并定向工作区 TEMP；分析只读固定哈希的 GPUInfoDLL 文件，不执行/加载该官方 DLL、调用 NVAPI 或运行硬件负载。第三方分析包本身须导入运行，这与只读文件数据不同，需要用户同意。

后续分析范围仍要区分：可靠解码可确认指令边界与寄存器/内存操作，不自动恢复函数原型、官方三档同步契约或安全恢复语义。先限定已知导出入口和对应 PE function 范围，不扫描用户字符串/凭据，也不因得出指令结果而启用产品硬件适配器。

## 官方归档侧任务

侧任务首轮实际读取 appxsym 和驱动 ZIP 的中央目录，2 归档/5 条目/0 GPU 来源名命中；没有展开 PDB 或任何普通文档正文。主包 msixbundle 与准确内层 msix 的来源/哈希已在既有 gcu-plugin-package-index 记录中，主代理据此补充同一只读中央目录任务，不重复旧失败 PDB 路线。

补查已完成：固定 msixbundle 外层 18 条目、准确 msix 内层 372 条目；只在内存读该 17,684,686 字节容器。加上首轮，总计 3 个磁盘归档＋1 个内包、395 条目，GPU 来源名命中 0；内包没有 .h/.hpp/.lib/.pdb 条目。未读文档/二进制/PDB条目正文，外包其他 13 个包及通用依赖内部未覆盖，不推断官方没有 SDK。两份归档 reader 各执行一次退出 0，不是产品测试。主代理回读 v2 清单中 9 项交付哈希全部一致；首轮原证据与报告快照保留。详见 docs/gcu-native-gpu-archive-sources-2026-11-16.md。

## 工程纪律与验证

本轮只新增静态调查/工具来源记录，维护根 README.md/AGENTS.md；不改产品 src/tests/UI，三个 Unavailable 适配器和 null store 保留。124 产品测试入口未运行，未编译/安装/运行官方程序/硬件/连接/提交推送。

收尾记录 .tools/official-read-investigation/native-gpu-tool-verification-2026-11-16.json 包含源码/官方档案/归档/交付哈希。哈希只证明被列出文件，不是全宿主写入审计。

关键目录：src/ 和 tests/ 是原产品，docs/ 是调查报告；.tools/official-read-investigation/native-gpu-tool-* 与 native-gpu-archive-* 保存本轮来源/归档 reader、结果和验证，旧失败证据保持不动。
