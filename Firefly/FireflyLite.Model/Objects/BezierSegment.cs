using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>不可变的三次贝塞尔段，仅保存离线图形控制点。</summary>
    public readonly struct BezierSegment
    {
        #region 字段与属性

        /// <summary>起点。</summary>
        public PlanarPoint P0 { get; }

        /// <summary>第一控制点。</summary>
        public PlanarPoint P1 { get; }

        /// <summary>第二控制点。</summary>
        public PlanarPoint P2 { get; }

        /// <summary>终点。</summary>
        public PlanarPoint P3 { get; }

        /// <summary>排除全部控制点重合的常量段，包括默认结构体。</summary>
        public bool IsValid => !(P0.Equals(P1) && P0.Equals(P2) && P0.Equals(P3));

        #endregion

        #region 构造函数

        /// <summary>构造一段非恒定曲线。</summary>
        /// <param name="p0">起点。</param>
        /// <param name="p1">第一控制点。</param>
        /// <param name="p2">第二控制点。</param>
        /// <param name="p3">终点。</param>
        public BezierSegment(PlanarPoint p0, PlanarPoint p1, PlanarPoint p2, PlanarPoint p3)
        {
            if (p0.Equals(p1) && p0.Equals(p2) && p0.Equals(p3))
            {
                throw new ArgumentException("曲线控制点不能全部相同。");
            }

            P0 = p0;
            P1 = p1;
            P2 = p2;
            P3 = p3;
        }

        #endregion
    }
}
