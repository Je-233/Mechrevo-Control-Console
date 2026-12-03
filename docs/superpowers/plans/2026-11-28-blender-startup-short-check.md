# Blender 短目录初始化验证 Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [x]`) syntax for tracking.

**Goal:** 准备可审阅的一次普通权限 Blender 初始化验证包；本阶段不执行实机检查。
**Architecture:** 复用已有短副本，独立 Python 检查模块/CYCLES/字体；PowerShell 入口管理固定输入、单次许可、输出和60秒运行上限。
**Tech Stack:** 工程内 Blender/Python、PowerShell 7、标准库；无新增依赖。
**Spec:** [设计](../specs/2026-11-28-blender-startup-short-check-design.md)

## Global Constraints
工程内写入，不提交推送；旧证据和根 Plan/Goal 不变。无 benchmark、场景、渲染、WPR、硬件探针、管理员或下载。现场验证另批一次。

## Review Focus
- 未批准或已消费必须在启动前拒绝。
- 输入/缓存摘要变化必须拒绝。
- 模块失败或来自其他安装不能误报通过。
- CYCLES未注册及字体失败必须保留部分结果并失败。
- 超时只清理本次进程，输出/退出状态不能误报成功。

## Task 1: 完整短副本核对与参数依据
Files: 新包 cache-inputs.json、cache-preflight.json/md；本机程序仅静态读取。
- [x] 子代理按历史清单映射6525项Blender子树，核对大小/SHA、路径和重解析点；保留额外文件。
- [x] 主线程核对所选启动参数与既有进程管理方式。

## Task 2: 最小检查与单次入口
Files: 新包 probe.py、test_probe.py、run-check.ps1、Test-ApprovalGate.ps1、run-config.json、authorization.json。
- [x] 先写替身用例：全通过、模块异常、错误来源、CYCLES缺失、字体失败和释放；验证失败后实现。
- [x] 检查结果返回详细记录，所有项通过才成功；不补装/注册插件。
- [x] 入口先校验许可与输入，独占marker，再启动一次；保存原始流并有限等待。
- [x] 授权拒绝/消费/正常用例通过，PowerShell语法通过，Python替身通过；不实际启动Blender。

## Task 3: 披露和交付
Files: 新包 run-disclosure.md、prepared-inputs.json、preparation-review.md、preparation-verification.json；根README/AGENTS、Blender README。
- [x] 独立审查启动范围、输出、测试和停止方式。
- [x] 固定输入、短副本报告及文档链接核验，授权仍false且无启动标记。
- [x] 汇报完整命令、写入、预计时长和边界后，申请本次普通权限启动许可。
- [x] 获批后实际验证：2026-11-28用户“允许”，一次运行16/16通过并正常退出；许可已消费，详见[运行结果](../../../.tools/blender/startup-short-check-2026-11-28/analysis.md)。
