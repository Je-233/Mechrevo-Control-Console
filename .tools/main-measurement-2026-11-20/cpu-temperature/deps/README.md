# 静态提取的 CPU 温度读取依赖

仅保存官方发布文件中的 x64 SDK 和 IntelMSR 模块。提取与核对没有执行安装器、加载 DLL/模块/驱动或访问本机硬件；文件存在不代表已获准安装或加载。

- `PawnIOLib.dll`：39,248 字节，PE32+ / AMD64 (`0x8664`)，SHA256 `D71F62627D66983BB9F5B1C269F27BCD8C1B8A46E794377A6330F84C198F4443`。导出表包含 `pawnio_open_nt`、`pawnio_load_nt`、`pawnio_execute_nt`、`pawnio_close_nt`。
- 对落盘 DLL 执行 `Get-AuthenticodeSignature` 得到 `Valid / Authenticode`，签名者 `CN=namazso.eu, O=namazso`，证书指纹 `F380DCC9F706E2756A5047B832FFE719E1BC35F5`，时间戳机构为 Microsoft；文件和产品版本均为 `2.2.0`。该检查验证 DLL 文件签名，没有加载其代码。
- 来源为 `../../PawnIO-setup-2.2.0.exe`，3,410,960 字节，SHA256 `1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032`。PE 资源 `RT_RCDATA / 105 / 1033` 位于文件偏移 445032，长度 2919482，SHA256 `F98CE0660A9E304CB83EB608F80741220578B29527ACA0A94D4B4D449C1CFE8B`。
- 使用已有 Node 24.22.3 的 `node:zlib.zstdDecompressSync` 在内存中解压资源，得到 24,066,685 字节的 CAB，SHA256 `C2F74446DDEBABEEAA8A5FE36C3BE3622EDB4FAC0635D81ABBA331A817F432B0`。纯文件解析 CAB 的第 13 号文件记录、第 7 号文件夹（均从 0 开始），合并未压缩 CFDATA 后取偏移 0、长度 39248；另一份同名 DLL 的机器类型是 ARM64，没有保存。
- `IntelMSR.bin`：5,452 字节，SHA256 `30A5A302283DE1E080DFEE99E686ECA91D7E53E911095CB91A320FB961F1CE12`。由 Python 标准库 `zipfile` 读取 `../../PawnIO-modules-0.2.12.zip` 中的同名条目，源 ZIP 为 83,556 字节，SHA256 `09698897CE19B92F1043A2E322CFCF0B1FE823E0B576971B178A65244FB0AF9D`。ZIP CRC 由解压读取验证；模块未执行，未将其摘要等同于模块签名验证。

这些摘要绑定实际内嵌文件，不能据此声称与公开源码可复现构建一致或本机兼容性已验证。来源与许可背景见 [CPU DTS 方案](../../../../docs/cpu-dts-read-plan-2026-11-21.md)。
