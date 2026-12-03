# 官方三档偏移：界面显示与保存档案对照（2026-11-17）

## 本轮结论

当前读取的15个命名档案中，三个Activated=true的Profile-1档案，与用户提供的官方界面值各有一组唯一的核心/显存数值对匹配。数值相关性支持这些文件作为保存值读取来源候选，不等于已核实模式编号契约、当前Profile选择规则、驱动生效值或双向同步。

| 官方界面证据（均Profile-1） | 核心偏移显示 | 显存偏移显示 | 本轮数值唯一匹配的已激活档案 |
|---|---:|---:|---|
| 办公：用户截图 | +70 MHz | +350 MHz | Mode2_Profile1.json |
| 游戏：前轮主代理窗口观察交接 | +100 MHz | +410 MHz | Mode1_Profile1.json |
| 狂飙：用户截图 | +150 MHz | +650 MHz | Mode3_Profile1.json |

游戏项只来源于前轮交接，未在本轮重新观察窗口，也没有新增游戏截图。两张截图的独立核对及文件身份记录见 official-offset-ui-evidence-2026-11-17.md。档案字段本身无单位声明，本轮数值与MHz界面显示一致，不据此推断其他字段单位。

## 读取范围与结果

- 精确复用 docs/official-read-snapshot-2026-11-16.json 中列出的15条官方档案路径，不搜索新目录、不读取账号或协议凭据。
- 原始目录：C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\UserPofiles。
- 从同一次字节读取解析Name、Activated及GPU.CoreClockOffset/GPU.MemoryClockOffset，计算SHA256后再次只读核对文件哈希；15项均稳定且与11月16日快照一致。这不是原子目录快照或运行时并发验收。
- 其余12个Profile-2至Profile-5档案均Activated=false、两偏移字段为0；不据此替用户选档、不把0当作驱动实测或安全解锁。
- 原始结构化记录：.tools/official-read-investigation/official-offset-profile-correlation-2026-11-17.json；其中保存读取时间、各档案身份、数值匹配和本轮34项产品源码基线。

## 尚未核实的边界

1. JSON ModeN编号与官方模式名称的调用链仍未核实；不能将数值相关性变成写入映射，也不能套用托盘0/1/2编号。
2. Activated字段的官方选择/切换语义、多Profile的保存顺序和并发规则尚未核实。本轮三个Profile-1相匹配，不覆盖用户以后切Profile或修改偏移的情况。
3. GPUInfoDLL的getter读取GPU性能状态，不是三档保存档案来源；不拿当前GPU的一组值填满三档。
4. 官方保存、应用和通知契约仍未知；不直接写官方C盘JSON，不绕过已拒绝连接试ClientId/密码。
5. CPU功耗、GPU锁频单位/安全范围/解除/冲突恢复及真实负载接口的缺口没有因本轮对照而消失。

## 工程变更与验证限制

本轮只新增此报告、截图证据报告及一份结构化对照记录，并同步根README.md/AGENTS.md。不改产品源码/UI/依赖/构建产物，不编译、不运行124个产品测试入口、不启动或操作GUI、不切档、不执行官方二进制/硬件调用、不连接服务/网络、不提交推送/建工作树。生产仍为三个Unavailable适配器及null store；真实读取显示、锁频和双向同步未接入。

本轮收尾逐项核对记录位于 .tools/official-read-investigation/official-offset-profile-correlation-verification-2026-11-17.json。文件级哈希核对不等于全宿主零写入审计。
