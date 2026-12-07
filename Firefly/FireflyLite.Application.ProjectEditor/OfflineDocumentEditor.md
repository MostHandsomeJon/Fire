# 独立普通文档编辑入口（阶段一）

## 当前验收结论（覆盖以下历史阶段状态）

独立普通文字及静态图片文档模块完成 Windows Release x64 构建、67 项精确回归和实际 EXE 启动/退出冒烟。已验收源码提交：`aa3eb8d531b3f9b57114cef2dfa2d8369568441f`；[CI 47721031549](https://github.com/MostHandsomeJon/Fire/actions/runs/47721031549)。实际日志：Total=67 Executed=67 Passed=67 Failed=0 ExitCode=0；Standalone startup smoke passed: ExitCode=0；两个项目均 Build succeeded、0 Error(s)。产物 offline-document-standalone-x64（ID 16017557263）和 offline-image-core-trx（ID 16017034796）均已上传。

验收记录、人工验证清单及维护规范见 [OfflineDocumentAcceptance.md](OfflineDocumentAcceptance.md)。以下保留历史阶段记录，待构建或回归描述不是当前状态。G8 自动化验收关闭，冻结独立普通文档源码基线；人工交互、DPI、性能待验收，不代表主应用或工业工程集成完成。

已验证的前序基线：d78bd6c，54 项 Windows CI 通过（47716362168）。本阶段仅面向独立普通文档编辑，不接入主应用、设备、工业工程运行配置或加工流程。

OfflineDocumentEditor 将标题、说明和普通图片资源置于独立草稿。TryApplyDraft 验证后发布内存快照；TrySave/TrySaveAs 以候选文档写入成功后才发布并重置草稿；TryDiscardDraft 恢复当前正式快照而非磁盘；TryRevert 恢复已保存内存快照；TryReload 重新读取磁盘。失败及未获授权的放弃操作保留草稿、正式快照和路径。图片操作复用普通像素图片列表服务，未改动旧格式或生产文件契约。

新增 5 项编辑会话测试，完整独立白名单 59 项，核心白名单仍为 40 项。新版本验收取决于实际 CI 结果；当前未新增可见窗口，仅为独立编辑入口的逻辑层。采用同步单线程处理，尚未测量性能或手动窗口体验。

## 阶段二：独立普通文档编辑窗口

c6a2d75 的 Windows CI（47717391049）已通过 59 项。新增 OfflineDocumentEditorForm，使用独立编辑会话绑定名称、说明、图片列表和静态缩略图；提供新建、打开、导入旧包、保存、另存为、应用/放弃草稿、重新加载、恢复已保存及关闭确认。文件冲突默认保留草稿，不提供强制覆盖入口；用户可另存为或明确确认重新加载。导入/移除只修改草稿。缩略图切换与窗口释放时释放旧 Bitmap。单次导入一个静态图片，单线程执行。

新增 3 项 STA 程序化窗口测试：初始化及草稿绑定、保存失败保护与成功同步、图片导入预览及放弃草稿。完整独立 CI 白名单 62 项，原 40 项核心范围保持不变；结果以新提交实际 CI 为准。没有主应用入口，没有实测 DPI、性能或实际对话框交互，不涉及设备运行配置。

## 阶段三：代码注释及应用统一样式

b56be0a 的 62 项 Windows CI（47717797727）已通过。独立窗口直接采用现有 FireflyTheme、PrimaryButton、SecondaryButton、InputTextBox、ItemListBox、BodyLabel、MutedLabel；窗体背景为主题 WindowBack RGB(42,44,70)，内容区采用 ContentBack，共用字体 UiFont。中文按钮按文字测量设置宽度，保留原生窗口边框及系统文件对话框；DPI 模式配置不代表人工 DPI 验收。编辑器与窗口增加中文 XML 方法注释及关键步骤内注释，解释草稿发布、状态保护、事件屏蔽、资源释放与文件冲突。未修改旧格式及主应用。

增加 1 项 STA 主题复用回归；独立测试项目直接链接 7 个已存在的公共样式源码，并将这些文件加入 CI 触发路径。完整独立白名单 63 项，纯核心 40 项不变。当前新提交实际 CI 状态以对应运行记录为准；未进行真实窗口截图比对或全应用样式验收。

## 早期独立图片窗口样式回查

60ba872 的 63 项 Windows CI（47718125918）成功。早期 OfflineImageLibraryForm 改用已有 FireflyTheme、DetailListView、InputTextBox、PrimaryButton、SecondaryButton、BodyLabel、MutedLabel、FlatCheckBox 和 TaskProgressBar；批次结果窗口也套用公共主题。增加中文方法及关键步骤注释。保留原生标题栏和系统文件对话框，系统进度条可能受 OS 视觉样式影响；未做人工 DPI 验收。

新增早期窗口主题测试，完整白名单 64 项，纯核心 40 项不变。仅涉及独立普通文档和静态图片模块，不涉及设备控制或工程运行配置。

## 阶段四：独立普通文档窗口交互收尾

5d3ef74 的 Windows CI（47718819678）已通过 64 项。新增 Ctrl+N/O/S、Ctrl+Shift+S、Ctrl+I、Ctrl+Enter 快捷键，复用已有文件及草稿入口；Delete 仅在图片列表获得焦点且存在选择时分派移除，文本编辑按键交回 WinForms。增加实时 UTF-8 说明字节计数、名称及超限反馈，保留未完成输入，不修改正式文档。新增窗口重复释放保护。反馈标签复用 MutedLabel，所有新增方法含中文 XML 参数/返回值及关键步骤注释。

增加三项 STA 程序化回归，完整白名单 67 项，纯核心 40 项不变。没有真实焦点交互、DPI 或性能测量记录；快捷键测试通过程序化分派，不等同于真实键盘事件及对话框验收。不涉及主应用、工业工程运行配置或设备流程。

## 阶段五：独立宿主与 G7 自动化基线

已验证 d8ef6d5 的 Windows CI（47719053145）67 项全部通过。新增独立普通文档宿主项目 FireflyLite.OfflineDocument.Standalone，采用 .NET Framework 4.8.1、Release x64 WinExe；仅链接与测试项目完全一致的 27 个普通文档生产源码和公共样式源码，无其他项目引用、第三方 SDK 或主应用启动入口。Program.Main 含中文职责、关键步骤及资源释放注释。窗口沿用已有主题，不新增颜色或控件实现。

Windows CI 增加链接源码集合一致性校验及独立宿主构建、EXE 存在检查；67 项精确白名单保持不变。不启动宿主进程或主应用；实际窗口交互、系统对话框、DPI 和性能仍需人工验证。是否成功构建以本次提交的 CI 记录为准。未提供安装包，不涉及设备或工业工程运行配置。

## 阶段六：独立宿主构建修正及产物交付

62615ed 的 Windows CI（47719348736）失败：测试程序集成功编译，独立宿主 Program.cs 的 Application 名称被解析为 FireflyLite.Application，导致三处 CS0234，后续 67 项回归被跳过。依据实际构建日志修正为全限定 WinFormsApplication 类型别名，保留原窗口、主题及全部启动行为。

CI 在独立宿主构建与 67 项精确回归全部成功后才上传 offline-document-standalone-x64，包含独立 EXE、README、BuildInfo.txt（源码提交、SHA-256、构建配置及平台）。不上传失败构建的程序，不修改文件契约或生产编辑逻辑。最新构建及上传结果以本次 CI 为准；实际窗口操作、DPI 和性能仍需人工验收。
