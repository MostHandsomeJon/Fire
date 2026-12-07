# G13 二维参考界面显示验收记录

## 范围

本记录仅针对普通二维参考画布外观与属性栏显示、公共控件、字体及页签资源生命周期。不涉及设备操作、加工、几何计算或工程接入。2026-12-07 对远程源码基线 77f6727cd3ba24a4af5d61cf77ad22e3f012a496 进行静态复查。

## 开发记录及待执行回归

| 阶段 | 生产代码提交 | 测试提交 | 回归方法 | 实际状态 |
| --- | --- | --- | --- | --- |
| G13.1 | cdfa4c1 | 0553cdc | CanvasFoundationTests.ViewToolbar_UsesSharedTheme | 源码存在，未取得运行结果 |
| G13.2 | c99e8ee / a59c475 | 34f8cbe | OfflinePropertyBinderTests.Header_EmptySelectionAndLongName | 源码存在，未取得运行结果 |
| G13.3 | 7ef4d30 | c1394e1 | OfflinePropertyBinderTests.Presentation_UsesSharedControlsAndTheme | 源码存在，未取得运行结果 |
| G13.4 | 8f3d53b | 77f6727 | OfflinePropertyBinderTests.Presentation_DisposesOwnedResourcesWithoutDisposingSharedTheme | 源码存在，未取得运行结果 |

已重新读取上述四个测试方法，均具有 TestMethod 标记及中文方法注释。分别查询四个测试提交的 push workflow runs，均未返回运行记录。不得将此前独立普通文档的 75 项回归结果替代本表结果。

## 显示验收清单

| 编号 | 检查项 | 预期 | 结果 |
| --- | --- | --- | --- |
| UI01 | 公共背景及字体 | 内容区沿用 FireflyTheme.ContentBack（RGB 42,44,70），文字颜色、层级及共享字体一致 | 待实测 |
| UI02 | 空选择显示 | 不显示示例对象，提示未选择对象，无有效属性页签 | 待实测 |
| UI03 | 长名称 | 320 / 460 px 宽度下名称区域与类型标签不重叠，原始名称不截断 | 待实测 |
| UI04 | 按钮外观 | 公共主、次操作控件的常态、悬停、禁用及重新启用状态可辨识 | 待实测 |
| UI05 | 页签生命周期 | 附着及已移出的普通页签释放；重复 Dispose 不再释放独占资源 | 待实测 |
| UI06 | 字体所有权 | 独占字体引用清理；关闭面板不释放全局共享字体 | 待实测 |
| UI07 | DPI 与实际布局 | 100%、125%、150%、200% 缩放下文字清晰，无明显遮挡 | 待实测 |

每次验收记录实际源码提交、Windows 环境、显示缩放、执行方法、预期、实测结果和异常。自动化属性断言不等同实际界面绘制验收；重复释放测试不等同长期内存泄漏证明。

## 维护约束

新增或修改的类、字段、属性、方法按职责补充中文注释；适用时补充参数、返回值和异常说明。方法内部注释按实际流程解释状态、资源所有权、失败分支及清理顺序，不以重复代码字面含义充数。测试说明应区分计划检查次数与实际结果。界面复用现有公共主题与控件，不另建颜色体系；共享资源不得由局部控件释放。

## 当前结论

G13.1—G13.4 代码和四个回归方法已提交；G13.5 仅记录源码核查和待验收事项。未在本轮执行 Windows 构建或运行测试，不标记自动化验收通过。没有新增生产代码、修改既有界面样式或调整测试白名单。后续有实际测试证据时更新对应状态。


## G14.5：文字属性界面显示回归审查（2026-12-07）

本节仅针对文字属性界面的普通文本显示、公共主题、只读示例、说明提示及控件资源管理；不修改几何计算、设备逻辑或工程接入。静态复查基线：5224d0f97c0bbf412bdfbe7c4e30a8b21c5ab94b。

| 阶段 | 生产代码提交 | 测试提交 | 回归方法 | 运行证据 |
| --- | --- | --- | --- | --- |
| G14.1 | 4660af7 | 0c4a339 | TextPropertyBinderTests.Presentation_UsesSharedThemeForTextPanel | 未取得 |
| G14.2 | 05a4459 / 716a9ca | f261f1b | TextPropertyBinderTests.Presentation_FontFeedbackKeepsFullTextAndClearsStaleHint | 未取得 |
| G14.3 | ad4ba2a / 194d2b4 | 525b837 | TextPropertyBinderTests.Presentation_DistinguishesMultilineInputAndReadOnlySample | 未取得 |
| G14.4 | c01e1bd / 0594654 | 5224d0f | TextPropertyBinderTests.Presentation_NarrowPanelKeepsCaptionFeedback | 未取得 |

静态核查：四个方法均存在于 TextPropertyBinderTests.cs，均具有 TestMethod 标记和中文方法说明；FireflyLite.Tests.csproj 显式包含该源码文件，目标 .NET Framework 4.8.1、x64、MSTest 2.2.10。分别查询四个测试提交的 push workflow runs，均返回空列表。以上不证明编译成功、测试被发现或测试通过。

### 文字界面专项待验收清单

| 编号 | 检查项 | 预期 | 结果 |
| --- | --- | --- | --- |
| TXT01 | 公共主题 | 属性区域及四个内容布局沿用 FireflyTheme.ContentBack，公共字体及主次按钮一致 | 待实测 |
| TXT02 | 表格显示 | 公共表头、网格线、选中颜色及交替行颜色生效 | 待实测 |
| TXT03 | 字体反馈 | 长名称、长检查提示可完整查看；输入变化后旧状态不残留 | 待实测 |
| TXT04 | 多行文本 | 可编辑内容和只读人工示例有独立标题；空行、前后空格和显示文本保持 | 待实测 |
| TXT05 | 底部反馈 | 长消息有完整提示；清空后提示同步清理 | 待实测 |
| TXT06 | 窄面板 | 320 与 460 像素宽度下四个页签均可访问，各内容区可滚动；不要求固定换行排数 | 待实测 |
| TXT07 | 属性说明 | 18 项固定说明的完整提示及辅助访问名称与显示文字一致 | 待实测 |
| TXT08 | 资源释放 | 既有提示组件复用、事件解除及重复释放后引用清理 | 待实测 |
| TXT09 | DPI 与实际绘制 | 100%、125%、150%、200% 下检查页签、说明文字、滚动及底部反馈；原生 ToolTip 外观由 Windows 决定 | 待实测 |

G14.4 的程序化宽度测试只检查页签集合、Multiline 设置和提示对象身份，不验证实际页签矩形或绘制效果。不得将其解释为窄面板可见性、实际鼠标悬停或 DPI 验收。重复释放测试只检查控件状态与字段清理，不作为长期内存无泄漏证明。

沿用本文件维护约束：新增字段及方法均说明职责，参数及返回值按需说明，方法内部注释解释实际执行顺序、异常及所有权；UI 继续复用 FireflyTheme 和公共控件。验收结果必须注明实际执行版本及证据。

G14.1—G14.4 已完成源码提交，G14.5 仅完成静态复查及待验收记录。本轮没有新增生产代码、没有调整既有样式、没有执行 Windows 构建或测试，不将 G12 独立普通文档的 75 项测试结果用于 G14。待实际证据齐备后更新验收状态。


## G15.5：条码属性界面显示回归审查（2026-12-07）

范围仅限普通内容输入与只读人工示例的显示、公共主题、属性说明、布局及控件资源管理，不涉及编码计算、加工、设备接口或工程文件接入。静态复查基线：aa372c3e8f526614ec89a043ed96a752d6e75516。

| 阶段 | 生产代码提交 | 测试提交 | 回归方法 | 运行证据 |
| --- | --- | --- | --- | --- |
| G15.1 | a6d124d | 48f117b | BarcodePropertyBinderTests.Presentation_UsesSharedThemeForBarcodePanel | 未取得 |
| G15.2 | a698565 / bdda33e | a0691b9 | BarcodePropertyBinderTests.Presentation_FixedCaptionsKeepFullDescription | 未取得 |
| G15.3 | d25b117 / cad13b5 / fd7b619 | 671d3e0 | BarcodePropertyBinderTests.Presentation_ReadOnlySampleAndStatusFeedback | 未取得 |
| G15.4 | 242ba64 | aa372c3 | BarcodePropertyBinderTests.Presentation_LayoutsAndFeedbackRemainIsolated | 未取得 |

