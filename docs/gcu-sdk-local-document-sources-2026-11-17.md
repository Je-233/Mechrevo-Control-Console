# GCU SDK/接入资料：本地说明文件补查（2026-11-17）

## 结论

本轮按SDK/插件/协议/说明文件名称和扩展名补查官方安装目录，并查看准确主包中此前未读的HTML正文，**在本轮覆盖范围内未找到GCU插件注册文档、参数API契约、SDK头文件或示例源码**。这不是全磁盘、全归档或全网无SDK的证明；不因此开放硬件或官方写入接口。

## 已执行的具体检查

1. 官方根目录 `C:\Program Files\OEM\机械革命电竞控制台`：仅枚举文件名/大小，40目录、266文件，0 reparse路径、0 README。以.md/.txt/.pdf/.chm/.html/.h/.hpp/.cs/.vb/.xml/.config/.ini/.json/.yaml/.yml/.ps1/.bat/.reg及sdk/gcu/plugin/bridge/protocol/api等名称筛选，排除UserPofiles正文。得到63候选和15磁盘归档。枚举不读注册表文件内容或配置凭据。
2. 候选名称主要为通用库XML（Newtonsoft、SharpDX、NLog、NAudio、EntityFramework）、安装脚本、显示/风扇数据、语言资源及service.ini。没有直接SDK/插件名称命中。通用依赖API文档不能当作GCU官方契约；本轮未读这些正文，也没有执行安装脚本或读取service.ini内容。
3. 精确主包 `PreinstallKit\GamingCenter3_Cross.UWP_3.17.42.0_x64.msixbundle` 的 `GamingCenter3_Cross.UWP_3.17.42.0_x64.msix`：372条目按本轮新SDK/说明关键词筛选，4条目为 `Pages/WebView/HtmlHelper.html`、AppxManifest.xml、AppxBlockMap.xml、[Content_Types].xml。三个包装/安装XML正文本轮不读，不重复先前manifest分析。
4. 唯一HTML为593字节，读取后确认仅嵌入Zendesk在线客服脚本，不包含GCU注册/参数API说明；未运行HTML/远程脚本、未打开客服或发消息。HTML SHA256=`DBA8DD76CB4E444DDF89F717E2DE8A6658A9C459BFD22C1FE7B818E63BD9702B`，只记录内容身份/用途，不复制客服标识或原正文进产品。

主包SHA256读前后为 `42129E493891A6972061AE9214D8443769CB23E14D8F6A2E912F366447A5B087`。包只在内存用标准ZipArchive打开；未展开官方二进制。12个通用依赖包、主bundle其他内包、其他位置均未在本轮展开。以前GPU来源归档结果仅读作覆盖范围参考，没有重新运行失败的IL/PDB/GPU/GCU方法reader。

## 与已有调查的区别

以前的归档检索针对GPUInfoDLL/NVControlSetting及GPU头文件/符号，本轮针对GCU插件接入/SDK说明。文件名枚举覆盖的安装树范围与之前相同；新内容是说明候选的分类及主包HTML正文，不冒称发现新目录或完整SDK契约。本轮最初尝试读取一个误猜的旧证据名 `native-gpu-archive-sources-2026-11-16.json` 不存在，随后按实际目录清单读既有archive-result/bundle-result，未运行这些旧reader。

## 工程内记录

- `.tools/official-read-investigation/sdk-local-candidates-2026-11-17.json`：限定安装树候选/归档文件名清单，及排除/范围。
- `.tools/official-read-investigation/sdk-local-package-documents-2026-11-17.json`：主包准确成员、4文档候选、HTML身份和用途；直接工具命令用标准ZipArchive读，未新增重复helper。
- `.tools/official-read-investigation/sdk-sources-before-2026-11-17.json`：本轮34项产品源码、15官方档案、原被动attempt marker/旧证据及包身份核对。
- `.tools/official-read-investigation/sdk-sources-verification-2026-11-17.json`：收尾文件核对。
- `docs/gcu-official-sdk-public-sources-2026-11-17.md` 与 `sdk-public-search-2026-11-17.json`：并行公开来源资料调查，独立于本地文件读取。

## 公开社区SDK线索的身份区分

主代理随后对侧任务新发现的社区线索作三项只读核对，没有扩大子任务的6组/7页上限：GitHub确认xteamlyer/open-revo为公开用户仓库（id1437733314），读取根README.md和docs/README.md；docs/core/README.md读取因connector传输故障失败，未重试、未读取SDK实现或下载包。

[社区根README](https://github.com/xteamlyer/open-revo/blob/main/README.md)（返回git blob60c6d702136d8737360baead5d4001e962683211）明确声明非厂家项目，描述为替代官方后台的独立硬件基座；[文档入口](https://github.com/xteamlyer/open-revo/blob/main/docs/README.md)（blob69914ee00ff56d5770e9bbb3ad57f662332898c2）导航至自身Core SDK，列有C#/WinUI3、C/C++、Linux及C-ABI。根README较长，工具显示存在截断，只采用返回可见的上述声明，不声称全文审查或采信性能/安全宣传。

这是一条不同来源的社区实现研究候选，不是厂家GCU插件SDK或已证明可双向同步的实现。本轮未核实其SDK生命周期、硬件支持、是否含GCU协议或许可兼容性，未复制源码/添加依赖/替换现有WinUI工程。禁止将其独立SDK命名当作官方接口；深入比对需要可靠源码内容而不是摘要。

## 操作边界与剩余缺口

本轮新增只限文档/证据，根README/AGENTS同步；不改已认可UI、产品源码或官方文件，不切档、不调用硬件、不连接本机服务、不读取凭据/进程/注册表，不安装、编译、运行124产品测试、提交推送或建工作树。不将客服Widget、包Manifest、GPU底层setter或SDK命名当作可用的三档保存通知契约；产品仍为三个Unavailable适配器和null store，真实测算/官方双向同步未接入。

静态来源不足时，下一种不同证据应为厂家的正式接入资料或用户另行允许的具体动态观察；不能继续批量尝试相似方法，也不能默认允许服务重连或硬件写入。文件级核对不是全宿主零写入审计。
