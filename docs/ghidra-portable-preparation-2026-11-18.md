# Ghidra与Java便携文件准备（2026-11-18）

用户已允许从官方来源核对固定版本/体积，并下载、解压到工程；不允许系统安装、改系统PATH、启动工具或分析官方DLL。本轮只完成文件准备，实际运行兼容及写入/网络隔离未验证。

## 固定版本与来源

- [Ghidra 12.2正式发布](https://github.com/NationalSecurityAgency/ghidra/releases/tag/Ghidra_12.2_build)：发布ID420474175、asset665189215，ghidra_12.2_PUBLIC_20261016.zip 为569712708字节（约543MiB），官方SHA256为2C2CD776DB3C1F6A097BA418922378AC3649CADD5E844A6F5F088AE628A7BE67。[固定版本要求](https://github.com/NationalSecurityAgency/ghidra/blob/Ghidra_12.2_build/GhidraDocs/GettingStarted.md)及解压后的application.properties均要求最低Java25 64位；不是沿用master猜版本。
- [Eclipse Adoptium Temurin 25.0.5+8-LTS](https://github.com/adoptium/temurin25-binaries/releases/tag/jdk-25.0.5%2B8)：Windows x64、HotSpot、正式JDK ZIP（非JRE/EA/MSI），141285173字节（约135MiB），官方SHA256为636BDC13DC649DDC7D5921C5C7D23CCA6E44FD19D662B45CC9C02135A6C96C42。官方API、包元数据及checksum文件一致，本地release确认JAVA_VERSION25.0.5、OS_ARCH x86_64、IMAGE_TYPE JDK。版本/架构符合要求，但没有运行验证。
- 两个ZIP合计710997881字节（约678MiB），完整保留；下载失败记录也保留。不下载源码版、不系统安装或编译工具。

## 工程内目录与校验

- .tools/ghidra-12.2-preparation-2026-11-18/：ZIP、source.json、download-verified.json、extraction-verified.json、static-file-verification.json、README；expanded/ghidra_12.2_PUBLIC/原样解压5324文件、908573269字节。
- .tools/ghidra-java-2026-11-18/：downloads/、metadata/、attempts/、tmp/、cache/、README与preparation.json；extracted/jdk-25.0.5+8/原样解压431文件、304138987字节。
- 解压前核对ZIP目标路径限定工程、拒绝路径逃逸/符号链接，不覆盖已有目标；解压文件数及长度核对。主代理独立流式回读两ZIP的大小/SHA256，均同官方；回读三份Java官方元数据、release和java.exe/javac.exe文件元数据，未执行。
- Ghidra GettingStarted.md Git blob为2dd828b7f1b83b51ec7104ecc775f8ce9b9db4d7、support/launch.properties为7b5bad29c31ca7d6038504b901e8c99049a9c48b，均与固定来源字节匹配。原版vendor配置未改；不把数量/总大小核对称为全部解压文件逐字节或完整安全审计。

## 失败、停止条件与后续

Ghidra首次沙箱请求域名解析失败，按require_escalated获批后同一固定URL重试一次成功。Java旁支4个请求失败、各获批后同一官方URL重试一次成功，记录保留；不改镜像、不用后台服务。主代理对Java交付回读后整合，子代理已关闭。

本轮没有新下载程序/版本命令执行，未生成启动器、修改Ghidra配置、持久设置PATH或注册表，未读取官方安装DLL/进程/硬件/凭据，未重新采集或重跑IL/PDB/XBF、未复查Procmon、编译/测试产品、建工作树或提交推送。34产品源码及上一轮就绪核对JSON在收尾fresh核对不变；三个Unavailable/null、124产品测试未运行、同步未接入保持。所有显式写入限定工程，这不是全宿主零写入审计。

**不要直接双击启动。** 下一步须另获许可核对并准备工程内项目库/日志、Ghidra设置/缓存/临时目录及Java用户目录的隔离配置；配置准备、首次运行和官方目标指令分析仍是不同范围。即使文件版本吻合，也不保证运行隔离或能够恢复Connect/handler。

总核对记录：.tools/official-read-investigation/ghidra-portable-preparation-verification-2026-11-18.json。
