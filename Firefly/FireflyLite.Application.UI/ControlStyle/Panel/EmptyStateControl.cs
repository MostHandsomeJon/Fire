using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>公共只读空状态，仅显示宿主提供的文字，不读取数据或推断业务状态。</summary>
    [ToolboxItem(true)]
    public partial class EmptyStateControl : UserControl
    {
        /// <summary>初始化可视化设计器声明的提示布局。</summary>
        public EmptyStateControl()
        {
            InitializeComponent();
            UpdateAccessibleDescription();
        }

        /// <summary>主要提示，可在设计器中设置。</summary>
        [Category("Firefly 外观")]
        [DefaultValue("暂无数据")]
        public string Heading
        {
            get { return _heading.Text; }
            set
            {
                _heading.Text = value ?? string.Empty;
                UpdateAccessibleDescription();
            }
        }

        /// <summary>辅助说明，保留完整文字与换行。</summary>
        [Category("Firefly 外观")]
        [DefaultValue("")]
        public string Detail
        {
            get { return _detail.Text; }
            set
            {
                _detail.Text = value ?? string.Empty;
                UpdateAccessibleDescription();
            }
        }

        /// <summary>批量更新提示，减少中间布局；不改变宿主选择或发布操作。</summary>
        public void SetMessage(string heading, string detail)
        {
            _layout.SuspendLayout();
            try
            {
                _heading.Text = heading ?? string.Empty;
                _detail.Text = detail ?? string.Empty;
                UpdateAccessibleDescription();
            }
            finally { _layout.ResumeLayout(true); }
        }

        /// <summary>辅助访问提供完整说明，避免窄窗口的视觉省略丢失语义。</summary>
        private void UpdateAccessibleDescription()
        {
            AccessibleName = _heading.Text;
            AccessibleDescription = _detail.Text;
            _heading.AccessibleName = _heading.Text;
            _detail.AccessibleName = _detail.Text;
        }
    }
}
