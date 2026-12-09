# 独立二维 UV 图集查看器

仅显示 Geometry.Preview.SyntheticUvPreview 内置立方体的六个固定图集区域，不接收 STL、外部图像、对象编辑或任何设备数据。不是曲面展开求解器。

## 架构
- Geometry：固定只读网格及面角点 UV。
- UvAtlasPainter：普通 GDI+ 绘制、等比例正方形视口、V 轴朝上、固定区域填充与编号。复用 FireflyTheme，释放自身 GDI 资源。
- UvAtlasControl：双缓冲、重绘、网格/编号显示开关。
- OfflineUvViewerForm：WinForms 窗口布局。
- UvViewerChecks：真实 Windows 位图像素及布局检查。

.NET Framework 4.8.1 / C# 7.3 / AnyCPU，独立构建，不加入正式解决方案，不引用 VTK 或设备 SDK。使用现有公共主题源文件，不修改主题。

## 验证
构建本项目后，无参数运行打开固定演示窗口；--self-test 运行四项位图检查。独立 CI 构建实际项目并核验四项输出。位图绘制通过不代表已人工检查可见 WinForms 窗口、DPI、字体或实际 VTK 三维显示。后续普通三维纹理预览仍需原生 SDK 验证。

## 第二阶段：固定立方体与二维图集并排展示

上一轮 UV Viewer #1 因 Program.cs 中 Application 命名空间冲突产生三个 CS0234 错误，未运行原四项测试。本轮使用完整 System.Windows.Forms.Application 名称修复。保留原四项断言，新增三个实际位图检查，固定总数 7。

- 窗口创建唯一 SyntheticUvPreview，两个控件共享只读实例。
- FixedChartPainter：六种现有主题颜色与四乘四固定棋盘样式，由两个普通屏幕绘制器共用。
- CubePreviewPainter / CubePreviewControl：内置立方体的两个固定轴测示意视图，分别显示互补的三个面；不接受任意模型，无自由旋转、原生 VTK 或通用纹理映射。
- 网格、编号和棋盘开关共享，另一固定视图开关只改变立方体显示。不是选取联动。
- 新增二维棋盘实际色值、互补视图区域可见性、普通填充及剪裁恢复检查。

本阶段依然不接入正式解决方案，不接收真实 STL、外部纹理或设备数据，不生成加工数据。GDI+ 示意与旧版 VTK 原生渲染严格区分；窗口人工布局及 DPI 尚未验收。
