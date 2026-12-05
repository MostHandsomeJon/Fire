using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.ControlStyle.Panel
{
    public partial class StatusLinePanel : UserControl
    {
        public StatusLinePanel()
        {
            InitializeComponent();
        }

        #region 主状态

        /// <summary>
        /// 左侧主状态文本。
        /// </summary>
        [Category("状态")]
        [Description("左侧主状态文本。")]
        public string PrimaryStatus
        {
            get => _primaryLabel.Text;
            set => _primaryLabel.Text = value ?? string.Empty;
        }

        /// <summary>
        /// 主状态文字颜色。
        /// </summary>
        [Category("状态")]
        [Description("主状态文字颜色。")]
        public Color PrimaryStatusColor
        {
            get => _primaryLabel.ForeColor;
            set => _primaryLabel.ForeColor = value;
        }

        /// <summary>
        /// 主状态字体（含字号）。
        /// </summary>
        [Category("状态")]
        [Description("主状态字体（含字号）。")]
        public Font PrimaryStatusFont
        {
            get => _primaryLabel.Font;
            set
            {
                if (value != null)
                    _primaryLabel.Font = value;
            }
        }

        #endregion

        #region 次要状态 1

        /// <summary>
        /// 右侧次要状态 1 文本。
        /// </summary>
        [Category("状态")]
        [Description("右侧次要状态 1 文本。")]
        public string SecondaryStatus1
        {
            get => _secondary1.Text;
            set => _secondary1.Text = value ?? string.Empty;
        }

        /// <summary>
        /// 次要状态 1 文字颜色。
        /// </summary>
        [Category("状态")]
        [Description("次要状态 1 文字颜色。")]
        public Color SecondaryStatus1Color
        {
            get => _secondary1.ForeColor;
            set => _secondary1.ForeColor = value;
        }

        /// <summary>
        /// 次要状态 1 字体（含字号）。
        /// </summary>
        [Category("状态")]
        [Description("次要状态 1 字体（含字号）。")]
        public Font SecondaryStatus1Font
        {
            get => _secondary1.Font;
            set
            {
                if (value != null)
                    _secondary1.Font = value;
            }
        }

        #endregion

        #region 次要状态 2

        /// <summary>
        /// 右侧次要状态 2 文本。
        /// </summary>
        [Category("状态")]
        [Description("右侧次要状态 2 文本。")]
        public string SecondaryStatus2
        {
            get => _secondary2.Text;
            set => _secondary2.Text = value ?? string.Empty;
        }

        /// <summary>
        /// 次要状态 2 文字颜色。
        /// </summary>
        [Category("状态")]
        [Description("次要状态 2 文字颜色。")]
        public Color SecondaryStatus2Color
        {
            get => _secondary2.ForeColor;
            set => _secondary2.ForeColor = value;
        }

        /// <summary>
        /// 次要状态 2 字体（含字号）。
        /// </summary>
        [Category("状态")]
        [Description("次要状态 2 字体（含字号）。")]
        public Font SecondaryStatus2Font
        {
            get => _secondary2.Font;
            set
            {
                if (value != null)
                    _secondary2.Font = value;
            }
        }

        #endregion
    }
}
