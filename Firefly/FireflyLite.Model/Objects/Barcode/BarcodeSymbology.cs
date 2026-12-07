namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 统一条码对象内部的码制分类。数值属于本项目，不映射第三方 SDK。
    /// 枚举存在仅代表配置模型受支持，不代表编码器已经实现。
    /// </summary>
    public enum BarcodeSymbology
    {
        /// <summary>Code 39。</summary>
        Code39 = 1,

        /// <summary>Code 128。</summary>
        Code128 = 2,

        /// <summary>EAN-13。</summary>
        Ean13 = 3,

        /// <summary>EAN-8。</summary>
        Ean8 = 4,

        /// <summary>UPC-A。</summary>
        UpcA = 5,

        /// <summary>标准 QR Code。</summary>
        QrCode = 6,

        /// <summary>DataMatrix ECC200。</summary>
        DataMatrix = 7,

        /// <summary>PDF417。</summary>
        Pdf417 = 8
    }

    /// <summary>用于属性面板的内部参数类别，不是独立工程对象。</summary>
    public enum BarcodeFamily
    {
        /// <summary>线性条码。</summary>
        Linear = 1,

        /// <summary>矩阵条码。</summary>
        Matrix = 2,

        /// <summary>堆叠式条码。</summary>
        Stacked = 3
    }
}
