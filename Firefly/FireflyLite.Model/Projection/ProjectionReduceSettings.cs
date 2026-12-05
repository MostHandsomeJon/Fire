namespace FireflyLite.Model.Projection
{
    /// <summary>
    /// 路径简化设置：自动减点开关与精度。
    /// </summary>
    public sealed class ProjectionReduceSettings
    {
        /// <summary>
        /// 默认减点精度，毫米。
        /// </summary>
        public const double DefaultTolerance = 0.01;

        /// <summary>
        /// 创建默认设置：未开启，精度 0.01 毫米。
        /// </summary>
        public ProjectionReduceSettings()
        {
            // 1、默认值只是起点，界面和校验以它为基础。
            Enabled = false;
            Tolerance = DefaultTolerance;
        }

        /// <summary>
        /// 是否自动减点。关闭时 <see cref="Tolerance"/> 保留，但不参与编辑和校验。
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// 减点精度，毫米。
        /// </summary>
        public double Tolerance { get; set; }

        /// <summary>
        /// 复制一份，修改副本不影响原对象。
        /// </summary>
        public ProjectionReduceSettings Clone()
        {
            // 1、逐项复制。
            return new ProjectionReduceSettings
            {
                Enabled = Enabled,
                Tolerance = Tolerance
            };
        }
    }
}
