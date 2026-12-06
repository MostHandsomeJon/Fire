using System;

namespace FireflyLite.Geometry
{
    /// <summary>
    /// 通用三维参数射线，用于离线图形数学表达。
    /// 方向保留输入长度，不隐式单位化；参数不是固定物理距离。
    /// </summary>
    public readonly struct Ray3
    {
        #region 字段与属性

        /// <summary>射线原点。</summary>
        public Vec3 Origin { get; }

        /// <summary>非零方向向量。</summary>
        public Vec3 Direction { get; }

        /// <summary>原点和方向是否合法；默认结构体无效。</summary>
        public bool IsValid => Origin.IsFinite && Direction.IsFinite && Direction != Vec3.Zero;

        #endregion

        #region 构造函数

        /// <summary>建立通用参数射线。</summary>
        /// <param name="origin">有限原点。</param>
        /// <param name="direction">有限非零方向。</param>
        /// <exception cref="ArgumentException">输入非法。</exception>
        public Ray3(Vec3 origin, Vec3 direction)
        {
            if (!origin.IsFinite || !direction.IsFinite || direction == Vec3.Zero)
            {
                throw new ArgumentException("射线需要有限原点和非零有限方向。");
            }

            Origin = origin;
            Direction = direction;
        }

        #endregion

        #region 公共方法

        /// <summary>计算非负参数对应的几何点。</summary>
        /// <param name="t">有限非负参数。</param>
        /// <returns>有限三维点。</returns>
        /// <exception cref="ArgumentOutOfRangeException">参数非法。</exception>
        /// <exception cref="InvalidOperationException">默认射线无效。</exception>
        /// <exception cref="OverflowException">结果超出有限数值范围。</exception>
        public Vec3 PointAt(double t)
        {
            // 1、默认结构体也可能被创建，使用前必须检查。
            if (!IsValid)
            {
                throw new InvalidOperationException("射线无效。");
            }

            if (double.IsNaN(t) || double.IsInfinity(t) || t < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(t));
            }

            // 2、拒绝不能表示的结果，避免污染离线显示数据。
            Vec3 point = Origin + Direction * t;
            if (!point.IsFinite)
            {
                throw new OverflowException("射线点超出有限数值范围。");
            }

            return point;
        }

        #endregion
    }
}
