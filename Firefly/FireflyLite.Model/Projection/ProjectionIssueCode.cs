namespace FireflyLite.Model.Projection
{
    /// <summary>
    /// 投影 / 包裹配置的校验问题代码。界面按代码选择提示，业务代码按代码判断，不比较文字。
    /// </summary>
    public enum ProjectionIssueCode
    {
        /// <summary>
        /// 模式不在界面可选范围内。
        /// </summary>
        TypeNotAvailable = 0,

        /// <summary>
        /// 数值不是有限数（NaN 或无穷）。
        /// </summary>
        ValueNotFinite = 1,

        /// <summary>
        /// 数值不能为负。
        /// </summary>
        ValueNegative = 2
    }
}
