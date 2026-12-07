using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 不可变二维屏幕预览仿射变换。采用 Y 向上的编辑坐标和列向量约定。
    /// 仅供离线显示原型使用，不修改图元原稿，也不定义设备变换。
    /// </summary>
    public sealed class PreviewTransform2D
    {
        #region 字段与属性

        /// <summary>第一行第一列。</summary>
        public double M11 { get; }
        /// <summary>第一行第二列。</summary>
        public double M12 { get; }
        /// <summary>第二行第一列。</summary>
        public double M21 { get; }
        /// <summary>第二行第二列。</summary>
        public double M22 { get; }
        /// <summary>X 方向平移。</summary>
        public double OffsetX { get; }
        /// <summary>Y 方向平移。</summary>
        public double OffsetY { get; }

        /// <summary>不改变预览坐标的单位变换。</summary>
        public static PreviewTransform2D Identity { get; } = new PreviewTransform2D(1, 0, 0, 1, 0, 0);

        #endregion

        #region 构造函数

        /// <summary>建立有限且非奇异的显示变换。</summary>
        /// <param name="a">第一行第一列。</param>
        /// <param name="b">第一行第二列。</param>
        /// <param name="c">第二行第一列。</param>
        /// <param name="d">第二行第二列。</param>
        /// <param name="x">X 平移。</param>
        /// <param name="y">Y 平移。</param>
        private PreviewTransform2D(double a, double b, double c, double d, double x, double y)
        {
            // 1、拒绝非有限矩阵或发生数值退化的组合。
            double determinant = a * d - b * c;
            if (!Finite(a) || !Finite(b) || !Finite(c) || !Finite(d) ||
                !Finite(x) || !Finite(y) || !Finite(determinant) || determinant == 0)
            {
                throw new ArgumentException("预览变换无效或发生数值退化。");
            }

            // 2、全部有效后发布不可变实例。
            M11 = a;
            M12 = b;
            M21 = c;
            M22 = d;
            OffsetX = x;
            OffsetY = y;
        }

        #endregion

        #region 公共方法

        /// <summary>构造相对移动的显示变换。</summary>
        /// <param name="dx">横向位移。</param>
        /// <param name="dy">纵向位移。</param>
        /// <returns>独立变换。</returns>
        public static PreviewTransform2D Move(double dx, double dy)
        {
            ObjectCoordinateRules.Check(dx, nameof(dx));
            ObjectCoordinateRules.Check(dy, nameof(dy));
            return new PreviewTransform2D(1, 0, 0, 1, dx, dy);
        }

        /// <summary>围绕显示参考点逆时针旋转，角度单位为度。</summary>
        /// <param name="degrees">旋转角。</param>
        /// <param name="pivot">固定参考点。</param>
        /// <returns>独立变换。</returns>
        public static PreviewTransform2D Rotate(double degrees, PlanarPoint pivot)
        {
            double radians = PlanarAngleRules.Normalize(degrees) * Math.PI / 180;
            double c = Math.Cos(radians);
            double s = Math.Sin(radians);
            return Around(c, -s, s, c, pivot);
        }

        /// <summary>按百分比缩放屏幕预览；负值不作为镜像的替代。</summary>
        /// <param name="percentX">X 方向正百分比。</param>
        /// <param name="percentY">Y 方向正百分比。</param>
        /// <param name="pivot">固定参考点。</param>
        /// <returns>独立变换。</returns>
        public static PreviewTransform2D Scale(double percentX, double percentY, PlanarPoint pivot)
        {
            CheckPercent(percentX, nameof(percentX));
            CheckPercent(percentY, nameof(percentY));
            return Around(percentX / 100, 0, 0, percentY / 100, pivot);
        }

        /// <summary>围绕参考点所在的竖直或水平轴翻转显示。</summary>
        /// <param name="flipLeftRight">为 true 时左右翻转，否则上下翻转。</param>
        /// <param name="pivot">固定参考点。</param>
        /// <returns>独立变换。</returns>
        public static PreviewTransform2D Mirror(bool flipLeftRight, PlanarPoint pivot)
        {
            return Around(flipLeftRight ? -1 : 1, 0, 0, flipLeftRight ? 1 : -1, pivot);
        }

        /// <summary>沿 X 或 Y 倾斜屏幕预览，避开正切奇点。</summary>
        /// <param name="alongX">为 true 时沿 X，否则沿 Y。</param>
        /// <param name="degrees">角度，严格位于 -89 到 89 度之间（本模块预览限制）。</param>
        /// <param name="pivot">固定参考点。</param>
        /// <returns>独立变换。</returns>
        public static PreviewTransform2D Skew(bool alongX, double degrees, PlanarPoint pivot)
        {
            if (!Finite(degrees) || degrees <= -89 || degrees >= 89)
            {
                throw new ArgumentOutOfRangeException(nameof(degrees));
            }

            double k = Math.Tan(degrees * Math.PI / 180);
            return Around(1, alongX ? k : 0, alongX ? 0 : k, 1, pivot);
        }

        /// <summary>顺序组合：先应用当前变换，再应用 next，不隐式交换顺序。</summary>
        /// <param name="next">后执行的显示变换。</param>
        /// <returns>新的组合变换。</returns>
        public PreviewTransform2D Then(PreviewTransform2D next)
        {
            if (next == null)
            {
                throw new ArgumentNullException(nameof(next));
            }

            return new PreviewTransform2D(
                next.M11 * M11 + next.M12 * M21,
                next.M11 * M12 + next.M12 * M22,
                next.M21 * M11 + next.M22 * M21,
                next.M21 * M12 + next.M22 * M22,
                next.M11 * OffsetX + next.M12 * OffsetY + next.OffsetX,
                next.M21 * OffsetX + next.M22 * OffsetY + next.OffsetY);
        }

        /// <summary>映射一个离线预览参考坐标，超出编辑输入范围时拒绝。</summary>
        /// <param name="point">原始预览坐标。</param>
        /// <returns>显示坐标。</returns>
        public PlanarPoint Map(PlanarPoint point)
        {
            return new PlanarPoint(M11 * point.X + M12 * point.Y + OffsetX,
                M21 * point.X + M22 * point.Y + OffsetY);
        }

        #endregion

        #region 私有方法

        /// <summary>将线性变换放置在指定参考点，参考点保持不动。</summary>
        /// <param name="a">第一行第一列。</param>
        /// <param name="b">第一行第二列。</param>
        /// <param name="c">第二行第一列。</param>
        /// <param name="d">第二行第二列。</param>
        /// <param name="p">参考点。</param>
        /// <returns>显示变换。</returns>
        private static PreviewTransform2D Around(double a, double b, double c, double d, PlanarPoint p)
        {
            return new PreviewTransform2D(a, b, c, d,
                p.X - a * p.X - b * p.Y, p.Y - c * p.X - d * p.Y);
        }

        /// <summary>校验有限值。</summary>
        /// <param name="value">待检查值。</param>
        /// <returns>有限时为 true。</returns>
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        /// <summary>限制正缩放百分比，仅用于离线预览输入。</summary>
        /// <param name="value">百分比。</param>
        /// <param name="name">参数名。</param>
        private static void CheckPercent(double value, string name)
        {
            if (!Finite(value) || value < 0.01 || value > 100000)
            {
                throw new ArgumentOutOfRangeException(name);
            }
        }

        #endregion
    }
}
