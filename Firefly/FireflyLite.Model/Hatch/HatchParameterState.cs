namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 某类型下某参数在界面中的状态。
    /// <see cref="Hidden"/> 不显示；<see cref="Disabled"/> 显示但灰掉，不能编辑；<see cref="Enabled"/> 可以编辑。
    /// 灰显的参数不参与编辑和验证。
    /// </summary>
    public enum HatchParameterState
    {
        /// <summary>
        /// 不显示。
        /// </summary>
        Hidden = 0,

        /// <summary>
        /// 显示但灰掉，不能编辑。
        /// </summary>
        Disabled = 1,

        /// <summary>
        /// 显示且可编辑（仍受前置条件和「启用填充」约束）。
        /// </summary>
        Enabled = 2
    }
}
