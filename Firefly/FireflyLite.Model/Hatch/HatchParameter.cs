namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 填充面板中的参数项。能力规则按它判断某个类型下是否显示、是否可编辑。
    /// 这里只是标识，不保存数值。
    /// </summary>
    public enum HatchParameter
    {
        /// <summary>
        /// 使能轮廓：是否包含源对象原始轮廓。
        /// </summary>
        ContourEnabled = 0,

        /// <summary>
        /// 轮廓优先：轮廓与填充的加工先后。
        /// </summary>
        ContourFirst = 1,

        /// <summary>
        /// 绕边走一次：是否额外包含填充区域的边界。
        /// </summary>
        OutlineOnce = 2,

        /// <summary>
        /// 填充角度。
        /// </summary>
        Angle = 3,

        /// <summary>
        /// 线间距。回形可用（截图），背景填充灰显。
        /// </summary>
        LineSpacing = 4,

        /// <summary>
        /// 填充边距。
        /// </summary>
        EdgeMargin = 5,

        /// <summary>
        /// 平均分布填充线。
        /// </summary>
        EvenDistribution = 6,

        /// <summary>
        /// 交叉填充：附加选项，不是独立类型。
        /// </summary>
        CrossHatch = 7,

        /// <summary>
        /// 开始偏移：填充排列起始端的偏移。
        /// </summary>
        StartOffset = 8,

        /// <summary>
        /// 结束偏移：填充排列结束端的偏移。
        /// </summary>
        EndOffset = 9,

        /// <summary>
        /// 直线缩进：填充线端点的收缩或延伸。
        /// </summary>
        LineInset = 10,

        /// <summary>
        /// 边界环数。
        /// </summary>
        BorderLoopCount = 11,

        /// <summary>
        /// 环间距：直线类与弓形类的边界环间距。回形灰显。
        /// </summary>
        LoopSpacing = 12,

        /// <summary>
        /// 填充笔号，范围 0 到 255。
        /// </summary>
        PenNumber = 13,

        /// <summary>
        /// 加工次数。
        /// </summary>
        MarkCount = 14,

        /// <summary>
        /// 自动旋转填充角度。
        /// </summary>
        AutoRotate = 15,

        /// <summary>
        /// 旋转增量。
        /// </summary>
        AutoRotateAngle = 16,

        /// <summary>
        /// 背景曲线来源列表。
        /// </summary>
        BackgroundSources = 17,

        /// <summary>
        /// 对象整体计算：把整个对象作为一个整体计算填充。
        /// </summary>
        WholeObjectCalc = 18,
        PointMode = 19,
        PointSpacing = 20
    }
}
