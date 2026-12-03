# GPU 锁频公开契约独立核对（2026-11-16）

## 结论

**在本轮实际读取的两份 NVIDIA 官方公开头文件中，未找到能够可靠对应本机锁频派发常量 `0x39442CFB` 与结构头 `0x2030C` 的公开定义。按指定范围到此停止，不生成调用契约。**

这是“所读版本/文件范围内未找到公开对应关系”，不是“厂家没有该 API”，也不是证明本机派发目标不存在。

## 输入与身份

| 输入 | 实际读取范围与身份 |
|---|---|
| 工程内已验证的 `nvapi.h` | 全文 26247 行、1393432 字节；文件内日期 Oct 29, 2026；SHA256 `9F301D0B362A017143D833CCB64D55B2D9CBD6A5C9705C11032C1D74335A6858`；Git blob `3a3a023c4f0562c8f76fa7c523062c7a6ad0c19f`。本轮重新计算并与既有身份吻合，没有重新下载或改写。 |
| 官方 `nvapi_interface.h` | 从 NVIDIA/nvapi 的提交 `51e5aae4bc40c3ccd3fb7d4dfd94256e7bfc496e` 读取全文 558 行、31781 字节；SHA256 `57DC6D5651B5811B5E76E3AD07B37B40DC1A16B50DA571F262F20AE3F31326BB`；Git blob `2d1d252d222f1424c79e110958241361872a21cb`，与 GitHub 文件读取所得 blob 身份吻合。网络字节只保留在内存，未另存头文件快照。 |

本轮的可复核版本身份以以上内容哈希/blob 为准；不把 nvapi_interface.h 的提交号未经核实地套给既有 nvapi.h。两份输入均成功按 UTF-8 完整解码，派发表尾部及闭合声明已核对，不用截断展示结果作“不存在”的证据。

已先读取根 README/AGENTS 和既有单位读回报告。docs、.tools、.tools/official-read-investigation 在进入时未发现 README.md。根 README/AGENTS 由主代理同步，本侧任务不修改；主代理可能并行更新它们，不能将其内容变化归因于本侧任务，也不作根文档前后不变断言。

## 检查方法与结果

1. 在两份头文件全文中比较准确数值字面量：忽略十六进制大小写及 C 整数后缀，同时核对等值十进制 `960769275` / `131852`。这是字面量核对，**没有执行预处理、求值版本宏、计算 sizeof 或重新推导任何单位/偏移布局**。
2. 按声明/标识符名称检查锁频关系：对下划线及 PascalCase 分词，检查 Lock/Locks/Locked/Locking 与 Clock/Clocks/Clk/Freq/Frequency/Frequencies/Boost 的组合；Clock 中的字符串“lock”不算锁定。另查看明确“clock lock / lock frequency”等相邻词说明。
3. 完整读取并解析 nvapi_interface.h 第 32–555 行的派发表：**524 个候选行全部解析为 524 条名称/id，遗漏候选行 0、重复 id 0**。

| 检查项 | nvapi.h | nvapi_interface.h |
|---|---|---|
| 精确值 0x39442CFB（含等值十进制） | 0 处字面量 | 0 处字面量，524 条派发表中匹配 0 条 |
| 精确值 0x2030C（含等值十进制） | 0 处字面量 | 0 处字面量 |
| 明确锁频结构/函数名称组合 | 未找到 | 未找到 GPU 锁频派发表名称 |
| 明确锁频相邻词说明 | 未找到 | 未找到 |

**结构头不是靠“搜索字面量为零”就能排除所有宏生成的版本值。** 本轮没有做尺寸身份反推；缺少公开名称、声明和目标 id 的明确关联，故不能将任何同大小结构认定为 0x2030C 的契约。

## 已核对但不能替代的公开名称

- nvapi_interface.h 第 131 行为 `NvAPI_GPU_GetAllClockFrequencies` → `0xdcb616c3`，不是目标 id。nvapi.h 第 5510–5512、5536 行说明它是频率结构查询声明，不是锁频设置契约；这里不分析其单位或布局。
- 第 126–129、132 行有性能状态/超频状态查询名称，但没有目标 id。它们不能仅因名称相关就替代本机锁频派发。
- 名称分词真正含 Lock 的公开 API 为 `NvAPI_VIO_IsFrameLockModeCompatible`：nvapi.h 第 23271–23293 行说明检查 SDI 设备帧锁模式兼容性，nvapi_interface.h 第 457 行 id 为 `0x7bf0a94d`。它不是 GPU 核心/显存频率锁定契约。

因此，本轮仍不能从这两份公开头文件确认目标函数签名、0x2030C 字段含义、参数单位、零值解除、恢复或硬件支持。未使用第三方私人 API 声明作契约。

## 执行边界与交付

仅对工程内指定公开头/文档作只读检查，并只读 GitHub NVIDIA/nvapi 官方文件及用于固定来源的 main 引用元数据。未下载整个 SDK、找遍互联网、任意扫描本机官方二进制字符串；未运行 decoder、产品测试/编译、官方 DLL，未连接服务/硬件或查询进程、注册表、凭据。不重复主代理 post-AL 辅助函数解码或上一轮单位/偏移布局核对。

本侧任务仅新增以下两文件，其他文件与历史证据不改；未提交、推送或新建工作树。输入与报告哈希在 JSON 中记录；JSON 自身哈希在最终交付答复中列出，避免自引用校验。

- 报告：D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\docs\gcu-native-lock-public-contract-review-2026-11-16.md
- 证据：D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\official-read-investigation\native-lock-public-contract-review-2026-11-16.json
- 已读本地 nvapi.h：D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\.tools\official-read-investigation\native-gpu-public-nvapi-header-2026-11-16.h
- 已读前置报告：D:\Tools\Codex\Codex Project\机械革命控制台-增强版\性能测算-模块\docs\gcu-native-gpu-unit-readback-2026-11-16.md

## 官方来源

- [既有 nvapi.h 的内容 blob](https://api.github.com/repos/NVIDIA/nvapi/git/blobs/3a3a023c4f0562c8f76fa7c523062c7a6ad0c19f)（GitHub 官方 blob 资源；对应已验证内容身份，不将 blob 当提交号）。
- [固定提交的 nvapi_interface.h](https://github.com/NVIDIA/nvapi/blob/51e5aae4bc40c3ccd3fb7d4dfd94256e7bfc496e/nvapi_interface.h#L29-L32)。
- [派发表中时钟查询条目](https://github.com/NVIDIA/nvapi/blob/51e5aae4bc40c3ccd3fb7d4dfd94256e7bfc496e/nvapi_interface.h#L126-L132)。
- [派发表中 VIO 帧锁条目](https://github.com/NVIDIA/nvapi/blob/51e5aae4bc40c3ccd3fb7d4dfd94256e7bfc496e/nvapi_interface.h#L457)。

范围到此停止：结论只覆盖上述实际读取的版本和两份文件，不宣称 NVIDIA 或整机厂家没有其他公开/非公开 API。
