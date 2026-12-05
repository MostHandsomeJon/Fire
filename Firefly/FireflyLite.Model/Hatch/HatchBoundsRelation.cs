namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 背景实例与被填充对象的包围盒关系，只用于界面提示。
    /// 这是包围盒预检查，不是真实几何相交的结论：包围盒相交时，实际裁剪结果仍可能为空。
    /// </summary>
    public enum HatchBoundsRelation
    {
        /// <summary>
        /// 无法判断，例如没有读到被填充对象或背景曲线的包围盒。
        /// </summary>
        Unknown = 0,

        /// <summary>
        /// 包围盒有正面积的交叠，实际是否有填充片段要等裁剪结果。
        /// </summary>
        PossiblyOverlapping = 1,

        /// <summary>
        /// 包围盒没有正面积的交叠（不相交，或只在边或点上接触）。
        /// </summary>
        NoOverlap = 2
    }
}
