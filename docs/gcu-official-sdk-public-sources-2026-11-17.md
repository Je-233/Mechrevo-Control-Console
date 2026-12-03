# GCU 官方 SDK 公开来源检索（2026-11-17）

## 结论与范围

完成 **6 组定向查询（15 个查询表达式）、7 次具体网页回读（含 2 次失败）** 后停止。本轮**未找到可确认为机械革命／Uniwill 厂家发布的 GCU 插件 SDK、注册说明或三档偏移读写／保存通知契约**；不代表全网没有 SDK，也不能排除支持门户、未被索引页面或需厂家授权的资料。

只查互联网文字资料和 GitHub 仓库搜索。不解析本地二进制、不下载／安装／执行包、不连接 MQTT、不试身份或密码，不做 GUI／硬件／进程／注册表／凭据／测试／编译／提交推送／新工作树。产品仍是离线阶段；不能把 `BridgeType.SDK`、`_PluginClient`、`DefaultTool` 等既有声明当作公开可用接入契约。

## 可验证的厂家来源

| 精确来源 | 厂家归属依据／本轮可访问性 | 查到与没查到 |
|---|---|---|
| [机械革命驱动下载](https://www.mechrevo.com/cn/downloads) | 品牌官网域名；搜索摘要可读，具体页面回读返回 `(400) Timeout fetching` | 摘要显示“应用软件／控制台”分类和 SN 查询入口；**未读到具体控制台条目或 SDK 正文**，不能把超时当作网站无文档。 |
| [机械革命首页](https://www.mechrevo.com/) → [英文官网](https://www.mechrevo.com/en) | 本轮观察到跳转；页面品牌和版权标识一致，正文可读 | 产品、About Us、Contact Us 链接；返回文字未提供 SDK／开发者入口。本轮不是完整网站导航审计。 |
| [机械革命 Contact Us](https://www.mechrevo.com/en/contact-us) | 从上述官网直接跟随 Contact Us；正文可读 | Service 栏明确列出 **global-service@mechrevo.com**。是全球服务联系地址，不是已确认的 SDK 技术支持部门或国内专用渠道；未发送邮件。 |
| [Uniwill 首页](https://www.uniwill.com.tw/) | 官网自述 ODM/OEM 厂家，品牌、地址和同域邮件一致；正文可读 | 首页直接链接 `support.uniwill.com.tw`，未见 SDK／GCU 开发者说明。 |
| [Uniwill About Us](https://www.uniwill.com.tw/?page_id=585) | 与官网首页导航相互关联；正文可读 | 厂家与研发／ODM/OEM 介绍，不是 GCU 注册／API 文档，也不证明任何 GitHub 仓库归属。 |
| [Uniwill Support](https://support.uniwill.com.tw/) | **首页 SUPPORT 直接外链**，归属有可验证依据；本轮访问 `TimeoutError` | 正文不可读，是否登录、是否含 SDK 均未知；未重试、未登录。 |
| [Uniwill Contact Us](https://www.uniwill.com.tw/?page_id=593) | 从官网 CONTACT US 直接跟随；正文可读 | **sales@uniwill.com.tw**、**+886-2-77188888** 和联系表单。表单提示需要 JavaScript；未提交。销售入口不是已确认的 SDK 工程支持，可请求转交相关团队。 |

上述可用入口可以询问：是否对第三方提供 GCU 插件 SDK／注册示例；适用控制台与 Bridge 版本；客户端分类／注册生命周期；三档 Profile 选择、偏移读回、保存通知与写入权限的正式契约。**本轮未联系厂家，未获得上述资料。**

## 查询及 GitHub 证据边界

具体参数、结果状态和链接保存在 JSON 中。检索主题包括厂家域名内 SDK／插件／GCU API、`GCUBridge`／`BridgeType`、GitHub 上 Uniwill SDK。第 3 组搜索整体为空；第 5 组 GitHub 仓库搜索 `Uniwill SDK` 返回 `repositories: []`。它只是一个仓库搜索表达式、首屏 10 条上限，不是所有 GitHub 源码或厂家账号的穷举。本轮**没有建立任何厂家拥有的 SDK 仓库证据**。

宽泛组合查询出现较多无关的 Unity／uni-app／其他 GCU 结果，部分长输出被工具截断；不据此作逐表达式全量阴性。第三方线索只保存选定索引链接，不回读或采纳其协议：

- [EpicYamo/Better-RGB-for-Tongfang_ITE8291](https://github.com/EpicYamo/Better-RGB-for-Tongfang_ITE8291)：索引摘要提及 GCUBridge／灯效；未证明厂家拥有，不当官方接入契约。
- [w568w Gist 搜索结果](https://gist.github.com/w568w/b2fc5f9d1f4dff13efe751abec27b396?permalink_comment_id=6195383)：摘要提及反编译归档；没有官方归属证据，未跟随云盘／归档或下载内容。
- [OpenRevo 第三方索引页](https://githubhelp.com/xteamlyer/open-revo)：摘要同时提及社区 SDK 和“非官方、无商业从属关系”声明。仅索引层线索，未回读镜像或原仓库，不能误认为厂家 SDK。

## 工具状态与交付

`codex_apps__search_service._web_run` 可用；一次机械革命下载页超时、一次 Uniwill 支持门户超时，均不重试。已有 GitHub 仓库搜索可用。本轮没有调用 `web.run`：此前 404 仅为上游交接背景，不当成本轮失败。`update_running_summary` 和工具搜索入口未提供，使用公开进度说明替代，不伪造调用。

只新建本报告和 `.tools/official-read-investigation/sdk-public-search-2026-11-17.json`。根 README.md／AGENTS.md、主代理记录与产品不写入；不覆盖旧文件。本报告不复述或重新验证主代理的本地文件名／HtmlHelper 补查结果。收尾仅回读文件、解析记录 JSON 和计算 SHA256，不代表产品测试、协议验收或全宿主零写入审计。
