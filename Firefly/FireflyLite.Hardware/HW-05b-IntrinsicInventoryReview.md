# HW-05b — 内参离线资源清单及标定语义边界

## 前置验收
HW-05a 最终提交 7fab5ef 的 CI 47987656807 已完成且 success。

## 源码核对与职责边界
CameraCalibrationConfig.cs 中 CameraIntrinsicConfig 的 Cameras 为普通列表；CameraIntrinsicUnit 仅含 Name、Matrix、Distortion。MonoIntrinsicControl 从索引 0 回显；StereoIntrinsicControl 从索引 0、1 回显。两者 GetData 重新创建固定长度列表，可能无法保留原始额外条目；本轮只记录问题，不修改控件保存逻辑。现有 Name 是显示名称，不能确定物理成像单元身份。
现有 CameraExtrinsicConfig 描述设备间外参，不能当作双目内部关系。双目内部相对位姿尚无独立字段；相机自身内参、双目内部关系、设备间外参属于不同资源语义。本轮仅审查并记录，不增加实际标定参数、计算、文件转换或运行时适配逻辑。

## 实现
新增 Model/Devices/OfflineIntrinsicInventory.cs，包括 IntrinsicDisplaySlot、OfflineIntrinsicInventoryItem、OfflineIntrinsicInventory。
- 复用 CameraConfigurationProfile 的精确布局声明解析；保留未知类型及原始名称。
- 区分缺失列表、空列表、空条目、缺失位置和额外条目。
- 显示位置与物理身份明确分离；不根据名称重排，不删除重复名称或额外项。
- 清单只保存元数据，独立于原始可变配置，不保存或复制标定矩阵、畸变数据，不读取文件。
- 未变更现有 JSON DTO、资源加载器、标定校验器或 UI；未将新清单接入设备或加工流程。

## 验收
新增 IntrinsicInventoryMissingEntries、IntrinsicInventoryPreservesIdentity 子检查，验证缺失状态、额外项、原始名称、未知类型、快照独立性。将三个公共类型纳入既有程序集归属检查（共 21 个类型），并在 CI 静态核对新源码编译项。保持 15 组固定入口及双模式；最终 CI 结论以真实运行结果为准。

## 后续
HW-06 从现有 Settings 的离线资源展示入口入手，审查只读清单如何接入界面且保持现有样式、原始诊断和配置身份。当前没有实际厂家 SDK 或完整解决方案、真实设备、标定有效性验收证据。
