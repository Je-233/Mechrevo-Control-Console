# 官方状态被动接收结果（2026-11-16）

## 范围与实现

用户专项允许一次本机官方状态被动订阅调查，最多30秒。临时探针使用预装Node标准库net，不加载官方客户端/服务，不安装依赖；目标固定127.0.0.1:13688，MQTT 3.1.1匿名、Clean Session、随机独立ClientId、无will。允许的出站帧仅CONNECT、exact Fan/Status和Tray/Status QoS0 SUBSCRIBE、DISCONNECT，无PUBLISH/GETSTATUS/GETSUPPORT/切档/写设置/凭据读取/重试。仅允许记录OperatingMode与FanBoostEnable的小范围枚举，保留retained标记，不落盘原始载荷。

接收前排他创建attempt marker，失败或中断也消耗本次授权；标记永久保留，禁止删除后重跑。独立子代理静态审查发现原结果文件防重复窗口，修正为连接前原子marker后局部复核关闭该项。静态复核不等于运行测试；目录并发替换、断电持久性及独立硬实时保证不在本临时调查证明范围内。

## 实际结果

- 2026-11-16 19:54:47（Asia/Shanghai），仅一次连接。
- TCP连通并收到MQTT CONNACK，返回码2；客户端判定connection_rejected，11ms后记录socketClosed=true。
- 实际出站日志只有CONNECT；未发送SUBSCRIBE或DISCONNECT（MQTT会话未获接受），未发送任何PUBLISH/查询/控制帧。
- received为空，subackCodes=null；没有收到模式、偏移或其他状态，不能称订阅成功。已停止，没有重试。
- 执行工具返回退出1；脚本将未获取状态的退出状态设置为2。结论依据落盘协议记录，不将任何退出码当成功。

按照[OASIS MQTT 3.1.1标准，表3.1](https://docs.oasis-open.org/mqtt/mqtt/v3.1.1/os/mqtt-v3.1.1-os.html)，返回码2表示客户端标识被拒绝，不等于用户名/密码错误，也不证明必须采用官方凭据。此次随机ClientId有下划线；标准要求服务端接受的基础字符集合是字母数字，下划线属于可选接受字符，可能是拒绝因素，但没有服务端原因证据，不能确定根因。不得为验证该推测自行改标识重连、复制正在使用的官方标识或读取凭据。

## 完整性与局限

接收前后34个src/tests源文件与15个官方档案SHA256完全一致。产品源码/UI未改，三个Unavailable适配器与null store保留；124测试入口均未运行，未编译、启动GUI或调用硬件。此哈希核对仅覆盖这些文件，不是全官方目录、服务日志或全宿主零写入审计；本机broker可能自行记录连接日志。回包证明该端口有响应方，不证明其官方服务身份、运行版本或可信读回能力。三档JSON映射/实时偏移/双向同步仍未实现。

## 证据目录

`.tools/official-read-investigation/`：
- `passive-status-probe-2026-11-16.cjs`：一次性调查脚本，不属于产品；SHA256 203C0027AD0348799646699893E0D53BA6FCA6D7ADF54BFAEEAE2E5102F51B2C。
- `passive-status-attempt-2026-11-16.json`：连接前永久授权消耗标记。
- `passive-status-result-2026-11-16.json`：实际协议结果，不包含凭据、ClientId或原始载荷。
- `passive-status-source-before-2026-11-16.json`、`passive-status-profiles-before-2026-11-16.json`：只读基线。
- `passive-status-verification-2026-11-16.json`：语法检查、执行退出与接收后哈希核对。

## 后续边界

本次授权已用完。若继续，先只读核对官方非秘密客户端标识约束及本地来源，再提出新的单次被动联调范围。真实认证、查询、三档变更、官方写入和硬件验证均不在本次授权内。不改变UI，不将文件保存值冒充实时偏移。