静态核查确认四个方法均有 TestMethod 标记及中文方法说明，FireflyLite.Tests.csproj 显式包含 BarcodePropertyBinderTests.cs，目标 .NET Framework 4.8.1、x64，引用 MSTest 2.2.10。四个测试提交的 push workflow runs 均返回空列表，不证明编译、测试发现或测试执行成功。

### 显示专项待验收清单

| 编号 | 检查项 | 预期 | 结果 |
| --- | --- | --- | --- |
| BAR01 | 公共主题 | 外壳、五个页签、内容布局、公共字体与按钮统一沿用既有主题 | 待实测 |
| BAR02 | 人工示例表格 | 公共深色表头、网格线、选择色与交替行颜色正确显示 | 待实测 |
| BAR03 | 固定说明 | 33 项原有固定标签及两个新增内容标题可完整查看，辅助访问名称一致 | 待实测 |
| BAR04 | 多行内容 | 可编辑内容与只读人工示例有明确可见区分，保留前后空格及空行 | 待实测 |
| BAR05 | 状态反馈 | 底部及字体状态完整提示，清空一项不影响另一项 | 待实测 |
| BAR06 | 附属文字显示 | 公共背景、边框及纵向滚动配置正确 | 待实测 |
| BAR07 | 窄面板 | 320、460 px 下五个页签可访问、内容可滚动，不预设换行排数 | 待实测 |
| BAR08 | 资源隔离 | 两个面板各自拥有独立提示组件，释放一个不影响另一个，共享字体保留 | 待实测 |
| BAR09 | DPI 与辅助访问 | 100%、125%、150%、200% 下检查实际绘制、悬停及页签名称 | 待实测 |

现有宽度测试只验证配置、页签集合及组件身份，不证明实际可见性或 DPI 适配。资源测试只验证所声明的状态、引用清理及共享字体使用，不证明长期无泄漏。原生提示外观由 Windows 决定。

沿用本文件的中文类、字段、属性、方法、参数及内部逻辑注释规范。公共显示控件复用 FireflyTheme，不新增独立配色。记录验收实际执行的提交、环境和结果，不以计划断言替代测试证据。

本轮仅维护 feature/vision-framework 的显示验收记录，不新增生产代码，不修改 feature/firefly-project-file、dev 或 master，不执行分支合并或变基。G15.1—G15.4 已提交，G15.5 完成静态审查记录，实际 Windows 编译、测试和绘制验收仍未关闭。


## G16.5：图片属性界面显示回归审查（2026-12-07）

本节仅涉及普通图片引用信息显示、公共主题、只读文字、状态提示及控件资源所有权，不涉及图片处理算法、加工、设备接口或工程文件接入。静态复查基线：c4877b6a7bb133d4170f80411dc5c0db8566ce93。

| 阶段 | 生产代码提交 | 测试提交 | 回归方法 | 运行证据 |
| --- | --- | --- | --- | --- |
| G16.1 | 3e26ac7 | 616b001 | ImagePropertyBinderTests.Presentation_UsesSharedThemeForImagePanel | 未取得 |
| G16.2 | 10e3b0c | 2f1b404 | ImagePropertyBinderTests.Presentation_ResourceInformationKeepsReadableText | 未取得 |
| G16.3 | d3584a4 / 3fac2c7 | 18c4afb | ImagePropertyBinderTests.Presentation_DisplayFeedbackKeepsFullStatus | 未取得 |
| G16.4 | 9653699 | c4877b6 | ImagePropertyBinderTests.Presentation_LayoutAndFeedbackResourcesStayIndependent | 未取得 |

静态核查：四个方法均存在，具有 TestMethod 标记及中文方法说明；FireflyLite.Tests.csproj 显式包含 ImagePropertyBinderTests.cs，目标 .NET Framework 4.8.1、x64、MSTest 2.2.10。四个测试提交的 push workflow runs 均返回空列表，不证明编译、测试发现或实际执行成功。

### 图片界面专项待验收清单

| 编号 | 检查项 | 预期 | 结果 |
| --- | --- | --- | --- |
| IMG01 | 公共主题 | 外壳、三类页签、内容布局、公共按钮与字体保持一致 | 待实测 |
| IMG02 | 初始资源信息 | 初始资源页显示尚未选择资源；只读标题与引用信息明确区分 | 待实测 |
| IMG03 | 长资源文字 | 长名称、多行人工说明保持原文，支持折行与纵向滚动 | 待实测 |
| IMG04 | 表格显示 | 公共表头、网格线、选中色及交替行显示一致 | 待实测 |
| IMG05 | 固定说明 | 八项固定标签及辅助访问名称保持完整原文 | 待实测 |
| IMG06 | 状态提示 | 长状态完整反馈、更新与清空同步，不改变资源说明文本 | 待实测 |
| IMG07 | 公共输入样式 | 四个文本输入框及原生下拉框保持公共配色；文本框采用 FixedSingle 边框 | 待实测 |
| IMG08 | 动态页签资源 | 未附着子页和独占提示组件释放；重复释放后引用清理；共享字体保留 | 待实测 |
| IMG09 | 多面板隔离 | 两个面板独立拥有提示组件和子页，释放其一不影响另一面板的显示反馈 | 待实测 |
| IMG10 | 窄面板及 DPI | 320、460 px 宽度及 100%、125%、150%、200% 缩放下检查实际可见性、折行、滚动和悬停 | 待实测 |

以上测试只验证所声明的显示控件属性、人工文本及资源状态，不验证实际图片解码、格式识别或预览成功。宽度配置断言不等同实际绘制和 DPI 验收；重复释放及多面板隔离断言不证明长期无内存泄漏。原生悬停提示由 Windows 绘制。动态页签当前新增测试覆盖初始未附着页的释放，其他附着状态仍需实际验收。

沿用本文件中文类、字段、属性、方法、参数、返回值及方法内部逻辑注释规范，公共主题复用 FireflyTheme，不新增独立颜色体系。验收记录须注明实际运行提交、环境与结果。

本轮仅更新 feature/vision-framework 的显示验收记录，不新增生产代码，不修改 feature/firefly-project-file、dev 或 master，不执行分支合并或变基。G16.1—G16.4 已提交，G16.5 完成静态审查记录；实际 Windows 构建、自动化测试及桌面验收仍未关闭。


## G17.5：基础图形属性界面显示回归审查（2026-12-07）

本节仅涉及普通属性界面的公共主题、固定说明、动态文字提示、表格显示配置及控件资源所有权，不涉及几何计算、加工、设备接口或工程文件接入。静态复查基线：4db26dc7cba679dac7d70037bb7a301eff44cedd。

| 阶段 | 生产代码提交 | 测试提交 | 回归方法 | 运行证据 |
| --- | --- | --- | --- | --- |
| G17.1 | b4a6cab / 8d7a217 | 7d18f49 | PrimitiveDetailTests.Presentation_UsesSharedThemeForPrimitivePanels | 未取得 |
| G17.2 | c3a6c93 / f6cc73f | 470bfdd | PrimitiveDetailTests.Presentation_CaptionsAndHintKeepCompleteText | 未取得 |
| G17.3 | 40c8bd7 / 26a270b | 007342a | PrimitiveDetailTests.Presentation_StatusAndReadOnlyHintStayIndependent | 未取得 |
| G17.4 | dc44fe7 / 96ab76a | 4db26dc | PrimitiveDetailTests.Presentation_LayoutAndRepeatedLifetime | 未取得 |

静态核查：四个方法均存在，具有 TestMethod 标记及中文方法说明；FireflyLite.Tests.csproj 显式包含 PrimitiveDetailTests.cs，目标 .NET Framework 4.8.1、x64、MSTest 2.2.10。四个测试提交的 push workflow runs 均返回空列表，不证明编译、测试发现或实际执行成功。

