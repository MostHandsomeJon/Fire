using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Resources;
using FireflyLite.Model.Hatch;

namespace FireflyLite.Application.UI.Controls.Hatch
{
    /// <summary>
    /// 填充类型选择。八个图标按钮，排成 4 列 2 行，顺序与金橙子截图一致。
    /// 按钮与类型的对应关系固定写在构造函数中，构造时会核对它与 <see cref="HatchUiCapabilities.SelectableTypes"/> 一致，不一致直接抛出异常。
    /// 选中项用强调色，其它用次要色。点已选中的类型不会再次发事件。
    /// </summary>
    [DefaultEvent("SelectedTypeChanged")]
    [DefaultProperty("SelectedType")]
    public partial class HatchModeSelector : UserControl
    {
        /// <summary>
        /// 按钮到填充类型的对应表，用于点击时判断是哪一个类型。
        /// </summary>
        private readonly Dictionary<IconButton, HatchType> _typeByButton = new Dictionary<IconButton, HatchType>();

        /// <summary>
        /// 当前选中的类型。默认单向直线。
        /// </summary>
        private HatchType _selectedType = HatchType.Unidirectional;

        /// <summary>
        /// 创建选择器。按钮和布局由设计器生成，图标与类型映射在这里补上。
        /// </summary>
        public HatchModeSelector()
        {
            // 1、设计器已经放好八颗按钮并写上文字。
            InitializeComponent();

            // 2、补图标、类型映射和点击事件；图标在构造函数里设置，设计器不依赖资源加载。
            BindButton(_modeUnidirectional, HatchType.Unidirectional, UiIcons.FillSingleLine);
            BindButton(_modeBidirectional, HatchType.Bidirectional, UiIcons.FillDoubleLine);
            BindButton(_modePolyline, HatchType.Polyline, UiIcons.FillZigzag);
            BindButton(_modeArbitraryAngle, HatchType.ArbitraryAngle, UiIcons.FillArbitraryAngle);
            BindButton(_modeContour, HatchType.Contour, UiIcons.FillConcentric);
            BindButton(_modeBow, HatchType.Bow, UiIcons.FillArc);
            BindButton(_modeOptimizedBow, HatchType.OptimizedBow, UiIcons.FillOptimizedArc);
            BindButton(_modeBackground, HatchType.Background, UiIcons.FillWave);

            IReadOnlyList<HatchType> types = HatchUiCapabilities.SelectableTypes;
            if (_typeByButton.Count != types.Count || _layout.Controls.Count != types.Count)
            {
                throw new InvalidOperationException("填充类型与按钮数量不一致。");
            }

            var seen = new HashSet<HatchType>();
            for (int index = 0; index < types.Count; index++)
            {
                var button = _layout.GetControlFromPosition(index % _layout.ColumnCount, index / _layout.ColumnCount) as IconButton;
                HatchType type;
                if (button == null || !_typeByButton.TryGetValue(button, out type) ||
                    type != types[index] || !seen.Add(type))
                {
                    throw new InvalidOperationException("填充类型与按钮映射或排列顺序不一致。");
                }
            }

            // 4、按默认类型刷新一次，设计页和运行时的选中态一致。
            ApplySelection();
        }

        /// <summary>
        /// 当前选中的填充类型。只能是界面可选类型，否则抛出异常。
        /// 程序写入不触发 <see cref="SelectedTypeChanged"/>，只有用户点击才会触发。
        /// </summary>
        [Category("数据")]
        [DefaultValue(HatchType.Unidirectional)]
        [Description("当前选中的填充类型。只能是界面可选类型。程序写入不触发 SelectedTypeChanged。")]
        public HatchType SelectedType
        {
            get
            {
                // 1、返回当前选中类型。
                return _selectedType;
            }
            set
            {
                // 2、不可选类型不能被选中，直接拒绝。
                if (!HatchUiCapabilities.IsSelectable(value))
                {
                    throw new ArgumentException("填充类型不可选: " + value, "value");
                }

                // 3、记下新类型，只刷新按钮外观，不发事件。
                _selectedType = value;
                ApplySelection();
            }
        }

        /// <summary>
        /// 用户点击了另一种填充类型。点已选中的类型不触发。
        /// 参数为空，新类型请读 <see cref="SelectedType"/>。
        /// </summary>
        [Category("行为")]
        [Description("用户点击了另一种填充类型时触发。程序写入 SelectedType 时不触发。")]
        public event EventHandler SelectedTypeChanged;

        /// <summary>
        /// 绑定一颗按钮：记录它代表的类型，设置图标，并挂上点击事件。
        /// </summary>
        private void BindButton(IconButton button, HatchType type, Image icon)
        {
            // 1、类型映射与图标。
            _typeByButton.Add(button, type);
            button.IconImage = icon;

            // 2、点击事件只绑定一次，统一处理。
            button.Click += OnModeClick;
        }

        /// <summary>
        /// 用户点击某个类型按钮。
        /// </summary>
        private void OnModeClick(object sender, EventArgs e)
        {
            // 1、找不到对应类型说明不是本控件的按钮，忽略。
            IconButton button = sender as IconButton;
            HatchType type;
            if (button == null || !_typeByButton.TryGetValue(button, out type))
            {
                return;
            }

            // 2、点的是已选中的类型，不改也不发事件。
            if (type == _selectedType)
            {
                return;
            }

            // 3、记下新类型，刷新外观，再通知外面。
            SelectedType = type;
            RaiseSelectedTypeChanged();
        }

        /// <summary>
        /// 按当前类型刷新全部按钮：选中用强调色，其它用次要色。
        /// </summary>
        private void ApplySelection()
        {
            // 1、逐颗按映射表刷新，映射表和按钮一一对应。
            foreach (KeyValuePair<IconButton, HatchType> pair in _typeByButton)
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
