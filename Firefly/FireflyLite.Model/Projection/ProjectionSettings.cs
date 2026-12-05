namespace FireflyLite.Model.Projection
{
    /// <summary>
    /// 一个对象的投影 / 包裹配置。每个支持投影的对象只有一份。
    /// 只保存配置，不保存派生结果。
    /// 当前模式不适用的参数（例如球面包裹下的 Y 方向包裹）仍然保留原值，切回支持它的模式时原样恢复；
    /// 它们是否参与几何计算，由后续的 IsEffective 规则决定，不能直接假定旧值有效。
    /// </summary>
    public sealed class ProjectionSettings
    {
        /// <summary>
        /// 默认最大垂直线，毫米。
        /// </summary>
        public const double DefaultMaxVerticalLine = 0.01;

        /// <summary>
        /// 创建默认配置：未启用，投影模式，移除未相交线段开启，其余开关关闭，数值取默认。
        /// </summary>
        public ProjectionSettings()
        {
            // 1、默认值只是起点，界面和校验以它为基础。
            Enabled = false;
            Type = ProjectionType.Projection;
            WrapAlongY = false;
            RemoveNoIntersection = true;
            MaxVerticalLine = DefaultMaxVerticalLine;
            ProjectToLowerSurface = false;
            ZLimit = 0;
            Diameter = 400;
            Offset = -150;
            Reduce = new ProjectionReduceSettings();
            Rotation = new ProjectionRotationSettings();
        }

        /// <summary>
        /// 是否启用投影 / 包裹。关闭时保留配置，所有参数都不可编辑。
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// 投影 / 包裹模式。
        /// </summary>
        public ProjectionType Type { get; set; }

        /// <summary>
        /// Y 方向包裹。
        /// </summary>
        public bool WrapAlongY { get; set; }

        /// <summary>
        /// 移除未相交线段。
        /// </summary>
        public bool RemoveNoIntersection { get; set; }

        /// <summary>
        /// 最大垂直线，毫米。
        /// </summary>
        public double MaxVerticalLine { get; set; }

        /// <summary>
        /// 下曲面投影。
        /// </summary>
        public bool ProjectToLowerSurface { get; set; }

        /// <summary>
        /// Z 极限值，毫米。
        /// </summary>
        public double ZLimit { get; set; }

        /// <summary>
        /// 直径，毫米。
        /// </summary>
        public double Diameter { get; set; }

        /// <summary>
        /// 偏移，毫米。
        /// </summary>
        public double Offset { get; set; }

        /// <summary>
        /// 路径简化设置。永不为 null。
        /// </summary>
        public ProjectionReduceSettings Reduce { get; private set; }

        /// <summary>
        /// 旋转设置。永不为 null。
        /// </summary>
        public ProjectionRotationSettings Rotation { get; private set; }

        /// <summary>
        /// 深复制整份配置。修改副本不影响原对象，用于「取消恢复上次提交」。
        /// </summary>
        public ProjectionSettings Clone()
        {
            // 1、先复制标量字段。
            ProjectionSettings copy = new ProjectionSettings
            {
                Enabled = Enabled,
                Type = Type,
                WrapAlongY = WrapAlongY,
                RemoveNoIntersection = RemoveNoIntersection,
                MaxVerticalLine = MaxVerticalLine,
                ProjectToLowerSurface = ProjectToLowerSurface,
                ZLimit = ZLimit,
                Diameter = Diameter,
                Offset = Offset
            };

            // 2、两组参数各复制成新对象。
            copy.Reduce = Reduce.Clone();
            copy.Rotation = Rotation.Clone();
            return copy;
        }
    }
}
