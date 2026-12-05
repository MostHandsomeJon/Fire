namespace FireflyLite.Model.Projection
{
    /// <summary>
    /// 旋转设置：开关与 X、Y、Z 三个角度。只有旋转体包裹使用。
    /// </summary>
    public sealed class ProjectionRotationSettings
    {
        /// <summary>
        /// 是否启用旋转角度。关闭时三个角度保留，但不参与编辑和校验。
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// 绕 X 轴旋转角度，度。
        /// </summary>
        public double X { get; set; }

        /// <summary>
        /// 绕 Y 轴旋转角度，度。
        /// </summary>
        public double Y { get; set; }

        /// <summary>
        /// 绕 Z 轴旋转角度，度。
        /// </summary>
        public double Z { get; set; }

        /// <summary>
        /// 复制一份，修改副本不影响原对象。
        /// </summary>
        public ProjectionRotationSettings Clone()
        {
            // 1、逐项复制。
            return new ProjectionRotationSettings
            {
                Enabled = Enabled,
                X = X,
                Y = Y,
                Z = Z
            };
        }
    }
}
