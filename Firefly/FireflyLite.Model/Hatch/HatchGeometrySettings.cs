namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 几何参数。单位：角度为度，长度为毫米，计数为整数。
    /// 哪些参数对哪种类型有效，由 <see cref="HatchUiCapabilities"/> 决定，这里保存的是全部可能的值。
    /// </summary>
    public sealed class HatchGeometrySettings
    {
        /// <summary>
        /// 填充角度，单位度。
        /// </summary>
        public double Angle { get; set; }

        /// <summary>
        /// 线间距，单位毫米，必须大于 0。回形、直线类、弓形类、折线与任意角度使用；背景填充灰显不使用。
        /// </summary>
        public double LineSpacing { get; set; }

        /// <summary>
        /// 填充边距，单位毫米，不能为负。
        /// </summary>
        public double EdgeMargin { get; set; }

        /// <summary>
        /// 是否平均分布填充线。
        /// </summary>
        public bool EvenDistribution { get; set; }

        /// <summary>
        /// 开始偏移，单位毫米，可以为负（表示向外延伸）。
        /// </summary>
        public double StartOffset { get; set; }

        /// <summary>
        /// 结束偏移，单位毫米，可以为负。
        /// </summary>
        public double EndOffset { get; set; }

        /// <summary>
        /// 直线缩进，单位毫米，可以为负。
        /// </summary>
        public double LineInset { get; set; }

        /// <summary>
        /// 边界环数，不能为负。回形类型不使用该值。
        /// </summary>
        public int BorderLoopCount { get; set; }

        /// <summary>
        /// 环间距，单位毫米。作为边界环之间的距离；回形灰显不使用。
        /// </summary>
        public double LoopSpacing { get; set; }

        /// <summary>
        /// 复制一份几何参数，修改副本不影响原对象。
        /// </summary>
        public HatchGeometrySettings Clone()
        {
            // 1、逐项复制所有数值。
            return new HatchGeometrySettings
            {
                Angle = Angle,
                LineSpacing = LineSpacing,
                EdgeMargin = EdgeMargin,
                EvenDistribution = EvenDistribution,
                StartOffset = StartOffset,
                EndOffset = EndOffset,
                LineInset = LineInset,
                BorderLoopCount = BorderLoopCount,
                LoopSpacing = LoopSpacing
            };
        }
    }
}
