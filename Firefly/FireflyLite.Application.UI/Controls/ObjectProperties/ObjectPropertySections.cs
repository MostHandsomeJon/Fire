using System;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 对象属性栏里的页签（属性分组）。一个对象具备哪些能力，就显示哪些页签。
    /// 页签顺序固定：属性、变换、对象处理、曲面贴合、激光参数。
    /// </summary>
    [Flags]
    public enum ObjectPropertySections
    {
        /// <summary>
        /// 没有任何页签。
        /// </summary>
        None = 0,

        /// <summary>
        /// 「属性」页签：基本信息（对象名称、显示、参与模拟演示）。
        /// </summary>
        Basic = 1,

        /// <summary>
        /// 「变换」页签：位置与尺寸。尺寸是否可编辑由 <see cref="ObjectPropertyProfile.HasSize"/> 决定。
        /// </summary>
        PositionAndSize = 2,

        /// <summary>
        /// 「对象处理」页签：填充。
        /// </summary>
        Hatch = 4,

        /// <summary>
        /// 「曲面贴合」页签：曲面投影 / 包裹。
        /// </summary>
        Projection = 8,

        /// <summary>
        /// 「激光参数」页签。
        /// </summary>
        Laser = 16,

        /// <summary>已接入的离线对象专属属性。</summary>
        Specific = 32,
    }
}
