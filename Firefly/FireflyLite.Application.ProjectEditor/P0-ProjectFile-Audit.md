# P0 — Firefly 工程文件专项：源码审查与开发边界

## 1. 基线与范围

- 专项分支：`feature/firefly-project-file`；审查基线：`a0691b9b465db11c749a3ebb0c34b44f2a05349e`。
- 并行分支：`feature/vision-framework`，负责公共二维编辑、对象属性及独立普通文档。
- 本阶段为源码静态审查，仅新增本记录，不改变应用代码、文件契约或项目依赖。
- 专项范围为离线工程数据、配置、资源、编辑和文件生命周期；不涉及真实设备操作、设备执行或控制逻辑。

## 2. 已核对源码与结论

| 基线源码（相对于 Firefly/） | 已确认现状 | 后续处理 |
| --- | --- | --- |
| FireflyLite.Application.Main/Presenters/MainPresenter.cs | 通过 XDocument 和文件路径持有当前工程；新建先写 FireflyProject/Objects；保存使用临时文件替换；编辑仅传工程名称 | 将文件服务与工程会话从 Presenter 分离；保留已有写入保护思想 |
| FireflyLite.Application.Main/Services/IWindowService.cs | ShowProjectEditor(string projectName) 只传名称；关闭方法无返回值 | 后续协调会话传递和取消关闭语义，不在 P0 改接口 |
| FireflyLite.Application.Main/Views/MainView.cs | 已有 .firefly 文件对话框及工程摘要 | 保留交互入口，后续连接工程服务 |
| FireflyLite.Application.ProjectEditor/ProjectEditorForm.cs | 私有 ObjectCollection、ImageAssetStore、VisionWorkflow；编辑、资源和视觉草稿为窗体本地状态 | 后续使用工程会话提供的正式数据与独立草稿 |
| FireflyLite.Model/Objects/ObjectCollection.cs、PlanarObject.cs | 已有对象快照、对象身份、编辑副本、撤销重做及资源引用查询 | 复用已有模型，先验证能否完整往返；不直接序列化撤销历史 |
| FireflyLite.Application.UI/Controls/Drawing/Canvas/ImageAssetStore.cs | 内存原始字节资源仓库，支持旧资源版本保留；不负责工程持久化 | 后续新增独立工程资源适配，不复制图片编辑代码 |
| FireflyLite.Application.UI/Controls/Drawing/Canvas/OfflineDocument.cs | ODOC0001 格式保存标题、说明和普通图片集合；具备文件校验及会话保护 | 参考原子保存、冲突检测、草稿发布原则，保持 .odoc 契约不变 |
| FireflyLite.Model/Vision/VisionWorkflow.cs | 已有节点、参数、执行连接、数据绑定、显式输出字典 | 复用离线配置模型，不在工程模块实现视觉算法 |
| FireflyLite.Model/Devices/CameraCalibrationConfig.cs、CameraDeviceFile.cs | 已有相机资源配置模型及标定数据定义 | 仅复用离线配置数据契约，具体资源适配后续审查 |
| FireflyLite.Tests/ObjectProperties/ProjectEditorIntegrationTests.cs | 已有窗口、对象应用、资源历史、关闭确认等测试 | 保留旧测试，另设工程专项测试 |
| FireflyLite.Application.ProjectEditor/FireflyLite.Application.ProjectEditor.csproj | .NET Framework 4.8.1；显式 Compile Include；依赖 Model、Vision、Share、UI | 新增源码时检查项目登记，避免无关解决方案调整 |

补充风险：MainPresenter 的 SaveCameraParameters 使用 SetElementValue 后追加元素；应在后续离线文件兼容性测试覆盖重复节点。Switch 当前直接调用关闭窗口方法，后续应核实取消关闭是否能阻止工程替换。

## 3. 数据边界（设计方向，未实现）

- 持久化根：工程标识、名称、工件说明、参考资源索引、对象原稿和编辑属性、离线视觉配置、必要配置引用及工作区设置。
- 工程会话：已应用数据、未保存状态、编辑草稿、当前路径、已保存快照；草稿失败不得覆盖正式数据。
- 非持久化：临时预览、运行结果、显示实例、撤销历史、连接状态。
- 工程窗口和主界面应共享同一个离线工程会话，而非维护互不相干的副本。
- 工程文件物理封装方式仍待确认；P0 不修改现有 XML 格式，不强行确定 ZIP/目录形式。
- 对象分类沿用统一文字、条码、图片、基础几何图形；编码/资源格式为对象属性。不得创建与并行分支竞争的公共对象编辑实现。

## 4. 并行开发约束

仅向专项分支提交。公共 Model 优先新增工程专用类型；UI 公共主题与控件优先复用；ProjectEditor 工程专项功能由本分支维护；新增测试与项目文件仅作必要登记。禁止未经协调修改另一分支、合并、变基或删除分支。新增 C# 类型、成员、方法及参数使用中文 XML 注释，方法内关键逻辑使用中文说明；界面复用现有主题 WindowBack RGB(42,44,70)。

## 5. P1 入口与验收

P1 优先确定离线工程数据契约、对象快照适配边界、资源引用与运行时隔离；不急于改变主窗口和文件格式。后续验收包含新建、保存、打开往返，资源引用完整性，损坏文件拒绝，未保存草稿保护，旧格式不被误覆盖，以及现有对象编辑回归。

## 6. P0 验证状态

已读取目标分支的 Git 引用、提交树及上表相关源码。P0 为静态审查，不声称已完成编译、自动化测试或人工界面验收。没有本地工作树访问能力；仅通过远端仓库操作。未审查完整仓库全部源码，未验证当前历史 CI 之外的实际运行结果。