### 基础图形界面专项待验收清单

| 编号 | 检查项 | 预期 | 结果 |
| --- | --- | --- | --- |
| PRM01 | 公共主题 | 两个面板背景、公共字体、主按钮及正文颜色保持一致 | 待实测 |
| PRM02 | 表格样式 | 公共表头、网格线、交替行及选中色正确显示 | 待实测 |
| PRM03 | 固定说明 | 三项固定标签保持完整原文、公共说明色及辅助访问名称 | 待实测 |
| PRM04 | 动态说明 | 长说明的完整提示和辅助访问同步，清空后无旧提示 | 待实测 |
| PRM05 | 状态反馈 | 长状态更新、清空与固定说明互不影响 | 待实测 |
| PRM06 | 只读显示 | 说明和状态标签不占用 Tab 焦点，保留原有输入控件顺序 | 待实测 |
| PRM07 | 表格滚动 | 保留原列宽策略及双向滚动配置，行列标题选中色一致 | 待实测 |
| PRM08 | 独占资源 | 两个面板分别拥有独立提示组件，释放其一不影响另一面板 | 待实测 |
| PRM09 | 重复生命周期 | 三轮双面板创建与交替关闭，重复释放后组件引用清理，共享字体保留 | 待实测 |
| PRM10 | 窄面板及 DPI | 320、460 px 宽度及 100%、125%、150%、200% 缩放下核对实际可见性、滚动和悬停 | 待实测 |

新增测试只检查声明的显示控件属性、人工文本、提示身份与资源状态，不验证实际绘制、几何数据或其他业务结果。程序化宽度调整不等同于真实桌面可见性及 DPI 验收。重复创建和释放断言不证明长期无内存泄漏；原生提示外观由 Windows 绘制。

继续沿用本文件的中文类、字段、属性、方法、参数、返回值和内部逻辑注释规范。公共显示控件复用 FireflyTheme，不建立独立配色。验收记录必须注明实际执行提交、环境及证据。

本轮仅更新 feature/vision-framework 的显示验收记录，不新增生产代码，不修改 feature/firefly-project-file、dev 或 master，不执行分支合并或变基。G17.1—G17.4 已提交，G17.5 完成静态审查记录；实际 Windows 编译、自动化测试和桌面验收仍未关闭。


## G18.5：公共编辑界面显示回归审查（2026-12-07）

仅涉及普通文档的列表、标题、固定说明、工具栏和状态反馈显示，不涉及设备控制、加工、几何计算或工程文件接入。原始审查基线：86b59993ad00018f4aca1734f2839d44623ff305。

| 阶段 | 显示代码提交 | 测试提交 | 回归方法 | 实际执行证据 |
| --- | --- | --- | --- | --- |
| G18.1 | e7d1fdc | 5d22db2 | ObjectListCoordinatorTests.Presentation_EmptyListUsesSharedTheme | 未取得 |
| G18.2 | 0f746c5 / 2b84117 | f084c5f | ObjectListCoordinatorTests.Presentation_LongNameAndNativeSelectionSettings | 未取得 |
| G18.3 | db0c908 | 1badbcb | ObjectPropertiesPanelTests.Presentation_HeaderAndBasicCaptionsKeepFullText | 未取得 |
| G18.4 | bda2a45 | 86b5999 | OfflineDocumentEditorFormTests.Presentation_ToolbarAndFeedbackAccessibility | 原 75 项基线未执行此新增方法；74e949f 已登记，待 76 项实际运行 |

四个方法均已核实存在并带 TestMethod 标记；三个对应测试源文件均纳入 FireflyLite.Tests.csproj，目标 .NET Framework 4.8.1、x64。G18.1—G18.3 对应测试提交的 push workflow runs 均为空。

### 已取得的独立普通文档运行证据

- Run 47739580672，job 146367445568，提交 86b59993ad00018f4aca1734f2839d44623ff305，完成状态 success。
- 实际日志显示两个构建均为 0 Warning(s)、0 Error(s)；共享源码基线检查成功。
- Test Run Successful，Total tests: 75，Passed: 75；Verified image method baseline: 75。启动冒烟 ExitCode=0。
- 该运行采用显式方法白名单；新增 G18.4 方法不在原白名单中。不能将 75/75 成功解释为四项新增显示回归全部通过，亦不等同全解决方案构建。
- 74e949f3a2b23c1c2b42ef70fde038cd562052a6 增加 G18.4 方法白名单登记，独立及 ImageOnly 预期方法数由 75 调整为 76，40 项 core 基线保持不变。提交已核实，但新提交尚未取得实际运行记录。

已上传产物（以下 SHA-256 来自 GitHub artifact 元数据，未独立下载或重新计算文件摘要）：

| 名称 | Artifact ID | 大小（字节） | SHA-256 |
| --- | --- | --- | --- |
| offline-document-standalone-x64 | 16025675419 | 48205 | 645bcb0867b30369c499b0e452e2f6c86b5cf55edf13a0c39f87b878dd0d6513 |
| offline-image-core-trx | 16025316349 | 15871 | 83c4240dca66af4be8de7e3343693cd7d319b351e2eaae58b0aea0422c72e656 |

产物元数据到期时间：2027-03-07T03:02:18Z。运行链接：https://github.com/MostHandsomeJon/Fire/actions/runs/47739580672

### 公共编辑界面专项待验收清单

| 编号 | 检查项 | 预期 | 结果 |
| --- | --- | --- | --- |
| EDT01 | 空列表主题 | 公共背景、字体、九个按钮及五列原生配置一致 | 待实测 |
| EDT02 | 长名称显示 | 人工长名称原文与行提示一致；正式行加载提示及刷新需补充实测 | 待实测 |
| EDT03 | 原生选择 | 整行、单选、失焦仍可见；实际颜色由 Windows 决定 | 待实测 |
| EDT04 | 属性标题 | 名称及类别完整提示，清空不残留旧文本 | 待实测 |
| EDT05 | 基本说明 | 基本信息卡片、名称标签、输入辅助访问保持一致 | 待实测 |
| EDT06 | 属性资源 | 两面板提示独立、重复释放及共享字体保留 | 待实测 |
| EDT07 | 独立文档工具栏 | 三组工具栏、13 个按钮及辅助访问名称、自动换行 | 新方法待执行 |
| EDT08 | 独立文档反馈 | 四类标签和只读路径同步完整提示、辅助访问及清空 | 新方法待执行 |
| EDT09 | 独立文档释放 | 显示监听解绑、重复关闭及共享字体保护 | 新方法待执行 |
| EDT10 | 桌面显示 | 320/460 px 面板、不同窗口尺寸及 100/125/150/200% DPI 下的悬停、焦点、滚动和布局 | 待实测 |

新增测试仅使用显示配置及人工文字，不等同于正式行加载、真实桌面绘制、长期内存或其他业务结果的验收。保持中文字段、方法、参数、返回值及内部逻辑注释，复用 FireflyTheme。未改动公共选择逻辑及工程专项接口。

本轮仅在 feature/vision-framework 更新独立文档测试登记及显示验收记录；未修改 feature/firefly-project-file、dev、master，未执行分支合并或变基。G18 五个计划子阶段的源码与记录已提交，实际 76 项独立基线和三项公共面板测试仍需取得运行证据。


## G19.5：独立普通文档整体显示回归审查（2026-12-07）

本节仅涉及独立普通文档的文字及静态图片显示、状态说明、公共字体、布局、辅助访问与显示资源所有权。审查基线：9f12b971b82b7775c497c86965c19ae196ad3370。

### 分阶段提交及实际运行证据

