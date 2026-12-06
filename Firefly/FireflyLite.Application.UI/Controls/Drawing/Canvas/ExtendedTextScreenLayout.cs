using System;
using System.Drawing;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 扩展文字的临时屏幕排版。仅在当前 Graphics 上测量和绘制字符串，
    /// 不公开排版坐标、字形轮廓或任何设备数据。
    /// </summary>
    internal static class ExtendedTextScreenLayout
    {
        #region 常量

        private const double Limit = 1000000;
        private const double MinStretch = 0.01;
        private const double MaxStretch = 100;

        #endregion

        #region 公共方法

        /// <summary>是否需要扩展屏幕排版，默认整行绘制保持原行为。</summary>
        internal static bool Required(TextLayoutSettings layout) =>
            layout.Arrangement == TextArrangement.Vertical ||
            layout.CharacterWidth.HasValue || layout.SpaceWidth.HasValue ||
            layout.SpacingMode != TextSpacingMode.FontDefault || layout.FixedTextLength.HasValue;

        /// <summary>校验扩展排版范围；不支持的组合不静默覆盖原参数。</summary>
        internal static string Unsupported(string content, TextLayoutSettings layout)
        {
            bool custom = layout.CharacterWidth.HasValue || layout.SpaceWidth.HasValue ||
                layout.SpacingMode != TextSpacingMode.FontDefault;
            if (layout.Arrangement == TextArrangement.Vertical &&
                (custom || layout.FixedTextLength.HasValue))
                return "竖排暂不支持自定义宽度、字距或定长";
            if (layout.FixedTextLength.HasValue && custom)
                return "定长暂不与自定义宽度或字距组合";
            if ((custom || layout.Arrangement == TextArrangement.Vertical) && !SimpleText(content))
                return "当前扩展排版仅支持基本拉丁字符及常用汉字";
            return null;
        }

        /// <summary>在调用方已设置为像素单位的上下文中绘制扩展文字。</summary>
        /// <param name="g">当前屏幕绘制上下文。</param>
        /// <param name="font">已验证的字体。</param>
        /// <param name="format">调用方持有的排版格式。</param>
        /// <param name="ink">显示画刷。</param>
        /// <param name="lines">归一化换行后的文本。</param>
        /// <param name="layout">不可变排版配置。</param>
        /// <param name="origin">屏幕参考位置。</param>
        /// <param name="scale">当前像素/mm 显示缩放。</param>
        /// <param name="reason">无法显示的原因。</param>
        /// <returns>绘制完成为 true，校验失败时未绘制任何文字。</returns>
        internal static bool TryDraw(Graphics g, Font font, StringFormat format, Brush ink,
            string[] lines, TextLayoutSettings layout, PointF origin, double scale, out string reason, CanvasRenderFrame frame = null)
        {
            reason = "扩展文字屏幕范围或比例无效";
            double height = font.GetHeight(g);
            double step = height + layout.LineSpacing * scale;
            if (!Safe(height) || height <= 0 || !Safe(step) || step <= 0) return false;

            // 1、仅在本次屏幕绘制调用中保留临时行或字符布局。
            var rows = new ScreenRow[lines.Length];
            for (int i = 0; i < lines.Length; i++)
            {
                var row = new ScreenRow();
                rows[i] = row;
                if (layout.Arrangement == TextArrangement.Vertical)
                {
                    row.Text = lines[i];
                    row.Width = height;
                    for (int j = 0; j < row.Text.Length; j++)
                        row.Width = Math.Max(row.Width, Measure(g, font, format, row.Text[j].ToString()));
                    row.Height = height * row.Text.Length;
                }
                else if (layout.FixedTextLength.HasValue)
                {
                    row.Text = lines[i];
                    double natural = Measure(g, font, format, row.Text);
                    row.Width = natural == 0 ? 0 : layout.FixedTextLength.Value * scale;
                    row.Stretch = natural == 0 ? 1 : row.Width / natural;
                    row.Height = height;
                    if (!StretchOk(row.Stretch)) return false;
                }
                else
                {
                    row.Text = lines[i];
                    row.Height = height;
                    row.Advances = new double[row.Text.Length];
                    row.Stretches = new double[row.Text.Length];
                    double sum = 0;
                    int count = 0;
                    for (int j = 0; j < row.Text.Length; j++)
                    {
                        double natural = Measure(g, font, format, row.Text[j].ToString());
                        if (!Safe(natural) || natural < 0) return false;
                        row.Advances[j] = natural;
                        if (row.Text[j] != ' ') { sum += natural; count++; }
                    }
                    double stretch = layout.CharacterWidth.HasValue && count > 0
                        ? layout.CharacterWidth.Value * scale / (sum / count) : 1;
                    if (!StretchOk(stretch)) return false;
                    double cursor = 0;
                    for (int j = 0; j < row.Text.Length; j++)
                    {
                        bool space = row.Text[j] == ' ';
                        row.Stretches[j] = space ? 1 : stretch;
                        double natural = row.Advances[j] * row.Stretches[j];
                        double width = space && layout.SpaceWidth.HasValue ? layout.SpaceWidth.Value * scale : natural;
                        double advance = layout.SpacingMode == TextSpacingMode.FixedAdvance &&
                            !(space && layout.SpaceWidth.HasValue) ? layout.CharacterSpacing * scale : width;
                        if (j < row.Text.Length - 1 && layout.SpacingMode == TextSpacingMode.ExtraGap)
                            advance += layout.CharacterSpacing * scale;
                        if (!Safe(width) || !Safe(advance) || advance < 0 ||
                            !Safe(cursor + width) || !Safe(cursor + advance))
                        {
                            reason = "自定义字距导致负前进距离或显示范围过大";
                            return false;
                        }
                        row.Width = Math.Max(row.Width, cursor + width);
                        cursor += advance;
                        row.Advances[j] = advance;
                    }
                }
                if (!Safe(row.Width) || !Safe(row.Height)) return false;
            }

            // 2、整批校验显示范围。竖排按输入行分列，列从左向右，字符保持直立。
            double totalWidth = 0;
            if (layout.Arrangement == TextArrangement.Vertical)
            {
                for (int i = 0; i < rows.Length; i++)
                    totalWidth += rows[i].Width + (i == 0 ? 0 : layout.LineSpacing * scale);
                if (!Safe(totalWidth)) return false;
            }
            double column = Left(origin.X, totalWidth, layout.Alignment);
            for (int i = 0; i < rows.Length; i++)
            {
                var row = rows[i];
                row.X = layout.Arrangement == TextArrangement.Vertical ? column :
                    Left(origin.X, row.Width, layout.Alignment);
                row.Y = layout.Arrangement == TextArrangement.Vertical ? origin.Y : origin.Y + i * step;
                if (!Safe(row.X) || !Safe(row.X + row.Width) ||
                    !Safe(row.Y) || !Safe(row.Y + row.Height)) return false;
                column += row.Width + layout.LineSpacing * scale;
            }

            // 3、只向屏幕绘制字符串。临时排版数据随当前调用释放。
            foreach (var row in rows)
            {
                if (layout.Arrangement == TextArrangement.Vertical)
                {
                    for (int j = 0; j < row.Text.Length; j++)
                    {
                        string ch = row.Text[j].ToString();
                        double w = Measure(g, font, format, ch);
                        Paint(g,font,format,ink,ch,row.X+(row.Width-w)/2,row.Y+j*height,1,frame);
                    }
                }
                else if (layout.FixedTextLength.HasValue)
                    Paint(g,font,format,ink,row.Text,row.X,row.Y,row.Stretch,frame);
                else
                {
                    double x = row.X;
                    for (int j = 0; j < row.Text.Length; j++)
                    {
                        if (row.Text[j] != ' ')
                            Paint(g,font,format,ink,row.Text[j].ToString(),x,row.Y,row.Stretches[j],frame);
                        x += row.Advances[j];
                    }
                }
            }
            reason = null;
            return true;
        }

        #endregion

        #region 私有方法

        /// <summary>只拆分基本拉丁可打印字符、基本汉字和换行，避免破坏复杂文字簇。</summary>
        private static bool SimpleText(string text)
        {
            foreach (char c in text)
                if (!(c == '\r' || c == '\n' || (c >= ' ' && c <= '~') ||
                    (c >= '\u4e00' && c <= '\u9fff'))) return false;
            return true;
        }

        private static double Measure(Graphics g, Font font, StringFormat format, string text) =>
            text.Length == 0 ? 0 : g.MeasureString(text,font,new SizeF((float)Limit,(float)Limit),format).Width;

        /// <summary>局部屏幕横向拉伸，绘制完成后恢复 Graphics 状态。</summary>
        private static void Paint(Graphics g, Font font, StringFormat format, Brush ink,
            string text, double x, double y, double stretch, CanvasRenderFrame frame)
        {
            if (string.IsNullOrWhiteSpace(text)) return;
            var state = g.Save();
            try
            {
                g.TranslateTransform((float)x,(float)y);
                g.ScaleTransform((float)stretch,1);
                g.DrawString(text,font,ink,PointF.Empty,format);
                frame?.RecordTransformedBounds(g,new RectangleF(0,0,(float)Measure(g,font,format,text),font.GetHeight(g)));
            }
            finally { g.Restore(state); }
        }

        private static double Left(double x,double width,TextAlignment alignment) =>
            alignment == TextAlignment.Center ? x-width/2 :
            alignment == TextAlignment.Right ? x-width : x;

        private static bool Safe(double value) => !double.IsNaN(value) &&
            !double.IsInfinity(value) && Math.Abs(value) <= Limit;

        private static bool StretchOk(double value) => Safe(value) && value >= MinStretch && value <= MaxStretch;

        /// <summary>仅在当前绘制调用使用的私有临时屏幕行，不作为业务数据。</summary>
        private sealed class ScreenRow
        {
            internal string Text;
            internal double X, Y, Width, Height;
            internal double Stretch = 1;
            internal double[] Advances, Stretches;
        }

        #endregion
    }
}
