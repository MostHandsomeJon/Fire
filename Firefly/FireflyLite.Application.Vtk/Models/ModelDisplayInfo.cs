namespace FireflyLite.Application.Vtk
{
    /// <summary>普通模型加载后的不可变摘要，不含原生对象。</summary>
    internal sealed class ModelDisplayInfo
    {
        #region 显示属性
        /// <summary>文件名，不含目录。</summary>
        public string FileName { get; }
        /// <summary>原始单元数。</summary>
        public long CellCount { get; }
        /// <summary>原始点数。</summary>
        public long PointCount { get; }
        /// <summary>读取及候选管线建立耗时（毫秒）。</summary>
        public double LoadMilliseconds { get; }
        #endregion

        #region 构造方法
        /// <summary>记录已成功提交的普通模型摘要。</summary>
        /// <param name="fileName">文件名。</param>
        /// <param name="cellCount">单元数。</param>
        /// <param name="pointCount">点数。</param>
        /// <param name="loadMilliseconds">加载耗时。</param>
        public ModelDisplayInfo(string fileName, long cellCount, long pointCount, double loadMilliseconds)
        {
            FileName = fileName;
            CellCount = cellCount;
            PointCount = pointCount;
            LoadMilliseconds = loadMilliseconds;
        }
        #endregion
    }
}
