using System.Collections.Generic;

namespace FireflyLite.Model.Devices
{
    /// <summary>
    /// 相机内参文件。单目一组，双目左右两组。
    /// </summary>
    public sealed class CameraIntrinsicConfig
    {
        /// <summary>
        /// 内参资源 Key。
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        /// 相机牌子。必须和设备一致。
        /// </summary>
        public string Brand { get; set; }

        /// <summary>
        /// 单目 Mono 或双目 Stereo。必须和设备一致。
        /// </summary>
        public string CameraType { get; set; }

        /// <summary>
        /// 成像单元。单目 1 个，双目 2 个。
        /// </summary>
        public List<CameraIntrinsicUnit> Cameras { get; set; }
    }

    /// <summary>
    /// 一个成像单元的内参矩阵和畸变。
    /// </summary>
    public sealed class CameraIntrinsicUnit
    {
        /// <summary>
        /// 显示名称。
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 内参矩阵，3×3，按行存放。
        /// </summary>
        public double[][] Matrix { get; set; }

        /// <summary>
        /// 畸变系数。
        /// </summary>
        public CameraDistortion Distortion { get; set; }
    }

    /// <summary>
    /// 畸变系数。K1、K2、K3 是径向，P1、P2 是切向。
    /// 五个系数都用可空类型：文件里漏写某个系数时读出来是 null，而不是悄悄变成 0，
    /// 这样检查器能把“没写”和“真的是 0”区分开。
    /// </summary>
    public sealed class CameraDistortion
    {
        /// <summary>
        /// 径向畸变 K1。文件里没写时为 null。
        /// </summary>
        public double? K1 { get; set; }

        /// <summary>
        /// 径向畸变 K2。文件里没写时为 null。
        /// </summary>
        public double? K2 { get; set; }

        /// <summary>
        /// 径向畸变 K3。文件里没写时为 null。
        /// </summary>
        public double? K3 { get; set; }

        /// <summary>
        /// 切向畸变 P1。文件里没写时为 null。
        /// </summary>
        public double? P1 { get; set; }

        /// <summary>
        /// 切向畸变 P2。文件里没写时为 null。
        /// </summary>
        public double? P2 { get; set; }
    }

    /// <summary>
    /// 相机到振镜的外参。不绑定品牌、单双目或某台设备。
    /// </summary>
    public sealed class CameraExtrinsicConfig
    {
        /// <summary>
        /// 外参资源自己的 Key，不是相机设备 Key。
        /// </summary>
        public string Key { get; set; }

        /// <summary>
        /// 旋转矩阵，3×3，按行存放。
        /// </summary>
        public double[][] RotationMatrix { get; set; }

        /// <summary>
        /// 平移向量，三个元素。
        /// </summary>
        public double[] TranslationVector { get; set; }
    }
}