| 阶段 | 显示代码提交 | 测试提交 | 基线登记提交 | CI Run | 实际基线 |
| --- | --- | --- | --- | --- | --- |
| G19.1 | 646d1da | 1e5e26e | dda0e9b | 47740244529 | 77/77 通过 |
| G19.2 | 3a4f65a | 6ec977a | 2c9b263 | 47740544883 | 78/78 通过 |
| G19.3 | 33bc66f | 74f19c6 | f0e94d5 | 47740830440 | 79/79 通过 |
| G19.4 | 4a3482f | 1a55457 | 9f12b97 | 47741134006 | 80/80 通过 |

最新 Run 47741134006，job 146372324484，提交 9f12b971b82b7775c497c86965c19ae196ad3370，实际完成状态 success。两个独立项目构建日志均为 0 Warning(s)、0 Error(s)，共享源码基线核对成功，Test Run Successful，Total tests: 80，Passed: 80，Verified image method baseline: 80，独立 EXE 启动冒烟 ExitCode=0。此为独立测试基线，不是全解决方案构建或全部公共属性面板测试。

| 最新运行中的专项方法（OfflineDocumentEditorFormTests） | 日志耗时 | 结果 |
| --- | --- | --- |
| Presentation_ToolbarAndFeedbackAccessibility | 13 ms | 通过 |
| Presentation_FeedbackRegistrationAndWindowIsolation | 9 ms | 通过 |
| Presentation_EmptyDocumentAndImageSelection | 9 ms | 通过 |
| Presentation_FontMetricsAndResponsiveLayout | 11 ms | 通过 |
| Presentation_AccessibleRolesAndFeedbackOwnership | 10 ms | 通过 |

G18.5 历史记录补充：76 项基线 Run 47739845081 已成功，G18.4 新增方法实际通过（20 ms），并在最新 80 项基线再次通过。原 G18.1—G18.3 公共面板专项测试仍无实际执行证据；G13—G17 公共面板测试亦不因本次独立基线通过而自动关闭。

### 最新独立产物

| 名称 | Artifact ID | 大小（字节） | SHA-256（GitHub 元数据） |
| --- | --- | --- | --- |
| offline-document-standalone-x64 | 16025113635 | 48594 | 7d2630e13f8bcb86cd9848fd79b736e6d2b2c6e5e77faa91a113fb32baa69433 |
| offline-image-core-trx | 16026405135 | 17177 | 1ec19826b14963f202533e68181dc0d95bed39c73ad75f9fb004440d4960f185 |

元数据到期时间：2027-03-07T03:15:33Z。运行链接：https://github.com/MostHandsomeJon/Fire/actions/runs/47741134006 。摘要为 GitHub artifact 元数据，未独立下载、解压或重新计算；测试结论来自实际 CI 日志，而非独立解析下载后的 TRX。

### 独立普通文档显示专项验收清单

| 编号 | 检查项 | 自动化证据 | 仍需人工验收 |
| --- | --- | --- | --- |
| DOC01 | 五类反馈注册、原文及独立窗口隔离 | G19.1 通过 | 实际悬停外观 |
| DOC02 | 无文档、空资源及未选择说明 | G19.2 通过 | 实际可见性 |
| DOC03 | 普通静态图片选择及取消选择 | G19.2 通过 | 桌面交互体验 |
| DOC04 | 两种客户区尺寸及三组工具栏 | G19.3 通过 | 连续拖动、最大化及恢复 |
| DOC05 | 18 磅字体度量、长反馈不挤压编辑区 | G19.3 通过 | 真实系统字体与 DPI |
| DOC06 | 四类只读标签和预览角色 | G19.4 通过 | 屏幕阅读器实际表现 |
| DOC07 | 反馈解绑及独占提示引用清理 | G19.4 通过 | 长期资源观察 |
| DOC08 | 三组工具栏及 13 个按钮辅助访问 | G18.4 最新回归通过 | 实际 Tab 与焦点提示 |
| DOC09 | 真实 100/125/150/200% DPI 及跨显示器 | 尚无实际证据 | 待验收 |
| DOC10 | 全解决方案及公共属性面板显示回归 | 不在本次独立基线范围 | 待独立验证 |

测试配置和实际执行的断言不能替代真实桌面 DPI、屏幕阅读器、连续长时间运行或无内存泄漏证明。保持公共主题和中文字段、方法、参数、返回值及内部逻辑注释。本轮仅更新 feature/vision-framework 的显示验收记录，不新增生产代码，不修改其他分支或执行合并、变基。G19.1—G19.4 独立显示专项自动化均有通过证据；G19.5 完成验收记录，真实桌面验收仍未关闭。


## G20.5：独立普通文档异常场景整体回归审查（2026-12-07）

本节仅涉及独立普通文档文字与静态图片的异常反馈、编辑显示状态保护和窗口独占显示资源。审查基线：2f50bfcbf283019cad5a470e53833d4ef83af35a。

### 分阶段提交及实际运行证据

| 阶段 | 显示代码提交 | 测试提交 | 基线登记提交 | CI Run | 实际基线 |
| --- | --- | --- | --- | --- | --- |
| G20.1 | 6313793 | 1bcb111 | 59704f4 | 47741663613 | 81/81 通过 |
| G20.2 | 3b05893 | 60ec0f3 | 878583d | 47741951844 | 82/82 通过 |
| G20.3 | b83e9c5 / 092bc24 | 57670cc | 720ebb0 | 47742303552 | 83/83 通过 |
| G20.4 | c4efe41 | 9c95283 | 2f50bfc | 47742603689 | 84/84 通过 |

最新 Run 47742603689，job 146377053069，提交 2f50bfcbf283019cad5a470e53833d4ef83af35a，实际完成状态 success。两个独立项目构建日志均为 0 Warning(s)、0 Error(s)，共享源码基线核对成功，Test Run Successful，Total tests: 84，Passed: 84，Verified image method baseline: 84，独立 EXE 启动冒烟 ExitCode=0。40 项 core 基线保持不变，但本次不单独报告 core 执行结果。

| 最新运行中的专项方法（OfflineDocumentEditorFormTests） | 日志耗时 | 结果 |
| --- | --- | --- |
| Presentation_DocumentFailureMessagesStayConsistent | 12 ms | 通过 |
| Presentation_FileFailurePreservesEditorDisplay | 30 ms | 通过 |
| Presentation_ImageImportAndPreviewFeedbackStayDistinct | 15 ms | 通过 |
| Presentation_FailedWindowsDetachAndDisposeIndependently | 23 ms | 通过 |

### 最新独立产物

| 名称 | Artifact ID | 大小（字节） | SHA-256（GitHub 元数据） |
| --- | --- | --- | --- |
| offline-document-standalone-x64 | 16027010514 | 48957 | 796b780acc7f5a8b23a39e52f9e7f909e69bc28bed461d30d941f35a5e73044a |
| offline-image-core-trx | 16027065441 | 18046 | 4c259f55743977d6ed0dc6b4c624a3f5d1b0061ac6141967f5c514d2182ccb20 |

元数据到期时间：2027-03-07T03:28:17Z。运行链接：https://github.com/MostHandsomeJon/Fire/actions/runs/47742603689 。摘要来自 GitHub artifact 元数据，未独立下载、解压或重新计算；测试结论来自实际 CI 日志，未独立解析下载后的 TRX。

### 普通文档异常显示专项验收清单

| 编号 | 检查项 | 自动化证据及边界 |
| --- | --- | --- |
| ERR01 | 12 类已知文件失败及未知结果映射 | G20.1 人工结果枚举通过，不代表所有实际故障均已触发 |
| ERR02 | 有无会话时的保留说明、成功结果区别 | G20.1 通过 |
| ERR03 | 缺失文档打开、已有目标文件禁止覆盖 | G20.2 临时文件实际场景通过 |
| ERR04 | 文件失败后的文字、选区、资源选择和预览引用 | G20.2 通过 |
| ERR05 | 最后成功路径保留、后续成功反馈替换 | G20.2 通过 |
| ERR06 | 无文档的图片导入状态 | G20.3 通过 |
| ERR07 | 图片导入与预览状态分类 | G20.3 人工预览结果映射通过，不代表所有解码异常均已实际触发 |
| ERR08 | 空图片导入失败后原有图片显示保留 | G20.3 临时静态图片文件场景通过 |
| ERR09 | 两个窗口不同实际异常、重复解绑及重复 Dispose | G20.4 通过 |
| ERR10 | 历史提示清除、独占资源引用清理、共享字体保持 | G20.4 通过；不证明长期无内存泄漏 |
| ERR11 | 全部原生文件对话框、导入旧资源包及恢复操作失败 | 本轮新增专项未覆盖全部路径，仍需补充验收 |
| ERR12 | 真实桌面 DPI、屏幕阅读器、连续运行与全解决方案 | 不在本次独立回归结论范围，待独立验证 |

