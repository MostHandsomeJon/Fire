namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 加工属性：填充笔号、加工次数、自动旋转。
    /// 填充笔号由本配置直接给出，范围 <see cref="MinPenNumber"/> 到 <see cref="MaxPenNumber"/>，默认 0。
    /// 没有「继承对象笔号」选项。
    /// </summary>
    public sealed class HatchProcessSettings
    {
        /// <summary>
        /// 填充笔号的最小值。
        /// </summary>
        public const int MinPenNumber = 0;

        /// <summary>
        /// 填充笔号的最大值。
        /// </summary>
        public const int MaxPenNumber = 255;

        /// <summary>
        /// 填充笔号，范围 0 到 255，默认 0。超出范围的值由 <see cref="HatchValidator"/> 报告。
        /// </summary>
        public int PenNumber { get; set; }

        /// <summary>
        /// 加工次数，至少为 1。
        /// </summary>
        public int MarkCount { get; set; }

        /// <summary>
        /// 对象整体计算。第一阶段只保存开关，算法不在本阶段实现。
        /// </summary>
        public bool WholeObjectCalc { get; set; }

        /// <summary>
        /// 是否启用自动旋转填充角度。
        /// </summary>
        public bool AutoRotateEnabled { get; set; }

        /// <summary>
        /// 旋转增量，单位度。只有 <see cref="AutoRotateEnabled"/> 为 true 时才参与计算。
        /// </summary>
        public double AutoRotateAngle { get; set; }

        public bool PointModeEnabled { get; set; }

        /// <summary>点间距，单位毫米。</summary>
        public double PointSpacing { get; set; } = 0.1;

        /// <summary>
        /// 复制一份加工属性，修改副本不影响原对象。
        /// </summary>
        public HatchProcessSettings Clone()
        {
            // 1、逐项复制，全部是值类型。
            return new HatchProcessSettings
            {
                PenNumber = PenNumber,
                MarkCount = MarkCount,
                WholeObjectCalc = WholeObjectCalc,
                AutoRotateEnabled = AutoRotateEnabled,
                AutoRotateAngle = AutoRotateAngle,
                PointModeEnabled = PointModeEnabled,
                PointSpacing = PointSpacing
            };
        }
    }
}
