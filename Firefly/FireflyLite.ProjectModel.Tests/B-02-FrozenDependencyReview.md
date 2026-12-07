# B-02 — 冻结旧文档模块依赖闭包审查

## 1. 边界及证据

- 审查基线：d357c20d59643398510987a33c36b13154d700a9（fix/firefly-common-ui）。
- 既有 CI 47771887672 / Job 146470033000：277/277，0 警告、0 错误。此 CI 不构建完整公共 UI。
- 已读取完整非截断 Git 树（2035 个节点）、INT-05、INT-06.1、11 个冻结源码文件、9 个相关项目文件及 12 个正式共享/工程源码文件。
- 保留旧模块原源码及测试；本轮只增加审查脚本、文档及现有 CI 入口，不修改任何生产项目编译项，不启动或扩展冻结工具。

## 2. 冻结候选编译闭包

以下文件均位于 FireflyLite.Application.UI/Controls/Drawing/Canvas，仍在正式 UI csproj 中。依赖栏为本次逐文件文本类型引用核对，包含签名、实现及字面引用；不是编译器语义分析。

| 冻结候选源码 | 同一冻结闭包内的引用 |
| --- | --- |
| OfflineDocument.cs | OfflineImageDocumentSession、OfflineImagePackage、OfflineImagePackageFile、OfflineImageResourceSet |
| OfflineDocumentEditor.cs | OfflineDocument、OfflineImageDocumentSession、OfflineImageLibrary、OfflineImageResourceSet |
| OfflineDocumentEditorForm.cs | OfflineDocument、OfflineDocumentEditor、OfflineImageDocumentSession、OfflineImageRaster、OfflineImageResourceSet、OfflineImageThumbnail |
| OfflineImageDocumentSession.cs | OfflineDocument、OfflineImagePackageFile、OfflineImageResourceSet |
| OfflineImageLibrary.cs | OfflineImageDocumentSession、OfflineImageRaster、OfflineImageResourceSet |
| OfflineImageLibraryForm.cs | OfflineImageDocumentSession、OfflineImageLibrary、OfflineImageRaster、OfflineImageResourceSet、OfflineImageThumbnail |
| OfflineImagePackage.cs | OfflineImageResourceSet |
| OfflineImagePackageFile.cs | OfflineImagePackage、OfflineImageResourceSet |
| OfflineImageRaster.cs | 无其他冻结候选文件类型 |
| OfflineImageResourceSet.cs | 无其他冻结候选文件类型 |
| OfflineImageThumbnail.cs | OfflineImageRaster、OfflineImageResourceSet |

不能只移除窗口类：文档与图片会话存在交叉引用。候选隔离单位是这 11 个编译项及对应测试闭包；保留文件本身和原 Compile Link，未经批准不执行隔离。

## 3. 正式公共共享依赖必须保留

| 组件 | 实际共享证据 |
| --- | --- |
| DrawingCanvasControl、CanvasSceneRenderer、CanvasSelectionCoordinator | 公共画布和正式工程窗口连接 |
| ImageAssetStore、IImageAssetResolver、ImageAssetReference | 正式 ProjectEditorForm / ProjectImageAssetAdapter 使用 |
| ImageAssetImporter、ImagePreviewService、ImagePreviewStatus | 正式窗口图片导入、预览、反馈 |
| ImageScreenRenderer、RasterImageScreenDecoder、TgaScreenReader | 公共二维图片显示链路；RasterImageScreenDecoder 引用 TgaScreenReader，旧 OfflineImageRaster 也引用后者 |
| FireflyTheme、公共输入、属性及列表控件 | 正式公共 UI；被冻结窗口复用不改变公共归属 |

读取的 12 个正式源码：DrawingCanvasControl、ImageAssetStore、ImageAssetImporter、ImagePreviewService、ImageScreenRenderer、RasterImageScreenDecoder、TgaScreenReader、CanvasSceneRenderer、CanvasSelectionCoordinator、ProjectEditorForm、ProjectImageAssetAdapter、ProjectEditorPresenter。未发现对 21 个冻结业务顶层类型的直接文本引用。这个结论仅适用于上述 12 个文件。

## 4. 编译及测试归属

- Application.UI.csproj：仍含 11 个冻结文件，ProjectReference 仅 Logger / Vision / Model。
- Tests.csproj：仍含 9 个冻结业务测试：OfflineDocumentTests、OfflineDocumentEditorTests、OfflineDocumentEditorFormTests、OfflineImageDocumentSessionTests、OfflineImageLibraryTests、OfflineImagePackageFileTests、OfflineImagePackageTests、OfflineImageResourceSetTests、OfflineImageThumbnailTests。
- OfflineDocument.Standalone.csproj：通过 Compile Link 直接编译全部 11 个旧文件；不依赖正式 UI DLL。
- OfflineImage.Core.Tests.csproj：通过 Compile Link 引用旧业务源码及旧测试。应保留历史测试入口。
- OfflineDataViewer.Standalone.csproj：独立项目；不纳入本轮修复或正式验收。
- ProjectEditor、Main、Shell 依赖公共 UI，未在其项目文件发现对旧独立应用的 ProjectReference。
- ProjectModel.Tests.csproj：仍独立链接选定公共源码，仅引用 Model 项目。
- OfflinePropertyBinderTests、Vision/OfflineExecutionReportTests、OfflineVisionCatalog 等不能仅凭名称归入旧文档冻结闭包。

## 5. 可重复的反向引用审查

在现有 Windows 离线回归 job 增加 Inspect-FrozenModuleReferences.ps1，扫描当前 HEAD 已跟踪的 .cs、.csproj、.sln、.resx、.xaml、.config、.ps1、.yml、.yaml、.props、.targets、.json 中 21 个顶层旧业务类型与 9 个旧测试类的完整词引用。两个嵌套私有类型不作为跨文件标识。按已知精确文件路径分类，其他命中报告文件、行号、文本；不自动删除、不将未知命中视为真实依赖，不抑制回归。脚本执行错误应导致 CI 失败；未知命中发出审查警告，由负责人确认。

本次提交前尚未取得新增扫描步骤的实际运行日志，因此不声明全仓库反向引用已清零。

## 6. 退出条件

1. 获取固定修复 SHA 的实际扫描日志，逐条复核未分类文本命中。
2. 确认反射动态名称、生成源码、资源及第三方程序集等非字面依赖；文本扫描不能证明这些依赖不存在。
3. 由集成负责人明确批准编译隔离后，才可调整正式 UI 的 11 个 Compile 项及正式 Tests 的 9 个 Compile 项，保留文件和独立 Compile Link。
4. 实际完整 Windows UI 编译、正式公共控件测试（含属性反馈、画布显示）、真实窗口与工程往返验收。
5. 仅由集成负责人确认统一候选基线；不自行合并或删除原分支。

当前结论：候选闭包和共享保留清单已形成，尚未授权物理或编译隔离。
