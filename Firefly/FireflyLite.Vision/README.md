# 萤火开放式视觉框架 — 第一阶段

独立开发，参考 VisionMaster / VisionStudio 的流程编辑思想，不引用 VisionStudio 项目，不引入算法库、第三方画布库或 IPC。

## 职责划分

- Model/Vision：工程文档数据，仅含节点、参数、执行线、数据绑定、显式输出和逻辑画布位置。
- Vision/Operators：不可变算子定义与实例级注册器；启动时注册、冻结后读取。输入输出端口及参数使用稳定键，不依赖界面名称。
- Vision/Workflow：添加/复制/删除节点、连接、解绑、断线和校验；执行关系与数据关系独立。草稿允许必需输入暂缺，运行前必须完整校验。
- Vision/Execution：通用执行接口与独立的离线标量运行器；模拟执行器仅放在测试中，未注册到主程序。
- Tests/Vision：回归测试，使用纯数值模拟，不需要相机、算法 DLL 或 VTK。

## 界面接入建议

下一阶段在 Application.UI 开发通用工具箱、节点画布和连接交互，在 Application.ProjectEditor 通过 Presenter 绑定 WorkflowEditor。不要在控件中持有算法执行器。参数修改使用草稿并在校验通过后提交；后续补充撤销重做、选择、缩放、专用 ROI 编辑与预览。

## 设计约束

执行顺序由 DAG 拓扑排序确定；数据来源必须在执行图上位于目标上游。禁用节点必须解除活动连接和输出引用。第一阶段不自动穿透禁用节点。删除执行线若破坏已有数据绑定则拒绝，先解绑再删除；删除节点清理直接引用，若破坏间接依赖则回滚。参数采用不变区域语言的字符串，UI 按定义转换，复杂 ROI/模板配置及正式序列化将在后续实现。端口类型仅精确匹配，不隐式转换。

视觉工程师提供算法、输入输出规范、参数约束、单位和生命周期说明；软件工程师提供定义、适配器、编辑与执行调度。当前未实现真实图像/点云载荷、坐标系、采集批次、原生资源所有权及取消契约；在正式接入前必须补齐。OfflineWorkflowRunner 仅用于模拟标量，不得作为真实设备运行引擎。未接入 Shell、Business 或主界面。

## 验证

使用 Visual Studio 2022，安装 .NET Framework 4.8.1 targeting pack，恢复仓库原有 NuGet 包，选择 Debug|x64，生成 FireflyLite.sln。在 Test Explorer 执行 VisionWorkflowTests。新增项目本身仅依赖 Model 及 .NET Framework 基础库。本次提交未在 Windows 环境完成编译或测试，不应直接作为发布版本。
