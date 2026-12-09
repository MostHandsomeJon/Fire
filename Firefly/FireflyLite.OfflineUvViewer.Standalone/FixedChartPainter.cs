using System;
using System.Drawing;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>固定立方体的共享棋盘显示样式，仅用于普通屏幕图形演示。</summary>
    internal static class FixedChartPainter
    {
        #region 颜色

        /// <summary>取得固定区域的主题颜色，深浅两色用于棋盘区分。</summary>
        /// <param name="chart">内置区域编号 0 至 5。</param>
        /// <param name="dark">是否为深色方格。</param>
        /// <returns>当前方格的显示颜色。</returns>
        internal static Color GetColor(int chart, bool dark)
        {
            Color color;
            switch (chart)
            {
                case 0: color = FireflyTheme.SelectionBack; break;
                case 1: color = FireflyTheme.ReferenceAxisY; break;
                case 2: color = FireflyTheme.ReferenceAxisX; break;
                case 3: color = FireflyTheme.ReferenceGridLabel; break;
                case 4: color = FireflyTheme.ReferenceHintText; break;
                case 5: color = FireflyTheme.TabAccent; break;
                default: throw new ArgumentOutOfRangeException(nameof(chart));
            }

            // 深色格与画布背景混合，仍保留区域本身的色相。
            if (!dark) return color;
            Color background = FireflyTheme.ReferenceCanvasBack;
            return Color.FromArgb((color.R + background.R) / 2,
                (color.G + background.G) / 2, (color.B + background.B) / 2);
        }

        #endregion

        #region 固定棋盘绘制

        /// <summary>在固定示例的屏幕平行四边形内绘制四乘四棋盘。</summary>
        /// <param name="graphics">宿主拥有的绘图对象。</param>
        /// <param name="chart">固定区域编号。</param>
        /// <param name="a">屏幕四边形首角。</param>
        /// <param name="b">与首角相邻的第二角。</param>
        /// <param name="d">与首角相邻的第四角。</param>
        internal static void Draw(Graphics graphics, int chart, PointF a, PointF b, PointF d)
        {
            // 只对固定屏幕四边形进行等分显示，无输入模型或反向坐标计算。
            using (var light = new SolidBrush(GetColor(chart, false)))
            using (var dark = new SolidBrush(GetColor(chart, true)))
            {
                for (int row = 0; row < 4; row++)
                    for (int column = 0; column < 4; column++)
                    {
                        float u = column / 4f, v = row / 4f;
                        var polygon = new[] { ScreenPoint(a, b, d, u, v),
                            ScreenPoint(a, b, d, u + .25f, v),
                            ScreenPoint(a, b, d, u + .25f, v + .25f),
                            ScreenPoint(a, b, d, u, v + .25f) };
                        graphics.FillPolygon((row + column) % 2 == 0 ? light : dark, polygon);
                    }
            }
        }

        /// <summary>计算固定屏幕四边形中的普通绘制点。</summary>
        /// <param name="a">首角。</param>
        /// <param name="b">第二角。</param>
        /// <param name="d">第四角。</param>
        /// <param name="u">屏幕横向比例。</param>
        /// <param name="v">屏幕纵向比例。</param>
        /// <returns>仅用于绘图的屏幕坐标。</returns>
        private static PointF ScreenPoint(PointF a, PointF b, PointF d, float u, float v)
        {
            return new PointF(a.X + (b.X - a.X) * u + (d.X - a.X) * v,
                a.Y + (b.Y - a.Y) * u + (d.Y - a.Y) * v);
        }

        #endregion
    }
}
