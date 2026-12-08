using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 图标绘制契约。只在指定矩形内画图标，不负责按钮背景、文字或交互。
    /// </summary>
    public interface IButtonIcon
    {
        /// <summary>
        /// 在 bounds 内绘制图标。
        /// </summary>
        /// <param name="graphics">目标画布。</param>
        /// <param name="bounds">图标占用的矩形。</param>
        /// <param name="context">颜色、启用状态、DPI 与线宽。</param>
        void Draw(Graphics graphics, Rectangle bounds, ButtonIconRenderContext context);
    }

    /// <summary>
    /// 绘制图标时按钮传入的颜色、启用状态、DPI 和线宽。
    /// </summary>
    public sealed class ButtonIconRenderContext
    {
        /// <summary>
        /// 用当前按钮状态创建一次绘制上下文。
        /// </summary>
        public ButtonIconRenderContext(Color color, bool enabled, float dpiScale, float strokeWidth)
        {
            Color = color;
            Enabled = enabled;
            DpiScale = dpiScale <= 0f ? 1f : dpiScale;
            StrokeWidth = strokeWidth <= 0f ? 1.5f : strokeWidth;
        }

        /// <summary>
        /// 图标颜色。位图染色和矢量描边都用它。
        /// </summary>
        public Color Color { get; private set; }

        /// <summary>
        /// 按钮是否可用。禁用时位图会降低透明度。
        /// </summary>
        public bool Enabled { get; private set; }

        /// <summary>
        /// 相对 96 DPI 的缩放。小于等于 0 时按 1 处理。
        /// </summary>
        public float DpiScale { get; private set; }

        /// <summary>
        /// 矢量描边宽度。小于等于 0 时按 1.5 处理。
        /// </summary>
        public float StrokeWidth { get; private set; }
    }

    /// <summary>
    /// 内置矢量图标。其它图标用 IconImage 或 Icon 注入。
    /// </summary>
    public enum ButtonIconKind
    {
        /// <summary>
        /// 不画图标。
        /// </summary>
        None = 0,

        /// <summary>
        /// 文件线框，与 FileIcon 共用 Painter。
        /// </summary>
        File = 1,

        /// <summary>
        /// 设置齿轮，与 SettingsIcon 共用 Painter。
        /// </summary>
        Settings = 2,

        /// <summary>
        /// 单向直线：四条平行线，箭头朝右。填充方式「单向直线」用。
        /// </summary>
        SingleLine = 3,

        /// <summary>
        /// 双向直线：四条平行线，两端都有箭头。填充方式「双向直线」用。
        /// </summary>
        DoubleLine = 4,

        /// <summary>
        /// 交叉网格：水平线和竖线交叉，无箭头。填充方式「交叉网格」用。
        /// </summary>
        Grid = 5,

        /// <summary>
        /// 点阵：规则排列的圆点。填充方式「点阵」用。
        /// </summary>
        Dots = 6,

        /// <summary>普通编辑图标：添加。</summary>
        Add = 7,
        /// <summary>普通编辑图标：复制。</summary>
        Copy = 8,
        /// <summary>普通编辑图标：删除。</summary>
        Remove = 9,
        /// <summary>普通编辑图标：上移。</summary>
        MoveUp = 10,
        /// <summary>普通编辑图标：下移。</summary>
        MoveDown = 11,
        /// <summary>普通编辑图标：置顶。</summary>
        MoveTop = 12,
        /// <summary>普通编辑图标：置底。</summary>
        MoveBottom = 13,
        /// <summary>普通编辑图标：显示切换。</summary>
        Visibility = 14,
        /// <summary>普通编辑图标：取消选择。</summary>
        ClearSelection = 15,
        /// <summary>普通编辑图标：撤销。</summary>
        Undo = 16,
        /// <summary>普通编辑图标：重做。</summary>
        Redo = 17,
        /// <summary>普通编辑图标：放大。</summary>
        ZoomIn = 18,
        /// <summary>普通编辑图标：缩小。</summary>
        ZoomOut = 19,
        /// <summary>普通编辑图标：适配视图。</summary>
        FitView = 20,
        /// <summary>普通编辑图标：复位视图。</summary>
        ResetView = 21,
        /// <summary>普通二维编辑工具：选择。</summary>
        SelectPointer = 22,
        /// <summary>普通二维编辑工具：点。</summary>
        DrawPoint = 23,
        /// <summary>普通二维编辑工具：直线。</summary>
        DrawLine = 24,
        /// <summary>普通二维编辑工具：曲线。</summary>
        DrawCurve = 25,
        /// <summary>普通二维编辑工具：矩形。</summary>
        DrawRectangle = 26,
        /// <summary>普通二维编辑工具：圆。</summary>
        DrawCircle = 27,
        /// <summary>普通二维编辑工具：椭圆。</summary>
        DrawEllipse = 28,
        /// <summary>普通二维编辑工具：多边形。</summary>
        DrawPolygon = 29,
        /// <summary>普通二维编辑工具：文字。</summary>
        DrawText = 30,
        /// <summary>普通二维编辑工具：条码。</summary>
        DrawBarcode = 31,
        /// <summary>普通二维编辑工具：图片。</summary>
        DrawImage = 32,
        /// <summary>普通二维编辑工具：粘贴。</summary>
        Paste = 33,
        /// <summary>普通二维编辑工具：移动。</summary>
        Translate = 34,
        /// <summary>普通二维编辑工具：旋转。</summary>
        Rotate = 35,
        /// <summary>普通二维编辑工具：缩放。</summary>
        Scale = 36,
        /// <summary>普通二维编辑工具：镜像。</summary>
        Mirror = 37,
        /// <summary>普通二维编辑工具：倾斜。</summary>
        Skew = 38,
        /// <summary>普通二维编辑工具：对齐。</summary>
        Align = 39,
        /// <summary>普通二维编辑工具：阵列。</summary>
        Array = 40
    }

    /// <summary>
    /// PNG/JPG 图标。单色透明图可染色；不负责释放 Image。
    /// </summary>
    public sealed class BitmapButtonIcon : IButtonIcon
    {
        /// <summary>
        /// 包装一张位图。tint 为 true 时按按钮颜色染色。
        /// </summary>
        public BitmapButtonIcon(Image image, bool tint)
        {
            if (image == null)
            {
                throw new ArgumentNullException("image");
            }
            Image = image;
            Tint = tint;
        }

        /// <summary>
        /// 原始位图。生命周期由调用方管理。
        /// </summary>
        public Image Image { get; private set; }

        /// <summary>
        /// 是否把单色图染成当前图标色。彩色图应为 false。
        /// </summary>
        public bool Tint { get; private set; }

        /// <summary>
        /// 在目标矩形内等比绘制。禁用时降低透明度。
        /// </summary>
        public void Draw(Graphics graphics, Rectangle bounds, ButtonIconRenderContext context)
        {
            if (graphics == null || Image == null || bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }

            Rectangle destination = Fit(Image.Size, bounds);
            Color color = context == null ? Color.White : context.Color;
            float alpha = context != null && !context.Enabled ? 0.45f : 1f;
            float r = Tint ? color.R / 255f : 1f;
            float g = Tint ? color.G / 255f : 1f;
            float b = Tint ? color.B / 255f : 1f;

            // 不染色且完全不透明时直接画，避免颜色矩阵带来的额外开销。
            if (!Tint && alpha >= 0.999f)
            {
                graphics.DrawImage(Image, destination);
                return;
            }

            // 染色时把白色单色图映射到目标色；彩色图保留原色。禁用时降低透明度。
            ColorMatrix matrix = new ColorMatrix(new float[][]
            {
                new float[] { r, 0f, 0f, 0f, 0f },
                new float[] { 0f, g, 0f, 0f, 0f },
                new float[] { 0f, 0f, b, 0f, 0f },
                new float[] { 0f, 0f, 0f, alpha, 0f },
                new float[] { 0f, 0f, 0f, 0f, 1f }
            });

            using (ImageAttributes attributes = new ImageAttributes())
            {
                attributes.SetColorMatrix(matrix, ColorMatrixFlag.Default, ColorAdjustType.Bitmap);
                graphics.DrawImage(Image, destination, 0, 0, Image.Width, Image.Height, GraphicsUnit.Pixel, attributes);
            }
        }

        /// <summary>
        /// 把源图等比放进目标矩形并居中。
        /// </summary>
        private static Rectangle Fit(Size source, Rectangle target)
        {
            if (source.Width <= 0 || source.Height <= 0)
            {
                return Rectangle.Empty;
            }
            float scale = Math.Min((float)target.Width / source.Width, (float)target.Height / source.Height);
            int width = Math.Max(1, (int)Math.Round(source.Width * scale));
            int height = Math.Max(1, (int)Math.Round(source.Height * scale));
            return new Rectangle(
                target.Left + (target.Width - width) / 2,
                target.Top + (target.Height - height) / 2,
                width,
                height);
        }
    }

    /// <summary>
    /// 把一段 GDI+ 绘制包装成可插拔矢量图标。
    /// </summary>
    public sealed class VectorButtonIcon : IButtonIcon
    {
        private readonly Action<Graphics, Rectangle, ButtonIconRenderContext> _draw;

        /// <summary>
        /// 保存绘制委托。按钮重绘时再调用。
        /// </summary>
        public VectorButtonIcon(Action<Graphics, Rectangle, ButtonIconRenderContext> draw)
        {
            if (draw == null)
            {
                throw new ArgumentNullException("draw");
            }
            _draw = draw;
        }

        /// <summary>
        /// 把按钮给出的矩形和上下文交给绘制委托。
        /// </summary>
        public void Draw(Graphics graphics, Rectangle bounds, ButtonIconRenderContext context)
        {
            if (graphics == null || bounds.Width <= 0 || bounds.Height <= 0)
            {
                return;
            }
            _draw(graphics, bounds, context);
        }
    }

    /// <summary>
    /// 内置矢量图标入口。File / Settings 与分区标题共用 Painter。
    /// </summary>
    public static class ButtonIcons
    {
        private static readonly IButtonIcon FileIconInstance = new VectorButtonIcon(FileIconPainter.Draw);
        private static readonly IButtonIcon SettingsIconInstance = new VectorButtonIcon(SettingsIconPainter.Draw);
        private static readonly IButtonIcon SingleLineInstance = new VectorButtonIcon(PatternIconPainter.SingleLine);
        private static readonly IButtonIcon DoubleLineInstance = new VectorButtonIcon(PatternIconPainter.DoubleLine);
        private static readonly IButtonIcon GridInstance = new VectorButtonIcon(PatternIconPainter.Grid);
        private static readonly IButtonIcon DotsInstance = new VectorButtonIcon(PatternIconPainter.Dots);

        /// <summary>
        /// 文件线框图标。
        /// </summary>
        public static IButtonIcon File
        {
            get
            {
                return FileIconInstance;
            }
        }

        /// <summary>
        /// 设置齿轮图标。
        /// </summary>
        public static IButtonIcon Settings
        {
            get
            {
                return SettingsIconInstance;
            }
        }

        /// <summary>
        /// 按按钮内置枚举取图标。None 返回 null。
        /// </summary>
        public static IButtonIcon FromKind(ButtonIconKind kind)
        {
            switch (kind)
            {
                case ButtonIconKind.File:
                    return File;
                case ButtonIconKind.Settings:
                    return Settings;
                case ButtonIconKind.SingleLine:
                    return SingleLineInstance;
                case ButtonIconKind.DoubleLine:
                    return DoubleLineInstance;
                case ButtonIconKind.Grid:
                    return GridInstance;
                case ButtonIconKind.Dots:
                    return DotsInstance;
                default:
                    return EditingToolIcons.Get(kind);
            }
        }

        /// <summary>
        /// 把分区标题的图标种类映射成按钮图标。两边枚举不合并。
        /// </summary>
        public static IButtonIcon FromSectionIconKind(SectionIconKind kind)
        {
            switch (kind)
            {
                case SectionIconKind.File:
                    return File;
                case SectionIconKind.Settings:
                    return Settings;
                default:
                    return null;
            }
        }
    }

    /// <summary>原创普通编辑线框图标，共用已有 IButtonIcon 契约。</summary>
    internal static class EditingToolIcons
    {
        private static readonly IButtonIcon[] Icons = CreateIcons();

        /// <summary>建立共享无状态矢量绘制器，不重复创建图标实例。</summary>
        private static IButtonIcon[] CreateIcons()
        {
            var result = new IButtonIcon[34];
            for (int i = 0; i < result.Length; i++)
            {
                var kind = (ButtonIconKind)(i + 7);
                result[i] = new VectorButtonIcon((g, b, c) => Draw(g, b, c, kind));
            }
            return result;
        }

        /// <summary>读取共享绘制器，未知枚举返回空。</summary>
        internal static IButtonIcon Get(ButtonIconKind kind)
        {
            int index = (int)kind - 7;
            return index >= 0 && index < Icons.Length ? Icons[index] : null;
        }

        /// <summary>在 24×24 逻辑坐标中绘制，最后恢复 GDI+ 状态。</summary>
        private static void Draw(Graphics g, Rectangle bounds, ButtonIconRenderContext context, ButtonIconKind kind)
        {
            if (bounds.Width < 4 || bounds.Height < 4) return;
            float side = Math.Min(bounds.Width, bounds.Height);
            var state = g.Save();
            try
            {
                // 1、居中等比缩放；裁剪避免图标覆盖相邻文字。
                g.SetClip(bounds, System.Drawing.Drawing2D.CombineMode.Intersect);
                g.TranslateTransform(bounds.X + (bounds.Width - side) / 2f, bounds.Y + (bounds.Height - side) / 2f);
                g.ScaleTransform(side / 24f, side / 24f);
                g.SmoothingMode = System.Drawing.Drawing2D.SmoothingMode.AntiAlias;
                using (var pen = new Pen(context == null ? Color.White : context.Color, 1.8f))
                {
                    pen.StartCap = pen.EndCap = System.Drawing.Drawing2D.LineCap.Round;
                    pen.LineJoin = System.Drawing.Drawing2D.LineJoin.Round;
                    // 2、按编辑语义绘制独立线框，颜色由按钮状态提供。
                    switch (kind)
                    {
                        case ButtonIconKind.Add:
                            g.DrawLine(pen,5,12,19,12); g.DrawLine(pen,12,5,12,19); break;
                        case ButtonIconKind.Copy:
                            g.DrawRectangle(pen,8,8,12,12); Lines(g,pen,4,16,4,4,16,4); break;
                        case ButtonIconKind.Remove:
                            Lines(g,pen,6,7,7,20,17,20,18,7); g.DrawLine(pen,4,7,20,7);
                            Lines(g,pen,9,7,9,4,15,4,15,7); break;
                        case ButtonIconKind.MoveUp:
                        case ButtonIconKind.MoveTop:
                            Lines(g,pen,6,11,12,5,18,11); g.DrawLine(pen,12,5,12,20);
                            if (kind == ButtonIconKind.MoveTop) g.DrawLine(pen,4,3,20,3); break;
                        case ButtonIconKind.MoveDown:
                        case ButtonIconKind.MoveBottom:
                            Lines(g,pen,6,13,12,19,18,13); g.DrawLine(pen,12,4,12,19);
                            if (kind == ButtonIconKind.MoveBottom) g.DrawLine(pen,4,21,20,21); break;
                        case ButtonIconKind.Visibility:
                            g.DrawBezier(pen,3,12,9,2,15,2,21,12); g.DrawBezier(pen,3,12,9,22,15,22,21,12);
                            g.DrawEllipse(pen,9,9,6,6); break;
                        case ButtonIconKind.ClearSelection:
                            g.DrawLine(pen,5,5,19,19); g.DrawLine(pen,19,5,5,19); break;
                        case ButtonIconKind.Undo:
                            Lines(g,pen,9,4,4,9,9,14); g.DrawBezier(pen,4,9,18,6,23,12,17,19); break;
                        case ButtonIconKind.Redo:
                            Lines(g,pen,15,4,20,9,15,14); g.DrawBezier(pen,20,9,6,6,1,12,7,19); break;
                        case ButtonIconKind.ZoomIn:
                        case ButtonIconKind.ZoomOut:
                            g.DrawEllipse(pen,3,3,13,13); g.DrawLine(pen,15,15,21,21); g.DrawLine(pen,6,9.5f,13,9.5f);
                            if (kind == ButtonIconKind.ZoomIn) g.DrawLine(pen,9.5f,6,9.5f,13); break;
                        case ButtonIconKind.FitView:
                            Lines(g,pen,3,9,3,3,9,3); Lines(g,pen,15,3,21,3,21,9);
                            Lines(g,pen,21,15,21,21,15,21); Lines(g,pen,9,21,3,21,3,15);
                            g.DrawRectangle(pen,8,8,8,8); break;
                        case ButtonIconKind.ResetView:
                            g.DrawArc(pen,4,4,16,16,-80,290); Lines(g,pen,14,3,20,4,19,10); break;
                        case ButtonIconKind.SelectPointer:
                            Lines(g,pen,5,3,19,14,12,14,9,21,5,3); break;
                        case ButtonIconKind.DrawPoint:
                            g.DrawEllipse(pen,10,10,4,4); break;
                        case ButtonIconKind.DrawLine:
                            g.DrawLine(pen,5,12,19,12); break;
                        case ButtonIconKind.DrawCurve:
                            g.DrawBezier(pen,3,17,9,1,15,23,21,7); g.DrawEllipse(pen,2,16,3,3); g.DrawEllipse(pen,19,5,3,3); break;
                        case ButtonIconKind.DrawRectangle:
                            g.DrawRectangle(pen,4,5,16,14); break;
                        case ButtonIconKind.DrawCircle:
                            g.DrawEllipse(pen,4,4,16,16); break;
                        case ButtonIconKind.DrawEllipse:
                            g.DrawEllipse(pen,3,7,18,10); break;
                        case ButtonIconKind.DrawPolygon:
                            Lines(g,pen,12,3,21,9,17,20,7,20,3,9,12,3); break;
                        case ButtonIconKind.DrawText:
                            g.DrawLine(pen,5,5,19,5); g.DrawLine(pen,12,5,12,19); g.DrawLine(pen,8,19,16,19); break;
                        case ButtonIconKind.DrawBarcode:
                            for (int x = 4; x <= 20; x += 4) g.DrawLine(pen,x,5,x,19); break;
                        case ButtonIconKind.DrawImage:
                            g.DrawRectangle(pen,4,4,16,16); g.DrawEllipse(pen,14,6,3,3); Lines(g,pen,5,18,10,11,14,15,19,10); break;
                        case ButtonIconKind.Paste:
                            g.DrawRectangle(pen,5,5,14,16); g.DrawRectangle(pen,9,3,6,4); g.DrawLine(pen,8,13,16,13); break;
                        case ButtonIconKind.Translate:
                            g.DrawLine(pen,3,12,21,12); g.DrawLine(pen,12,3,12,21);
                            Lines(g,pen,7,8,3,12,7,16); Lines(g,pen,17,8,21,12,17,16);
                            Lines(g,pen,8,7,12,3,16,7); Lines(g,pen,8,17,12,21,16,17); break;
                        case ButtonIconKind.Rotate:
                            g.DrawArc(pen,4,4,16,16,-80,290); Lines(g,pen,14,3,20,4,19,10); break;
                        case ButtonIconKind.Scale:
                            g.DrawLine(pen,5,19,19,5); Lines(g,pen,5,12,5,19,12,19); Lines(g,pen,12,5,19,5,19,12); break;
                        case ButtonIconKind.Mirror:
                            g.DrawLine(pen,12,3,12,21); Lines(g,pen,4,5,9,12,4,19,4,5); Lines(g,pen,20,5,15,12,20,19,20,5); break;
                        case ButtonIconKind.Skew:
                            Lines(g,pen,3,19,8,5,21,5,16,19,3,19); break;
                        case ButtonIconKind.Align:
                            g.DrawLine(pen,4,3,4,21); g.DrawRectangle(pen,7,6,12,4); g.DrawRectangle(pen,7,14,8,4); break;
                        case ButtonIconKind.Array:
                            for (int y = 4; y < 20; y += 9)
                                for (int x = 4; x < 20; x += 9) g.DrawRectangle(pen,x,y,6,6); break;
                    }
                }
            }
            finally { g.Restore(state); }
        }

        /// <summary>将成对逻辑坐标绘制为连续折线。</summary>
        private static void Lines(Graphics g, Pen pen, params float[] coordinates)
        {
            var points = new PointF[coordinates.Length / 2];
            for (int i = 0; i < points.Length; i++)
                points[i] = new PointF(coordinates[i * 2], coordinates[i * 2 + 1]);
            g.DrawLines(pen, points);
        }
    }

    /// <summary>
    /// 从文件加载位图。返回的 Image 由调用方释放。
    /// </summary>
    public static class IconButtonLoader
    {
        /// <summary>
        /// 复制文件中的图像。避免 Image.FromFile 长期锁住源文件。
        /// </summary>
        public static Image LoadImage(string filePath)
        {
            if (String.IsNullOrWhiteSpace(filePath))
            {
                throw new ArgumentException("图标路径不能为空。", "filePath");
            }
            if (!File.Exists(filePath))
            {
                throw new FileNotFoundException("找不到图标文件。", filePath);
            }

            using (Image source = Image.FromFile(filePath))
            {
                return new Bitmap(source);
            }
        }

        /// <summary>
        /// 加载 PNG。与 LoadImage 相同，只是名称标明用途。
        /// </summary>
        public static Image LoadPng(string filePath)
        {
            return LoadImage(filePath);
        }
    }
}