本轮保持中文方法、参数、返回值及内部逻辑注释规范和公共主题，不新增生产代码。仅在 feature/vision-framework 更新显示验收记录，不修改 feature/firefly-project-file、dev 或 master，不执行分支合并或变基。G20.1—G20.4 的独立专项自动化均有实际通过证据；G20.5 完成记录。G13—G18 尚未取得运行证据的公共面板专项及真实桌面验收仍未关闭。


## G21.2：独立普通文档交付产物完整性复核（2026-12-07）

实际构建提交 ca99245019e8851a036a4deb8e06d0ed823dada7，Run 47743123073，job 146378706511，success。日志确认两个独立项目均 0 Warning(s)、0 Error(s)，84/84 测试通过，启动冒烟 ExitCode=0。另有 Actions Node.js 20 弃用警告，属于构建工具链维护事项，不是 C# 编译警告。

### 本轮独立字节复核

实际下载两个 ZIP 至检查环境，使用 Python hashlib、zipfile 和 ElementTree 读取原始字节、重新计算摘要、校验 ZIP 条目 CRC 及解析 TRX；未运行下载的 EXE。

| 归档 | Artifact ID | 实测字节数 | 实测 SHA-256（与 GitHub 元数据一致） |
| --- | --- | --- | --- |
| offline-document-standalone-x64 | 16027185152 | 49532 | 499b4f81ca45d756b3b6b682de00add7f1c5de10c7678689c262e5dd9514d3ad |
| offline-image-core-trx | 16025903945 | 17434 | e930c762bfb2a433296c92b84687f1a20afd9470538793d1b445b25da2a6eaa0 |

两个 ZIP 的 testzip 均返回 None（未发现条目 CRC 错误）。程序包实际包含且仅包含 BuildInfo.txt（183 字节）、FireflyLite.OfflineDocument.Standalone.exe（95744 字节）、README.md（7544 字节）；README 包含 84 项基线说明。

| BuildInfo 字段 | 实际读取值 |
| --- | --- |
| Commit | ca99245019e8851a036a4deb8e06d0ed823dada7 |
| SHA256 | 889d01ee287bcd2df3d51e79bf8008a602f5e972dc7366d8f69a4b9224bddb46 |
| Configuration | Release |
| Platform | x64 |
| StartupSmoke | Passed |

直接读取 ZIP 内 EXE 字节重新计算 SHA-256，得到 889d01ee287bcd2df3d51e79bf8008a602f5e972dc7366d8f69a4b9224bddb46，与包内 BuildInfo 完全一致。BuildInfo 中 Commit 与实际构建提交一致；Configuration、Platform 与 StartupSmoke 为记录值，未在本地重新执行 Windows 启动或独立验证 PE 架构。

TRX 归档仅含 18b7af0ba66947609c885a6569f694f1/offline.trx（112488 字节）。XML 实际解析得到 ResultSummary outcome=Completed，Counters total=84、executed=84、passed=84、failed=0、error=0、timeout=0、aborted=0、notExecuted=0；UnitTestResult 节点共 84 个。与 CI 日志总数一致。

产物元数据到期时间 2027-03-07T03:32:49Z；运行链接：https://github.com/MostHandsomeJon/Fire/actions/runs/47743123073 。此为该具体归档的实际字节完整性复核，不等同数字签名、真实桌面验收、全部公共属性面板测试或全解决方案构建。包内 README 仍以此前 G20.4 通过记录为历史依据，实际产物身份以包内 BuildInfo 为准。仅提交验收文档，不修改生产代码、其他分支或公共主题。


## G21.5：独立普通文档交付资料整体审查（2026-12-07）

本节只审查独立普通文字及静态图片文档的交付说明、自动化记录、归档元数据和人工验收计划，不涉及主应用集成或其他工程。审查基线：15696c8d05ece126c56c7866f768c81bbc8671d4。

| 阶段 | 提交 | 资料审查内容 |
| --- | --- | --- |
| G21.1 | ca99245 | README 与 84 项独立测试基线一致 |
| G21.2 | affc7b2 | 历史产物完整性核验记录；本轮未重新读取历史归档字节 |
| G21.3 | dc30e27 | 使用说明、草稿和内存快照、文件及静态图片异常反馈 |
| G21.4 | 15696c8 | 19 项 Windows 桌面人工验收步骤、预期及记录模板 |
| G21.5 | dd21729 | README 区分最新 CI 构建与历史完整性核验记录 |

最新实际 CI：Run 47744162294，job 146382019214，提交 15696c8d05ece126c56c7866f768c81bbc8671d4，success。两个独立项目构建日志均为 0 Warning(s)、0 Error(s)，Total tests: 84，Passed: 84，Verified image method baseline: 84，独立 EXE 启动冒烟 ExitCode=0。脚本保留 40 项核心白名单，不能将其另计为本次实际执行数量。

| 最新 CI 产物 | Artifact ID | 大小（字节） | SHA-256（GitHub 归档元数据） |
| --- | --- | --- | --- |
| offline-document-standalone-x64 | 16027685786 | 53315 | dcad0c56334727c1bea2fd039cf43ec49e07cec63d404338bd639208daf165f5 |
| offline-image-core-trx | 16027093593 | 17919 | 9e8b9f416086ce4ac26e5907d3e3db81d4aae1b0bacf3137d19ee12009eb997c |

元数据到期时间：2027-03-07T03:41:55Z。运行链接：https://github.com/MostHandsomeJon/Fire/actions/runs/47744162294 。本轮未独立下载上述归档或读取其内部 EXE、BuildInfo、README 与 TRX，不将 G21.2 其他产物的字节复核结论转用于本次构建。README 新提交也不代表已生成包含该最新说明的新包，交付身份以对应构建和包内 BuildInfo 为准。

### 交付门槛及待完成事项

| 检查项 | 当前结论 |
| --- | --- |
| 独立程序构建、84 项自动化回归及启动冒烟 | 15696c8 对应 CI 通过 |
| README 使用说明、异常处理、人工验收记录模板 | 已提交并回读核对 |
| README 与执行脚本的测试范围 | 84 项独立白名单与 40 项核心白名单一致 |
| 最新归档完整性 | CI 上传及元数据已核实；实际字节复核待完成 |
| Windows 人工验收 M01/M02/M03a-c/M04a-d/M05a-b/M06a-c/M07a-b/M08a-b/M09 | 19 项均未执行 |
| 全解决方案、G13—G18 未执行公共面板回归 | 不属于本次独立 CI 结论，待独立验证 |
| Actions 工具链 | 日志存在 Node.js 20 弃用提示，涉及 checkout@v4、upload-artifact@v4、setup-msbuild@v2；本轮不改工作流 |
| 签名、真实 DPI、屏幕阅读器及长期内存 | 尚无本轮独立实测证据 |

G21 五个计划子阶段的资料已提交；不将文档提交完成等同全部交付验收通过。G22 优先关闭独立普通文档剩余证据缺口：核对最终 CI 及对应归档、复查测试执行范围和历史证据、保留人工验收未执行状态并整理交付清单。仅更新 feature/vision-framework 的独立文档 README 与验收记录，不修改生产代码、文件格式、公共主题或其他分支，不执行合并或变基。


## G22.1：独立普通文档最终 CI 与交付产物核查（2026-12-07）

