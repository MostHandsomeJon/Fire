namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 一类对象的属性能力：属性栏显示哪些页签，位置与尺寸里有没有尺寸，右上角的类型标签写什么。
    /// 只是一份描述，不含任何界面和业务；属性栏据此组装，选中对象的代码决定用哪一份。
    /// </summary>
    public sealed class ObjectPropertyProfile
    {
        /// <summary>
        /// 创建能力描述。
        /// </summary>
        /// <param name="typeCaption">类型标签文字，如「点」「矩形」。</param>
        /// <param name="sections">要显示的页签。</param>
        /// <param name="hasSize">对象是否有尺寸。没有尺寸（如点）时，三个尺寸显示 0.000 且不能编辑，也不显示保持比例。</param>
        public ObjectPropertyProfile(string typeCaption, ObjectPropertySections sections, bool hasSize)
        {
            TypeCaption = typeCaption ?? string.Empty;
            Sections = sections;
            HasSize = hasSize;
        }

        /// <summary>
        /// 类型标签文字。
        /// </summary>
        public string TypeCaption { get; private set; }

        /// <summary>
        /// 要显示的页签。
        /// </summary>
        public ObjectPropertySections Sections { get; private set; }

        /// <summary>
        /// 对象是否有尺寸。
        /// </summary>
        public bool HasSize { get; private set; }

        /// <summary>
        /// 是否包含某个页签。
        /// </summary>
        public bool Has(ObjectPropertySections section)
        {
            return section != ObjectPropertySections.None && (Sections & section) == section;
        }
    }

    /// <summary>
    /// 已定义的对象能力。先放点和矩形，其他对象类型按同样方式增加。
    /// </summary>
    public static class ObjectPropertyProfiles
    {
        private const ObjectPropertySections All =
            ObjectPropertySections.Basic |
            ObjectPropertySections.PositionAndSize |
            ObjectPropertySections.Hatch |
            ObjectPropertySections.Projection |
            ObjectPropertySections.Laser;

        /// <summary>
        /// 点：属性、变换（位置；尺寸固定为 0，不能编辑）、对象处理、曲面贴合、激光参数。
        /// </summary>
        public static readonly ObjectPropertyProfile Point = new ObjectPropertyProfile("点", All, false);

        /// <summary>
        /// 矩形：和点相同的页签，尺寸可编辑。
        /// </summary>
        public static readonly ObjectPropertyProfile Rectangle = new ObjectPropertyProfile("矩形", All, true);
    }
}
