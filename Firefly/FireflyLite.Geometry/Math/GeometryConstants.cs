namespace FireflyLite.Geometry
{
    /// <summary>
    /// 通用离线几何计算的数值约定，不包含设备或业务参数。
    /// 容差仅用于明确指定的数值判断，不参与精确相等及哈希计算。
    /// </summary>
    public static class GeometryConstants
    {
        #region 字段与属性

        /// <summary>判断近零向量长度的绝对阈值，沿用原数学库的 1e-9。</summary>
        public const double Epsilon = 1e-9;

        #endregion
    }
}
