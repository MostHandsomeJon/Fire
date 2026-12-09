# 普通三维显示组件：版本与依赖兼容性审查

审查日期：2026-12-09。范围仅限独立普通图形显示组件及其项目声明。不进行实际设备控制、实际曲面求解或生产业务集成。

## 1. 仓库事实

基线 b64eade350edbd60deb6d40fc30765b0d6d332d3：
- FireflyLite.Application.Vtk.csproj 和 FireflyLite.OfflineVtkViewer.Standalone.csproj 均声明 .NET Framework v4.8.1、C# 7.3、PlatformTarget x64。
- 两个项目各自显式引用 Kitware.VTK 5.8.0.607 与 Kitware.mummy.Runtime 1.0.2.599，Culture neutral，PublicKeyToken 995c7fb9db2c1b44，AMD64；SpecificVersion 与 Private 为 true，HintPath 均来自 VtkSdkDir。
- 正式解决方案登记 VTK 类库，但默认构建不启用该项目；独立固定 UV 查看器不引用 VTK 或设备项目。
- 既有 SDK 元数据审查仅核对程序集声明，缺少完整且已授权的原生 SDK；无法据此认定旧版包装器 API 或运行兼容。

## 2. 公开资料核对

| 对象 | 可核对的公开事实 | 本项目尚未验证的事项 |
| --- | --- | --- |
| VTK | 官方 BSD-3-Clause 授权 | 与旧版 C# 封装的接口、二进制和部署兼容性 |
| ActiViz 历史发行 | Kitware 2011 年公布 ActiViz.NET 开源，早期 mummy 相关源码采用 BSD | 仓库声明的精确二进制发行包来源、完整性、授权及原生依赖 |
| 当代 ActiViz | 官方有 9.7 发行及独立商业授权说明 | 与 5.8 的二进制替代关系、当前框架兼容性、项目使用许可；均不能从 VTK BSD 授权推导 |
| HelixToolkit.Wpf 3.1.2 | NuGet 包包含 net48 目标，net481 为计算兼容项；另有现代 Windows .NET 目标 | 现有旧格式 csproj、C# 7.3 项目构建、传递依赖、运行、显示正确性 |
| WPF 原生 Viewport3D | Microsoft 文档描述 WPF 内置 3D 可视元素 | 作为独立普通图形界面的性能、布局及实测 |
| .NET Framework 4.8.1 | Microsoft 区分开发者包及运行时，并列出支持系统 | 实际目标 Windows 机器环境 |

Helix Toolkit 仓库公开说明 v2 处于维护模式；本次只核对固定版本 3.1.2 的 NuGet 元数据，不声称其为最新发行。其 net48 依赖组列出 CommunityToolkit.Common、CommunityToolkit.Diagnostics、CommunityToolkit.Mvvm、HelixToolkit、HelixToolkit.Geometry 和 System.IO.Compression。包目标兼容是初步证据，不等同工程编译或运行验收。未恢复、安装或复制这些包。

## 3. 新增静态 CI 检查

Offline VTK managed 工作流增加两份 SDK 项目声明的固定框架、平台、语言版本、程序集标识及 HintPath/SpecificVersion/Private 核对；另检查固定 UV 查看器没有直接引用原生 VTK 或生产项目。该检查只解析 XML，不加载 SDK、不验证原生 API、不下载任何 DLL，不改变生产或独立项目构建配置。既有 19 项托管检查、进程保护检查和缺失 SDK 审查保留。新 CI 尚须实际运行确认。

## 4. 来源（官方或项目原始资料）

- VTK license: https://kitware.github.io/vtk-website/about/license.html
- Kitware 2011 开源公告: https://www.kitware.com/activiz-released-as-free-and-open-source-software/
- Kitware 2011 历史新闻（ActiViz.NET/mummy）: https://www.kitware.com/january-2011-kitware-news-part-1/
- Kitware ActiViz 产品及授权说明: https://www.kitware.eu/activiz/
- Kitware ActiViz 9.7 发布: https://www.kitware.com/activiz-9-7-release/
- HelixToolkit.Wpf 3.1.2 包目标与依赖: https://www.nuget.org/packages/HelixToolkit.Wpf/3.1.2
- Helix Toolkit 原始仓库: https://github.com/helix-toolkit/helix-toolkit
- Microsoft WPF 3D 概述: https://learn.microsoft.com/en-us/dotnet/desktop/wpf/graphics-multimedia/3-d-graphics-overview
- Microsoft .NET Framework 开发者包: https://learn.microsoft.com/en-us/dotnet/framework/install/guide-for-developers

## 5. 结论

不更换当前绘制框架，不增加 NuGet 或原生 SDK 引用。已验证的独立固定图形查看器与未验证的旧版 VTK 原生组件保持分离；原生运行验收仍缺合法完整 SDK 和实机环境。公开版本及许可证信息不能替代具体二进制来源审查。以上调研不代表实际曲面参数化或实际设备能力已实现。
