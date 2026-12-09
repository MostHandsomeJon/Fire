# FireflyLite.Application.Vtk

归属 Application 分组的独立普通三维浏览类库（.NET Framework 4.8.1 / x64 / C# 7.3）。没有新增架构层。

| 目录 | 职责 |
|---|---|
| Controls | 普通视口、Renderer 宿主及主动刷新 |
| Rendering | 普通 STL/PLY 显示与资源替换 |
| Camera | 普通浏览视角 |
| Interaction | 方向标识、屏幕显示偏好 |
| Models | 显示模式、摘要、宿主外观 |
| IO | 本地普通模型文件约束 |
| Diagnostics | 有限容量主动刷新统计 |
| Resources | 普通资源逆序释放 |

单一源码迁移，不复制实现。组件不引用 Business、Hardware、Vision、主界面、工程业务或加工接口，不返回原生对象。独立验收宿主经友元程序集使用内部视口；现有 FireflyTheme 外观由宿主传入。普通图片及固定棋盘演示仍属独立宿主。托管测试链接本类库实际源码。保留旧版 ActiViz 显式依赖；SDK 元数据审查改读本项目，固定演示仍需相同直接 SDK 引用。解决方案登记 ActiveCfg 但暂不启用 Build.0，避免缺失 SDK 阻断其他项目；无正式业务项目引用。原生 SDK、编译、实际显示及生命周期尚未验收。独立验收不连接实际设备。

## 公开版本及依赖声明核查

见 [DISPLAY_DEPENDENCY_REVIEW.md](DISPLAY_DEPENDENCY_REVIEW.md)。CI 增加两份旧 SDK 项目声明一致性及固定 UV 查看器直接依赖隔离检查，不变更 SDK、源码、项目引用或默认解决方案构建行为。实际原生验收仍未完成。
