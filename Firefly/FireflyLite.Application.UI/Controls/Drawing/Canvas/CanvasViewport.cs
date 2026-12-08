using System;
using System.Drawing;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>离线二维视图变换；单位为 mm，X 向右、Y 向上。仅用于屏幕显示。</summary>
    public sealed class CanvasViewport
    {
        #region 字段与属性

        /// <summary>最小屏幕缩放（像素/mm）。</summary>
        public const double MinimumScale = 0.0001;
        /// <summary>最大屏幕缩放（像素/mm）。</summary>
        public const double MaximumScale = 1000;
        /// <summary>当前屏幕缩放。</summary>
        public double Scale { get; private set; } = 5;
        /// <summary>视图中心世界 X。</summary>
        public double CenterX { get; private set; }
        /// <summary>视图中心世界 Y。</summary>
        public double CenterY { get; private set; }

        #endregion

        #region 公共方法

        /// <summary>设定有限视图中心及合法缩放，失败不改变旧状态。</summary>
        public void Set(double x, double y, double scale)
        {
            if (!Finite(x) || !Finite(y) || Math.Abs(x) > 1e8 || Math.Abs(y) > 1e8 ||
                !Finite(scale) || scale < MinimumScale || scale > MaximumScale)
                throw new ArgumentOutOfRangeException(nameof(scale), "视图超出允许范围。");
            CenterX = x; CenterY = y; Scale = scale;
        }

        /// <summary>世界坐标映射至屏幕坐标；不改变原稿坐标。</summary>
        public PointF ToScreen(double x, double y, Size size)
        {
            return new PointF((float)(size.Width / 2.0 + (x - CenterX) * Scale),
                (float)(size.Height / 2.0 - (y - CenterY) * Scale));
        }

        /// <summary>屏幕坐标反算；不限制为模型可编辑坐标范围。</summary>
        public void ToWorld(PointF screen, Size size, out double x, out double y)
        {
            x = CenterX + (screen.X - size.Width / 2.0) / Scale;
            y = CenterY - (screen.Y - size.Height / 2.0) / Scale;
        }

        /// <summary>以像素位移平移视图，内容与鼠标同向移动。</summary>
        public void Pan(double dx, double dy) => Set(CenterX - dx / Scale, CenterY + dy / Scale, Scale);

        /// <summary>围绕屏幕指定点缩放，保持该点下的世界坐标不变。</summary>
        public void Zoom(double factor, PointF pivot, Size size)
        {
            if (!Finite(factor) || factor <= 0) throw new ArgumentOutOfRangeException(nameof(factor));
            ToWorld(pivot, size, out double x, out double y);
            double next = Math.Max(MinimumScale, Math.Min(MaximumScale, Scale * factor));
            // 到达缩放边界时保持完整旧状态，避免重复滚动引起浮点中心漂移。
            if(next==Scale)return;
            Set(x - (pivot.X - size.Width / 2.0) / next,
                y + (pivot.Y - size.Height / 2.0) / next, next);
        }

        /// <summary>根据参考边界适配视图；空范围由调用方处理，点范围保留默认可读比例。</summary>
        public void Fit(double minX, double minY, double maxX, double maxY, Size size)
        {
            if (!Finite(minX) || !Finite(minY) || !Finite(maxX) || !Finite(maxY) ||
                maxX < minX || maxY < minY || size.Width <= 0 || size.Height <= 0)
                throw new ArgumentException("视图适配范围无效。");
            double width = maxX - minX, height = maxY - minY;
            // 正常视口保留原 40px 单侧留白；极窄视口按比例缩减，避免只剩 1px 可用范围。
            double sx = Math.Max(1, size.Width - Math.Min(80, size.Width/2.0)) / Math.Max(1, width);
            double sy = Math.Max(1, size.Height - Math.Min(80, size.Height/2.0)) / Math.Max(1, height);
            double scale = width == 0 && height == 0 ? 5 : Math.Min(sx, sy);
            Set(minX + width / 2, minY + height / 2, Math.Max(MinimumScale, Math.Min(MaximumScale, scale)));
        }

        /// <summary>选择 1/2/5 × 10^n 的网格间距，限制屏幕线密度。</summary>
        public double GridStep()
        {
            double target = 65 / Scale;
            double unit = Math.Pow(10, Math.Floor(Math.Log10(target)));
            double value = target / unit;
            return unit * (value <= 1 ? 1 : value <= 2 ? 2 : value <= 5 ? 5 : 10);
        }

        /// <summary>返回可选辅助网格间距；屏幕线间距不足时不绘制辅助线。</summary>
        /// <returns>五等分间距，或 0 表示当前缩放不适合显示辅助网格。</returns>
        public double MinorGridStep()
        {
            // 主网格保持原 1/2/5 级数，辅助线不改变主刻度和视图状态。
            double step=GridStep()/5.0;
            return step*Scale>=12.0?step:0.0;
        }

        #endregion

        private static bool Finite(double n) => !double.IsNaN(n) && !double.IsInfinity(n);
    }
}
