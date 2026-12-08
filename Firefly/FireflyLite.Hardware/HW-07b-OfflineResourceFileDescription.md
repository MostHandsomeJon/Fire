# HW-07b — 离线文件描述与工程资源边界

## 前置验收
HW-07a 最终提交 184bc03 的 Hardware offline contract checks 47995865159 和 Settings offline page checks 47995865192 均 completed / success。

## 现有资源结构
ProjectResourceDescriptor 仅支持 Image 和 ReferenceModel，复用现有不可变专属引用；ProjectResourceKey 使用 ResourceId + ContentVersion 联合键。FireflyProject.cs 中的 ProjectResourceManifest 分别保存图片和参考模型索引。ProjectResourceStore 管理已登记的离线内容及摘要，ProjectResourceIntegrityReport 记录检查结果，ProjectResourceManifestCodec 编解码既有类别。不能把离线文本 ResourceId 当成工程联合键，也不能把普通网格描述当作参考模型引用。
OfflineCameraSample 保存样本类别、尺寸、点数、格式、来源及资源文本身份，不包含文件内容。图像宽高和文件字节数是不同描述。

## 本轮实现
新增 Project/OfflineResourceFileDescription.cs，提供 OfflineResourceFileKind、OfflineResourceFileStatus 和 OfflineResourceFileDescription。仅用于通用离线文件元数据浏览，支持 Unknown、Image、Depth、Height、PointCloud、Mesh 类别；原始名称、格式、来源、可选字节数及报告状态独立保留。不依据文件扩展名推断格式，不将高度图等同于深度图，不推断点云组织方式，不读取文件、不处理实际载荷、不创建运行时通路。ReportedPresent / ReportedMissing 均为调用方声明，不是内容完整性证明。未建立资源仓库或持久化类型，未修改 ProjectResourceKind、工程包、ManifestCodec 或视觉端口模型。

## 回归
正式 Model 与独立源码模式纳入相同文件；OfflineResourceFileDeclarations 检查类别、原始字段、未知值、零长度、状态独立及非法参数。程序集归属核对扩大至 24 个公共类型，CI 核对编译项。保留固定 15 组入口；本轮结果以实际 CI 为准。

## 剩余事项
本轮仅定义只读元数据，尚无界面绑定、实际文件检查、格式解析或视觉运行接入。HW-07c 继续审查现有视觉端口声明及离线非标量拒绝边界；真实设备、标定、加工控制和完整解决方案均未验证。Settings 正式编辑基线接入仍未完成。
