using System;
using System.Globalization;

namespace FireflyLite.Geometry
{
    /// <summary>
    /// 不可变双精度三维向量，也可表达三维坐标。
    /// 坐标单位由调用方统一约定；本类型不包含坐标系转换或设备语义。
    /// 支持 IEEE 754 运算，输入及结果的有限性可通过 IsFinite 检查。
    /// </summary>
    public readonly struct Vec3 : IEquatable<Vec3>
    {
        #region 字段与属性

        /// <summary>X 分量。</summary>
        public double X { get; }
        /// <summary>Y 分量。</summary>
        public double Y { get; }
        /// <summary>Z 分量。</summary>
        public double Z { get; }
        /// <summary>零向量。</summary>
        public static Vec3 Zero => default(Vec3);
        /// <summary>X 轴单位向量。</summary>
        public static Vec3 UnitX => new Vec3(1, 0, 0);
        /// <summary>Y 轴单位向量。</summary>
        public static Vec3 UnitY => new Vec3(0, 1, 0);
        /// <summary>Z 轴单位向量。</summary>
        public static Vec3 UnitZ => new Vec3(0, 0, 1);
        /// <summary>分量均为有限数时为 true。</summary>
        public bool IsFinite => Finite(X) && Finite(Y) && Finite(Z);
        /// <summary>长度平方；极大或极小数值可能溢出或下溢。</summary>
        public double LengthSquared => Dot(this, this);
        /// <summary>欧几里得长度；真实长度不可表示时返回正无穷。</summary>
        public double Length
        {
            get
            {
                if (!IsFinite)
                {
                    return double.NaN;
                }

                // 按最大分量缩放，避免直接平方导致不必要的溢出。
                double scale = MaxComponent();
                if (scale == 0)
                {
                    return 0;
                }

                Vec3 scaled = this / scale;
                return scale * Math.Sqrt(scaled.LengthSquared);
            }
        }

        #endregion

        #region 构造函数

        /// <summary>创建三维向量，保留原始分量。</summary>
        /// <param name="x">X 分量。</param>
        /// <param name="y">Y 分量。</param>
        /// <param name="z">Z 分量。</param>
        public Vec3(double x, double y, double z)
        {
            X = x;
            Y = y;
            Z = z;
        }

        #endregion

        #region 公共方法

        /// <summary>尝试获得单位向量，拒绝非有限值和近零向量。</summary>
        /// <param name="unit">成功时为单位向量，失败时为零向量。</param>
        /// <returns>归一化成功时返回 true。</returns>
        public bool TryNormalize(out Vec3 unit)
        {
            // 1、先检查输入，避免 NaN 通过普通大小比较。
            unit = Zero;
            if (!IsFinite)
            {
                return false;
            }

            double scale = MaxComponent();
            if (scale == 0)
            {
                return false;
            }

            // 2、先缩放再计算长度，避免分量平方溢出。
            Vec3 scaled = this / scale;
            double norm = Math.Sqrt(scaled.LengthSquared);
            if (scale <= GeometryConstants.Epsilon / norm)
            {
                return false;
            }

            // 3、只对缩放后的有限向量归一化。
            unit = scaled / norm;
            return true;
        }

        /// <summary>获取单位向量；无法归一化时返回零向量。</summary>
        /// <returns>单位向量或零向量。</returns>
        public Vec3 Normalized()
        {
            Vec3 unit;
            return TryNormalize(out unit) ? unit : Zero;
        }

        /// <summary>计算两个向量的内积。</summary>
        /// <param name="a">第一个向量。</param>
        /// <param name="b">第二个向量。</param>
        /// <returns>内积结果。</returns>
        public static double Dot(Vec3 a, Vec3 b)
        {
            return a.X * b.X + a.Y * b.Y + a.Z * b.Z;
        }

        /// <summary>计算两个向量的右手系外积。</summary>
        /// <param name="a">第一个向量。</param>
        /// <param name="b">第二个向量。</param>
        /// <returns>外积向量。</returns>
        public static Vec3 Cross(Vec3 a, Vec3 b)
        {
            return new Vec3(a.Y * b.Z - a.Z * b.Y,
                a.Z * b.X - a.X * b.Z, a.X * b.Y - a.Y * b.X);
        }

        /// <summary>尝试计算夹角余弦，结果限制在 [-1,1]。</summary>
        /// <param name="a">第一个向量。</param>
        /// <param name="b">第二个向量。</param>
        /// <param name="cosine">成功时为余弦，失败时为 NaN。</param>
        /// <returns>两个方向均有效时为 true。</returns>
        public static bool TryCosAngle(Vec3 a, Vec3 b, out double cosine)
        {
            cosine = double.NaN;
            Vec3 u;
            Vec3 v;
            // 先单位化，避免直接相乘长度平方产生溢出。
            if (!a.TryNormalize(out u) || !b.TryNormalize(out v))
            {
                return false;
            }

            cosine = Math.Max(-1, Math.Min(1, Dot(u, v)));
            return true;
        }

        /// <summary>精确比较各分量，不使用容差。</summary>
        /// <param name="other">比较对象。</param>
        /// <returns>分量相等时为 true。</returns>
        public bool Equals(Vec3 other)
        {
            return X.Equals(other.X) && Y.Equals(other.Y) && Z.Equals(other.Z);
        }

        /// <summary>比较对象是否为相等向量。</summary>
        /// <param name="obj">比较对象。</param>
        /// <returns>相等时为 true。</returns>
        public override bool Equals(object obj) => obj is Vec3 other && Equals(other);

        /// <summary>生成与精确相等语义一致的哈希值。</summary>
        /// <returns>哈希值。</returns>
        public override int GetHashCode()
        {
            unchecked
            {
                return ((X.GetHashCode() * 397) ^ Y.GetHashCode()) * 397 ^ Z.GetHashCode();
            }
        }

        /// <summary>使用固定区域语言格式输出分量，便于离线诊断。</summary>
        /// <returns>向量的文本表示。</returns>
        public override string ToString() => string.Format(CultureInfo.InvariantCulture, "({0:G17}, {1:G17}, {2:G17})", X, Y, Z);

        #endregion

        #region 运算符

        /// <summary>分量相加。</summary>
        /// <param name="a">左向量。</param>
        /// <param name="b">右向量。</param>
        /// <returns>和向量。</returns>
        public static Vec3 operator +(Vec3 a, Vec3 b) => new Vec3(a.X + b.X, a.Y + b.Y, a.Z + b.Z);

        /// <summary>分量相减。</summary>
        /// <param name="a">左向量。</param>
        /// <param name="b">右向量。</param>
        /// <returns>差向量。</returns>
        public static Vec3 operator -(Vec3 a, Vec3 b) => new Vec3(a.X - b.X, a.Y - b.Y, a.Z - b.Z);

        /// <summary>分量取反。</summary>
        /// <param name="v">向量。</param>
        /// <returns>反向向量。</returns>
        public static Vec3 operator -(Vec3 v) => new Vec3(-v.X, -v.Y, -v.Z);

        /// <summary>向量乘标量。</summary>
        /// <param name="v">向量。</param>
        /// <param name="s">标量。</param>
        /// <returns>乘积向量。</returns>
        public static Vec3 operator *(Vec3 v, double s) => new Vec3(v.X * s, v.Y * s, v.Z * s);

        /// <summary>标量乘向量。</summary>
        /// <param name="s">标量。</param>
        /// <param name="v">向量。</param>
        /// <returns>乘积向量。</returns>
        public static Vec3 operator *(double s, Vec3 v) => v * s;

        /// <summary>向量除以标量，遵循 IEEE 754。</summary>
        /// <param name="v">向量。</param>
        /// <param name="s">标量。</param>
        /// <returns>商向量。</returns>
        public static Vec3 operator /(Vec3 v, double s) => new Vec3(v.X / s, v.Y / s, v.Z / s);

        /// <summary>精确相等判断。</summary>
        /// <param name="a">左向量。</param>
        /// <param name="b">右向量。</param>
        /// <returns>相等时为 true。</returns>
        public static bool operator ==(Vec3 a, Vec3 b) => a.Equals(b);

        /// <summary>精确不等判断。</summary>
        /// <param name="a">左向量。</param>
        /// <param name="b">右向量。</param>
        /// <returns>不等时为 true。</returns>
        public static bool operator !=(Vec3 a, Vec3 b) => !a.Equals(b);

        #endregion

        #region 私有方法

        /// <summary>计算绝对值最大的分量。</summary>
        /// <returns>最大绝对分量。</returns>
        private double MaxComponent() => Math.Max(Math.Abs(X), Math.Max(Math.Abs(Y), Math.Abs(Z)));

        /// <summary>检查标量是否有限。</summary>
        /// <param name="value">标量。</param>
        /// <returns>有限时为 true。</returns>
        private static bool Finite(double value) => !double.IsNaN(value) && !double.IsInfinity(value);

        #endregion
    }
}