本节仅核查独立普通文字及静态图片文档的构建、自动化回归和交付资料，不涉及主应用或其他工程。实际构建提交 dd2172986205c4049505aac5328ba7fe0c5dddd1（G21.5 README 更新），Run 47744389539，job 146382739877，完成状态 success。两次独立项目构建均 0 Warning(s)、0 Error(s)，Total tests: 84，Passed: 84，Verified image method baseline: 84，EXE 启动冒烟 ExitCode=0。40 项核心白名单不另计为本次实际执行。CI 另有 Node.js 20 弃用提示，非 C# 编译警告。

### 最新归档实际字节复核

通过 GitHub 下载两个实际 ZIP，在检查环境使用 Python pathlib、hashlib、zipfile、struct 和 ElementTree 读取原始字节、计算 SHA-256、检查 ZIP 条目 CRC、读取 PE 文件头及解析 TRX；未执行下载的 EXE。

| 归档 | Artifact ID | 实测字节数 | 实测 SHA-256（与 GitHub 元数据及上传日志一致） |
| --- | --- | --- | --- |
| offline-document-standalone-x64 | 16027721132 | 53600 | 0010a1baa901146096f37d7c4046445c9b0ad2a9ea35240ea9d12671e486f583 |
| offline-image-core-trx | 16027132839 | 18099 | f7aeb474426c785be0224dc78eb2df77741cac31cbd46bc866b83f13cc2591e0 |

两个 ZIP 的 testzip 均返回 None。独立程序归档实际包含且仅包含 BuildInfo.txt（183 字节）、FireflyLite.OfflineDocument.Standalone.exe（95744 字节）、README.md（19026 字节）。包内 README 包含 84 项独立基线、19 项未执行人工验收及此前 Run 47744162294 的记录；由于它是构建时的文档快照，实际归档身份以本包 BuildInfo 为准。

| BuildInfo 字段 | 实际读取值 |
| --- | --- |
| Commit | dd2172986205c4049505aac5328ba7fe0c5dddd1 |
| SHA256 | 889d01ee287bcd2df3d51e79bf8008a602f5e972dc7366d8f69a4b9224bddb46 |
| Configuration | Release |
| Platform | x64 |
| StartupSmoke | Passed |

直接对包内 EXE 字节计算 SHA-256，得到 889d01ee287bcd2df3d51e79bf8008a602f5e972dc7366d8f69a4b9224bddb46，与 BuildInfo 一致。PE 文件头签名为 PE\0\0，Machine=0x8664（AMD64），Optional Header Magic=0x20b（PE32+）。此为静态文件头核查，不是本地 Windows 启动、数字签名或完整依赖验证。

测试归档仅含 9c19a858065d4c65b7ac983ea845bce9/offline.trx（112489 字节）。XML 解析结果：ResultSummary outcome=Completed；Counters total=84、executed=84、passed=84、failed=0、error=0、timeout=0、aborted=0、notExecuted=0；UnitTestResult 节点共 84 个。与实际 CI 日志一致。

同时重新读取 G21.2 两个历史 ZIP（16027185152、16025903945），实测归档摘要、条目大小、CRC、BuildInfo、EXE 摘要及 TRX 计数与 G21.2 文档一致，EXE 同为 AMD64/PE32+。历史与最新 EXE 摘要相同，但两次构建的 README、归档摘要及 Commit 不同，不混用构建身份或产物链接。

最新归档元数据到期时间：2027-03-07T03:43:56Z。运行链接：https://github.com/MostHandsomeJon/Fire/actions/runs/47744389539 。

### 当前证据边界

独立程序 84 项回归、CI 启动冒烟、最新归档及 EXE 字节完整性与 PE 文件头均有实际证据。19 项 Windows 桌面人工验收仍未执行；数字签名、长期内存、真实 DPI、屏幕阅读器、全解决方案构建及未执行公共属性面板回归不得据此判为通过。当前只提交验收资料，不修改生产代码、文件格式、公共主题或其他分支，不执行合并或变基。G22.2 继续复查实际执行范围及遗漏。


## G22.2：独立普通文档自动化执行范围及遗漏审查（2026-12-07）

审查源码提交 f23016636462f628b1a8e9199d5d324a4b33dcd4。实际运行仍为 dd2172986205c4049505aac5328ba7fe0c5dddd1 对应 Run 47744389539、job 146382739877。本轮仅审查独立普通文字、静态图片及文件编辑测试范围，不扩大至主应用。

读取 FireflyLite.OfflineImage.Core.Tests.csproj 的九个链接测试源文件，逐一提取带 TestMethod 标记的 public void 方法；与 Run-OfflineEditorChecks.ps1 中显式完整限定名白名单比对。检查范围内未发现 DataTestMethod、DataRow 或 Ignore 标记及带参数的 TestMethod 标记。84 个白名单名称均唯一，无缺失登记或陈旧名称。CI 实际日志中 84 条 Passed 方法名也均唯一，与白名单方法短名集合相同。

| 独立测试类 | 源码方法数 | 白名单数 | TRX 实际通过数 |
| --- | ---: | ---: | ---: |
| OfflineImageResourceSetTests | 5 | 5 | 5 |
| OfflineImagePackageTests | 6 | 6 | 6 |
| OfflineImagePackageFileTests | 4 | 4 | 4 |
| OfflineImageDocumentSessionTests | 7 | 7 | 7 |
| OfflineDocumentTests | 18 | 18 | 18 |
| OfflineImageLibraryTests | 12 | 12 | 12 |
| OfflineImageThumbnailTests | 2 | 2 | 2 |
| OfflineDocumentEditorTests | 6 | 6 | 6 |
| OfflineDocumentEditorFormTests | 24 | 24 | 24 |
| 合计 | 84 | 84 | 84 |

本轮实际读取本地已下载 TRX ZIP（Artifact 16027132839），18099 字节，SHA-256 f7aeb474426c785be0224dc78eb2df77741cac31cbd46bc866b83f13cc2591e0，与 GitHub 元数据一致，ZIP CRC 检查无错误。解析 84 个测试定义，以 testId 关联 84 个 UnitTestResult；84 个唯一完整方法名，所有 outcome 均为 Passed，按类计数如上。Counters total=84、executed=84、passed=84、failed=0、notExecuted=0、error=0、timeout=0、aborted=0。

实际 CI 使用 ImageStandalone 模式、Release/x64 独立测试程序集；脚本按完整限定名过滤，并检查每个登记方法恰有一个通过结果、无额外方法和总数一致。ImageOnly 分支共享相同 84 项白名单但使用另一测试程序集；本次没有单独运行该分支。ImageCoreOnly 按五类筛选 40 项，属于当前完整独立白名单的子集；本次没有单独运行该模式，不能另计 40 项。默认类过滤模式没有在本次运行。启动冒烟独立于 84 项测试。

### 未验证范围

检查独立 csproj 的链接文件可确认公共属性与对象列表专项测试源文件未纳入该独立项目。此前 G13—G18 的公共面板测试仍需独立证据，不能依据本轮 84 项通过关闭；本轮不扩展测试执行范围、不修改其他业务代码。19 项 Windows 人工验收仍未执行；源码测试方法完整登记不等同于所有行为路径、全解决方案或真实桌面均通过，也不是代码覆盖率统计。

仅更新验收文档，不修改生产代码、测试方法或白名单，不修改其他分支，不执行合并或变基。下一项为历史验收证据与交付资料一致性复查。


## G22.3：历史验收证据与交付资料一致性复查（2026-12-07）

审查范围为独立普通文档的历史验收记录、使用说明与当前专项验收记录。历史基线与现行基线分别记录，不把 README 在构建时引用的上一轮 CI 当成本包构建身份。

