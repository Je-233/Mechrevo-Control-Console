# Intel CPU 指标映射静态补查（2026-11-20）

固定版本的资源声明已确认：PackageEnergy → 数字 ID 1000 / Package TDP / W；CpuCoreFrequency0 → 41 / Core 0 Frequency / GHz；CpuDieTemperature → 2701131778 / CPU Die Temperature / °C。这是文件中的元数据映射，不是本机可用指标清单、实际读值或硬件标定结果。

## 映射与换算

唯一读取的资源为 IntelOverclockingSDK.Metadata.MonitorMetadata.xml：ManifestResource token 0x28000004，载荷文件偏移 0x0005A35C，71567 字节，SHA256 A563BC4FC7A42A5ACB61C35DAACB28C9AD5814138228CB1B843BDADEE212DE83。读取依据是 MonitorMetadataManager.Initialize（0x0600027E）IL_0005 的完整资源名字面量及 IL_000A 的 GetManifestResourceStream 引用；调查脚本通过 PE 原始字节提取，没有调用目标程序集的方法。

| 资源字符串 id | 数字 monitor_id（uint） | Name | Units | FormatString | 资源行 |
|---|---|---|---|---|---|
| PackageEnergy | 1000 / 0x000003E8 | Package TDP | W | 0 | 741 |
| CpuDieTemperature | 2701131778 / 0xA1000002 | CPU Die Temperature | °C | 0 | 823 |
| CpuCoreFrequency0 | 41 / 0x00000029 | Core 0 Frequency | GHz | 0.00 | 149 |

三条记录只有 Name、Units、FormatString、Description，没有倍率或缩放项。Name 的 isL10nKey=true，Units=false；已读加载器直接取文本，未见本地化转换。温度原始 XML 用 &#0176;C，XML 解析后为 °C；JSON 的 xml 字段是解析后的文本，换行及字符引用已标准化，不能当成逐字节原文。

按这些 Units 声明归一化：W → W 数值不变，°C → °C 不变，GHz → MHz 乘 1000。这是单位换算，SDK 的已读客户端方法没有执行该倍率。FormatString 的 0 / 0.00 是显示格式，不是倍率或采样精度。PackageEnergy 的描述文本是“Amount of energy used by the CPU Package.”，而 Units 明确为 W、Name 为 Package TDP；不能凭名字将其当累计焦耳，也不能据此证明它是瞬时/平均功率或某个功率限制。服务端数值和时间语义仍未知。

## 关联链与初始化行为

- 0x0600027E 在 IL_0099–00AD 读取字符串 id，在 IL_00BC–00F4 读取 monitor_id 并经 UInt32.TryParse 写入 MonitorId。缺少数字属性时保留 uint 全 1；解析失败分支 IL_010D 引用 LogError，本次未展开日志函数。
- 同方法的四个直接谓词 0x06000280–283 按 item 的 name 属性选 Name、Units、FormatString、Description；分别设置 MonitorMetadata 字段。Name/Units getter 与 setter 已核实是原样读写同一后备字段 0x040002D0 / 0x040002D1，没有转换。
- CreateClientMonitor（0x0600026C）复制服务返回的 XtuMonitorData.Id/上下限；IL_003B 调 TryGetMonitor（0x0600027D），后者要求匹配数为 1，再取 Single。第二层谓词 0x06000B1A/0x06000B1B 在 IL_0002 调 get_MonitorId（0x0600027A），IL_000D 与请求 uint 做 ceq。MonitorId 属性 0x1700008E、签名 280009 将该 getter 与已读 setter 0x0600027B 关联。
- 匹配成功后 CreateClientMonitor 的 IL_0045/004A 复制 Name，IL_0052/0057 复制 Units，IL_006D/0072 复制非空格式。匹配失败只将数字 ID 转为 Name，未补单位；没有设置 Value 或换算实测值。旧报告已核 GetValue 直接转发远端 decimal。
- MonitoringLibrary..cctor（0x0600026F）仅创建本地列表和锁对象，设置 channelFactory=null、initialized=false、isConnectionSuccessful=false。MonitorMetadataManager..ctor（0x0600027F）仅建立本地列表。其 Initialize 读取内嵌 XML、构造元数据列表、缓存谓词，结束时 Dispose 流；本次已读这些方法没有服务连接或硬件设置调用。

完整 Initialize/Start 的既有 WCF Connect/Start 行为仍见上一轮报告，不能据本轮本地初始化结论外推服务端无写入。也未验证已有服务、权限、指标是否返回、采样周期、缓存新旧、无效值和 package 覆盖范围。

明确剩余被调点：get_MonitorId 0x0600027A 在新根之后第三条辅助调用边，其签名 200009 和属性关联已记录，方法体未读；没有把它另立新根。已核客户端构造器/访问器沿用旧 JSON，不重复展开。日志、未知程序集及其他资源全部停止；不扩展新源或运行 CPU 采样。

## 产物与核验

只新增 .tools/main-measurement-2026-11-20/intel-monitoring-mapping.ps1、同目录 intel-monitoring-mapping.json，以及本报告。新脚本读取旧脚本文本，对固定根、输出、辅助方法白名单和资源读取做唯一锚点替换后执行文件解析；不执行目标 IL。旧 script/json/report 的原始 SHA 在新 JSON previousDeliverySha256 中逐个保存并核对不变。README/AGENTS 留给主线程。

输入仍为 C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\IntelOverclockingSDK.dll（735024 字节，6.4.1.24）。读取前后 SHA256 均为 FD5BAD91B8ECA581E85C9B47355EC1E1255BBC1266457921CAD2C4BA7019FBA8。

正式生成退出 0；21 个方法体、1028 IL 字节、327 条指令、0 解码错误，分支/异常边界有效；读取 1 个被点名资源，仅输出 3 个目标记录。PowerShell 语法错误为 0。静态核验对照 PE 原始方法体及资源载荷哈希，并按 XML 的换行/字符引用规则比较三个目标记录；不属于产品或宿主测试。

在工程根目录执行新脚本可生成结果；已有 JSON 时拒绝覆盖。复核命令：

~~~powershell
& '.tools/main-measurement-2026-11-20/intel-monitoring-mapping.ps1' -InspectOnly
~~~

TEMP/TMP/XDG_CACHE_HOME/DOTNET_CLI_HOME/NUGET_PACKAGES 均设在工程目录；未编译、下载、加载目标、BinaryFormatter 反序列化或查询宿主/硬件。未提交、推送或创建工作树。

新脚本 SHA256：322E2DB9D072A32DE39058CC60E4DC2BAF17D426FA8B6D46E7515690516BF2A1。
新 JSON SHA256：FC374C98C51122F957CA95EF52C054C7963543902013AB4AD1254DF7D274BC4C。
