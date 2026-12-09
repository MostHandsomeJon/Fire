namespace FireflyLite.Application.Vtk
{
    /// <summary>
    /// 普通模型加载后的不可变摘要，不含原生对象。
    /// </summary>
    public sealed class ModelDisplayInfo
    {
        #region 显示属性
        /// <summary>
        /// 文件名，不含目录。
        /// </summary>
        public string FileName { get; }
        /// <summary>
        /// 原始单元数。
        /// </summary>
        public long CellCount { get; }
        /// <summary>
        /// 原始点数。
        /// </summary>
        public long PointCount { get; }

        /// <summary>
        /// 源模型的多边形面数。
        /// </summary>
        public long FaceCount { get; }

        /// <summary>
        /// STL 三角面顶点记录数，共用的顶点按每个三角面分别计数。
        /// </summary>
        public long? StlVertexRecordCount { get; }

        /// <summary>
        /// 源模型 X、Y、Z 三轴坐标范围的显示文字。
        /// </summary>
        public string BoundsSummary { get; }
        /// <summary>
        /// 读取及候选管线建立耗时（毫秒）。
        /// </summary>
        public double LoadMilliseconds { get; }
        #endregion

        #region 构造方法
        /// <summary>
        /// 记录已成功提交的普通模型摘要。
        /// </summary>
        /// <param name="fileName">文件名。</param>
        /// <param name="cellCount">单元数。</param>
        /// <param name="pointCount">点数。</param>
        /// <param name="loadMilliseconds">加载耗时。</param>
        /// <param name="faceCount">多边形面数。</param>
        /// <param name="stlVertexRecordCount">STL 的三角面顶点记录数，其他格式为空。</param>
        /// <param name="bounds">按 X、Y、Z 依次排列的最小值与最大值。</param>
        public ModelDisplayInfo(string fileName, long cellCount, long pointCount, double loadMilliseconds,
            long faceCount, long? stlVertexRecordCount, double[] bounds)
        {
            FileName = fileName;
            CellCount = cellCount;
            PointCount = pointCount;
            LoadMilliseconds = loadMilliseconds;
            FaceCount = faceCount;
            StlVertexRecordCount = stlVertexRecordCount;

            // 1、复制为显示文字，摘要无需持有 VTK 原生对象或其数组。
            BoundsSummary = string.Format(
                "X：{0:F4} ～ {1:F4}\r\nY：{2:F4} ～ {3:F4}\r\nZ：{4:F4} ～ {5:F4}",
                bounds[0], bounds[1], bounds[2], bounds[3], bounds[4], bounds[5]);
        }
        #endregion
    }
}
