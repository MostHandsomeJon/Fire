# HW-C02 — 相机公共离线资料浏览

## 前置验收
HW-C01 最终提交 c32a2fa 的 Hardware offline contract checks 48025261700 与 Settings offline page checks 48025261570 均 completed / success，正式模式核对三个相机资料类库的程序集身份。

## 本轮实现
在 Camera.Base 的现有 OfflineCameraModuleDescription.cs 中增加 OfflineCameraExampleRow 与 OfflineCameraModuleCatalog。汇总显式提供的只读模块资料与 Model 的 CameraConfigurationProfile，保留原始顺序、空模块、重复名称及示例位置。FilterForDisplay 仅按声明成像类别筛选；null 表示全部，Unknown 只表示未知类别，非法枚举拒绝。模块及展示行集合为独立只读快照；位置不作为设备 Key、持久化身份或厂家实现选择依据。不新增 DTO、依赖、设备管理器或框架。
OfflineCameraModuleCatalogBrowsing 纳入已有 ModelReportedValues 检查组，验证顺序、空模块、重复名称、未知类别、筛选、只读性、非法输入及程序集归属。实际结果以 CI 为准。

## 限制
未修改正式 UI、设备控制、SDK、实际采集、标定或工程文件。三相机项目仍为离线资料类库，不是已完成的设备基类或驱动。实际设备实现和安全验收由合格维护人员负责。后续 HW-C03 仅核查 Kwm 厂家资料来源、缺口与配置描述一致性，不推断真实设备支持。
