using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Resources;
using FireflyLite.Model.Projection;

namespace FireflyLite.Application.UI.Controls.ProjectionWrap
{
    /// <summary>
    /// 投影 / 包裹模式选择。六个图标按钮，排成 3 列 2 行：
    /// 投影、包裹、包裹 XY / 圆柱包裹、球面包裹、旋转体包裹。
    /// 按钮与模式的对应关系固定写在构造函数中，构造时会核对它与 <see cref="ProjectionUiCapabilities.SelectableTypes"/> 一致，不一致直接抛出异常。
    /// 选中项用强调色，其它用次要色。点已选中的模式不会再次发事件。
    /// </summary>
    [DefaultEvent("SelectedTypeChanged")]
    [DefaultProperty("SelectedType")]
    public partial class ProjectionModeSelector : UserControl
    {
        /// <summary>
        /// 按钮到模式的对应表，用于点击时判断是哪一个模式。
        /// </summary>
        private readonly Dictionary<IconButton, ProjectionType> _typeByButton = new Dictionary<IconButton, ProjectionType>();

        /// <summary>
        /// 当前选中的模式。默认投影。
        /// </summary>
        private ProjectionType _selectedType = ProjectionType.Projection;

        /// <summary>
        /// 创建选择器。按钮和布局由设计器生成，图标与模式映射在这里补上。
        /// </summary>
        public ProjectionModeSelector()
        {
            // 1、设计器已经放好六颗按钮并写上文字。
            InitializeComponent();

            // 2、补图标、模式映射和点击事件；图标在构造函数里设置，设计器不依赖资源加载。
            BindButton(_modeProjection, ProjectionType.Projection, UiIcons.ProjectionProject);
            BindButton(_modeWrap, ProjectionType.Wrap, UiIcons.ProjectionWrap);
            BindButton(_modeWrapXY, ProjectionType.WrapXY, UiIcons.ProjectionWrapXY);
            BindButton(_modeCylinder, ProjectionType.CylinderWrap, UiIcons.ProjectionCylinder);
            BindButton(_modeSphere, ProjectionType.SphereWrap, UiIcons.ProjectionSphere);
            BindButton(_modeRevolution, ProjectionType.RevolutionWrap, UiIcons.ProjectionRevolution);

            // 3、核对按钮数量、排列位置与能力规则里的可选模式一致。
            IReadOnlyList<ProjectionType> types = ProjectionUiCapabilities.SelectableTypes;
            if (_typeByButton.Count != types.Count || _layout.Controls.Count != types.Count)
            {
                throw new InvalidOperationException("投影模式与按钮数量不一致。");
            }

            HashSet<ProjectionType> seen = new HashSet<ProjectionType>();
            for (int index = 0; index < types.Count; index++)
            {
                IconButton button = _layout.GetControlFromPosition(index % _layout.ColumnCount, index / _layout.ColumnCount) as IconButton;
                ProjectionType type;
                if (button == null || !_typeByButton.TryGetValue(button, out type) ||
                    type != types[index] || !seen.Add(type))
                {
                    throw new InvalidOperationException("投影模式与按钮映射或排列顺序不一致。");
                }
            }

            // 4、按默认模式刷新一次，设计页和运行时的选中态一致。
            ApplySelection();
        }

        /// <summary>
        /// 当前选中的模式。只能是界面可选模式，否则抛出异常。
        /// 程序写入不触发 <see cref="SelectedTypeChanged"/>，只有用户点击才会触发。
        /// </summary>
        [Category("数据")]
        [DefaultValue(ProjectionType.Projection)]
        [Description("当前选中的投影 / 包裹模式。只能是界面可选模式。程序写入不触发 SelectedTypeChanged。")]
        public ProjectionType SelectedType
        {
            get
            {
                // 1、返回当前选中模式。
                return _selectedType;
            }
            set
            {
                // 2、不可选模式不能被选中，直接拒绝。
                if (!ProjectionUiCapabilities.IsSelectable(value))
                {
                    throw new ArgumentException("投影模式不可选: " + value, "value");
                }

                // 3、记下新模式，只刷新按钮外观，不发事件。
                _selectedType = value;
                ApplySelection();
            }
        }

        /// <summary>
        /// 用户点击了另一种模式。点已选中的模式不触发。
        /// 参数为空，新模式请读 <see cref="SelectedType"/>。
        /// </summary>
        [Category("行为")]
        [Description("用户点击了另一种模式时触发。程序写入 SelectedType 时不触发。")]
        public event EventHandler SelectedTypeChanged;

        /// <summary>
        /// 绑定一颗按钮：记录它代表的模式，设置图标，并挂上点击事件。
        /// </summary>
        private void BindButton(IconButton button, ProjectionType type, Image icon)
        {
            // 1、模式映射与图标。
            _typeByButton.Add(button, type);
            button.IconImage = icon;

            // 2、点击事件只绑定一次，统一处理。
            button.Click += OnModeClick;
        }

        /// <summary>
        /// 用户点击某个模式按钮。
        /// </summary>
        private void OnModeClick(object sender, EventArgs e)
        {
            // 1、找不到对应模式说明不是本控件的按钮，忽略。
            IconButton button = sender as IconButton;
            ProjectionType type;
            if (button == null || !_typeByButton.TryGetValue(button, out type))
            {
                return;
            }

            // 2、点的是已选中的模式，不改也不发事件。
            if (type == _selectedType)
            {
                return;
            }

            // 3、记下新模式，刷新外观，再通知外面。
            SelectedType = type;
            RaiseSelectedTypeChanged();
        }

        /// <summary>
        /// 按当前模式刷新全部按钮：选中用强调色，其它用次要色。
        /// </summary>
        private void ApplySelection()
        {
            // 1、逐颗按映射表刷新，映射表和按钮一一对应。
            foreach (KeyValuePair<IconButton, ProjectionType> pair in _typeByButton)
            {
                bool selected = pair.Value == _selectedType;
                pair.Key.Variant = selected ? IconButtonVariant.Accent : IconButtonVariant.Secondary;
            }
        }

        /// <summary>
        /// 触发 <see cref="SelectedTypeChanged"/>。
        /// </summary>
        private void RaiseSelectedTypeChanged()
        {
            // 1、先取到本地变量，避免读取事件和调用之间被别处改掉。
            EventHandler handler = SelectedTypeChanged;
            if (handler != null)
            {
                handler(this, EventArgs.Empty);
            }
        }
    }
}
