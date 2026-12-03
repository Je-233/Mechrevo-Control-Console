# 官方 Profile 索引已有证据独立审查（2026-11-17）

## 结论与范围

**有可复用的声明/磁盘定位正面证据，但没有可直接用于读取当前索引、选择档案或实现官方同步的已核实接口证据。** 本侧只复核下列工程内既有材料及主代理新增成功记录；未重新读取官方组件、运行解析器或重跑失败路线。根 README/AGENTS、旧报告/证据和产品源码均不由本侧修改。

## 四种管理器：已定位声明，未确认本机实际使用者

输入：`.tools/official-read-investigation/profile-index-existing-evidence-review-2026-11-17.json` 的 `managerDeclarations.variants`。下表行号是该 JSON **转录的既有 service 清单一基行号**，不是本侧重新读取该清单所得；共同基类为 `MyControlCenter.MyFanManager`。

| 完整类型名 | 类型行 | m_path 行 | LoadMainOptionFromJson / WriteMainOptionToJson 行 | SetOperatingModeProfileIndex / UpdateStatusToClient 行 |
|---|---:|---:|---|---|
| MyControlCenter.MyFan.MyFanManager_RamFan1p5_NV | 180 | 182 | 249 / 251 | 291 / 221 |
| MyControlCenter.MyFan.MyFanManager_RamFan1p5_CML | 367 | 369 | 435 / 437 | 478 / 408 |
| MyControlCenter.MyFan.MyFanManager_RamFan1p5_Normal | 561 | 563 | 610 / 612 | 649 / 586 |
| MyControlCenter.MyFan.MyFanManager_RamFan1p5 | 748 | 751 | 854 / 856 | 905 / 822 |

四者另均列有 `SetPairedProfileIndex`、`LoadProfileAll`、`CreateMainOption`、`CreateModeProfiles`、`LoadProfileFromJson`、`WriteProfileToJson`、`SetOperatingModeProfileIndexThread` 声明。`m_path`、`m_Option`、`currentProfile` 仅是字段名；未取得字段类型/赋值、具体保存位置或调用链。NV/CML 各列6个档案字段，Normal列2个，无后缀列15个；这种形状及后缀不能确定当前管理器或软件版本。

## 三索引及数据类型的可复用定位

输入：`docs/official-profile-schema-2026-11-17.md` 的“输入身份与定位方式”“MainOption 字段与属性声明”，以及 `.tools/official-read-investigation/profile-schema-result-2026-11-17.json` 的 `inventoryAnchors`、`whitelist`、`types`。

- `CreateMainOption` token `0x060013A5`、签名 `200101128D38` → TypeDef 行846、token `0x0200034E`、`MyControlCenter.MyFan.MainOption`。
- `CreateModeProfiles` token `0x060013A6`、签名 `200101128D3C` → TypeDef 行847、token `0x0200034F`、`MyControlCenter.MyFan.ModeProfile`。

| MainOption 字段 | 类型/可见性 | Field token |
|---|---|---|
| GamingProfileIndex | System.UInt32 / Public | 0x040017E3 |
| OfficeProfileIndex | System.UInt32 / Public | 0x040017E4 |
| TurboProfileIndex | System.UInt32 / Public | 0x040017E5 |

`OperatingMode` 为公开读写的 `UInt32` 属性（`0x170002FB`），另有私有 `_OperatingMode` 字段；访问器方法体未读。`ModeProfile.Activated` 为公开 Boolean 字段（`0x040017EF`），不是选择优先级证据。两类基类均为 `System.Object`；精确简单名 `Mode` 的 TypeDef 匹配0、枚举常量读取0，不排除其他名称或外部枚举。

旁证已交叉核对：`profile-schema-reader-2026-11-17.ps1`（只读文本、未执行）、`profile-schema-result-2026-11-17.json`、`profile-schema-stdout-2026-11-17.txt`、`profile-schema-stderr-2026-11-17.txt`、`profile-schema-run-2026-11-17.json`，均在 `.tools/official-read-investigation/`。reader/result/stdout/stderr 当前哈希与 run 的交付记录一致；run 记录历史运行1次、退出0、20字段/1属性，stderr确为空。它们支持声明读取完成，不支持实际值、实现或产品验收。

