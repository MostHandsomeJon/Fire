using System;
using System.Drawing;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 圆弧文字的独立屏幕外观预览，仅在 GDI+ 上绘制字符。
    /// 不提取字形、不公开派生坐标、不产生可复用路径或设备数据。
    /// </summary>
    internal static class ArcTextScreenLayout
    {
        #region 常量

        /// <summary>限制屏幕绘图范围，避免极端缩放。</summary>
        private const double Limit = 1000000;

        /// <summary>限制独立字符显示的资源开销。</summary>
        private const int MaxCharacters = 512;

        #endregion

        #region 公共方法

        /// <summary>本阶段只支持单行直立字符、自然字距的圆弧外观。</summary>
        /// <param name="content">固定文字或离线变量示例。</param>
        /// <param name="layout">不可变文字排版配置。</param>
        /// <returns>不支持原因；可尝试显示时为空。</returns>
        internal static string Unsupported(string content, TextLayoutSettings layout)
        {
            if (layout.Arrangement != TextArrangement.Horizontal ||
                layout.CharacterWidth.HasValue || layout.SpaceWidth.HasValue ||
                layout.FixedTextLength.HasValue || layout.SpacingMode != TextSpacingMode.FontDefault ||
                layout.SlantAngle != 0 || layout.LineSpacing != 0)
                return "圆弧预览暂仅支持普通横排与自然字距";
            if (content.Length > MaxCharacters) return "超出圆弧文字预览长度上限";
            foreach (char c in content)
                if (!((c >= ' ' && c <= '~') || (c >= '\u4e00' && c <= '\u9fff')))
                    return "圆弧预览暂仅支持单行基本拉丁字符和基本汉字";
            return null;
        }

        /// <summary>使用当前像素上下文显示圆弧文字外观。</summary>
        /// <param name="g">调用方持有的绘图上下文。</param>
        /// <param name="font">已确认的屏幕字体。</param>
        /// <param name="format">共享字符串绘制格式。</param>
        /// <param name="ink">显示画刷。</param>
        /// <param name="content">单行文字内容。</param>
        /// <param name="layout">屏幕排版配置。</param>
        /// <param name="arc">圆弧外观配置。</param>
        /// <param name="center">屏幕参考圆中心。</param>
        /// <param name="scale">当前显示缩放。</param>
        /// <param name="reason">无法显示的原因。</param>
        /// <returns>已完成屏幕显示为 true。</returns>
        internal static bool TryDraw(Graphics g, Font font, StringFormat format, Brush ink,
            string content, TextLayoutSettings layout, ArcTextSettings arc, PointF center,
            double scale, out string reason, CanvasRenderFrame frame = null)
        {
            reason = Unsupported(content, layout);
            if (reason != null) return false;

            // 1、仅按屏幕字体度量及参考圆大小决定预览是否可读。
            double radius = arc.Diameter * scale / 2;
            double height = font.GetHeight(g);
            if (!Safe(radius) || !Safe(height) || radius < 2 || height <= 0 ||
                !Safe(Math.Abs(center.X) + radius + height) ||
                !Safe(Math.Abs(center.Y) + radius + height))
            {
                reason = "圆弧预览屏幕范围无效";
                return false;
            }

            // 2、反序只影响显示字符串，不改动正式原稿。
            var chars = content.ToCharArray();
            if (arc.ReverseOrder) Array.Reverse(chars);
            var widths = new double[chars.Length];
            double total = 0;
            for (int i = 0; i < chars.Length; i++)
            {
                widths[i] = g.MeasureString(chars[i].ToString(), font,
                    new SizeF((float)Limit, (float)Limit), format).Width;
                if (!Safe(widths[i]) || widths[i] < 0 ||
                    (chars[i] != ' ' && widths[i] <= 0))
                {
                    reason = "圆弧文字字体度量不可用";
                    return false;
                }
                total += widths[i];
            }

            // 3、仅检查屏幕排版角度，不压缩或截断原稿。
            double span = total / radius * 180 / Math.PI;
            if (!Safe(span) || span > (arc.AngleLimit ?? 360) + 1e-8)
            {
                reason = "文字超出圆弧预览角度限制";
                return false;
            }
            // 屏幕约定：参考点为圆心，0 度向右，90 度向上；
            // 左/中/右对齐分别将整段文字起始/中心/结束对齐基准角。
            // 仅为当前屏幕布局，不定义业务或加工坐标。
            double angle = -arc.ReferenceAngle;
            if (layout.Alignment == TextAlignment.Center) angle -= span / 2;
            else if (layout.Alignment == TextAlignment.Right) angle -= span;

            // 4、逐字符局部绘制，绘图变换仅在本调用中有效。
            for (int i = 0; i < chars.Length; i++)
            {
                double half = widths[i] / radius * 90 / Math.PI;
                angle += half;
                if (chars[i] != ' ')
                {
                    var state = g.Save();
                    try
                    {
                        g.TranslateTransform(center.X, center.Y);
                        g.RotateTransform((float)(angle + 90));
                        g.TranslateTransform(0, (float)-radius);
                        if (arc.FlipVertical) g.ScaleTransform(1, -1);
                        g.DrawString(chars[i].ToString(), font, ink,
                            new PointF((float)-widths[i]/2, (float)-height), format);
                        frame?.RecordTransformedBounds(g,new RectangleF((float)-widths[i]/2,(float)-height,(float)widths[i],(float)height));
                    }
                    finally { g.Restore(state); }
                }
                angle += half;
            }
            reason = null;
            return true;
        }

        #endregion

        /// <summary>检查屏幕数值有限且在保守范围内。</summary>
        private static bool Safe(double value) => !double.IsNaN(value) &&
            !double.IsInfinity(value) && Math.Abs(value) <= Limit;
    }
}
