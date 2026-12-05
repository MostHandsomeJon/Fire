namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 填充类型。一个对象只有一种类型。
    /// 数值写入工程文件后不得改动，只能在末尾追加新值。
    /// </summary>
    public enum HatchType
    {
        /// <summary>
        /// 单向直线：各条填充线方向一致。
        /// </summary>
        Unidirectional = 0,

        /// <summary>
        /// 双向直线：相邻填充线方向交替。
        /// </summary>
        Bidirectional = 1,

        /// <summary>
        /// 回形：逐层嵌套的环，间距由线间距决定；环间距灰显。
        /// </summary>
        Contour = 2,

        /// <summary>
        /// 弓形：相邻行方向相反，同侧短连接。
        /// </summary>
        Bow = 3,

        /// <summary>
        /// 优化弓形：考虑孔洞和分离区域的连接关系。
        /// </summary>
        OptimizedBow = 4,

        /// <summary>
        /// 背景填充：以工程中的曲线对象作为来源，按目标轮廓裁剪。
        /// </summary>
        Background = 5,

        /// <summary>
        /// 折线填充：同向主扫描线，终点斜连下一条起点。
        /// 界面可选，与金橙子截图一致。
        /// </summary>
        Polyline = 6,

        /// <summary>
        /// 任意角度填充。界面可选，与金橙子截图一致。
        /// </summary>
        ArbitraryAngle = 7
    }
}
