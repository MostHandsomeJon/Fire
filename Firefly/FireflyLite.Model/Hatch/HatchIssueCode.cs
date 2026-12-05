namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 填充配置的校验问题代码。界面按代码选择提示文字，业务代码按代码判断，不比较文字。
    /// </summary>
    public enum HatchIssueCode
    {
        /// <summary>
        /// 角度不是有限数值。
        /// </summary>
        AngleNotFinite = 0,

        /// <summary>
        /// 线间距必须大于 0。
        /// </summary>
        LineSpacingNotPositive = 1,

        /// <summary>
        /// 填充边距不能为负。
        /// </summary>
        EdgeMarginNegative = 2,

        /// <summary>
        /// 开始偏移或结束偏移不是有限数值。
        /// </summary>
        OffsetNotFinite = 3,

        /// <summary>
        /// 直线缩进不是有限数值。
        /// </summary>
        LineInsetNotFinite = 4,

        /// <summary>
        /// 边界环数不能为负。
        /// </summary>
        BorderLoopCountNegative = 5,

        /// <summary>
        /// 环间距必须大于 0。
        /// </summary>
        LoopSpacingNotPositive = 6,

        /// <summary>
        /// 加工次数至少为 1。
        /// </summary>
        MarkCountBelowOne = 7,

        /// <summary>
        /// 旋转增量不是有限数值。
        /// </summary>
        AutoRotateAngleNotFinite = 10,

        /// <summary>
        /// 背景填充至少需要一个背景来源。
        /// </summary>
        BackgroundSourceEmpty = 11,

        /// <summary>
        /// 背景来源 ID 不能为空。
        /// </summary>
        BackgroundSourceIdEmpty = 12,

        /// <summary>
        /// 同一背景曲线 ID 在来源列表中出现了两次。按 ID 判断，不按几何判断。
        /// 问题的 SourceId 为重复的 ID。需要多次加工请用加工次数，不要重复添加来源。
        /// </summary>
        BackgroundSourceDuplicate = 13,

        /// <summary>
        /// 当前类型在界面中不可选，不能应用。
        /// </summary>
        TypeNotAvailable = 14,

        /// <summary>
        /// 某个背景来源的位置或缩放无效：偏移不是有限数值，或缩放不是大于 0 的有限数值。
        /// 注意：包围盒不重叠不是配置错误，只在背景配置面板中提示，不出现在这里。
        /// </summary>
        BackgroundPlacementInvalid = 15,

        /// <summary>
        /// 填充笔号超出 0 到 255 的范围。只在笔号可编辑时检查。
        /// </summary>
        PenNumberOutOfRange = 16,
        PointSpacingNotPositive = 17
    }
}
