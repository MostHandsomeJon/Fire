# 独立普通图形预研：公开资料与许可证调研

调研日期：2026-12-09。对象为普通计算机图形学中的固定示例显示、网格信息可视化与质量指标表达。以下基于公开项目说明及许可证，不是已安装依赖清单，不代表完成兼容性验证。不涉及实际设备控制、物理加工坐标或生产工程接入。

## 公开项目对照

| 项目 | 公开定位 | 公开授权 | 参考资料 |
| --- | --- | --- | --- |
| VTK | 三维可视化与纹理显示 | BSD-3-Clause；独立封装授权另查 | https://docs.vtk.org/en/latest/about.html ; https://github.com/Kitware/VTK |
| Helix Toolkit | .NET 三维组件及 WPF 显示 | MIT | https://github.com/helix-toolkit/helix-toolkit |
| Blender | 三维创作与 UV 编辑、角度及面积变形显示 | GPL；文档授权另查 | https://docs.blender.org/manual/en/4.4/editors/uv/overlays.html ; https://www.blender.org/about/license/ |
| MeshLab | 独立网格处理与显示工具 | GPL | https://github.com/cnr-isti-vclab/meshlab |
| libigl | 计算几何研究库 | 主要 MPL-2.0，依赖另查 | https://github.com/libigl/libigl |
| CGAL | 计算几何库 | 组件级 GPL/LGPL 或商业授权 | https://www.cgal.org/license.html |
| xatlas | 图形学 UV 图集库 | MIT | https://github.com/jpcy/xatlas |

以上为公开项目层级的用途与授权概述，不表示其全部代码、示例、依赖和商业 SDK 均采用相同授权。未下载、复制、编译或引入上述第三方源代码，也未评估其生产适用性。

## 对现有独立显示模块的审查结论

- VTK 与 Helix Toolkit 的公开定位是显示与可视化组件。现有独立 WinForms/GDI+ 固定示例不需要为此次资料调研更换绘制框架。
- Blender 官方 UV Overlays 文档区分角度及面积变形；现有固定二维样本已经分别展示相关指标。可作为独立图形界面表达的参考，不照搬源代码。
- MeshLab 可作为独立网格信息可视化工具的功能参考。
- 参数化研究库的公开定位与当前固定图形比较器不同。不得将普通图形演示结果描述成已完成实际模型求解。
- 新版 VTK 文档不证明当前旧版 .NET 封装具有相同接口或授权。当前 .NET Framework 4.8.1 与任意新组件的兼容性均未实测。
- 本次仅整理公开资料，不选定新增依赖，不改变正式解决方案、程序代码、运行配置或生产接口。若未来单独评估普通图形组件，应先明确版本、许可证、依赖及可复现的独立展示验证范围。

## 已验收交付基线

80c6479e54e63afdbfc24c14b59ce4797da526c3 的 UV Viewer #11 已完成成功：
https://github.com/MostHandsomeJon/Fire/actions/runs/48231847921

构建目录与交付目录均为 20/20 托管检查、5/5 窗口检查；0 警告、0 错误。交付包已成功上传，Artifact ID 16248909699，56458 字节，保留期至 2026-12-23 04:54:36 UTC。
https://github.com/MostHandsomeJon/Fire/actions/runs/48231847921/artifacts/16248909699

集成 #177：成功。
人工 DPI、跨显示器、剪贴板及长期运行验收仍待执行，原生 VTK 未验收。

## 版本级复核

进一步的官方版本、NuGet 包目标、授权及项目声明核对见 [DISPLAY_DEPENDENCY_REVIEW.md](../FireflyLite.Application.Vtk/DISPLAY_DEPENDENCY_REVIEW.md)。未引入第三方依赖。归档基线 b64eade 的 UV Viewer #12 已完成成功；Integration #178 成功。
