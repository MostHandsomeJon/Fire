using System;

namespace FireflyLite.Geometry
{
    /// <summary>
    /// 不可变轴对齐包围盒，用于离线图形边界、显示范围与数据检查。
    /// 默认结构体表示空盒；单点和零厚度盒都是有效盒。
    /// </summary>
    public readonly struct Aabb3
    {
        #region 字段与属性

        /// <summary>区分空盒和位于原点的单点盒。</summary>
        private readonly bool _hasBounds;

        /// <summary>最小角点；空盒时为默认向量，不可作为实际边界使用。</summary>
        public Vec3 Min { get; }

        /// <summary>最大角点；空盒时为默认向量。</summary>
        public Vec3 Max { get; }

        /// <summary>空包围盒，等同于 default(Aabb3)。</summary>
        public static Aabb3 Empty => default(Aabb3);

        /// <summary>是否包含有效边界。</summary>
        public bool IsValid => _hasBounds;

        /// <summary>盒中心。空盒时抛出异常，不返回虚假坐标。</summary>
        public Vec3 Center
        {
            get
            {
                EnsureValid();
                // 分别乘以 0.5，避免同号大数直接相加造成溢出。
                return Min * 0.5 + Max * 0.5;
            }
        }

        /// <summary>三个轴的全尺寸。极端范围可能超出 double 表示能力。</summary>
        public Vec3 Extent
        {
            get
            {
                EnsureValid();
                return Max - Min;
            }
        }

        #endregion

        #region 构造函数

        /// <summary>创建有限且有序的包围盒。</summary>
        /// <param name="min">最小角点。</param>
        /// <param name="max">最大角点。</param>
        /// <exception cref="ArgumentException">角点非有限或任一轴顺序颠倒。</exception>
        public Aabb3(Vec3 min, Vec3 max)
        {
            // 1、先验证完整边界，禁止无效值进入有效包围盒。
            if (!min.IsFinite || !max.IsFinite || min.X > max.X || min.Y > max.Y || min.Z > max.Z)
            {
                throw new ArgumentException("包围盒角点必须有限，且最小值不得大于最大值。");
            }

            // 2、仅在全部合法后建立不可变边界。
            Min = min;
            Max = max;
            _hasBounds = true;
        }

        #endregion

        #region 公共方法

        /// <summary>返回包含指定点的新包围盒，不修改原盒。</summary>
        /// <param name="point">有限三维点。</param>
        /// <returns>扩展后的独立包围盒。</returns>
        /// <exception cref="ArgumentException">点非有限。</exception>
        public Aabb3 Encapsulate(Vec3 point)
        {
            // 1、空盒由第一个有效点初始化，不使用无穷大作为边界。
            if (!point.IsFinite)
            {
                throw new ArgumentException("包围盒不接受非有限点。", nameof(point));
            }

            if (!IsValid)
            {
                return new Aabb3(point, point);
            }

            // 2、分别扩展三个轴的最小及最大值。
            return new Aabb3(new Vec3(Math.Min(Min.X, point.X), Math.Min(Min.Y, point.Y), Math.Min(Min.Z, point.Z)),
                new Vec3(Math.Max(Max.X, point.X), Math.Max(Max.Y, point.Y), Math.Max(Max.Z, point.Z)));
        }

        /// <summary>检查有限点是否位于盒内，包含边界；空盒返回 false。</summary>
        /// <param name="point">待检查点。</param>
        /// <returns>位于闭合边界内时为 true。</returns>
        public bool Contains(Vec3 point)
        {
            return IsValid && point.IsFinite &&
                point.X >= Min.X && point.X <= Max.X &&
                point.Y >= Min.Y && point.Y <= Max.Y &&
                point.Z >= Min.Z && point.Z <= Max.Z;
        }

        #endregion

        #region 私有方法

        /// <summary>拒绝读取空盒的派生几何属性。</summary>
        /// <exception cref="InvalidOperationException">当前盒为空。</exception>
        private void EnsureValid()
        {
            if (!IsValid)
            {
                throw new InvalidOperationException("空包围盒没有中心或尺寸。");
            }
        }

        #endregion
    }
}
