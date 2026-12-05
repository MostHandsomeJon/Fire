namespace FireflyLite.Model.Projection
{
    /// <summary>
    /// 投影 / 包裹面板里的参数。能力规则按它逐项判断；面板不隐藏参数，不适用的只是灰显。
    /// 数值只在内存里使用，不写入工程文件。
    /// </summary>
    public enum ProjectionParameter
    {
        /// <summary>
        /// Y 方向包裹。
        /// </summary>
        WrapAlongY = 0,

        /// <summary>
        /// 移除未相交线段。
        /// </summary>
        RemoveNoIntersection = 1,

        /// <summary>
        /// 最大垂直线（毫米）。
        /// </summary>
        MaxVerticalLine = 2,

        /// <summary>
        /// 下曲面投影。
        /// </summary>
        ProjectToLowerSurface = 3,

        /// <summary>
        /// Z 极限值（毫米）。
        /// </summary>
        ZLimit = 4,

        /// <summary>
        /// 直径（毫米）。
        /// </summary>
        Diameter = 5,

        /// <summary>
        /// 偏移（毫米）。
        /// </summary>
        Offset = 6,

        /// <summary>
        /// 自动减点开关。
        /// </summary>
        AutoReduce = 7,

        /// <summary>
        /// 减点精度（毫米）。只在自动减点开启时可编辑。
        /// </summary>
        ReduceTolerance = 8,

        /// <summary>
        /// 旋转角度开关。面板上叫「旋转角度」，打开后 X、Y、Z 角度才可编辑。
        /// </summary>
        RotateEnabled = 9,

        /// <summary>
        /// 绕 X 轴旋转角度（度）。
        /// </summary>
        RotateX = 10,

        /// <summary>
        /// 绕 Y 轴旋转角度（度）。
        /// </summary>
        RotateY = 11,

        /// <summary>
        /// 绕 Z 轴旋转角度（度）。
        /// </summary>
        RotateZ = 12
    }
}
