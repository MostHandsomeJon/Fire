# HW-C01 — 相机项目结构补全（离线资料模块）

## 当前基线
原分支 HEAD 78fcd00，公共契约 CI 48000608443 与 Settings CI 48000608435 均 success。原解决方案 19 个项目中没有独立相机项目。

## 本轮建立
在现有 Hardware 解决方案目录中新增 Camera.Base、Camera.Kwm、Camera.Rvb 三个 .NET Framework 4.8.1 / x64 / C# 7.3 类库。Base 当前仅引用 Model；Kwm 和 Rvb 当前直接引用 Base 与 Model。没有引入 Prism、WPF 或新的框架，也未加入运行时设备引用。复用 CameraConfigurationProfile，不重复定义配置 DTO。OfflineCameraModuleDescription 保存独立只读配置资料；KwmOfflineModule 和 RvbOfflineModule 分别展示已有 KWM Mono 与 RVBUST Mono/Stereo 配置声明，不是实机支持清单。Rvb 名称沿用当前配置格式，厂家资料尚待核实。
三个项目均在解决方案中登记 Debug/Release 的 Any CPU 与 x64 映射至 x64，并归入 Hardware 文件夹。

## 回归
原双模式检查项目链接明确的资料源码或引用正式三类库，检查示例、只读快照、非法输入及程序集来源。CI 正式模式检查三个 DLL，并核对 CAMERA_OFFLINE_MODULES: 3 输出。实际验收以最终 CI 为准。

## 未完成事项
本轮仅建立独立离线资料模块，并非相机设备基类、实际厂家驱动或完整硬件接入。未修改设备运行、SDK、采集、标定、加工、Shell 装配、正式 UI 和工程格式。正式设备驱动及与危险设备相关的行为应由合格维护人员完成独立安全评审及验收。未完成全解决方案构建和 Prism.Core 遗留依赖清理。下一步可继续完善离线资料浏览和已有 Settings 的公共数据展示，不将配置示例视为运行时能力。
