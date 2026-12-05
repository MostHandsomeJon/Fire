namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 几何变换的种类。Presenter 用它决定读取哪一组参数。
    /// </summary>
    public enum TransformKind
    {
        /// <summary>
        /// 移动：相对位移 ΔX、ΔY。
        /// </summary>
        Move = 0,

        /// <summary>
        /// 旋转：角度和旋转中心。
        /// </summary>
        Rotate = 1,

        /// <summary>
        /// 缩放：X、Y 百分比和缩放中心。
        /// </summary>
        Scale = 2,

        /// <summary>
        /// 镜像：翻转方向和镜像基准点。
        /// </summary>
        Mirror = 3,

        /// <summary>
        /// 倾斜：方向、角度和基准点。
        /// </summary>
        Skew = 4
    }
}
