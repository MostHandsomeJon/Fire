using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>离线属性面板所用的边界来源，不代表已经生成的图形。</summary>
    public enum PlacementBoundsKind
    {
        /// <summary>只知道原稿参考位置，尚未测量外包框。</summary>
        ReferenceOnly = 0,
        /// <summary>可由当前原稿直接确定的二维边界。</summary>
        DefinedBounds = 1,
        /// <summary>用户指定的名义显示框，不宣称是真实轮廓边界。</summary>
        DisplayFrame = 2
    }

    /// <summary>不可变的离线位置尺寸读数；不保存回原稿，避免重复状态。</summary>
    public sealed class PlacementSnapshot
    {
        #region 字段与属性

        /// <summary>对象稳定身份。</summary>
        public Guid ObjectId { get; }

        /// <summary>边界数据来源。</summary>
        public PlacementBoundsKind BoundsKind { get; }

        /// <summary>参考点或已定义边界左下角 X，毫米。</summary>
        public double MinX { get; }

        /// <summary>参考点或已定义边界左下角 Y，毫米。</summary>
        public double MinY { get; }

        /// <summary>编辑平面高度。</summary>
        public double Z { get; }

        /// <summary>边界宽度；未知时为空，点及水平或垂直线允许零宽度。</summary>
        public double? Width { get; }

        /// <summary>边界高度；未知时为空。</summary>
        public double? Height { get; }

        /// <summary>是否支持九宫格参考点；点及未知边界使用唯一原稿参考点。</summary>
        public bool HasAnchors => Width.HasValue && Height.HasValue &&
            (Width.Value > 0 || Height.Value > 0);

        /// <summary>是否允许通过本适配器修改显示尺寸。</summary>
        public bool CanResize { get; }

        /// <summary>是否必须保持等宽高；用于圆和圆形螺旋显示框。</summary>
        public bool AspectForced { get; }

        #endregion

        #region 构造函数

        /// <summary>由统一适配器构造只读位置快照。</summary>
        /// <param name="id">对象 ID。</param>
        /// <param name="kind">边界来源。</param>
        /// <param name="x">参考点或左下角 X。</param>
        /// <param name="y">参考点或左下角 Y。</param>
        /// <param name="z">编辑平面高度。</param>
        /// <param name="width">可选宽度。</param>
        /// <param name="height">可选高度。</param>
        /// <param name="canResize">是否支持尺寸编辑。</param>
        /// <param name="aspectForced">是否强制等宽高。</param>
        internal PlacementSnapshot(Guid id, PlacementBoundsKind kind, double x, double y, double z,
            double? width, double? height, bool canResize, bool aspectForced)
        {
            ObjectId = id;
            BoundsKind = kind;
            MinX = x;
            MinY = y;
            Z = z;
            Width = width;
            Height = height;
            CanResize = canResize;
            AspectForced = aspectForced;
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 读取九宫格坐标；索引与现有 UI AnchorPoint 的 0 至 8 顺序一致。
        /// 切换参考点只读取坐标，不移动对象。无边界对象返回唯一参考点。
        /// </summary>
        /// <param name="index">从左到右、从上到下的九宫格索引。</param>
        /// <returns>有限编辑坐标的参考点；超出原有编辑范围时抛出异常。</returns>
        public PlanarPoint GetAnchor(int index)
        {
            CheckAnchor(index);
            if (!HasAnchors)
            {
                return new PlanarPoint(MinX, MinY);
            }

            return new PlanarPoint(MinX + Width.Value * (index % 3) / 2,
                MinY + Height.Value * (2 - index / 3) / 2);
        }

        #endregion

        #region 内部方法

        /// <summary>检查九宫格索引；不接受其他 UI 枚举值。</summary>
        /// <param name="index">定位点索引。</param>
        internal static void CheckAnchor(int index)
        {
            if (index < 0 || index > 8)
            {
                throw new ArgumentOutOfRangeException(nameof(index));
            }
        }

        #endregion
    }
}
