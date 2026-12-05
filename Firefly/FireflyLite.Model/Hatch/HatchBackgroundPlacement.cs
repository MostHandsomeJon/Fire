using System;

namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 背景局部变换的纯计算：应用变换、按目标对齐（适配、居中）、包围盒重叠预检查。
    /// 只处理包围盒数值，不接触曲线的几何内容，也不修改工程对象。
    /// 变换定义：先以源包围盒左下角为基准缩放，再平移；
    /// 因此 Apply(源, PlaceAt(源, 目标)) 的结果就是目标包围盒。
    /// </summary>
    public static class HatchBackgroundPlacement
    {
        /// <summary>
        /// 包围盒交叠的最小宽高（mm）。小于它的交叠视为只在边或点上接触，不算重叠。
        /// </summary>
        public const double OverlapTolerance = 0.001;

        /// <summary>
        /// 变换是否有效：偏移为有限数值，缩放为大于 0 的有限数值。
        /// </summary>
        /// <param name="placement">要检查的变换。</param>
        public static bool IsValid(HatchBackgroundSource placement)
        {
            // 1、空值无效。
            if (placement == null)
            {
                return false;
            }

            // 2、逐项检查有限性与缩放下限。
            return IsFinite(placement.OffsetX)
                && IsFinite(placement.OffsetY)
                && IsFinite(placement.ScaleX) && placement.ScaleX > 0
                && IsFinite(placement.ScaleY) && placement.ScaleY > 0;
        }

        /// <summary>
        /// 把变换应用到源包围盒上，得到背景实例的包围盒。
        /// </summary>
        /// <param name="source">工程中背景曲线的包围盒。</param>
        /// <param name="placement">本次填充的变换。</param>
        public static HatchBounds Apply(HatchBounds source, HatchBackgroundSource placement)
        {
            // 1、变换必须有效。
            if (!IsValid(placement))
            {
                throw new ArgumentException("背景变换无效。", "placement");
            }

            // 2、以左下角为基准缩放，再平移。
            return new HatchBounds(
                source.X + placement.OffsetX,
                source.Y + placement.OffsetY,
                source.Width * placement.ScaleX,
                source.Height * placement.ScaleY);
        }

        /// <summary>
        /// 生成一个变换，使源包围盒经变换后恰好等于期望的包围盒。
        /// 源和期望的包围盒都必须有正宽高。
        /// </summary>
        /// <param name="sourceId">背景曲线对象的 ID。</param>
        /// <param name="source">工程中背景曲线的包围盒。</param>
        /// <param name="desired">期望的背景实例包围盒。</param>
        public static HatchBackgroundSource PlaceAt(Guid sourceId, HatchBounds source, HatchBounds desired)
        {
            // 1、源包围盒必须有面积，否则无法算出缩放倍数。
            if (!(source.Width > 0) || !(source.Height > 0))
            {
                throw new ArgumentException("背景曲线的包围盒没有面积，无法缩放。", "source");
            }

            // 2、期望包围盒也必须有面积。
            if (!(desired.Width > 0) || !(desired.Height > 0))
            {
                throw new ArgumentException("期望的包围盒宽高必须大于 0。", "desired");
            }

            // 3、缩放倍数 = 期望尺寸 / 源尺寸；偏移 = 期望左下角 - 源左下角。
            HatchBackgroundSource placement = new HatchBackgroundSource(sourceId);
            placement.ScaleX = desired.Width / source.Width;
            placement.ScaleY = desired.Height / source.Height;
            placement.OffsetX = desired.X - source.X;
            placement.OffsetY = desired.Y - source.Y;
            return placement;
        }

        /// <summary>
        /// 生成恒等变换：不偏移、不缩放。
        /// </summary>
        /// <param name="sourceId">背景曲线对象的 ID。</param>
        public static HatchBackgroundSource Identity(Guid sourceId)
        {
            return new HatchBackgroundSource(sourceId);
        }

        /// <summary>
        /// 居中：保持背景实例当前的尺寸，只移动使其中心对准目标中心。
        /// </summary>
        /// <param name="sourceId">背景曲线对象的 ID。</param>
        /// <param name="source">工程中背景曲线的包围盒。</param>
        /// <param name="current">背景实例当前的包围盒（已应用变换）。</param>
        /// <param name="target">被填充对象的包围盒。</param>
        public static HatchBackgroundSource Center(Guid sourceId, HatchBounds source, HatchBounds current, HatchBounds target)
        {
            // 1、保持当前尺寸，左下角 = 目标中心 - 半宽高。
            HatchBounds desired = new HatchBounds(
                target.CenterX - current.Width / 2,
                target.CenterY - current.Height / 2,
                current.Width,
                current.Height);

            // 2、交给 PlaceAt 换算变换。
            return PlaceAt(sourceId, source, desired);
        }

        /// <summary>
        /// 适配目标：背景实例的包围盒与目标包围盒完全重合（位置和尺寸都对齐）。
        /// </summary>
        /// <param name="sourceId">背景曲线对象的 ID。</param>
        /// <param name="source">工程中背景曲线的包围盒。</param>
        /// <param name="target">被填充对象的包围盒。</param>
        public static HatchBackgroundSource Fit(Guid sourceId, HatchBounds source, HatchBounds target)
        {
            // 1、目标包围盒即期望结果。
            return PlaceAt(sourceId, source, target);
        }

        /// <summary>
        /// 判断背景实例与目标的包围盒关系。要求两个方向的交叠都大于 <see cref="OverlapTolerance"/>，
        /// 只在边或点上接触不算重叠。
        /// </summary>
        /// <param name="current">背景实例的包围盒（已应用变换）。</param>
        /// <param name="target">被填充对象的包围盒。</param>
        public static HatchBoundsRelation Relate(HatchBounds current, HatchBounds target)
        {
            // 1、计算两个方向的交叠宽高，负值表示不相交。
            double overlapWidth = Math.Min(current.Right, target.Right) - Math.Max(current.X, target.X);
            double overlapHeight = Math.Min(current.Top, target.Top) - Math.Max(current.Y, target.Y);

            // 2、两个方向都有正面积交叠才算可能重叠。
            if (overlapWidth > OverlapTolerance && overlapHeight > OverlapTolerance)
            {
                return HatchBoundsRelation.PossiblyOverlapping;
            }

            return HatchBoundsRelation.NoOverlap;
        }

        /// <summary>
        /// 是否为有限数值。
        /// </summary>
        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
