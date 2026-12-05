namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 几何变换提交的目标。控件只说明「改原对象」还是「改副本」，复制和变换由编辑器完成。
    /// </summary>
    public enum TransformApplyTarget
    {
        /// <summary>
        /// 对当前选中对象直接执行一次变换。
        /// </summary>
        Original = 0,

        /// <summary>
        /// 从提交前的基线复制一个副本，只对副本执行一次变换，原对象保持不动。
        /// </summary>
        Copy = 1
    }
}
