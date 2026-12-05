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
        Dots = 6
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
                    return null;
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
