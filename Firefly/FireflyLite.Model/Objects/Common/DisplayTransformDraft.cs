using System;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 单个对象的临时显示变换草稿，基于一次不可变位置快照。
    /// 只显示参考点或原始显示框，不计算真实轮廓包围盒。
    /// 不提交到对象集合；原稿编辑或对象切换后应重新创建草稿。
    /// </summary>
    public sealed class DisplayTransformDraft
    {
        #region 字段与属性

        /// <summary>草稿的原始位置快照。</summary>
        public PlacementSnapshot Baseline { get; }

        /// <summary>当前累计屏幕预览变换。</summary>
        public PreviewTransform2D Transform { get; }

        /// <summary>原对象身份。</summary>
        public Guid ObjectId => Baseline.ObjectId;

        /// <summary>原始参考框是否支持九宫格。</summary>
        public bool HasAnchors => Baseline.HasAnchors;

        #endregion

        #region 构造函数

        /// <summary>从当前位置快照建立单位变换草稿。</summary>
        /// <param name="baseline">不可变位置快照。</param>
        public DisplayTransformDraft(PlacementSnapshot baseline)
            : this(baseline, PreviewTransform2D.Identity)
        {
        }

        /// <summary>建立完整候选草稿，并验证所有参考框角点。</summary>
        /// <param name="baseline">原始位置快照。</param>
        /// <param name="transform">累计显示变换。</param>
        private DisplayTransformDraft(PlacementSnapshot baseline, PreviewTransform2D transform)
        {
            Baseline = baseline ?? throw new ArgumentNullException(nameof(baseline));
            Transform = transform ?? throw new ArgumentNullException(nameof(transform));

            // 验证全部参考点在编辑范围内。失败不影响已有不可变草稿。
            GetFramePoints();
        }

        #endregion

        #region 公共方法

        /// <summary>读取变换后的参考框四角；无已知框时只返回一个参考点。</summary>
        /// <returns>独立只读参考坐标集合，而非图元轮廓。</returns>
        public IReadOnlyList<PlanarPoint> GetFramePoints()
        {
            if (!HasAnchors)
            {
                return Array.AsReadOnly(new[] { Transform.Map(Baseline.GetAnchor(4)) });
            }

            // 每次从同一基线映射，不使用上一次轴对齐外框作为新原稿。
            return Array.AsReadOnly(new[] { 6, 8, 2, 0 }
                .Select(i => Transform.Map(Baseline.GetAnchor(i))).ToArray());
        }

        /// <summary>读取当前变换参考框的轴对齐外框定位点，非真实轮廓边界。</summary>
        /// <param name="index">九宫格索引；未知边界时只允许中心索引表示原稿参考点。</param>
        /// <returns>预览参考坐标。</returns>
        public PlanarPoint GetPivot(int index)
        {
            PlacementSnapshot.CheckAnchor(index);
            var points = GetFramePoints();
            if (!HasAnchors)
            {
                if (index != 4)
                {
                    throw new InvalidOperationException("当前只有原稿参考点，没有九宫格边界。");
                }

                return points[0];
            }

            double minX = points.Min(p => p.X);
            double minY = points.Min(p => p.Y);
            double width = points.Max(p => p.X) - minX;
            double height = points.Max(p => p.Y) - minY;
            return new PlanarPoint(minX + width * (index % 3) / 2,
                minY + height * (2 - index / 3) / 2);
        }

        /// <summary>解析相对当前参考框中心的输入，沿编辑平面 X/Y 轴。</summary>
        /// <param name="offset">相对偏移。</param>
        /// <returns>绝对参考点；未知边界时拒绝相对中心模式。</returns>
        public PlanarPoint ResolveRelativeCenter(PlanarPoint offset)
        {
            if (!HasAnchors && Baseline.BoundsKind == PlacementBoundsKind.ReferenceOnly)
            {
                throw new InvalidOperationException("当前对象中心尚未测量。");
            }

            var center = GetPivot(4);
            return new PlanarPoint(center.X + offset.X, center.Y + offset.Y);
        }

        /// <summary>追加一次显示移动，返回新的草稿。</summary>
        /// <param name="dx">X 相对位移。</param>
        /// <param name="dy">Y 相对位移。</param>
        /// <returns>独立预览草稿。</returns>
        public DisplayTransformDraft Move(double dx, double dy)
        {
            return Append(PreviewTransform2D.Move(dx, dy));
        }

        /// <summary>追加一次显示旋转。</summary>
        /// <param name="degrees">旋转角。</param>
        /// <param name="pivot">绝对预览参考点。</param>
        /// <returns>独立预览草稿。</returns>
        public DisplayTransformDraft Rotate(double degrees, PlanarPoint pivot)
        {
            return Append(PreviewTransform2D.Rotate(degrees, pivot));
        }

        /// <summary>追加一次显示缩放，尊重基线强制等比约束。</summary>
        /// <param name="percentX">X 方向百分比。</param>
        /// <param name="percentY">Y 方向百分比。</param>
        /// <param name="pivot">绝对预览参考点。</param>
        /// <returns>独立预览草稿。</returns>
        public DisplayTransformDraft Scale(double percentX, double percentY, PlanarPoint pivot)
        {
            if (Baseline.AspectForced && percentX != percentY)
            {
                throw new ArgumentException("当前对象要求等比缩放预览。");
            }

            return Append(PreviewTransform2D.Scale(percentX, percentY, pivot));
        }

        /// <summary>追加一次显示镜像。</summary>
        /// <param name="flipLeftRight">左右翻转或上下翻转。</param>
        /// <param name="pivot">绝对预览参考点。</param>
        /// <returns>独立预览草稿。</returns>
        public DisplayTransformDraft Mirror(bool flipLeftRight, PlanarPoint pivot)
        {
            return Append(PreviewTransform2D.Mirror(flipLeftRight, pivot));
        }

        /// <summary>追加一次显示倾斜；强制等比对象暂不允许倾斜。</summary>
        /// <param name="alongX">倾斜轴向。</param>
        /// <param name="degrees">倾斜角。</param>
        /// <param name="pivot">绝对预览参考点。</param>
        /// <returns>独立预览草稿。</returns>
        public DisplayTransformDraft Skew(bool alongX, double degrees, PlanarPoint pivot)
        {
            if (Baseline.AspectForced)
            {
                throw new NotSupportedException("当前对象暂不支持倾斜预览。");
            }

            return Append(PreviewTransform2D.Skew(alongX, degrees, pivot));
        }

        /// <summary>放弃全部累计预览，恢复原始参考框。</summary>
        /// <returns>新的单位变换草稿。</returns>
        public DisplayTransformDraft Reset()
        {
            return new DisplayTransformDraft(Baseline);
        }

        #endregion

        #region 私有方法

        /// <summary>追加显示操作并验证候选参考框，不修改已有实例。</summary>
        /// <param name="operation">下一次显示变换。</param>
        /// <returns>独立候选草稿。</returns>
        private DisplayTransformDraft Append(PreviewTransform2D operation)
        {
            return new DisplayTransformDraft(Baseline, Transform.Then(operation));
        }

        #endregion
    }
}
