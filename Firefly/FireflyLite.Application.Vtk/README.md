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

## 当前公共控件与依赖边界

- `VtkViewportControl` 为公开的 WinForms UserControl，提供无参构造、Designer 文件、工具箱声明及只读普通模型浏览能力。
- 公共库直接引用 Application.UI 以复用 IconButton；不直接引用 Business、Hardware 或 Vision。Application.UI 本身具有其他项目引用，因此不能宣称整个传递依赖图与 Vision 完全隔离。
- 设置窗口的 ROI、3D 算子页已通过 SettingsModelViewport 创建各自独立的普通离线浏览实例。未启用可选依赖的构建保留原有空状态提示。该显示入口不传递区域参数、视觉算子输入输出或设备服务。
- 保留原项目 GUID、旧版 ActiViz 显式依赖和解决方案 ActiveCfg；VTK 项目未启用默认 Build.0。普通无 SDK 构建与原生显示构建属于不同验证范围。
- 公共控件不返回原生对象。独立验收宿主及托管检查保留原有用途，不连接实际设备。

## 验证记录（2026-12-10）

| 项目 | 结果 | 范围 |
|---|---|---|
| Settings #93 | 通过 | 无 SDK 设置页面回归 |
| VTK Managed #23 | 21/21 | 托管源码检查，含新增显示摘要检查 |
| 启动监控固定样例 | 5/5 | 非原生 VTK |
| Integration #195 | 599/599 | 工程模型 323、公共 UI 198、工程编辑 59、主界面 19 |
| 启用可选依赖后的完整原生编译与双视口运行 | 尚未验证 | 不能由上述托管回归代替 |

对应提交：`383d97b`（设置页普通显示入口）、`df13005`（初始化失败提示）、`c39f796`（显示摘要测试）。

## 公开版本及依赖声明核查

见 [DISPLAY_DEPENDENCY_REVIEW.md](DISPLAY_DEPENDENCY_REVIEW.md)。CI 增加两份旧 SDK 项目声明一致性及固定 UV 查看器直接依赖隔离检查，不变更 SDK、源码、项目引用或默认解决方案构建行为。实际原生验收仍未完成。
