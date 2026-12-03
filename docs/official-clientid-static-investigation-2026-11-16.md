# 官方客户端标识静态核对（2026-11-16）

## 本轮范围

用户同意先静态核对非秘密ClientId规则。本轮只用PEReader/MetadataReader在内存解析已核对哈希的预安装包托盘组件，未加载或执行官方组件，未连接本机服务、查询、设置或读取凭据内容；不改UI/产品源码、不运行测试或编译。探针result和永久attempt marker保持原样，没有再次连接。

## 发现

限定方法`UWP_Refactor.DataService.MQTTDatsService+<ClientConnection>d__25::MoveNext`：方法token0600019F，RVA29476，457字节，145指令，8个分支目标均落在指令边界。

- `IL_0007 ldc.i4.s 10` → `stloc.1`，在ClientId拼接中作为固定数字转字符串。
- `IL_0017 ldstr 70001D4B` → `IL_001C ldloca.s 1` → `IL_001E Int32.ToString` → `IL_0023 String.Concat` → `IL_0028 stfld clientId`。即静态前缀＋常量10，限定方法内不是随机独立标识。
- 固定前缀10 UTF8字节，包含1个下划线，其余为ASCII字母数字；拼接后12字节。只记录形状，未输出前缀或完整标识。
- `IL_0122 clientId`、`IL_0128 username`、`IL_012E password`随后传给`IL_0135 Connect`。这里只确认字段参与调用；未读取username/password字面量内容，也未确认服务端如何校验它们。

辅助脚本最初全面禁止GetUserString；观察非秘密ClientId写入链后，将唯一前缀token加入精确读取，并在读取前校验官方包/组件哈希和7个指令锚点。所有其他ldstr只输出token，不访问字符串值。脚本不打印ClientId前缀，只输出字节数和字符类别。前一次脚本生成发生转义语法错误（未运行官方组件或连接），已修正生成字符串替换问题，最终静态解析退出0；不是软件测试通过。

## 对上次拒绝的解释

临时探针采用`ptro_`加16位随机十六进制，共21字节、含1个下划线，匿名CONNECT的其余编码未见明显结构问题（独立只读审查，非抓包）。上次返回码2按[MQTT 3.1.1标准§3.1.3.1/表3.1](https://docs.oasis-open.org/mqtt/mqtt/v3.1.1/os/mqtt-v3.1.1-os.html)表示标识被拒绝；下划线是服务端可选接受字符，但**官方ClientId也含下划线，因此不能简单把下划线当作原因**。固定格式/前缀校验、客户端注册或身份关联均只是可能因素，尚无服务端实现证据，不能认定必须用官方密码。

不能复制官方固定ClientId重连：依照同一标准§3.1.4，重复ClientId可能导致既有客户端被断开。这里是协议风险，不宣称本机发生过或确定采用该实现。匿名新标识是否能接收、服务端是否需要身份、响应端口是否对应同版本官方broker，均未验证。

## 完整性与证据

- 源包SHA256：42129E493891A6972061AE9214D8443769CB23E14D8F6A2E912F366447A5B087。
- 托盘组件SHA256：7866EFFF1AEA9BF97E6A7385BEFD26A911871121B46EFBF0451EC9FD473831F2。
- 脚本SHA256：D060D98E97AE9F5E842E131E60143A721BA955B889044D0ED34C3E273823AFE4。
- 本轮接收后基线34源文件均未变；124测试入口仍未运行，生产三个Unavailable适配器+null store保持。未进行全宿主/全官方文件审计。
- `.tools/official-read-investigation/clientid-metadata-readonly-2026-11-16.ps1`：限定离线解析脚本。
- `.tools/official-read-investigation/clientid-il-2026-11-16.txt`：最终指令与聚合形状，不含凭据/原始标识。
- `.tools/official-read-investigation/clientid-static-verification-2026-11-16.json`：解析与源码哈希核对。

## 下一步

继续先静态追查服务端CONNACK=2的校验分支；若无法安全读取就报告缺口，不解壳、不执行目标、不复制官方身份、不读取凭据或扩大宿主实验。任何新连接须另行确认单次范围。实时三档偏移、JSON模式映射和双向同步仍未接通。

## 独立静态复核

子代理只读审查确认当前日志未输出前缀/密码原文，通用ldstr不解码、仅精确非秘密prefix读取，Connect仅是IL文本，不是脚本连接。指出异常日志原可输出Exception.Message，已改为异常类型＋固定提示，最终再次静态解析退出0。整个组件字节包含于内存中，不将“未解码凭据字面量”夸大为完全未接触含凭据的字节。复核不证明broker实际接受官方标识、运行组件身份或认证要求。
