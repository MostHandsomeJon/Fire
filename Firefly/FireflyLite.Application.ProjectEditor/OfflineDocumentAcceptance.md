# 独立普通文档模块验收与维护规范

## 1. G8 历史自动化验收基线（当前基线见 G10.4）

| 项目 | 记录 |
| --- | --- |
| 分支 | feature/vision-framework |
| 已验证源码 | aa3eb8d531b3f9b57114cef2dfa2d8369568441f |
| Windows CI | [47721031549](https://github.com/MostHandsomeJon/Fire/actions/runs/47721031549) |
| Job | 146308490179 |
| 独立测试项目 | Release / x64，Build succeeded，0 Error(s) |
| 独立 WinExe 项目 | Release / x64，Build succeeded，0 Error(s) |
| 精确回归 | Total=67 Executed=67 Passed=67 Failed=0 ExitCode=0 |
| 实际 EXE 启动冒烟 | Standalone startup smoke passed: ExitCode=0 |
| 生产源码一致性 | 宿主与测试项目链接同一 27 个生产及样式源码，通过 CI 检查 |
| 程序产物 | offline-document-standalone-x64，artifact 16017557263，44,260 字节 |
| TRX 产物 | offline-image-core-trx，artifact 16017034796，13,359 字节 |

以上取自实际 CI job 日志及 GitHub Actions 产物记录，而非静态推断。产物有保留期限，需要具有仓库访问权限；可在对应运行记录的 Artifacts 区域获取。程序压缩包包含 EXE、README 和构建信息，后者记录源码提交和 EXE SHA-256。该程序不是签名安装包。实际 EXE 已通过独立进程启动、Shown、主题、消息循环、关闭及释放检查；未进行运行画面的人工视觉验收。

## 2. 已自动化验收的范围

普通离线文件与静态图片资源、严格格式校验、保存及异常保护、未保存状态、草稿编辑、预览、主题控件类型、程序化窗口操作及快捷键分派。原有 ODOC0001 / FIMGPKG1 v1 格式保持不变。

冻结当前生产代码基线。后续仅针对可复现的普通文档缺陷或明确的新需求修改；不为增加提交数量重复改写通过测试的逻辑。不包含工业工程运行配置、设备控制或主应用集成。

## 3. 中文代码注释规范

- 类和接口：说明职责、使用边界、调用关系，以及线程或资源所有权约束。
- 字段和属性：尤其注明状态基线、缓存、事件屏蔽、资源归属、单位及有效范围；简单属性无需机械重复名称。
- 方法：使用 XML summary 说明目的及副作用；有参数时逐一使用 param，非 void 方法说明 returns；可能抛出的明确契约异常使用 exception。
- 方法内部：按实际步骤说明输入检查、状态前置条件、候选构建、成功发布、失败保留及清理；简单方法无需无意义的序号。复杂方法应解释为什么采取该步骤，而非仅将语句翻译成中文。
- 所有注释应与代码真实行为一致。不要用注释承诺未实现的原子性、线程安全、性能或验收结论。
- 测试方法注明验证目标；涉及状态转换的测试应标明准备、执行、断言和资源清理。

## 4. 公共界面规范

窗口及内容区使用 FireflyTheme.WindowBack / ContentBack（RGB 42,44,70），字体使用 UiFont，文字及边框沿用公共主题。主要与次要操作分别使用 PrimaryButton / SecondaryButton；输入、列表、说明、复选框及进度控件优先复用已有公共类型。禁止另建与公共主题重复的颜色常量及重复控件实现。保留系统标题栏和文件对话框的现有实现；系统绘制差异应明确列入视觉验收。变更公共控件后，继续执行独立主题复用回归。

## 5. 人工验收清单（尚未执行）

| 验收项 | 通过条件 | 实际结果 |
| --- | --- | --- |
| 独立 EXE 正常启动及退出 | 人工启动无参数模式并关闭窗口 | 自动化冒烟已通过；人工验证待完成 |
| 窗口缩放与主题 | 100%/125%/150%/200% 缩放下文字可读、按钮不截断、无异常遮挡；与实际公共主题一致 | 待验证 |
| 文件与草稿交互 | 新建、保存、打开、另存为、取消、失败及冲突提示符合现有文档语义 | 待验证 |
| 键盘及焦点 | 文本框原生编辑按键正常，资源删除仅作用于列表焦点 | 待验证 |
| 静态图片与资源释放 | 反复切换、移除、关闭及重新打开时预览正确，资源释放无明显异常 | 待验证 |
| 容量及响应 | 记录样本数量、字节量、实际耗时及峰值内存；先测量，不虚设达标结论 | 待验证 |
| 文件竞争 | 记录外部改写、共享访问和路径别名的实际行为；不承诺跨进程互斥或断电耐久性 | 待验证 |

本次为验收及维护规范文档提交，不改生产源码，也不将其计作一次新的构建或回归运行。

## 6. 实际 EXE 启动冒烟门槛（已通过）

在原有 67 项精确回归之外，CI 使用独立程序的 `--startup-smoke` 模式进行单独进程检查。检查真实普通文档窗体的 Shown、窗口句柄与可见状态、FireflyTheme 的背景/正文/字体、消息循环中的关闭回调、FormClosed 以及释放状态；成功返回 0。CI 为该进程设置 20 秒超时，非零退出或超时均阻止产物上传。BuildInfo 增加 StartupSmoke=Passed 字段，仅通过后写入。正常启动无参数，仍使用同一窗口；不新增配色、不修改文件格式或编辑业务逻辑。

启动冒烟独立于 67 项 MSTest 白名单，实际 CI 47721031549 显示 Standalone startup smoke passed: ExitCode=0。两个项目均编译成功，67 项精确回归通过，两个产物均上传成功。此前 6f2f5ba 的构建记录属于历史基线，由本页新基线替代。真实桌面使用、DPI、系统对话框和性能仍需人工验证。

## 7. 阶段关闭

G8 独立普通文档模块自动化验收结束，冻结 aa3eb8d 的源码与测试基线。此次文档提交不改变生产源码或样式，不计作新增测试，不产生新的 EXE。没有明确新需求或可复现缺陷时，不再追加重复验收阶段；人工检查以第 5 节为准，不填造结果。范围仅为普通文字及静态图片文档。

## 8. G9 容量与响应测量（新增，待实际 CI 数据）

保留 aa3eb8d 的 G8 67 项回归及 EXE 冒烟通过记录。G9 新增一项独立普通文档容量测量测试，不修改生产代码、文件契约、窗口及公共样式。使用自动生成的 768×768、24 位 BMP 和 60,000 字节 UTF-8 文字，分别构建 1、8、16 个资源的独立会话。记录导入、应用、保存、打开、全部缩略图生成的毫秒耗时、实际资源及文档字节数，以及测试进程当前工作集、进程生命周期峰值工作集、托管内存估算。检查保存后重新打开内容等价、图片数量及缩略图尺寸；所有临时文件由测试清理。

完整独立精确白名单扩展至 68 项，纯核心 40 项保持不变，额外 EXE 启动冒烟不变。测量行 CAPACITY_SAMPLE / CAPACITY_RESULT 写入实际 TRX；不预设性能合格阈值，不将共享测试进程内存解释为单文档独占内存。单次运行受 CI 主机、缓存及其他测试影响，不代表生产性能，也不替代人工窗口渲染、DPI 和真实键鼠验收。实际数值和通过情况以新提交的 CI 报告为准。

## G9：普通文档窗口长反馈布局保护

基于 49989d3 的容量测量变更，补充普通文档窗口的长名称及反馈处理：状态、详情、校验反馈限定为单行，使用原生 AutoEllipsis，完整文字通过窗口拥有的 ToolTip 获取；不改变公共主题、文档契约及业务逻辑。窗口释放时清理 ToolTip，事件在释放过程中停止。新增 1 项 STA 程序化布局测试，在两种客户区尺寸下对比长文本前后文字编辑及预览边界，验证完整提示。独立白名单由 68 增至 69 项，纯核心 40 项不变。49989d3 当时 CI 尚在运行；新提交以实际 CI 结果为准。该测试不是不同系统 DPI、真实键鼠或像素级人工验收。

## 9. G9 普通窗口路径与刷新交互修正

以 49989d3 的已成功 CI 47722271543 为前序基线，保留随后 0dcb3eb 的长反馈布局修复。修复旧窗口不显示文件路径、同文档重新加载时资源实例变化导致选择丢失、以及不必要的文本重新赋值影响编辑选区的问题。新增只读 InputTextBox 路径反馈，成功打开或保存后更新，失败保留原路径；同文档按资源 ID 和内容版本恢复选择，跨文档清除选择；文本值未变时不重新赋值。沿用 FireflyTheme、BodyLabel 和 InputTextBox，不新增配色或设备依赖。新增三个 STA 程序化回归，合并长反馈布局回归后完整精确白名单 72 项，纯核心 40 项不变。实际新 CI 结果待确认；不声称真实键鼠焦点、DPI 或视觉验收已完成。

## G9：普通文档主动检查已保存文件

前序 a437579 的 CI 47722656071 已成功（72 项精确回归和独立启动冒烟）。窗口新增“检查文件”次要操作按钮，仅存在已保存路径时启用；显式调用现有只读 CheckExternalChange，区分磁盘基线一致、未保存草稿、外部变化和其他文件错误。检查不改变正式快照、草稿、路径、选区或预览，不在文字输入过程中自动读取文件；正式保存继续执行原有外部变化保护。新增中文字段、方法返回值及内部步骤注释，复用 SecondaryButton 与 FireflyTheme，保持原文件格式。

新增 1 项 STA 回归，覆盖未保存、磁盘一致但有草稿、另一会话修改文件、检查和保存冲突保留、另存为后重新检查。精确白名单 73 项，纯核心 40 项及 EXE 冒烟保持不变。当前新增测试结果须以实际 CI 为准；不等同于人工 DPI、真实焦点或跨进程锁验证。范围仅为独立普通文档。

## G9：普通图片导入及移除后的选择联动

前序 139aaae 的 CI 47724191847 成功，73 项回归通过。本次修正独立普通文档窗口导入成功后仍停留旧选择，以及移除后未自动选择相邻图片的问题。成功导入以返回的稳定资源身份选择新图片，避免同名及排序造成误选；失败导入保留已有选择、位图及文字草稿。明确确认移除后优先选择原下一项，末尾选择上一项，最后一项清空预览；已失效的资源选择拒绝移除，原始文件不受影响。复用已有 ItemListBox、PictureBox、主题和按钮，不更改文件格式。新增方法及关键步骤采用中文注释。

新增 2 项 STA 程序化回归，完整精确白名单 75 项，纯核心 40 项、独立 EXE 冒烟不变。当前新增测试须以新 CI 实际结果为准；未完成真实对话框、DPI、人工键鼠验收。仅适用于普通离线文字及静态图片文档。

## G9.9–G9.10：组合回归及验收边界

前序 cf2fb894da8a51434f8d4e0c92532af1f6e46c24 的 [CI 47725297155](https://github.com/MostHandsomeJon/Fire/actions/runs/47725297155) 已核实：Job 146322072808，两个独立项目构建均成功且各为 0 Error(s)，Total=75 Executed=75 Passed=75 Failed=0 ExitCode=0，精确白名单校验为 75，独立 EXE 启动冒烟 ExitCode=0。该记录仅对应前序源码，不代表后续变更已验证。

G9.9 提交 20e3413d655dd2811cdf1db4d0a9f3dfdb1f90dd 扩展原有 WindowFileCheckPreservesDraftAndSelectionOnExternalChange 测试：保存含图片的文档、保留文字选区并导入第二张图片、主动检查、外部修改与保存冲突、另存为、同文档重载、移除及放弃草稿、关闭清空状态；检查原始图片及外部文件保留。仍为 75 项精确白名单，未新增独立测试方法，不改变生产源码、主题及文件契约。其结果以 [CI 47725600040](https://github.com/MostHandsomeJon/Fire/actions/runs/47725600040) 实际日志为准。

关闭 G9 自动化阶段的条件：上述组合回归所在提交的两个独立项目构建成功、75 项全部执行且通过、独立 EXE 启动冒烟成功；若任何一项失败，先修复可复现问题并重新执行，不将旧基线冒充当前结果。真实系统对话框的取消与确认、实际焦点及键鼠、100%/125%/150%/200% DPI、桌面布局与跨进程文件竞争仍按第 5 节独立人工验收；未执行不得标记通过。此节只维护可追溯验收记录，不计为新增测试或生产功能。


## G10.4：独立普通文档最终自动化验收（2026-12-07）

以下记录对应实际 Windows CI 日志与产物列表，冻结 G10 独立普通文字及静态图片文档的自动化验收基线。历史 G8/G9 记录保留，不再将旧基线作为当前版本结果。

| 项目 | 实际结果 |
| --- | --- |
| 分支 | feature/vision-framework |
| 验证源码及测试提交 | 2e4563baca5b9dc5c3f09796d58309f069ee6b0a |
| Windows CI | [47726235879](https://github.com/MostHandsomeJon/Fire/actions/runs/47726235879) |
| Job | [146325044776](https://github.com/MostHandsomeJon/Fire/actions/runs/47726235879/job/146325044776) |
| 独立测试及程序构建 | 两个项目均 Build succeeded，各 0 Error(s) |
| 生产源码一致性检查 | 通过 |
| 精确回归 | Total=75 Executed=75 Passed=75 Failed=0 ExitCode=0 |
| 精确方法白名单 | 75 |
| 独立 EXE 启动冒烟 | ExitCode=0 |
| 独立程序产物 | offline-document-standalone-x64，ID 16019332664，45,264 字节 |
| TRX 产物 | offline-image-core-trx，ID 16018898549，15,609 字节 |
| 产物有效期 | 查询时未过期；记录到期时间 2027-03-07 01:01:21 UTC |

阶段问题闭环：G10.1 原生撤销记录跨文档隔离（0cdb67b，CI 47725831370 成功）；G10.2 路径提示及辅助访问名称（574e293，CI 47725992193 为 74 通过/1 失败）；G10.3 将组合回归中的固定列表索引依赖改为资源身份断言（4d401fd，CI 47726162546 成功），随后完善文档会话与图片资源释放（ed02099，CI 47726206422 成功），最终扩展带草稿窗口重复释放及磁盘保护测试（2e4563b，CI 47726235879 成功）。修正后的 75 项全部通过，未删减白名单。

交付时通过上述 CI 的 Artifacts 区域获取对应程序和 TRX；以产物内构建信息核对源提交和 EXE SHA-256。此记录不声称已下载或独立复算 EXE 哈希，不将独立程序视为签名安装包。独立启动冒烟与 75 项 MSTest 回归分别统计；纯核心 40 项为脚本保留的白名单范围，不声称本次另行执行了 40 项。

自动化阶段关闭条件已满足。第 5 节人工验收仍未执行：真实系统文件对话框、确认取消、焦点及键鼠、100%/125%/150%/200% DPI、桌面视觉、长期内存及跨进程文件竞争。人工验收必须记录环境、步骤、实际现象及结果；不能用程序化测试替代。保持现有公共主题、中文注释及文件格式，不为增加提交数量重复重构。此次仅提交验收记录，不修改生产源码或测试，不产生新的独立程序，不包含设备控制或主应用集成。


## G11.5：独立普通文档交付基线（2026-12-07）

本节取代 G10.4 作为当前独立模块自动化基线，保留历史记录。仅针对普通文字和静态图片文档（.odoc），不代表 .firefly 工程文件、主程序接入或完整解决方案通过。

| 项目 | 已核实的实际结果 |
| --- | --- |
| 源码与测试提交 | 7e5e7b05fb5054ba9cacd61cd8a62a661f7077c3 |
| Windows CI | [47729096101](https://github.com/MostHandsomeJon/Fire/actions/runs/47729096101) |
| Job | [146334065966](https://github.com/MostHandsomeJon/Fire/actions/runs/47729096101/job/146334065966) |
| 两个独立项目构建 | Build succeeded，各 0 Error(s) |
| 共享生产源码一致性 | 通过 |
| 完整精确回归 | Total=75 Executed=75 Passed=75 Failed=0 ExitCode=0 |
| 精确方法白名单 | 75 |
| 独立 EXE 启动冒烟 | ExitCode=0 |
| 独立程序产物 | [offline-document-standalone-x64](https://github.com/MostHandsomeJon/Fire/actions/runs/47729096101/artifacts/16021301361)，47,444 字节 |
| TRX 产物 | [offline-image-core-trx](https://github.com/MostHandsomeJon/Fire/actions/runs/47729096101/artifacts/16020444720)，15,905 字节 |
| 产物到期时间 | 2027-03-07 01:26:52 UTC，查询时未过期 |

阶段闭环：G11.1（48782f7，CI 47726538707）更新随包交付说明；G11.2（acde862，CI 47726753504）统一公共内容背景、操作行换行和字体尺寸；G11.3（3f28f15，CI 47726950471）明确非破坏性默认确认及保存失败保护；G11.4（7e5e7b0，CI 47729096101）扩展 WindowDisposeCanBeRepeated，包含 24 次窗口生命周期、96 次预览选择与尺寸检查、草稿与会话清理、磁盘保护。上述 CI 均已核实成功，未缩减 75 项白名单。

实际日志显示 WindowDisposeCanBeRepeated Passed [286 ms]，这是整个测试方法耗时，不是独立循环耗时。WINDOW_LIFECYCLE_SAMPLE 在测试代码中通过 Console.WriteLine 输出；当前查询的 CI 文本日志未展示该采样行，未独立检查 TRX 内的标准输出，因此不记录未经核实的私有内存或工作集数值，也不宣称不存在内存泄漏。24 次短周期程序化操作不能代替真实桌面长期运行。

交付操作按独立宿主 README 的环境、Commit 与 SHA256 核验及 M01–M08 人工清单执行。产物清单与上传结果已核实；未独立下载解包并复算 EXE 哈希。不同 DPI、真实键鼠焦点、原生系统对话框、实际长期内存及跨进程文件竞争仍待人工验证。完整 FireflyLite.sln 的 Debug/x64 与 Release/x64 编译不在本 CI 覆盖范围，不能用该结果替代。

G11 独立模块自动化开发阶段关闭；人工交付验收未关闭。除明确的新需求、实际复现缺陷或人工验收反馈外，不再人为增加重复开发阶段。保持 FireflyTheme、公共控件、中文方法及内部逻辑注释、现有文件契约。此次仅追加独立普通文档验收记录，不修改生产代码、测试、工程文件结构、主界面接入或设备业务，不合并其他分支。


### G11.5 补充：真实产物下载与摘要复核（2026-12-07）

针对 CI 47729096101 的两个既有产物执行独立下载、ZIP 读取及 SHA-256 重新计算，补充上节原先未取得的证据；没有重新执行 Windows 测试或启动 EXE。

| 文件 | 独立复算 SHA-256 |
| --- | --- |
| 程序 ZIP（16021301361） | 0f11c7ba1dfff09473ba88f2d924b0a04218ac419cb07dabf5bcf1f3c8f7a5fd |
| TRX ZIP（16020444720） | 7980cdf53bcfdee20a950556ee69f54b92b16757a654c910f539ed6687d41456 |
| FireflyLite.OfflineDocument.Standalone.exe | f6a41b4e34f7b7f4f680a615f0ae950ff7c1830e67d8a2a77ccab24129343251 |

两个 ZIP 摘要均与 GitHub Actions 产物元数据一致；EXE 摘要与包内 BuildInfo.txt 的 SHA256 一致。包内还有 README.md；BuildInfo 记录 Commit=7e5e7b05fb5054ba9cacd61cd8a62a661f7077c3、Configuration=Release、Platform=x64、StartupSmoke=Passed。哈希一致不代表数字签名验证。

从实际 TRX 的 WindowDisposeCanBeRepeated 结果节点读取 outcome=Passed、duration=00:00:00.2864461 及 StdOut 原始采样：

```text
WINDOW_LIFECYCLE_SAMPLE Iterations=24 ElapsedMs=257 PrivateBefore=306470912 PrivateAfter=306479104 WorkingSetBefore=333119488 WorkingSetAfter=333197312
```

私有内存增量 8,192 字节（8 KiB），工作集增量 77,824 字节（76 KiB）；257 ms 为循环计时，286.4461 ms 为整个测试方法耗时。共享测试进程单次短周期采样不建立长期性能阈值，也不能证明没有内存泄漏。此前未取得采样值及未独立复算哈希的记录至此补齐。真实 Windows 桌面 DPI、键鼠、系统对话框、长期运行、跨进程竞争及完整解决方案构建仍待验证。

本次仅补充独立普通文档交付证据，不改生产代码、测试、公共主题或 .firefly 工程接入，不新增开发阶段。


## G12.4：文件及图片异常修正后的独立回归基线（2026-12-07）

本节记录 G12.1–G12.3 修改后的实际独立模块回归，取代 G11 作为当前自动化交付基线。保留历史验收记录，不将独立普通文档（.odoc）与主程序 .firefly 工程文件混同。

| 项目 | 实际结果 |
| --- | --- |
| 验证源码及测试提交 | de7e7189c6679c5c37622babeb24d8306ff7b24f |
| Windows CI | [47731713313](https://github.com/MostHandsomeJon/Fire/actions/runs/47731713313)，completed / success |
| Job | [146342364752](https://github.com/MostHandsomeJon/Fire/actions/runs/47731713313/job/146342364752) |
| 独立测试及宿主构建 | 均 Build succeeded，各 0 Error(s) |
| 共享生产源码一致性 | 通过 |
| 精确回归 | Total=75 Executed=75 Passed=75 Failed=0 ExitCode=0 |
| 方法白名单 | 75 |
| 独立 EXE 启动冒烟 | ExitCode=0 |
| 独立程序 ZIP | [16021667660](https://github.com/MostHandsomeJon/Fire/actions/runs/47731713313/artifacts/16021667660)，48,021 字节 |
| TRX ZIP | [16022210507](https://github.com/MostHandsomeJon/Fire/actions/runs/47731713313/artifacts/16022210507)，15,460 字节 |
| 产物保留期限 | 2027-03-07 01:51:26 UTC，查询时均未过期 |

| 修正阶段 | 提交及实测回归 |
| --- | --- |
| G12.1 | f163cd5 / cbed949，CI 47730437666 成功；WindowShortcutsUseExistingActionsAndProtectTextKeys 在最终 CI 通过，38 ms |
| G12.2 | c401c84 / 4f6c32b，CI 47730661162 成功；WindowFileCheckPreservesDraftAndSelectionOnExternalChange 在最终 CI 通过，41 ms |
| G12.3 | 8abdbed / de7e718，最终 CI 成功；WindowImportSelectsExactResourceAndFailurePreservesPreview 通过，14 ms |

耗时为整个测试方法耗时，非独立文件操作基准。G12.1 只检查原生对话框选项，不声称实际桌面 RestoreDirectory 行为已经验收。G12.2 与 G12.3 使用真实 FileShare.None 文件独占锁及文件样本，验证失败后保留草稿、正式快照、资源身份、路径、选区及预览，解除锁后恢复操作；同一测试进程内文件共享限制不替代独立进程间竞争验证。

GitHub Actions 元数据登记 ZIP SHA-256：程序 d6c84836cda1b24ef2b545b5ae6d773e7bc61aa5d2074d2cf6b2457c054070a8；TRX 4c55557318d5ac981bd07df22572acc6697110587c96b1f2e2ba61f2424c0282。此处仅转录服务端摘要，未下载解包独立复算新 ZIP 或 EXE 哈希；交付时仍需按包内 BuildInfo.txt 核对 Commit 与 SHA256，不沿用 G11 旧产物哈希。

G12 自动化回归闭环完成。实际系统对话框及工作目录恢复、DPI、真实键鼠、长期内存、跨进程竞争、完整解决方案 Debug/x64 和 Release/x64 构建均未由本次独立 CI 验证。后续按真实缺陷或新增需求开展，不为增加阶段编号重复修改。此次只维护独立模块验收记录，不修改生产代码、测试、公共主题、工程接入或设备业务。


## G22.3：历史证据独立复核及当前基线索引（2026-12-07）

本节是历史验收资料补充，不改变 G11、G12 原始阶段的范围或结论。上述各节中的“当前”仅指该节记录时的基线；当前独立普通文档实际 CI 基线为 84 项，详细的 G19—G22 验收记录见 ../FireflyLite.Tests/ObjectProperties/PresentationAcceptance.md，当前使用说明及 19 项待执行人工检查见 ../FireflyLite.OfflineDocument.Standalone/README.md。

本轮实际从 GitHub 获取 G11.5 的两个归档并在检查环境读取原始字节，重新计算 SHA-256、检查 ZIP 条目 CRC、读取 BuildInfo.txt 和 EXE 字节、解析 TRX XML。没有执行下载的 EXE。

| 历史产物 | 实测字节数 | 实测 SHA-256 |
| --- | ---: | --- |
| 程序 ZIP 16021301361 | 47444 | 0f11c7ba1dfff09473ba88f2d924b0a04218ac419cb07dabf5bcf1f3c8f7a5fd |
| TRX ZIP 16020444720 | 15905 | 7980cdf53bcfdee20a950556ee69f54b92b16757a654c910f539ed6687d41456 |
| 包内 EXE | 92160 | f6a41b4e34f7b7f4f680a615f0ae950ff7c1830e67d8a2a77ccab24129343251 |

两归档摘要与 GitHub 元数据一致，testzip 均返回 None。BuildInfo 的 Commit 为 7e5e7b05fb5054ba9cacd61cd8a62a661f7077c3、SHA256 与实测 EXE 一致。历史 TRX 的 Counters total=75、executed=75、passed=75、failed=0；WindowDisposeCanBeRepeated outcome=Passed、duration=00:00:00.2864461，StdOut 与 G11.5 补充记录的原始采样完全一致。原历史记录可保留，但仅对应 Run 47729096101。

同时实际读取当前 G22.1 归档 16027721132、16027132839，两个 ZIP 大小及 SHA-256 与 G22.1 记录一致，CRC 无错误，EXE SHA-256 与 BuildInfo 一致，Commit=dd2172986205c4049505aac5328ba7fe0c5dddd1，TRX total=84、executed=84、passed=84、failed=0。当前构建对应 Run 47744389539，不使用 G11 历史 EXE 摘要替代。

当前 TRX 的 WindowDisposeCanBeRepeated outcome=Passed、duration=00:00:00.1496485，StdOut 为：

```text
WINDOW_LIFECYCLE_SAMPLE Iterations=24 ElapsedMs=128 PrivateBefore=247758848 PrivateAfter=247910400 WorkingSetBefore=275845120 WorkingSetAfter=275968000
```

本次采样私有内存增量 151552 字节，工作集增量 122880 字节；128 ms 为循环计时，149.6485 ms 为测试方法耗时。与 G11.5 样本来自不同构建、测试进程及运行时刻，不以两次单样本计算性能改善率或宣称无内存泄漏。19 项 Windows 桌面人工验收仍未执行，真实长期运行、全解决方案及未执行公共面板回归仍待独立验证。本轮仅修订独立普通文档验收记录，不修改生产代码或测试。