## 仍未证实的事项与排除项

1. **位置与实际值**：`profile-index-file-candidates-2026-11-17.json`（同一证据目录）的 `InstallCandidates` 只记录命名筛选见 MainOption及15档；`LocalState`/`RoamingState` 是枚举时为空。`SettingsContentRead=false`、`SettingsStoresProfileIndexVerified=false`：settings.dat 等仅列名，不能认定索引存放其中。`docs/official-profile-observation-2026-11-17.md` 的可见基线、临时选择及切回章节记录 MainOption414字节全零不可解析，不等于索引实际为0；UI与保存值吻合也不证明底层生效或选择算法。
2. **选择实现**：当前管理器、三个当前索引、索引起点/编号含义、模式编号映射、索引与磁盘档案/UI的对应、Activated优先级、冲突/失败处理仍未知。同模式多个 Activated=true 的观察不能提供唯一选中项。Whisper Mode按用户澄清为手动修改，不归因切档副作用。
3. **加载/保存/通知**：`docs/official-profile-selection-notification-2026-11-17.md` 的“精确目标与平台规则对照”记录无后缀管理器的 LoadProfileFromJson（`0x060013A8`）头格式不合、WriteProfileToJson（`0x060013AA`）fat头大小不合、UpdateStatusToClient（`0x06001387`）tiny候选首指令unknown_opcode，未读通调用链。仅后者曾尝试该结构解码，不称三者都完整解码。保存请求schema、入口/权限、应用顺序、通知/应答、超时/并发/恢复均未核；不重跑这些失败解析。
4. **不能升级为接口的线索**：既有 review JSON 的 `anonymousReferences` 两组匿名泛型索引/ProfileName引用没有实例化、发送或主题证据；`otherInventories.client` 的 Topic/DataChange/AppService仅通信声明。`otherInventories.bridge.excludedFact` 明确 CurrentProfile属 `NetFwTypeLib.INetFwPolicy` 防火墙，不是性能档案；INI/安装器路径声明也未关联索引文件。

## 主代理五名称成功检索的一致性审查

新增输入：`.tools/official-read-investigation/profile-index-client-names-completed-2026-11-17.json`；本侧核对SHA256为 `002A6FE40A5892A3749E5288EC3934477FEBFEF5BBD05223428C5CD24CC69CA5`，与交接值一致。锚点：`Executed`、`Client.StableAcrossRead`、`NamedMatches`、`WhitelistedVariantMatches`、`MatchSemantics`、`Limitations`。

- 三索引各UTF-8子串5次、UTF-16LE 1次；各自UTF-8 `get_`/`set_`片段各1次，索引名称位于片段起点后4字节，已含在5次内，不另计两次。OperatingMode为3/1，MainOption为0/0。
- 名称的UTF-8/ASCII位置记录于 `.rdata`，UTF-16LE于 `.data`；只证明所检索磁盘DLL中的字节与位置，不是函数体、运行地址、活进程值或持久化位置。服务端字段声明与客户端名称片段来自不同组件，不能据此合并为同一对象或证明访问器实现；二者证据层级并不矛盾。
- MainOption零命中不否定服务端MainOption类型，也不证明没有主选项或存储。该记录的当前索引/位置/起点/映射/通知核实标志仍为false，与原有缺口一致。旧候选/观察记录的未执行属于先前阶段，新成功记录不改写旧失败事实。

因此可复用上述精确声明、类型定位及新增名称磁盘位置；**在不取得新外部证据、不重跑失败解析的限制下，仍不足以补齐当前索引与安全同步链。** 本侧未编译、测试、GUI、查询进程/注册表、连接服务/硬件/网络、创建工作树或提交推送；唯一写集为本报告。
