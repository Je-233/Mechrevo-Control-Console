# 处理器测温依赖

| 文件 | 来源 | 字节数 | SHA-256 文件摘要 |
| --- | --- | ---: | --- |
| `PawnIOLib.dll` | [PawnIO](https://github.com/namazso/PawnIO) 2.2.0 安装包的 x64 库 | 39,248 | `D71F62627D66983BB9F5B1C269F27BCD8C1B8A46E794377A6330F84C198F4443` |
| `IntelMSR.bin` | [PawnIO.Modules](https://github.com/namazso/PawnIO.Modules) 0.2.12 模块包 | 5,452 | `30A5A302283DE1E080DFEE99E686ECA91D7E53E911095CB91A320FB961F1CE12` |

来源文件 `PawnIO-setup-2.2.0.exe` 的 SHA-256 为 `1F519A22E47187F70A1379A48CA604981C4FCF694F4E65B734AAA74A9FBA3032`，`PawnIO-modules-0.2.12.zip` 的 SHA-256 为 `09698897CE19B92F1043A2E322CFCF0B1FE823E0B576971B178A65244FB0AF9D`。摘要可用于核对文件内容。实际读取还需要单独安装匹配的驱动。

官方二进制与开源代码的许可条款有区别。PawnIO 源码采用 GPL-2.0-or-later，附 IOCTL 例外。PawnIOLib 和 IntelMSR 的源码采用 LGPL-2.1-or-later。分发前请核对上游相应版本及发布包的许可条款。
