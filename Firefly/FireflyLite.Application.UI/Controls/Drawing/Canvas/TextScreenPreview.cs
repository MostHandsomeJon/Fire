using System;
using System.Drawing;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 普通文字的离线屏幕显示快照。只使用 GDI+ DrawString；
    /// 不提取字形轮廓，不生成路径，不访问外部变量数据。
    /// </summary>
    internal sealed class TextScreenPreview
    {
        #region 字段与属性

        /// <summary>屏幕预览文本长度限制，不修改正式原稿。</summary>
        private const int MaxCharacters = 4096;

        /// <summary>单次屏幕显示行数限制。</summary>
        private const int MaxLines = 128;

        /// <summary>保守屏幕坐标和排版范围限制。</summary>
        private const double ScreenLimit = 1000000;

        /// <summary>当前离线示例文字。</summary>
        private readonly string _content;

        /// <summary>原稿参考位置。</summary>
        private readonly PlanarPoint _position;

        /// <summary>不可变字体和排版配置。</summary>
        private readonly FontSettings _font;
        private readonly TextLayoutSettings _layout;
        private readonly TextShapeSettings _shape;

        /// <summary>当前文字来自人工示例而不是固定原稿。</summary>
        private readonly bool _sample;

        #endregion

        #region 构造函数

        /// <summary>捕获正式文字原稿及不可变配置。</summary>
        /// <param name="item">正式文字原稿副本。</param>
        internal TextScreenPreview(TextObject item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            _content = item.GetPreviewText();
            _position = item.Position;
            _font = item.Font;
            _layout = item.Layout;
            _shape = item.Shape;
            _sample = item.Variables.Enabled;
        }

        #endregion

        #region 公共方法

        /// <summary>绘制普通及受支持的扩展文字，未支持配置不静默忽略。</summary>
        /// <param name="g">本次屏幕绘制上下文。</param>
        /// <param name="frame">冻结的视图。</param>
        /// <param name="ink">文字显示画刷。</param>
        /// <param name="reason">无法绘制时的屏幕提示。</param>
        /// <returns>普通文字屏幕绘制完成时为 true。</returns>
        internal bool TryDraw(Graphics g, CanvasRenderFrame frame, Brush ink, out string reason)
        {
            // 1、先校验本阶段支持的显示能力及资源上限。
            reason = UnsupportedReason(frame);
            if (reason != null) return false;
            var origin = frame.ToScreen(_position.X, _position.Y);
            double size = _layout.CharacterHeight * frame.Scale;
            double extra = _layout.LineSpacing * frame.Scale;
            if (!Safe(origin.X) || !Safe(origin.Y) || size < 1 || size > 512 || !Safe(extra))
            {
                reason = "当前缩放下暂无法显示文字";
                return false;
            }
            var lines = _content.Replace("\r\n", "\n").Replace('\r', '\n').Split('\n');

            // 2、精确请求已安装的字体族和样式，不主动替换字体。
            Font font = CreateFont((float)size, out reason);
            if (font == null) return false;
            using (font)
            using (var format = StringFormat.GenericTypographic)
            {
                var state = g.Save();
                try
                {
                    g.PageUnit = GraphicsUnit.Pixel;
                    g.PageScale = 1;
                    format.FormatFlags |= StringFormatFlags.NoWrap | StringFormatFlags.MeasureTrailingSpaces |
                        StringFormatFlags.NoClip;
                    format.Alignment = StringAlignment.Near;
                    format.LineAlignment = StringAlignment.Near;
                    if (_shape.Kind == TextShapeKind.Arc)
                        return ArcTextScreenLayout.TryDraw(g, font, format, ink, _content,
                            _layout, _shape.Arc, origin, frame.Scale, out reason, frame);
                    if (ExtendedTextScreenLayout.Required(_layout))
                        return ExtendedTextScreenLayout.TryDraw(g, font, format, ink, lines,
                            _layout, origin, frame.Scale, out reason, frame);
                    double step = font.GetHeight(g) + extra;
                    var widths = new float[lines.Length];
                    // 3、预先检查所有行的显示范围，避免部分绘制后再降级。
                    for (int i = 0; i < lines.Length; i++)
                    {
                        widths[i] = lines[i].Length == 0 ? 0 : g.MeasureString(lines[i], font,
                            new SizeF((float)ScreenLimit, (float)ScreenLimit), format).Width;
                        double x = LeftOf(origin.X, widths[i]);
                        double y = origin.Y + i * step;
                        if (!Safe(x) || !Safe(x + widths[i]) || !Safe(y) || !Safe(y + step))
                        {
                            reason = "文字屏幕范围过大";
                            return false;
                        }
                    }

                    // 4、当前约定参考点为首行顶端，对齐方式决定横向锚点。
                    //    字符高度在这里仅为字体 em 像素大小，不代表实际字形高度。
                    for (int i = 0; i < lines.Length; i++)
                    {
                        if (lines[i].Length == 0) continue;
                        var location=new PointF((float)LeftOf(origin.X,widths[i]),(float)(origin.Y+i*step));
                        g.DrawString(lines[i],font,ink,location,format);
                        frame.RecordTransformedBounds(g,new RectangleF(location,
                            new SizeF(widths[i],font.GetHeight(g))));
                    }
                }
                finally { g.Restore(state); }
            }
            return true;
        }

        /// <summary>是否使用离线变量示例，供显示器添加提示。</summary>
        internal bool IsSample => _sample;

        /// <summary>标记圆弧外观预览，参考点只作为当前屏幕圆心。</summary>
        internal bool IsArc => _shape.Kind == TextShapeKind.Arc;

        #endregion

        #region 私有方法

        /// <summary>返回本阶段不支持的配置原因，不修改任何原稿属性。</summary>
        private string UnsupportedReason(CanvasRenderFrame frame)
        {
            if (_shape.Kind == TextShapeKind.AlongCurve)
            {
                // 仅查看当前参考场景的身份和类型，不解析参考曲线。
                foreach (var item in frame.Scene.Items)
                    if (item.Id == _shape.Curve.ReferenceObjectId)
                        return item.Type == GeometryObjectType.Curve
                            ? "参考曲线存在，沿曲线排版尚未接入"
                            : "参考对象不是曲线";
                return "参考曲线不存在";
            }
            return GetConfigurationIssue(_content, _font, _layout, _shape, _sample);
        }

        /// <summary>检查静态屏幕兼容性；不查询字体、不读取外部数据、不修改原稿。</summary>
        /// <param name="item">需要检查的独立文字候选。</param>
        /// <returns>当前屏幕不支持的原因；无静态问题时为空。</returns>
        internal static string GetConfigurationIssue(TextObject item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            return GetConfigurationIssue(item.GetPreviewText(), item.Font, item.Layout, item.Shape,
                item.Variables.Enabled);
        }

        /// <summary>统一属性页和画布的静态兼容规则，引用状态由场景单独检查。</summary>
        private static string GetConfigurationIssue(string content, FontSettings font,
            TextLayoutSettings layout, TextShapeSettings shape, bool sample)
        {
            if (shape.Kind == TextShapeKind.AlongCurve) return "沿曲线排版尚未接入";
            if (font.Kind != TextFontKind.TrueType)
                return FontResourceManager.Describe(FontResourceStatus.AdapterUnavailable);
            if (layout.SlantAngle != 0) return "自定义字符倾斜尚未预览";
            if (content.Length > MaxCharacters) return "超出文字预览长度上限";
            if (string.IsNullOrWhiteSpace(content)) return sample ? "空变量示例" : "空文字";
            // 行数限制不依赖字体或缩放，提前反馈给属性面板。
            int lines = 1;
            for (int i = 0; i < content.Length; i++)
                if (content[i] == '\n' || (content[i] == '\r' &&
                    (i + 1 == content.Length || content[i + 1] != '\n'))) lines++;
            if (lines > MaxLines) return "超出文字预览行数上限";
            return shape.Kind == TextShapeKind.Arc
                ? ArcTextScreenLayout.Unsupported(content, layout)
                : ExtendedTextScreenLayout.Unsupported(content, layout);
        }

        /// <summary>按明确的字体族和样式创建短生命周期屏幕字体。</summary>
        /// <param name="pixels">请求的 em 像素大小。</param>
        /// <param name="reason">字体不可用原因。</param>
        /// <returns>调用方拥有的字体；不可用时为空。</returns>
        private Font CreateFont(float pixels, out string reason)
        {
            var font = FontResourceManager.TryCreateScreenFont(_font, pixels, out var status);
            reason = status == FontResourceStatus.Available ? null : FontResourceManager.Describe(status);
            return font;
        }

        /// <summary>按当前横向对齐方式得到屏幕行左边位置。</summary>
        private double LeftOf(double anchor, double width)
        {
            if (_layout.Alignment == TextAlignment.Center) return anchor - width / 2;
            if (_layout.Alignment == TextAlignment.Right) return anchor - width;
            return anchor;
        }

        /// <summary>检查有限的保守屏幕坐标。</summary>
        private static bool Safe(double value) => !double.IsNaN(value) &&
            !double.IsInfinity(value) && Math.Abs(value) <= ScreenLimit;

        #endregion
    }
}
