# HW-07d — 离线资源来源与结果展示

## 前置验收
HW-07c 代码提交 bc2e485 的 Hardware offline contract checks 47996756249 completed / success。本轮补齐 HW-07c 审查文档（51a3c71）。

## 本轮实现
在已有 OfflineResourceFileDescription.cs 内增加 OfflineResourceAssociationState 与 OfflineResourceBrowseRow，统一展示原始 OfflineCameraSampleSet、OfflineCameraSample、OfflineResourceFileDescription 的文本身份关系。仅按 Ordinal 匹配同一浏览范围内的 ResourceId；未声明或空白为 Undeclared，无候选为 Unmatched，一个为 Unique，多个为 Ambiguous。保留所有候选原始顺序，唯一描述仅在 Unique 时返回，原始样本来源与文件来源各自保留。候选、行集合独立只读，未关联文件仍由原始文件清单管理。不按名称、格式、类别或报告状态选择候选；不检查实际文件、格式或内容，不构成视觉运行绑定、工程资产联合键或设备可用性证明。

## 回归
OfflineResourceBrowseAssociation 覆盖未声明、空白、精确大小写、未匹配、唯一、多候选、多样本共用标识、原始来源、顺序、未关联文件保留、外部集合修改、只读集合及空输入。新增两种公共类型纳入既有程序集归属检查（26 个类型）。沿用原有双模式离线回归，正式 Settings 工作流也会按既有配置触发。本轮实际结果以 CI 为准。

## 限制与下一阶段
仅提供浏览数据模型，尚未绑定正式界面或结果展示控件；不执行实际文件解析、视觉算法、设备操作、标定或加工流程。没有验证完整解决方案和实际厂家 SDK。HW-07e 重点联合复核现有离线数据契约及编译证据，不扩大实际运行支持范围。Settings 正式编辑基线接入仍未完成。
