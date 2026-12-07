# INT-05 — 冻结模块编译边界与成果筛选

## 1. 基线与证据

集成基线 ddb92d6d43437b981185990de2d593f5051ffdc6。
CI 47767885250 / Job 146457182023：实际 272/272，0 警告、0 错误。
本轮读取完整非截断 Git 树、正式解决方案、正式 UI / Tests 项目文件、三个独立项目文件、两个独立工具 CI、相关图片和普通文档源码及视觉分支 26 项差异清单。只修改本审查文档，不改动生产代码、项目编译项、工作流或原始分支。完整解决方案、实际窗口仍未验收。

## 2. 现有项目边界

| 项目 | 在 FireflyLite.sln 中 | 处理建议 |
| --- | --- | --- |
| FireflyLite.Application.UI | 是 | 保留公共控件；待审查冻结业务源码的编译归属 |
| FireflyLite.Tests | 是 | 保留正式回归；冻结工具测试单独分类 |
| FireflyLite.OfflineDocument.Standalone | 否 | 冻结，保留历史与独立源码 |
| FireflyLite.OfflineDataViewer.Standalone | 否 | 冻结，不要求修复独立查看器已知编译失败 |
| FireflyLite.OfflineImage.Core.Tests | 否 | 保留既有离线工具测试，不作为正式软件验收 |
| FireflyLite.ProjectModel.Tests | 否 | 保留本轮集成离线专项证据，不能替代正式 UI 程序集 |

两个独立应用均通过 Compile Link 直接引用公共源码，并非正式 UI 项目对独立应用的 ProjectReference。正式 UI 项目引用 Logger、Vision、Model，未引用上述独立应用。独立工具工作流的 push 分支为 feature/vision-framework；当前 integration 分支运行独立的 integration-offline-project.yml。保留原工作流与历史，不以冻结工具失败替代正式软件失败判定。

## 3. 仍参与正式 UI 编译的旧文档体系（11 个）

以下均位于 Application.UI/Controls/Drawing/Canvas，且登记在 Application.UI.csproj：
- OfflineDocument.cs（普通文档、编解码、文件、会话）
- OfflineDocumentEditor.cs（普通文档编辑协调）
- OfflineDocumentEditorForm.cs（独立普通文档窗口）
- OfflineImageDocumentSession.cs（旧图片文档会话）
- OfflineImageLibrary.cs（旧图片资料库）
- OfflineImageLibraryForm.cs（旧图片库窗口）
- OfflineImagePackage.cs（旧图片包编解码）
- OfflineImagePackageFile.cs（旧图片包文件）
- OfflineImageResourceSet.cs（旧资料集合及仓库包装）
- OfflineImageThumbnail.cs（旧资料缩略图）
- OfflineImageRaster.cs（旧资料栅格辅助）

旧体系仍在正式 UI 编译范围内，但独立工程编辑器的 ProjectEditorForm 源码直接使用 ProjectImageAssetAdapter、ImageAssetStore、IImageAssetResolver、ImageAssetImporter、ImagePreviewService，未直接引用上述 11 个类型。DrawingCanvasControl 使用 IImageAssetResolver；ImageAssetImporter 和 ImagePreviewService 使用公共资源接口。上述结论仅为已读取文件的直接引用检查，不代表全仓库没有反射、其他调用方或间接依赖。

**保留公共基础**：ImageAssetReference、ImageAssetStore、IImageAssetResolver、ImagePreviewStatus、ImageAssetImporter、ImagePreviewService、公共主题/列表/按钮/输入控件。TgaScreenReader 等图像辅助类需按实际公共调用关系核对，不能因为被旧工具引用而一并隔离。

正式 Tests.csproj 仍登记以下九份冻结业务相关测试：OfflineDocumentTests、OfflineDocumentEditorTests、OfflineDocumentEditorFormTests、OfflineImageDocumentSessionTests、OfflineImageLibraryTests、OfflineImagePackageFileTests、OfflineImagePackageTests、OfflineImageResourceSetTests、OfflineImageThumbnailTests。OfflinePropertyBinderTests 属于公共属性编辑，不能仅凭名称 Offline 归入冻结范围。Vision/OfflineExecutionReportTests 不属于本轮独立工具分类。

## 4. 视觉分支 26 项差异分类

| 类别 | 数量 | 处理 |
| --- | ---: | --- |
| 公共列表及属性控件源码 | 9 | 保留候选，正式 UI 编译及完整回归后确认 |
| 公共控件相关测试 | 5 | 保留候选（BarcodePropertyBinder、ImagePropertyBinder、ObjectListCoordinator、ObjectPropertiesPanel、PrimitiveDetail） |
| 公共显示验收资料 | 1 | 保留作为审查依据（PresentationAcceptance.md） |
| 共享测试脚本 | 1 | 保留待复核；避免冻结测试与正式公共测试相互替代（Run-OfflineEditorChecks.ps1） |
| 旧文档及图片工具、独立查看器相关 | 10 | 冻结原状，评估隔离；不纳入正式验收 |

最后 10 项为 OfflineDocumentEditorForm.cs、OfflineDocumentEditorFormTests.cs、OfflineImageThumbnailTests.cs、OfflineDocumentAcceptance.md、OfflineDocument.Standalone/README.md、OfflineDataViewer.Standalone 四份文件及 standalone-ordinary-data-viewer.yml。以上为共同祖先之后的差异分类，不等于全部旧模块文件数量。

## 5. 统一基线前的判定

- INT-01 试合并及 INT-03 离线专项通过；INT-05 编译归属与成果分类完成。
- W01/W02（关闭取消、旧格式/宿主入口）、W03（释放后查询）、W04（工作区显示契约）仍按 INT-03.3 跟踪。无本轮生产修复。
- 隔离旧文档编译项前，需要有完整引用审查与正式程序集编译、公共控件测试、真实窗体测试的证据；不直接删除文件或移除测试。
- INT-04 完整窗口业务闭环和 INT-06 正式统一基线批准仍未完成。具有相应 Windows 环境的工程人员负责完整应用和专业设备相关验收。本轮不启动主程序或执行设备测试。
- 另一个线程可依据上述分类准备针对性的公共显示问题清单，两个原始分支继续冻结；不得把本审查文档视为正式合并批准。
