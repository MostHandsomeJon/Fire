using System;
using System.Globalization;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>离线图元属性表的显示模式，与业务对象类型独立。</summary>
    public enum PrimitiveDetailMode
    {
        Line, Curve, Vertices, Regular, Circular, Rectangular
    }

    /// <summary>表格与原稿的转换。仅处理独立二维图形编辑数据，不生成曲线或设备数据。</summary>
    public static class PrimitiveDetailData
    {
        #region 公共方法

        /// <summary>当前批次支持的图元。</summary>
        public static bool Supports(IGeometryObject item) =>
            item is LineObject || item is CurveObject || item is PolygonObject || item is SpiralObject;

        /// <summary>读取当前类型允许的编辑模式。</summary>
        public static PrimitiveDetailMode[] Modes(IGeometryObject item)
        {
            switch (item)
            {
                case LineObject _: return new[] { PrimitiveDetailMode.Line };
                case CurveObject _: return new[] { PrimitiveDetailMode.Curve };
                case PolygonObject _: return new[] { PrimitiveDetailMode.Vertices, PrimitiveDetailMode.Regular };
                case SpiralObject _: return new[] { PrimitiveDetailMode.Circular, PrimitiveDetailMode.Rectangular };
                default: throw new ArgumentException("不支持当前对象。", nameof(item));
            }
        }

        /// <summary>读取原稿的当前模式。</summary>
        public static PrimitiveDetailMode ModeOf(IGeometryObject item)
        {
            if (item is PolygonObject p) return p.IsRegular ? PrimitiveDetailMode.Regular : PrimitiveDetailMode.Vertices;
            if (item is SpiralObject s) return s.Shape == SpiralShape.Circular ? PrimitiveDetailMode.Circular : PrimitiveDetailMode.Rectangular;
            return Modes(item)[0];
        }

        /// <summary>返回表格列名称；每行描述一个完整逻辑单元。</summary>
        public static string[] Columns(PrimitiveDetailMode mode)
        {
            switch (mode)
            {
                case PrimitiveDetailMode.Line: return new[] { "起点 X", "起点 Y", "终点 X", "终点 Y" };
                case PrimitiveDetailMode.Curve: return new[] { "P0 X", "P0 Y", "P1 X", "P1 Y", "P2 X", "P2 Y", "P3 X", "P3 Y" };
                case PrimitiveDetailMode.Vertices: return new[] { "X", "Y" };
                case PrimitiveDetailMode.Regular: return new[] { "中心 X", "中心 Y", "边数", "参考半径", "参考圆 (0外/1内)", "旋转角" };
                case PrimitiveDetailMode.Circular:
                case PrimitiveDetailMode.Rectangular: return new[] { "圈数" };
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }
        }

        /// <summary>读取原稿的完整表格，采用往返格式保留原始精度。</summary>
        public static string[][] Read(IGeometryObject item)
        {
            switch (item)
            {
                case LineObject l:
                    return new[] { Row(l.Start.X, l.Start.Y, l.End.X, l.End.Y) };
                case CurveObject c:
                    return c.Segments.Select(s => Row(s.P0.X, s.P0.Y, s.P1.X, s.P1.Y,
                        s.P2.X, s.P2.Y, s.P3.X, s.P3.Y)).ToArray();
                case PolygonObject p:
                    if (!p.IsRegular) return p.Vertices.Select(v => Row(v.X, v.Y)).ToArray();
                    var r = p.RegularSettings;
                    return new[] { Row(r.Center.X, r.Center.Y, r.SideCount, r.Radius,
                        (int)r.ReferenceCircle, r.RotationAngle) };
                case SpiralObject s:
                    return new[] { Row(s.Turns) };
                default: throw new ArgumentException("不支持当前对象。", nameof(item));
            }
        }

        /// <summary>校验整表并返回同身份独立候选；失败不修改原稿。</summary>
        /// <param name="item">当前正式对象草稿。</param>
        /// <param name="mode">编辑模式。</param>
        /// <param name="rows">表格输入。</param>
        /// <returns>独立候选。</returns>
        public static IGeometryObject Build(IGeometryObject item, PrimitiveDetailMode mode, string[][] rows)
        {
            // 1、先核对模式、行列结构和有限数字，禁止隐式补点或转换模式。
            if (!Modes(item).Contains(mode)) throw new ArgumentException("属性模式与对象类型不一致。");
            bool multiple = mode == PrimitiveDetailMode.Curve || mode == PrimitiveDetailMode.Vertices;
            if (rows == null || rows.Length == 0 || rows.Length > 4096 || (!multiple && rows.Length != 1))
                throw new ArgumentException("表格行数无效（最多 4096 行）。");
            int columns = Columns(mode).Length;
            var data = rows.Select(r =>
            {
                if (r == null || r.Length != columns) throw new ArgumentException("表格列数不完整。");
                return r.Select(Number).ToArray();
            }).ToArray();

            // 2、在独立副本上调用原模型校验，保留高度及公共身份。
            var candidate = item.CloneForEdit();
            double[] a = data[0];
            switch (candidate)
            {
                case LineObject l:
                    l.SetEndpoints(Point(a, 0), Point(a, 2), l.Z);
                    break;
                case CurveObject c:
                    c.SetSegments(data.Select(r => new BezierSegment(Point(r, 0), Point(r, 2),
                        Point(r, 4), Point(r, 6))), c.Z);
                    break;
                case PolygonObject p:
                    if (mode == PrimitiveDetailMode.Vertices)
                        p.SetVertices(data.Select(r => Point(r, 0)), p.Z);
                    else
                    {
                        if (a[2] < 3 || a[2] > 1024 || a[2] != Math.Truncate(a[2]) ||
                            (a[4] != 0 && a[4] != 1))
                            throw new ArgumentException("边数须为 3 至 1024 的整数，参考圆须为 0 或 1。");
                        p.SetRegular(new RegularPolygonSettings(Point(a, 0), (int)a[2], a[3],
                            (PolygonReferenceCircle)(int)a[4], a[5]), p.Z);
                    }
                    break;
                case SpiralObject s:
                    // 切换圆形时沿用现有尺寸；不自动压缩矩形外框。
                    s.SetAppearance(s.Center, s.Z, s.Width, s.Height, a[0],
                        mode == PrimitiveDetailMode.Circular ? SpiralShape.Circular : SpiralShape.Rectangular);
                    break;
            }
            return candidate;
        }

        /// <summary>比较规范化后的专属输入，避免无变化提交。</summary>
        public static bool Equivalent(IGeometryObject left, IGeometryObject right)
        {
            return ModeOf(left) == ModeOf(right) && EqualRows(Read(left), Read(right));
        }

        /// <summary>逐行比较表格快照。</summary>
        public static bool EqualRows(string[][] left, string[][] right)
        {
            return left.Length == right.Length && left.Zip(right, (a, b) => a.SequenceEqual(b)).All(x => x);
        }

        #endregion

        #region 私有方法

        /// <summary>以当前界面文化保存无损往返数值。</summary>
        private static string[] Row(params double[] values) =>
            values.Select(v => v.ToString("R", CultureInfo.CurrentCulture)).ToArray();

        /// <summary>拒绝空白、非数字及非有限输入。</summary>
        private static double Number(string value)
        {
            if (!double.TryParse(value, NumberStyles.Float, CultureInfo.CurrentCulture, out double n) ||
                double.IsNaN(n) || double.IsInfinity(n))
                throw new ArgumentException("每个单元格必须填写有限数字。");
            return n;
        }

        /// <summary>从相邻两列构造原稿坐标。</summary>
        private static PlanarPoint Point(double[] row, int index) => new PlanarPoint(row[index], row[index + 1]);

        #endregion
    }
}