- 历史验收文档 OfflineDocumentAcceptance.md 的 G11.5 补充记录，已通过本轮实际下载和读取 Artifact 16021301361、16020444720 重新验证；两归档及包内 EXE 的摘要、CRC、BuildInfo 与 75 项 TRX 通过计数均相符，历史窗口生命周期 StdOut 也相符。详细复核记录见 8993c8e。
- G12.4 的 75 项记录为历史阶段，不替代当前独立 84 项基线；其归档摘要仍为该节明确登记的 GitHub 元数据，本轮未下载 G12.4 归档。
- 当前 G22.1 产物 16027721132、16027132839 已再次实际读取，归档摘要、CRC、EXE 摘要与 BuildInfo 一致，TRX 84/84。实际构建 Commit 为 dd2172986205c4049505aac5328ba7fe0c5dddd1，Run 47744389539。
- README 的 15696c8 / Run 47744162294 是构建时可用的历史 CI 指针；本次不更新 README 以免产生新的仅文档构建，最新产物索引以本验收记录及包内 BuildInfo 为准。19 项人工验收仍为未执行。
- 当前 TRX 真实生命周期采样为 24 次、循环 128 ms、整个测试方法 149.6485 ms、私有内存增量 151552 字节、工作集增量 122880 字节。不同构建的单次进程采样不可作为性能改善率或无内存泄漏结论，原始 StdOut 已写入历史验收文档的 G22.3 补充。
- 本轮不重复运行 Windows EXE、不修改测试基线、不改变生产代码及公共主题。全解决方案及此前未执行公共面板回归、19 项桌面人工验收、数字签名和长期运行仍未关闭。

仅在 feature/vision-framework 追加两个独立普通文档验收文件，不修改其他分支，不执行合并或变基。


## G22.4：独立普通文档剩余问题及人工验收事项汇总（2026-12-07）

本节只整理独立普通文字、静态图片文档的剩余验收与维护事项，不扩展生产功能。审查源码基线 155114ee8470217155f0feafd218da2eedf12f82；本轮重新读取实际 CI Run 47744389539、job 146382739877 日志，确认对应构建 dd2172986205c4049505aac5328ba7fe0c5dddd1 的两次独立项目构建均为 0 Warning(s)、0 Error(s)，84/84 项通过，Verified image method baseline: 84，EXE 启动冒烟 ExitCode=0。G22.1—G22.3 已登记产物及历史证据；本轮未重新读取归档字节，不将历史记录称为本轮新增独立核验。

### 人工验收执行优先级

以下 P0、P1、P2 是本轮建议的执行顺序，不是已发现缺陷的严重程度，不意味着可以免除任一验收项。直接回读独立宿主 README 第 5 节，19 个编号均唯一且结果为未执行。操作步骤、样本、预期结果和记录模板以该节为准；本表仅建立剩余事项索引，不重复创建第二套验收标准。

| 优先级 | 原验收编号 | 检查内容 | 当前状态 |
| --- | --- | --- | --- |
| P0 | M01、M02 | 实际启动退出、新建、保存及重新打开 | 未执行 |
| P0 | M03a、M03b、M03c | 草稿、恢复、未保存关闭与取消 | 未执行 |
| P0 | M04a、M04b、M04c、M04d | 原生对话框、文件冲突、损坏副本、图片导入异常 | 未执行 |
| P0 | M08b | 独立进程间普通文档文件竞争 | 未执行 |
| P1 | M05a、M05b | 快捷键、原生键盘输入、Delete 与焦点 | 未执行 |
| P1 | M06a、M06b、M06c | 100/125/150/200% DPI、长反馈和跨显示器 | 未执行 |
| P1 | M07a、M07b | 多窗口实际隔离、重复图片选择及关闭 | 未执行 |
| P1 | M09 | 实际屏幕阅读器及辅助访问 | 未执行 |
| P2 | M08a | 长期进程内存、句柄及资源趋势观察 | 未执行 |

P0 共 10 项，P1 共 8 项，P2 共 1 项，合计 19 项且不重复。优先完成基础使用与普通文件内容保护，再完成实际桌面交互及辅助访问，最后完成长期资源观察。真实桌面验收以对应实际构建身份、环境和用户操作证据为准，不把自动化断言、短周期采样、截图示意或配置检查标记为人工通过。

### 其他未关闭事项

| 编号 | 事项 | 当前证据 | 后续关闭条件 |
| --- | --- | --- | --- |
| OPEN01 | Windows 实际桌面验收 | 0/19 已执行 | 按 README 第 5 节逐项记录、失败项修复后复测 |
| OPEN02 | 长期内存与句柄观察 | 仅有 24 次短周期程序化采样记录 | 完成 M08a，记录实际样本、时间、轮次及趋势，不凭单样本断定无泄漏 |
| OPEN03 | 原生对话框及独立进程文件竞争 | 独立程序化回归通过；真实桌面证据缺失 | 完成 M04a-c、M08b；不得将同进程文件锁测试代替实际竞争 |
| OPEN04 | 实际 DPI、焦点及辅助访问 | 有程序化显示配置测试，非真实桌面验收 | 完成 M05a-b、M06a-c、M09；缺少环境时维持未执行 |
| OPEN05 | G13—G18 公共面板专项及全解决方案 | 未纳入当前 84 项独立程序集的测试不能据此判定通过 | 在独立的适用验证范围中取得对应测试及构建证据；不扩大本次独立普通文档的验收结论 |
| OPEN06 | 交付数字签名 | README 明确非签名安装包；未执行签名验证 | 如交付方明确要求签名，另行确认签名要求及验证结果；哈希校验不等同签名 |
| OPEN07 | Actions Node.js 20 弃用 | Run 47744389539 实际日志提示 checkout@v4、upload-artifact@v4、setup-msbuild@v2；本次 CI 成功 | 作为维护事项独立评估；本轮不修改工作流，不宣称已修复 |
| OPEN08 | 产物保留期限及版本身份 | 归档元数据与 BuildInfo 索引见 G22.1，构建与验收文档提交不同 | 使用对应 Run、Artifact ID 和包内 BuildInfo；过期或新构建须重新取得证据，不沿用旧包摘要 |

OPEN01—OPEN04 是交叉索引，不是新增人工测试，不重复统计 19 项；OPEN05—OPEN08 为范围或维护条件，也不算入 84 项独立测试结果。未验证不等同已发现缺陷。若实际验收出现普通文档内容丢失、异常退出、错误覆盖或阻断正常编辑，记录真实复现步骤与缺陷，并在修复版本复测前不标记对应项目通过。

当前结论：独立普通文档具备已有 CI 通过的待人工验收候选产物，不能宣称最终桌面验收或全解决方案通过。G22.5 将整理固定构建身份的交付清单与阶段总结；没有真实桌面环境与证据的项目保持未执行。本轮只追加验收文档，不修改生产代码、测试方法、白名单、公共主题、README 或其他分支，不执行合并及变基。


## G22.5：独立普通文档最终交付清单及阶段总结（2026-12-07）

本节固定独立普通文字及静态图片文档的候选交付身份，完成 G22 计划资料收尾，不扩大至主应用或其他工程。资料审查基线 2081a7f23802e93f447406011c3c99c8a4539a84；实际程序构建提交仍为 dd2172986205c4049505aac5328ba7fe0c5dddd1。后续仅验收记录的提交不是新的程序构建。

### 固定交付索引

