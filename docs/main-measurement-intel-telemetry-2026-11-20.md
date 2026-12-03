# Intel 监测接口定点元数据核对（2026-11-20）

输入：`C:\Program Files\OEM\机械革命电竞控制台\UniwillService\MyControlCenter\IntelOverclockingSDK.dll`，735024 字节，程序集版本 `6.4.1.24`。
SHA256：`FD5BAD91B8ECA581E85C9B47355EC1E1255BBC1266457921CAD2C4BA7019FBA8`（读取前后相同）。仅用平台 PEReader 读取指定名称的声明、签名及属性类型；未使用 Assembly.Load，未执行目标代码、解析方法体/资源、读取配置、查询或连接服务及硬件。

**类型与公开签名。** I=`Intel.Overclocking.SDK.Monitoring.IMonitoringLibrary`（`0x02000045`），M=同命名空间的 `MonitoringLibrary`（`0x02000057`）；X=`IronCity.Core.IXtuMonitoring`（`0x02000005`），L=`IronCity.Core.ILenovoUtilConfig`（`0x02000006`）。表中均为实例方法，只有 M.get_Instance 为静态。

| 所属 | MethodDef token | 声明转写 | 原始签名 blob |
|---|---|---|---|
| I | `0x06000182` | `void Initialize()` | `200001` |
| I | `0x06000183` | `bool InitializeCheck()` | `200002` |
| I | `0x06000184` | `int GetNumberOfAvailableMonitors()` | `200008` |
| I | `0x06000185` | `List<ClientMonitor> GetAvailableMonitors()` | `200015123101128118` |
| I | `0x06000186` | `decimal GetValue(uint id)` | `2001113509` |
| I | `0x06000187` | `bool MonitorIsReady(uint id)` | `20010209` |
| I | `0x06000188` | `void Start()` | `200001` |
| I | `0x06000189` | `void Stop()` | `200001` |
| I | `0x0600018A` | `bool IsRunning()` | `200002` |
| M | `0x06000260` | `static MonitoringLibrary get_Instance()` | `000012815C` |
| X | `0x0600000D` | `List<XtuMonitorData> GetMonitorIds()` | `2000151231011138` |
| L | `0x0600001B` | `decimal GetCurrentCpuFrequency()` | `20001135` |

签名直接引用：`ClientMonitor`=`Intel.Overclocking.SDK.Monitoring.ClientMonitor`（TypeDef `0x02000046`）；`XtuMonitorData`=`IronCity.Core.XtuMonitorData`（`0x0200000E`）；`List<T>`/`decimal` 分别为 TypeRef `0x0100000C`/`0x0100000D`。未展开返回类型成员。
M 实现 I；M.GetAvailableMonitors=`0x06000264`，签名同 I；Initialize/InitializeCheck 的显式接口实现为 `0x06000261`/`0x06000262`，签名分别 `200001`/`200002`。M 无公开构造器，`.ctor`（`0x0600025F`）为 private；公开获取入口是 Instance getter。参数及方法未见单位属性。

**三个指标没有可用字段 token/签名。** 对 `PackageEnergy`、`CpuDieTemperature`、`CpuCoreFrequency0` 精确查找 FieldDef、MethodDef、Property、MemberRef 均无命中（MethodDef 另查同名属性 getter/setter），故归属类型、字段 token、字段签名与指标数值 ID 均未证实。前轮 ASCII 命中偏移分别为 `0x6391D`、`0x64924`、`0x5C166`，均在 CLR 元数据区间 `[0x6BAEC, 0xB084C)` 之外；不能当成枚举字段。本轮未转去解析资源或方法体。

**可直接实现与剩余缺口。** 可据上述签名编写类型化适配器声明，确定 Instance 获取入口及 I 的枚举/按 ID 读取方法形状；尚不能实现可信的 CPU package 瓦数、温度或频率采样。指标 ID/对应关系、单位/换算、是否累计能量、更新周期/缓存与失效语义均未确定。`GetCurrentCpuFrequency` 属于 L，返回 decimal 不证明 MHz；`GetMonitorIds` 返回数据对象列表，不是整数 ID 列表。
X/L 带 `ServiceContractAttribute`，两方法带 `OperationContractAttribute`，仅证明存在 WCF 契约声明；不能证明 I.Initialize 实际调用它们。Instance/Initialize/Start 的运行副作用、服务/驱动依赖、权限、调用顺序、本机可用指标与真实读值仍待独立证据。本次到此停止，不猜单位或初始化依赖；未执行采样或测试、未涉及 GPU/NVML，仅写本文件。
