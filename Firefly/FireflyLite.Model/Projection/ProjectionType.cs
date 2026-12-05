namespace FireflyLite.Model.Projection
{
    /// <summary>
    /// 投影 / 包裹模式。一个对象只有一种模式。
    /// 数值就是 SDK 模式编号，写入工程文件后不得改动，只能在末尾追加新值。
    /// 界面排列顺序与数值顺序不同，见 <see cref="ProjectionUiCapabilities.SelectableTypes"/>。
    /// </summary>
    public enum ProjectionType
    {
        /// <summary>
        /// 投影。SDK = 0。
        /// </summary>
        Projection = 0,

        /// <summary>
        /// 包裹（曲面包裹）。SDK = 1。支持 X、Y 两个包裹方向。
        /// </summary>
        Wrap = 1,

        /// <summary>
        /// 圆柱包裹。SDK = 2。界面参数可用性与 <see cref="Wrap"/> 一致。
        /// </summary>
        CylinderWrap = 2,

        /// <summary>
        /// 球面包裹。SDK = 3。
        /// </summary>
        SphereWrap = 3,

        /// <summary>
        /// 旋转体包裹。SDK = 4。
        /// </summary>
        RevolutionWrap = 4,

        /// <summary>
        /// 包裹 XY。SDK = 5。
        /// </summary>
        WrapXY = 5
    }
}
