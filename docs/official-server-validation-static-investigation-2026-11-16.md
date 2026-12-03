# 服务端客户端标识校验：静态调查（2026-11-16）

## 范围

用户同意继续只读检查拒绝客户端标识逻辑。本轮只读取官方安装目录下两个EXE及独立MQTT库的元数据/IL，不加载执行组件、不解壳、不连接服务、不读取字符串字面量或密码内容，不修改官方文件、UI或产品源码。子代理并行只读枚举直属目录的相关依赖、版本和哈希。未运行软件测试、编译或GUI；既有一次连接attempt marker保持，不重连。

## 新发现与实际证据

### 1. 确认磁盘上的桥接与协议库引用关系

`UniwillService/GCUBridge.exe`包含`MQTT_SERVER.MQTTServer`类型，字段`mqttServer`，以及`ValidatingMqttClients`、`LocalHostNetwork`、`OutofLocalHostNetwork`方法。其AssemblyReferences明确引用`MQTTnet version=2.8.5.0`。

独立文件`UniwillService/MQTTnet.dll`实际存在，144384字节，文件版本2.8.5、产品版本1.0.0，SHA256 A0E07D2F2BD999DB9FFD727343C98609135BAAD814BC9BCB7AC45526FAF0C6E1。该库存在可正常解析的`MQTTnet.Server.MqttClientSessionsManager`，不是将客户端M2Mqtt库当服务端。两个直属目录按MQTT/broker文件名筛选还发现`MyControlCenter/M2Mqtt.Net.dll`（客户端库，50688字节，4.3.0.0），不扩展为其他安装位置或全部子目录。

引用证明磁盘Bridge声明依赖同版本MQTTnet，不证明上次13688端口响应进程身份或运行时实际装载该文件。

### 2. 真正应用层校验无法正常解释

限定Bridge五个方法：

| 方法 | token / RVA | 静态读取结果 |
| --- | --- | --- |
| StartMqttserver | 06000049 / 17492 | 可取得59字节body，IL解码失败 |
| ValidatingMqttClients | 0600004C / 8667 | 方法体读取错误 |
| LocalHostNetwork | 0600004D / 17880 | 方法体读取错误 |
| OutofLocalHostNetwork | 0600004E / 17996 | 方法体读取错误 |
| <ValidatingMqttClients>b__37_0 | 06000052 / 18152 | 可取得34字节body，IL解码失败 |

共3次body错误、2次解码失败；没有可靠指令流，不猜比较对象、白名单、标识格式或拒绝分支。这是静态工具读不出的边界，不据此确定具体保护方式。最初继承解析器吞失败导致外层退出0，已收紧为汇总失败并请求非零退出；最终shell观察退出1、`STATIC_DECODE_FAILURES=5`，明确不是成功解析。辅助脚本初次路径转义错误已修正，未因此执行任何官方代码。

### 3. 独立协议库仅提供通用回调机制

`MQTTnet.Server.MqttClientSessionsManager::ValidateConnection` token060000C0，RVA14860，75字节IL，完整26指令、1分支目标边界有效。

- `IL_0006 get_ConnectionValidator`，未设置时`IL_000D ldc.i4.0` → ret。
- 有回调时，从连接报文取ClientId、Username、Password、WillMessage和adapter.Endpoint，构造`MqttConnectionValidatorContext`。这些是IL字段访问名称，未读取任何运行值或凭据。
- `IL_0039 get_ConnectionValidator` → `IL_003F Invoke`，然后`IL_0045 context.get_ReturnCode` → ret。

此方法没有明确字符/前缀校验分支，也不直接设置返回2；它把决定权交给应用提供的回调。不能把“这个方法没有字符检查”推广为整个协议库/应用不检查标识。该回调是否由上述Bridge方法配置、什么条件返回2、匿名连接是否允许，均无已解码调用链可证。最终库静态解析退出0、失败0，不是宿主测试或功能验收。

## 可确认和不可确认

可确认：磁盘Bridge引用MQTTnet2.8.5.0；库的限定连接验证方法可读；Bridge存在应用校验入口但本工具无法正常解析。

不可确认：上次返回2究竟来自哪个分支、下划线/随机前缀/身份关联是否影响、是否需要官方认证，以及官方模式/每档偏移消息格式。不能复制固定官方ClientId、试密码、自动重试、发送GETSTATUS或直接写JSON来绕过这些缺口。

## 证据与完整性

`.tools/official-read-investigation/`：
- `server-metadata-readonly-2026-11-16.ps1`：标准PEReader解析器，IL方法精确白名单，无GetUserString，无官方组件加载；SHA256 B3571B65B46EB4785484614A570FE4B4BEB7BA38AB8BF1EBAE9322CD1F456C7A。
- `server-service-inventory-2026-11-16.txt`、`server-bridge-inventory-2026-11-16.txt`、`server-library-inventory-2026-11-16.txt`：限定类型及桥接AssemblyReferences。
- `server-bridge-validation-il-2026-11-16.txt`：五项无法解析的明确失败记录。
- `server-library-validation-il-2026-11-16.txt`：库通用验证回调完整IL。
- `server-static-verification-2026-11-16.json`：哈希、退出、失败数及源码完整性。

当前34个src/tests源文件SHA256与上次接收后基线一致；UI、三个Unavailable适配器与null store不变，124测试入口仍未运行。根README/AGENTS和调查文档同步。哈希只覆盖列出的文件，不是全宿主零写入审计。

## 当前结论

本次静态调查到此停止，**未找到可确认的拒绝条件，也未接通实时偏移读取或双向同步**。下一步需要能证明合法接入方式的官方文档/SDK或可正常解析的应用层验证实现；在获得证据前不继续宿主试错，不把方法名或客户端线索当作已验证接口。

## 独立静态复核

子代理回读当前脚本哈希与verification一致，未发现目标执行、联网、配置或凭据值解码路径，确认结论仅通用回调，不证明真实拒绝条件或运行broker身份。整个组件字节会被读入内存，不将“未解码字面量”夸大为未接触字节；26指令/1分支核对不是完整类型/栈验证。脚本哈希与此次执行由主代理单独保存于verification，不将子代理静态阅读当运行验证。
