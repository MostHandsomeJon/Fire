# HW-07a — 相机与视觉模块离线数据边界

## 前置验收
HW-06e4 最终提交 c42285f 的 Hardware offline contract checks 47995502993 与 Settings offline page checks 47995502968 均 completed / success。独立编辑基线尚未接入实际保存路径，不能据此认定无损编辑完成。

## 现有源码核对
- FireflyLite.Vision.csproj 仅引用 Model 项目及 System、System.Core；无厂家 SDK 直接引用。
- Model/Vision/VisionWorkflow.cs 的 VisionDataType 声明图像、掩膜、深度图、有序/无序点云、网格等逻辑类型。VisionWorkflow 保存节点、执行关系、数据绑定和命名输出，不持有运行数据。
- Vision/Operators/OperatorDefinition.cs 的 VisionPortDefinition 保存稳定端口 Key、名称、逻辑类型、必需标记；WorkflowValidator 验证端口方向、类型、绑定唯一性及执行依赖。
- Vision/Execution/IVisionOperatorExecutor.cs 的 VisionValue 由逻辑类型和 object 载荷组成，提供者负责契约；其本身未定义原生资源所有权。
- Vision/Execution/OfflineWorkflowRunner.cs 仅接受 Number、Boolean、Text 标量，预检拒绝非标量端口；输出校验要求实际标量类型匹配、数值有限。VisionExecutionReport 仅在全部成功时发布命名输出。
- Model/Devices/OfflineCameraSample.cs 仅描述离线样本元数据，不含实际像素、点列、网格、原生句柄或同步证据。高度图不能默认为深度图，未声明点云组织方式不能推断为有序/无序点云。现有样本类别也不包含网格。

## 本轮实现
新增 OfflineCameraSampleSet.FindByResourceId，仅用于离线清单浏览。按 Ordinal 精确比较文本资源标识，返回所有匹配的只读描述，保留原始顺序。SampleId、ResourceId、CameraKey、SetId 分别为样本、资源、配置及分组的不同描述，不相互替代。资源标识允许多条描述关联，未知资源保持未知。不打开文件、不建立运行时绑定、不转换数据或计算坐标。
新增 OfflineSampleResourceIdentity 检查，覆盖多条关联、大小写、未知资源、无匹配、输入非法、只读结果及原清单保留。纳入原有双模式检查组，实际结果以 CI 为准。

## 剩余边界
HW-07b 后续审查离线资源目录及格式描述，HW-07c 审查已有端口声明的兼容性和非标量拒绝边界。当前不改变运行器接受的数据类型，不增加实际采集、视觉处理、设备连接、标定、加工或运行时数据通路。尚未验证厂家 SDK、真实载荷及完整解决方案。Settings 的基线接入与端到端编辑仍是未完成事项。
