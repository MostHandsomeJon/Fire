using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 深色普通按钮共用基类。保留 WinForms Button 的点击、快捷键、对话框及
    /// 可访问性行为，仅负责主题绘制和视觉状态；不调用业务代码。
    /// </summary>
    public class FireflyTextButton : Button
    {
        private readonly bool _primary;
        private bool _hover;
        private bool _mousePressed;
        private bool _spacePressed;
        private int _cornerRadius = 4;
        private ButtonIconKind _toolbarIcon;
        private bool _showIconText = true;
        private bool _iconAboveText;
        private bool _selectedAppearance;

        /// <summary>工具栏图标在文字上方绘制；普通按钮默认保持横向布局。</summary>
        [Category("Firefly 外观")]
        [DefaultValue(false)]
        public bool IconAboveText
        {
            get => _iconAboveText;
            set { if (_iconAboveText == value) return; _iconAboveText = value; RefreshContentLayout(); }
        }

        /// <summary>显示当前工具的选中外观，不影响原生点击及命令状态。</summary>
        [Category("Firefly 外观")]
        [DefaultValue(false)]
        public bool SelectedAppearance
        {
            get => _selectedAppearance;
            set { if (_selectedAppearance == value) return; _selectedAppearance = value; Invalidate(); }
        }

        /// <summary>供设计器实例化基类；默认使用次按钮配色。</summary>
        public FireflyTextButton() : this(false) { }

        /// <summary>由具体按钮指定主题角色，保留原有尺寸和原生 Button 契约。</summary>
        protected FireflyTextButton(bool primary)
        {
            _primary = primary;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                     ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            FlatStyle = FlatStyle.Flat;
            FlatAppearance.BorderSize = 0;
            UseVisualStyleBackColor = false;
            Font = FireflyTheme.UiFont;
            Size = new Size(72, 28);
            Cursor = Cursors.Hand;
        }

        /// <summary>逻辑像素圆角半径。0 为直角，由设计器或业务布局按需配置。</summary>
        [Category("Firefly 外观")]
        [Description("96 DPI 下的圆角半径，0 表示直角。")]
        [DefaultValue(4)]
        public int CornerRadius
        {
            get { return _cornerRadius; }
            set
            {
                _cornerRadius = Math.Max(0, value);
                Invalidate();
            }
        }

        /// <summary>共享矢量图标；None 保留普通文字按钮外观。</summary>
        [Category("Firefly 外观")]
        [DefaultValue(ButtonIconKind.None)]
        public ButtonIconKind ToolbarIcon
        {
            get { return _toolbarIcon; }
            set { if (_toolbarIcon == value) return; _toolbarIcon = value; RefreshContentLayout(); }
        }

        /// <summary>是否绘制图标旁文字，不修改原始 Text 或辅助访问名称。</summary>
        [Category("Firefly 外观")]
        [DefaultValue(true)]
        public bool ShowIconText
        {
            get { return _showIconText; }
            set { if (_showIconText == value) return; _showIconText = value; RefreshContentLayout(); }
        }

        /// <summary>视觉属性变化时刷新父布局。</summary>
        private void RefreshContentLayout()
        {
            Invalidate();
            if (Parent != null) Parent.PerformLayout(this, "PreferredSize");
        }

        /// <summary>96 DPI 逻辑尺寸换算为实际像素。</summary>
        private int ScaleLogical(int pixels)
        {
            return Math.Max(1, (int)Math.Round(pixels * DeviceDpi / 96d));
        }

        /// <summary>图标按钮使用紧凑推荐尺寸，其余按钮沿用原生测量。</summary>
        public override Size GetPreferredSize(Size proposedSize)
        {
            if (ButtonIcons.FromKind(_toolbarIcon) == null) return base.GetPreferredSize(proposedSize);
            int icon = ScaleLogical(18);
            int pad = ScaleLogical(6);
            if (_iconAboveText && _showIconText && !string.IsNullOrEmpty(Text))
                return new Size(Math.Max(icon + 2 * pad, TextRenderer.MeasureText(Text, Font).Width + pad),
                    icon + Font.Height + 2 * pad + ScaleLogical(2));
            int width = icon + 2 * pad;
            if (_showIconText && !string.IsNullOrEmpty(Text))
                width += ScaleLogical(4) + TextRenderer.MeasureText(Text, Font,
                    Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width;
            return new Size(width, Math.Max(ScaleLogical(28), Font.Height + 2 * pad));
        }

        /// <summary>按禁用、有效按下、悬停、常态的优先级解析背景色。</summary>
        protected Color ResolveBackground()
        {
            if (!Enabled)
                return FireflyTheme.ActionButtonDisabledBack;
            // 拖出按钮时不显示鼠标按下色；空格按下不依赖鼠标位置。
            if (_spacePressed || (_mousePressed && _hover))
                return _primary ? FireflyTheme.PrimaryButtonPressed : FireflyTheme.SecondaryButtonPressed;
            if (_selectedAppearance) return FireflyTheme.PrimaryButton;
            if (_hover)
                return _primary ? FireflyTheme.PrimaryButtonHover : FireflyTheme.SecondaryButtonHover;
            return _primary ? FireflyTheme.PrimaryButton : FireflyTheme.SecondaryButtonBack;
        }

        /// <summary>绘制深色背景、圆角、焦点边框及文字。</summary>
        protected override void OnPaint(PaintEventArgs e)
        {
            if (ClientSize.Width <= 1 || ClientSize.Height <= 1)
                return;

            // 1、圆角外侧使用宿主的背景，避免出现系统默认白色四角。
            Color host = Parent == null ? FireflyTheme.ContentBack : Parent.BackColor;
            if (host.A != 255)
                host = FireflyTheme.ContentBack;
            using (var background = new SolidBrush(host))
                e.Graphics.FillRectangle(background, ClientRectangle);

            // 2、统一状态配色；禁用优先，焦点仅在启用且需要键盘提示时显示。
            Color text = !Enabled ? FireflyTheme.ActionButtonDisabledText :
                (_hover ? FireflyTheme.ActionButtonHoverText : FireflyTheme.ActionButtonText);
            Color border = !Enabled ? FireflyTheme.ActionButtonDisabledBorder :
                (Focused && ShowFocusCues ? FireflyTheme.ActionButtonFocusBorder :
                    (_primary ? FireflyTheme.PrimaryButtonBorder : FireflyTheme.SecondaryButtonBorder));

            // 3、根据当前绘制 DPI 缩放圆角，并约束到实际客户区，防止小尺寸溢出。
            var bounds = new Rectangle(0, 0, ClientSize.Width - 1, ClientSize.Height - 1);
            int maximum = Math.Min(bounds.Width, bounds.Height) / 2;
            int radius = (int)Math.Min(maximum, Math.Round(_cornerRadius * (double)e.Graphics.DpiX / 96d));
            GraphicsState state = e.Graphics.Save();
            try
            {
                e.Graphics.SmoothingMode = SmoothingMode.AntiAlias;
                using (var path = CreateShape(bounds, radius))
                using (var brush = new SolidBrush(ResolveBackground()))
                using (var pen = new Pen(border))
                {
                    e.Graphics.FillPath(brush, path);
                    e.Graphics.DrawPath(pen, path);
                }
            }
            finally
            {
                // GDI+ 状态必须恢复，避免影响后续文字绘制。
                e.Graphics.Restore(state);
            }

            // 4、文字保持原有居中方式，空间不足使用省略号；快捷键下划线遵循系统设置。
            TextFormatFlags flags = TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter |
                                    TextFormatFlags.SingleLine | TextFormatFlags.EndEllipsis;
            if (!UseMnemonic)
                flags |= TextFormatFlags.NoPrefix;
            else if (!ShowKeyboardCues)
                flags |= TextFormatFlags.HidePrefix;
            // 5、图标与文字共用状态色；紧凑模式仅隐藏文字绘制。
            var icon = ButtonIcons.FromKind(_toolbarIcon);
            if (icon == null)
            {
                TextRenderer.DrawText(e.Graphics, Text, Font, ClientRectangle, text, flags);
                return;
            }
            int pad = Math.Min(ScaleLogical(4), Math.Max(0, (ClientSize.Width - 1) / 2));
            int side = Math.Min(ScaleLogical(18), Math.Min(ClientSize.Width - 2 * pad, ClientSize.Height - 2));
            if (side <= 0) return;
            bool show = _showIconText && !string.IsNullOrEmpty(Text);
            // 垂直图标文字布局只影响外观，不改变按钮原有 Text、快捷键或辅助访问。
            if (_iconAboveText && show)
            {
                int line = Math.Min(Font.Height + 2, ClientSize.Height);
                int iconSpace = Math.Max(0, ClientSize.Height - line - 2);
                int glyph = Math.Min(side, iconSpace);
                if (glyph > 0) icon.Draw(e.Graphics, new Rectangle((ClientSize.Width - glyph) / 2,
                    (iconSpace - glyph) / 2, glyph, glyph),
                    new ButtonIconRenderContext(text, Enabled, e.Graphics.DpiX / 96f, 1.5f));
                TextRenderer.DrawText(e.Graphics, Text, Font,
                    new Rectangle(0, ClientSize.Height - line - 1, ClientSize.Width, line), text, flags);
                return;
            }
            int gap = show ? ScaleLogical(4) : 0;
            int textWidth = show ? Math.Min(Math.Max(0, ClientSize.Width - 2 * pad - side - gap),
                TextRenderer.MeasureText(Text, Font, Size.Empty, TextFormatFlags.SingleLine | TextFormatFlags.NoPadding).Width) : 0;
            if (textWidth == 0) gap = 0;
            int x = (ClientSize.Width - side - gap - textWidth) / 2;
            icon.Draw(e.Graphics, new Rectangle(x, (ClientSize.Height - side) / 2, side, side),
                new ButtonIconRenderContext(text, Enabled, e.Graphics.DpiX / 96f, 1.5f));
            if (textWidth > 0)
                TextRenderer.DrawText(e.Graphics, Text, Font,
                    new Rectangle(x + side + gap, 0, textWidth, ClientSize.Height), text, flags | TextFormatFlags.NoPadding);
        }

        /// <summary>创建已限制半径的圆角路径，调用方负责释放。</summary>
        private static GraphicsPath CreateShape(Rectangle bounds, int radius)
        {
            var path = new GraphicsPath();
            if (radius <= 0)
            {
                path.AddRectangle(bounds);
                return path;
            }
            // 四段圆弧闭合成一个路径，边框与填充共用相同轮廓。
            int d = radius * 2;
            path.AddArc(bounds.Left, bounds.Top, d, d, 180, 90);
            path.AddArc(bounds.Right - d, bounds.Top, d, d, 270, 90);
            path.AddArc(bounds.Right - d, bounds.Bottom - d, d, d, 0, 90);
            path.AddArc(bounds.Left, bounds.Bottom - d, d, d, 90, 90);
            path.CloseFigure();
            return path;
        }

        /// <summary>鼠标进入，刷新悬停状态。</summary>
        protected override void OnMouseEnter(EventArgs e)
        {
            _hover = Enabled;
            Invalidate();
            base.OnMouseEnter(e);
        }

        /// <summary>鼠标离开，只清除悬停，保持原生拖出再拖回的点击语义。</summary>
        protected override void OnMouseLeave(EventArgs e)
        {
            _hover = false;
            Invalidate();
            base.OnMouseLeave(e);
        }

        /// <summary>记录左键按下的视觉状态，点击仍由原生 Button 处理。</summary>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (Enabled && e.Button == MouseButtons.Left)
            {
                _mousePressed = true;
                _hover = ClientRectangle.Contains(e.Location);
                Invalidate();
            }
        }

        /// <summary>松开左键时先恢复视觉状态，再交还原生事件处理。</summary>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Left)
            {
                _mousePressed = false;
                _hover = Enabled && ClientRectangle.Contains(e.Location);
                Invalidate();
            }
            base.OnMouseUp(e);
        }

        /// <summary>鼠标捕获被取消后清除按下态，避免状态残留。</summary>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            if (!Capture)
            {
                _mousePressed = false;
                Invalidate();
            }
            base.OnMouseCaptureChanged(e);
        }

        /// <summary>空格键按下时更新视觉反馈，不拦截或重复发送点击。</summary>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (Enabled && e.KeyCode == Keys.Space)
            {
                _spacePressed = true;
                Invalidate();
            }
            base.OnKeyDown(e);
        }

        /// <summary>空格键释放后恢复视觉反馈，原生按钮负责触发点击。</summary>
        protected override void OnKeyUp(KeyEventArgs e)
        {
            if (e.KeyCode == Keys.Space)
            {
                _spacePressed = false;
                Invalidate();
            }
            base.OnKeyUp(e);
        }

        /// <summary>禁用时清理瞬时状态，重新启用不保留旧按下或悬停色。</summary>
        protected override void OnEnabledChanged(EventArgs e)
        {
            if (!Enabled)
            {
                _hover = false;
                _mousePressed = false;
                _spacePressed = false;
            }
            Invalidate();
            base.OnEnabledChanged(e);
        }

        /// <summary>获得焦点后刷新边框。</summary>
        protected override void OnGotFocus(EventArgs e)
        {
            Invalidate();
            base.OnGotFocus(e);
        }

        /// <summary>失去焦点后清除键盘按下状态并刷新边框。</summary>
        protected override void OnLostFocus(EventArgs e)
        {
            _spacePressed = false;
            Invalidate();
            base.OnLostFocus(e);
        }
    }
}
