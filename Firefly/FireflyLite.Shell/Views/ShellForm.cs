using System;
using System.Collections.Generic;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Forms;
using FireflyLite.Application.UI.Mvp;

namespace FireflyLite.Shell.Views
{
    /// <summary>
    /// 主窗口。实现 <see cref="IShellView"/>。
    /// 当前单页产品不显示顶部导航；页面直接嵌在 _pageHost。
    /// </summary>
    public partial class ShellForm : FireflyForm, IShellView
    {
        public ShellForm()
        {
            InitializeComponent();
            EnsureShellLayout();

            lblDateTime.MouseDown += OnDateTimeMouseDown;
            lblRunStatus.MouseDown += OnRunStatusMouseDown;
            UpdateDateTime();
            LayoutTitleChrome();
        }

        /// <summary>
        /// 用户选中导航项时触发。当前无导航条，事件不会从本窗体发出；接口仍保留供 Presenter 订阅。
        /// </summary>
#pragma warning disable CS0067
        public event EventHandler<string> PageSelected;
#pragma warning restore CS0067

        /// <summary>
        /// 当前窗口标题。
        /// </summary>
        public string Title
        {
            get
            {
                return Text ?? string.Empty;
            }
        }

        private void EnsureShellLayout()
        {
            if (_pageHost.Parent != ContentHost)
            {
                ContentHost.Controls.Add(_pageHost);
            }

            _pageHost.Dock = DockStyle.Fill;

            if (lblDateTime.Parent != TitleBar)
            {
                TitleBar.Controls.Add(lblDateTime);
            }

            if (lblRunStatus.Parent != TitleBar)
            {
                TitleBar.Controls.Add(lblRunStatus);
            }

            lblDateTime.BringToFront();
            lblRunStatus.BringToFront();
            // 靠右锚定会在按钮变宽后把状态文字推进语言按钮里。
            lblRunStatus.Anchor = AnchorStyles.Top;

            // Designer 里 SetChildIndex 会把底部分界线压到下面，这里再提到最前。
            var separator = TitleBar.Controls["titleSeparator"];
            if (separator != null)
            {
                separator.BringToFront();
            }
        }

        public void SetTitle(string title)
        {
            Text = title ?? string.Empty;
            LayoutTitleChrome();
        }

        public void SetRunStatus(string text, Color foreColor)
        {
            lblRunStatus.Text = text ?? string.Empty;
            lblRunStatus.ForeColor = foreColor;
            LayoutTitleChrome();
        }

        /// <summary>
        /// 保留接口；单页产品不画导航条。
        /// </summary>
        public void SetPages(IReadOnlyList<PageLink> pages)
        {
        }

        /// <summary>
        /// 保留接口；单页产品无导航高亮。
        /// </summary>
        public void SetActivePage(string name)
        {
        }

        public void SetContent(Control content)
        {
            Control previous = null;
            if (_pageHost.Controls.Count > 0)
            {
                previous = _pageHost.Controls[0];
            }

            if (content != null)
            {
                content.Dock = DockStyle.Fill;
                _pageHost.Controls.Add(content);
            }

            if (previous != null)
            {
                _pageHost.Controls.Remove(previous);
                previous.Dispose();
            }
        }

        private void DateTimeTimer_Tick(object sender, EventArgs e)
        {
            UpdateDateTime();
        }

        private void UpdateDateTime()
        {
            lblDateTime.Text = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss");
            LayoutTitleChrome();
        }

        private void LayoutTitleChrome()
        {
            if (TitleBar == null)
            {
                return;
            }

            if (lblDateTime != null)
            {
                var titleFont = TitleBar.Font ?? Font;
                var titleWidth = TextRenderer.MeasureText(Text ?? string.Empty, titleFont).Width;
                var x = 20 + titleWidth + 24;
                var y = Math.Max(0, (TitleBar.ClientSize.Height - lblDateTime.Height) / 2);
                var rightLimit = TitleBar.ClientSize.Width - 400 - lblDateTime.Width;
                if (x > rightLimit)
                {
                    x = Math.Max(20, rightLimit);
                }

                lblDateTime.Location = new Point(x, y);
            }

            if (lblRunStatus != null)
            {
                var buttonWidth = titleButtonHost != null && titleButtonHost.Visible ? titleButtonHost.Width : 0;
                var textWidth = TextRenderer.MeasureText(lblRunStatus.Text ?? string.Empty, lblRunStatus.Font).Width;
                lblRunStatus.Size = new Size(textWidth + 8, 32);
                const int gap = 24;
                var x = TitleBar.ClientSize.Width - buttonWidth - gap - lblRunStatus.Width;
                var y = Math.Max(0, (TitleBar.ClientSize.Height - lblRunStatus.Height) / 2);
                lblRunStatus.Location = new Point(Math.Max(20, x), y);
            }
        }

        /// <summary>
        /// 按钮宽度变化后，运行状态重新让到语言按钮左边。
        /// </summary>
        protected override void OnTitleButtonsLaidOut()
        {
            LayoutTitleChrome();
        }

        protected override void OnResize(EventArgs e)
        {
            base.OnResize(e);
            LayoutTitleChrome();
        }

        private void OnDateTimeMouseDown(object sender, MouseEventArgs e)
        {
            ForwardTitleDrag(lblDateTime, e);
        }

        private void OnRunStatusMouseDown(object sender, MouseEventArgs e)
        {
            ForwardTitleDrag(lblRunStatus, e);
        }

        private void ForwardTitleDrag(Control source, MouseEventArgs e)
        {
            if (e.Button != MouseButtons.Left || TitleBar == null || source == null)
            {
                return;
            }

            var screen = source.PointToScreen(e.Location);
            var titlePoint = TitleBar.PointToClient(screen);
            HandleTitleBarMouseDown(new MouseEventArgs(e.Button, e.Clicks, titlePoint.X, titlePoint.Y, e.Delta));
        }
    }
}
