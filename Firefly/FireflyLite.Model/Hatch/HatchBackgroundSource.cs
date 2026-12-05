using System;

namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 背景填充的一个来源：引用工程中的背景曲线对象，并保存本次填充专用的局部变换。
    /// 变换以该曲线包围盒的左下角为基准：先按比例缩放，再平移。
    /// 工程中的原始曲线不会因为这里的变换而改变，同一条曲线可以被多个填充使用，各自有各自的变换。
    /// 只保存位置与缩放的数值，不保存几何内容。
    /// </summary>
    public sealed class HatchBackgroundSource
    {
        /// <summary>
        /// 创建来源，变换为恒等（不偏移、不缩放）。
        /// </summary>
        /// <param name="sourceId">背景曲线对象的 ID。</param>
        public HatchBackgroundSource(Guid sourceId)
        {
            // 1、保存 ID，变换取恒等值。
            SourceId = sourceId;
            ScaleX = 1;
            ScaleY = 1;
        }

        /// <summary>
        /// 背景曲线对象的 ID。创建后不再改变。
        /// </summary>
        public Guid SourceId { get; private set; }

        /// <summary>
        /// X 方向平移量（mm）。
        /// </summary>
        public double OffsetX { get; set; }

        /// <summary>
        /// Y 方向平移量（mm）。
        /// </summary>
        public double OffsetY { get; set; }

        /// <summary>
        /// X 方向缩放倍数，必须大于 0。
        /// </summary>
        public double ScaleX { get; set; }

        /// <summary>
        /// Y 方向缩放倍数，必须大于 0。
        /// </summary>
        public double ScaleY { get; set; }

        /// <summary>
        /// 深复制。修改副本不影响原对象。
        /// </summary>
        public HatchBackgroundSource Clone()
        {
            // 1、ID 保持不变，其余数值逐项复制。
            HatchBackgroundSource copy = new HatchBackgroundSource(SourceId);
            copy.OffsetX = OffsetX;
            copy.OffsetY = OffsetY;
            copy.ScaleX = ScaleX;
            copy.ScaleY = ScaleY;
            return copy;
        }
    }
}
