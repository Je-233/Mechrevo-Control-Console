# CPU 设置、实测与恢复关联实施计划

用户已批准本轮离线实现和测试。设置75W表示EC长时功耗设置，不要求负载持续达到75W。本轮不运行应用、UAC、Blender、硬件接口或负载，不提交/推送/新建工作树。

## 设计
复用既有GamePl1Control的before/applied/restored读数，生成同次GamePl1SettingsEvidence。ControlVerified仅表示官方界面与EC设置一致；FormalEligible仍false。Blender上下文带入这个证据，旧CLI/历史记录没有证据时维持false。最终GamePl1Result增加可选Record，将同一RunId/CaptureId、四阶段观察、Blender各轮/场景真实成绩、功耗、温度及最终恢复关联到一份JSON；原manifest保留。缺测用null，取消/温停不发布完整统计。

## 接口与分工
- worker负责Core新GamePl1SettingsEvidence(Before,Applied)记录，bool Verified检查phase、无ReadError、同一非空窗口、before80/80/165与applied75/80/165两路相同。BlenderCpuStageContext增加init属性SettingsEvidence及派生ControlVerified；更新stage报告/日志与既有BlenderCpuStageTests。不动主线程文件。
- 主线程负责Core GamePl1RunRecord/Measurement/Round/Scene记录和GamePl1Result.Record可选属性；BlenderGamePl1Stage在进入work时带设置证据，保存同次测量；Entry RunGaming75参数为settingsEvidence以及完成后收集trace/manifest的回调。直接typed trace转换，不重新扫旧结果。
- 主线程负责MainViewModel现有GamePl1Text：设置确认、测量状态、实测功耗/最高温度、RunId及结果位置，恢复仍使用原独立状态。无负载检查不冒称Blender测量完成。
- 既有helper退出码/等待恢复保持；新结构通过现有JSON返回并保存。所有旧缺Record结果可读。

## 验证
先写对证据真假、低于75W仍正常、取消/温停保留部分结果、恢复失败不丢测量、RunId串接及旧记录兼容的失败测试，再实现。主线程统一用Verify.ps1离线还原/构建/测试，.build/cr与.build/cre隔离；运行精确用例并扩至允许的离线集合，排除两项真实CPU基准。最终App/Tests Release0警告错误、独立审查，更新根README/AGENTS和校准目录README，保存证据。实际验收为后续另定范围。

## 进度
- 已保存15项改前文件，读取现有入口/记录/测试。
- 待证据、最终记录与UI接线，RED/GREEN，审查和文档收尾。


## 完成记录

各项已完成。18项新增测试，581/581完整离线及最终文案3项通过，Tests/App构建0警告错误，独立整合审查通过。实际现场待后续验收；完整证据见../../../.tools/cpu-run-record-20261201/result-report.md。
