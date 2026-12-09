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