| 项目 | 对应记录 |
| --- | --- |
| 实际构建 | dd2172986205c4049505aac5328ba7fe0c5dddd1 |
| CI | [47744389539](https://github.com/MostHandsomeJon/Fire/actions/runs/47744389539)，completed / success |
| Job | 146382739877 |
| 独立程序 ZIP | [16027721132](https://github.com/MostHandsomeJon/Fire/actions/runs/47744389539/artifacts/16027721132)，53600 字节 |
| TRX ZIP | [16027132839](https://github.com/MostHandsomeJon/Fire/actions/runs/47744389539/artifacts/16027132839)，18099 字节 |
| 程序 ZIP SHA-256（GitHub 元数据） | 0010a1baa901146096f37d7c4046445c9b0ad2a9ea35240ea9d12671e486f583 |
| TRX ZIP SHA-256（GitHub 元数据） | f7aeb474426c785be0224dc78eb2df77741cac31cbd46bc866b83f13cc2591e0 |
| 产物到期时间（UTC） | 2027-03-07T03:43:56Z，本轮查询 expired=false |
| 使用说明及人工验收步骤 | [独立宿主 README](../../FireflyLite.OfflineDocument.Standalone/README.md) |
| 历史验收记录 | [OfflineDocumentAcceptance.md](../../FireflyLite.Application.ProjectEditor/OfflineDocumentAcceptance.md) |
| 执行范围及当前验收记录 | 本文件 G22.1—G22.5 |

本轮重新查询 CI 状态、实际 job 日志及归档元数据：两个独立项目均 0 Warning(s)、0 Error(s)，Total tests: 84，Passed: 84，Verified image method baseline: 84，EXE 启动冒烟 ExitCode=0。未在本轮重新下载、读取归档字节或启动 EXE，包内清单、摘要、PE 文件头、TRX 及短周期采样的既有记录见 G22.1—G22.3；不将已有记录冒充本轮新增实测。实际交付时以固定 Run、Artifact ID、包内 BuildInfo 及对应文件摘要核对为准。若产物过期或程序重新构建，重新核对新版本，不沿用旧包身份。

### 阶段完成情况

| 阶段 | 已提交资料 | 当前结论 |
| --- | --- | --- |
| G22.1 | f230166：最终独立 CI 与产物记录 | CI 通过 |
| G22.2 | 1a7a8fc：源码、白名单及实际执行范围 | 独立 84 项，40 项核心子集不重复统计 |
| G22.3 | 8993c8e / 155114e：历史与现行证据区分 | 历史记录按构建身份保留 |
| G22.4 | 2081a7f：人工验收及剩余事项 | 19 项未执行，OPEN01—OPEN08 已登记 |
| G22.5 | 本节：固定交付索引及阶段总结 | 资料收尾，待真实桌面验收 |

### 最终交付判定与后续条件

当前独立程序是通过已执行自动化检查的候选交付产物，而不是最终人工验收通过的发布版本。README 第 5 节 19 项人工验收状态全部为未执行；执行建议为 P0 10 项、P1 8 项、P2 1 项，优先级不表示已发现缺陷的严重程度。未执行公共面板测试、全解决方案构建、数字签名及长期运行均不因独立 84 项通过而关闭。Node.js 20 弃用提示保留为工具链维护事项，不属于 C# 编译警告。

使用真实 Windows 桌面及临时普通文档副本，按 README 第 5 节记录实际结果；若发生缺陷，记录环境、构建身份、复现步骤、实际现象及复测结果。无实际证据的项目保持未执行，不用程序化测试代替。此阶段不再人为新增重复编号或重复修改 README 来刷新产物链接。下一项实际工作应由人工验收反馈、可复现缺陷或明确的新需求驱动。

G22 五项计划资料工作已提交收尾，独立普通文档自动化已有通过记录，人工验收尚未关闭。本轮仅追加本验收文档，不修改生产代码、文件格式、测试白名单、公共主题、其他分支或工作流，不执行合并及变基。


## G22 收尾后补充：人工验收判定规则修正（2026-12-07）

本轮发现 README 原 M02、M03c、M04c、M08a 的预期或步骤与当前独立普通文档实际行为存在不一致或测量前提不明确，依据 OfflineDocumentEditorForm.cs 的 RefreshViewCore、CanLeave、ResolveLeaveChoice、OnFormClosing 等实现进行非生产代码修正。README 修正提交 65d66a8aec5c1aac17a6831ac49f171515b63533。

| 编号 | 修正要点 | 人工实测 |
| --- | --- | --- |
| M02 | 保存内容与临时图片选择分开验收；重新启动后手动选择对应资源再检查预览 | 未执行 |
| M03c | 补充明确选择否允许关闭且不保存；选择是必须保存成功；取消或失败保留会话；默认取消 | 未执行 |
| M04c | 故障场景明确不预先保存，以故障前草稿为基线；确认重新加载失败时验证保留内容 | 未执行 |
| M08a | 在同一进程关闭前采样内存及句柄，退出后确认进程状态，不读取已不存在的进程指标 | 未执行 |

19 项人工检查编号及 P0/P1/P2 分类保持不变，本轮不是人工通过记录。已有 dd21729 候选归档内 README 是旧快照，人工验收以本轮修正后的仓库 README 为准；若产生包含新 README 的新构建，应核对其实际 CI 和归档身份，不能把旧 BuildInfo 或归档摘要用作新构建结果。

本轮在检查环境实际读取已下载的六个 ZIP（16021301361、16020444720、16027185152、16025903945、16027721132、16027132839），逐一计算 SHA-256、检查条目 CRC，读取三个 EXE 的字节与 BuildInfo、解析三份 TRX。归档摘要分别与历史 G11.5、G21.2、G22.1 已登记值一致；三个 EXE 摘要与各自 BuildInfo 一致，PE 文件头均为 AMD64/PE32+；三个 TRX 实际通过数分别为 75、84、84。未执行 EXE，未进行数字签名或真实 Windows 桌面验证。原候选构建身份仍为 dd21729，对应 Run 47744389539。本轮不扩大测试范围、不改生产代码或其他分支。


## UAT.1：独立普通文档候选版本核验及基础桌面验收入口（2026-12-07）

本轮固定包含四项修正后人工验收规则的候选构建 65d66a8aec5c1aac17a6831ac49f171515b63533，对应 [Run 47752131478](https://github.com/MostHandsomeJon/Fire/actions/runs/47752131478)、job 146407161660，completed / success。实际日志显示两个独立项目均 0 Warning(s)、0 Error(s)，84/84 测试通过，Verified image method baseline: 84，EXE 启动冒烟 ExitCode=0；Node.js 20 弃用提示仍为工具链维护事项。

| 实际下载产物 | 字节数 | 本轮重新计算 SHA-256 |
| --- | ---: | --- |
| [程序 ZIP 16031240031](https://github.com/MostHandsomeJon/Fire/actions/runs/47752131478/artifacts/16031240031) | 53954 | ff40272c17d23851370dec487e28cc757e729f6eceac14e8bc5606a86fd70b00 |
| [TRX ZIP 16030701082](https://github.com/MostHandsomeJon/Fire/actions/runs/47752131478/artifacts/16030701082) | 18192 | aac43addc479b5ed22e9cacdee630e65a861b394fa92c58fad93f38590b0e6a9 |

本轮使用 Python 实际读取两个 ZIP 原始字节，摘要与 GitHub 元数据一致，testzip 均返回 None。程序归档包含 BuildInfo.txt（183 字节）、FireflyLite.OfflineDocument.Standalone.exe（95744 字节）、README.md（19908 字节）。BuildInfo 的 Commit 为 65d66a8aec5c1aac17a6831ac49f171515b63533、Configuration=Release、Platform=x64、StartupSmoke=Passed。实际 EXE SHA-256 为 889d01ee287bcd2df3d51e79bf8008a602f5e972dc7366d8f69a4b9224bddb46，与 BuildInfo 一致；PE 签名有效，Machine=0x8664，Optional Header Magic=0x20b。实际包内 README 含 M02、M03c、M04c、M08a 修正后的规则，均未执行。TRX 归档含 e13ec4ebbf4845158c794c926bc8d063/offline.trx（112489 字节），XML Counters total=84、executed=84、passed=84，failed/error/timeout/aborted/notExecuted 均为 0。归档元数据到期时间 2027-03-07T04:51:14Z。

### UAT.1 实际桌面执行状态

| 验收编号 | 依照包内 README 执行 | 结果 |
| --- | --- | --- |
| M01 | 在真实 Windows 环境无参数启动、观察空白窗口并正常关闭 | 未执行 |
| M02 | 新建临时普通文档、编辑文字、导入静态图片、保存 .odoc、关闭后重新打开并手动选择图片 | 未执行 |

本轮完成候选版本的 CI 和静态文件核验，但没有可操作的真实 Windows 桌面，未启动下载的 EXE、未观察实际界面或输入操作。UAT.1 不得标记通过。实际执行者按 README 第 5 节记录运行环境、构建身份、截图及现象，出现缺陷后再修复并回归。其余 17 项人工验收仍未执行；不把自动化或静态校验当作人工通过。不修改生产代码、测试白名单、公共主题、其他分支或工作流。
