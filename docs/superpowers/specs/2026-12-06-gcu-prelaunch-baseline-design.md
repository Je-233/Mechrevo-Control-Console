# 共同入口提权前固定输入核验

用户已接受上一轮“把实际包与基准比对设为提权前必经步骤”的建议并要求实施。本文件记录本轮工程选择；范围是离线修改、验证、构建和固定新输入，不包含新现场。

## 问题与选择

918运行表明，依靠UAC等待时人工运行核验脚本，不能保证比对先于后台启动。现有App在Prepare之后直接runas。

选择在Prepare与runas之间执行一次普通权限的纯文件核验，复用CpuPackage.ps1的包边界校验。C#不复制PowerShell的输入收集规则；继续人工抢UAC空档不能保证先后关系。基准编号和SHA也不硬编码进App，否则基准又包含App自身摘要，形成自引用。

固定基准记录位于.tools/gcu-pl1-control/app-input-baseline.json，内容为schemaVersion=1、packageId、sha256。它由本轮离线收尾明确写入，指向独立未执行的基准包；不会由App开始操作生成或更新，也不列入基准包自己的输入清单。缺失、损坏或摘要不符时拒绝。记录是本地发布输入，不是用户现场许可或防恶意本地管理员的签名体系。

## 流程与边界

App先生成新的RunId和staging、Prepare并验证响应身份；然后运行固定CPU入口的-VerifyPrepared <RunId> -ExpectedSha256 <本包SHA>。只有核验exit0且回执身份匹配，才调用原LaunchAsync；取消也在核验完整退出后检查，禁止Kill或用取消令牌中断子进程收尾。

PowerShell核验读取固定基准记录、基准和实际包。两包编号须不同，均为当前CPU范围的prepared包；比较完整输入路径/顺序/SHA、runtime和scope，JSON对象键顺序不影响等价。再按既有输入收集器重算当前输入一次。双方launch.once/launch-completion、CPU results或共同JSON存在则拒绝。核验不创建launch/results，不检查服务/设备，不进入执行分支。

核验返回schemaVersion=1、status=verified、executed=false、packageId、sha256、baselinePackageId、baselineSha256、inputCount。stdout/stderr保存在本次staging的verify.stdout.log/verify.stderr.log。C#验证回执绑定，失败返回NotStarted且无CPU原件，既有App保存startup-result的规则保持。

原RunPrepared仍在自身边界重新验证包和当前输入、检查全部历史，再独占写launch并执行。它是后续执行边界，不用之前核验回执跳过检查。停止/退出等待、CPU温控80/95/90°C规则、条件恢复、CPU检查点后GPU、旧历史兼容均保持。

## 改动与验收

PS调整CpuPackage.ps1和Invoke-GcuCpuDiagnostic.ps1，增加CpuBaseline.Tests.ps1。Windows修改GcuCpuAppStage及相关Host/跨层测试。新构建组gb、环境gbe，同步现有Host部署检查、CPU输入/历史路径与测试，保留旧gu/gj/grh/rr和所有包原件。

离线验证覆盖：未核验绝不提权；拒绝/抛错/取消零launch；通过只启动一次；缺失/错误基准、相同编号、输入或runtime/scope变化、已消费包拒绝；JSON键序变化可通过；核验无launch/results副作用；原RunPrepared历史和一次性规则保持。只运行精确C#过滤和已知离线PS套件，不运行可能含真实负载的无过滤测试。

完成新构建后单次Prepare新基准并写固定记录，核对部署、全输入和纯文件历史。旧7e5/918包不再匹配新输入且不复跑。新App及新提权步骤仍需后续单独现场范围，不能把离线回归当现场成功。
