using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 标题栏按钮。尺寸、字体、常态色和悬停色都可在设计器里改，不绑死某一套主题。
    /// </summary>
    public class TitleBarButton : System.Windows.Forms.Button
    {
        private bool _close;
        private bool _hovering;
        private Color _normalBack;
        private Color _hoverBack;
        private Color _closeHoverBack;

        /// <summary>
        /// 设计器默认构造。颜色只是初始值，设计器改了会写进 Designer。
        /// </summary>
        public TitleBarButton()
        {
            AutoSize = false;
            Size = new Size(72, 72);
            MinimumSize = Size.Empty;
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            _normalBack = FireflyTheme.TitleButton;
            _hoverBack = FireflyTheme.TitleButtonHover;
            _closeHoverBack = FireflyTheme.CloseHover;
            BackColor = _normalBack;
            ForeColor = FireflyTheme.TitleText;
            Font = FireflyTheme.UiFont;
            Margin = new Padding(0);
            TabStop = false;
            MouseEnter += OnMouseEnter;
            MouseLeave += OnMouseLeave;
        }

        /// <summary>
        /// 是否按关闭按钮使用关闭悬停色。
        /// </summary>
        [Category("Firefly")]
        [Description("为 true 时悬停使用关闭悬停色。")]
        [DefaultValue(false)]
        public bool IsCloseButton
        {
            get
            {
                return _close;
            }
            set
            {
                _close = value;
            }
        }

        /// <summary>
        /// 悬停底色。下一个项目可改成别的颜色。
        /// </summary>
        [Category("Firefly")]
        [Description("鼠标悬停时的底色。")]
        public Color HoverBackColor
        {
            get
            {
                return _hoverBack;
            }
            set
            {
                _hoverBack = value;
            }
        }

        /// <summary>
        /// 关闭按钮悬停底色。
        /// </summary>
        [Category("Firefly")]
        [Description("关闭按钮悬停时的底色。")]
        public Color CloseHoverBackColor
        {
            get
            {
                return _closeHoverBack;
            }
            set
            {
                _closeHoverBack = value;
            }
        }

        /// <summary>
        /// 设计器改 BackColor 时记下常态色，鼠标离开后回到这个颜色。
        /// </summary>
        protected override void OnBackColorChanged(EventArgs e)
        {
            base.OnBackColorChanged(e);
            if (!_hovering)
            {
                _normalBack = BackColor;
            }
        }

        private void OnMouseEnter(object sender, EventArgs e)
        {
            _hovering = true;
            BackColor = _close ? _closeHoverBack : _hoverBack;
        }

        private void OnMouseLeave(object sender, EventArgs e)
        {
            _hovering = false;
            BackColor = _normalBack;
        }
    }
}
