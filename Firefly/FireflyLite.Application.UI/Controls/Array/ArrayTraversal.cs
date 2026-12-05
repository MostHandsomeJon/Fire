namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 矩形阵列的走线优先级。只决定序号顺序，不改变副本坐标。
    /// </summary>
    public enum ArrayPriority
    {
        /// <summary>
        /// 先沿 X 走完一行，再进入下一行。
        /// </summary>
        RowFirst = 0,

        /// <summary>
        /// 先沿 Y 走完一列，再进入下一列。
        /// </summary>
        ColumnFirst = 1
    }

    /// <summary>
    /// 矩形阵列换行或换列时的方向。只决定序号顺序，不改变副本坐标。
    /// </summary>
    public enum ArrayDirection
    {
        /// <summary>
        /// 每一行或每一列都从起始边走向增量方向。
        /// </summary>
        OneWay = 0,

        /// <summary>
        /// 相邻行或相邻列来回反向，形成蛇形序号。
        /// </summary>
        TwoWay = 1
    }
}
