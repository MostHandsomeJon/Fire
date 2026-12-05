using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 圆形复选框。外层是 UserControl，左侧是自绘的圆形勾选框（CircleCheckGlyph），
    /// 右侧是文字标签（caption）。点文字也能切换勾选，状态以 glyph 为准。
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent(nameof(CheckedChanged))]
    [DefaultProperty(nameof(Text))]
    public partial class CircleCheckBox : UserControl
    {
        /// <summary>
        /// 创建控件：把 glyph 的状态变化转发到本控件，并让点击文字等同于点击圆圈。
        /// </summary>
        public CircleCheckBox()
        {
            InitializeComponent();

            // 勾选状态的真正来源是 glyph，这里原样转发出去。
            glyph.CheckedChanged += (s, e) => CheckedChanged?.Invoke(this, e);
            glyph.CheckStateChanged += (s, e) => CheckStateChanged?.Invoke(this, e);

            // 点文字时切换勾选，与点圆圈效果一致。
            caption.Click += (s, e) => glyph.ActivateFromCaption();
        }

        /// <summary>
        /// 显示文字。赋值后同步到右侧的 caption 标签。
        /// </summary>
        [Browsable(true)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Visible)]
        public override string Text
        {
            get
            {
                return base.Text;
            }
            set
            {
                base.Text = value;
                // 设计器初始化时 caption 可能还未创建，需判空。
                if (caption != null)
                {
                    caption.Text = base.Text;
                }
            }
        }

        /// <summary>
        /// 是否勾选。读写都直接转到内部 glyph。
        /// </summary>
        [DefaultValue(false)]
        [Bindable(true)]
        public bool Checked
        {
            get
            {
                return glyph.Checked;
            }
            set
            {
                glyph.Checked = value;
            }
        }

        /// <summary>
        /// 三态勾选状态（未选 / 选中 / 半选）。转到 glyph。
        /// </summary>
        [DefaultValue(CheckState.Unchecked)]
        public CheckState CheckState
        {
            get
            {
                return glyph.CheckState;
            }
            set
            {
                glyph.CheckState = value;
            }
        }

        /// <summary>
        /// 是否启用三态。开启后可切到半选（Indeterminate）。
        /// </summary>
        [DefaultValue(false)]
        public bool ThreeState
        {
            get
            {
                return glyph.ThreeState;
            }
            set
            {
                glyph.ThreeState = value;
            }
        }

        /// <summary>
        /// 文字对齐方式。作用于右侧 caption 标签，不影响圆圈位置。
        /// </summary>
        [DefaultValue(System.Drawing.ContentAlignment.MiddleLeft)]
        public System.Drawing.ContentAlignment TextAlign
        {
            get
            {
                return caption.TextAlign;
            }
            set
            {
                caption.TextAlign = value;
            }
        }

        /// <summary>
        /// 勾选状态变化（Checked 改变时触发）。由 glyph 转发。
        /// </summary>
        public event EventHandler CheckedChanged;

        /// <summary>
        /// 三态状态变化（CheckState 改变时触发）。由 glyph 转发。
        /// </summary>
        public event EventHandler CheckStateChanged;
    }
}
