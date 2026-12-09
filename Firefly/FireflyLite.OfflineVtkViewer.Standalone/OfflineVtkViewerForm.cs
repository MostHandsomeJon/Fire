using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Application.Vtk;
using System.Diagnostics;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>独立离线浏览窗口，只承载浏览控件，不持有任何 VTK 数据或设备对象。</summary>
    internal sealed class OfflineVtkViewerForm : Form
    {
        #region 字段

        private readonly VtkViewportControl _viewer;

        #endregion

        #region 构造与辅助界面

        /// <summary>建立独立窗口及其唯一浏览控件，使用既有深色主题。</summary>
        public OfflineVtkViewerForm()
        {
            Text = "离线 VTK 模型浏览";
            ClientSize = new Size(960, 680);
            MinimumSize = new Size(540, 360);
            FireflyTheme.Apply(this);
            BackColor = FireflyTheme.WindowBack;
            // 1、现有公共主题提供只读外观，类库不重复定义主题类型。
            var appearance = new VtkViewAppearance(FireflyTheme.UiFont, FireflyTheme.WindowBack, FireflyTheme.Text, FireflyTheme.MutedText, FireflyTheme.InputFill, FireflyTheme.SecondaryButtonBack, FireflyTheme.ActionButtonText, FireflyTheme.SecondaryButtonBorder, FireflyTheme.SecondaryButtonHover, FireflyTheme.SecondaryButtonPressed);
            _viewer = new VtkViewportControl(appearance) { Dock = DockStyle.Fill };
            Controls.Add(_viewer);

            // 2、普通图片及固定棋盘演示仍属于独立验收窗口，不进入类库。
            var auxiliary = new FlowLayoutPanel { Dock = DockStyle.Top, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(5), WrapContents = true };
            auxiliary.Controls.Add(MakeAuxiliaryButton("图片查看", () => OfflineImageViewer.ShowImage(this)));
            auxiliary.Controls.Add(MakeAuxiliaryButton("纹理演示", () =>
            {
                using (var demo = new OfflineTextureDemoForm()) demo.ShowDialog(this);
            }));
            Controls.Add(auxiliary);
        }

        /// <summary>建立仅用于独立验收宿主的辅助按钮。</summary>
        private Button MakeAuxiliaryButton(string text, Action action)
        {
            var button = new Button { Text = text, AutoSize = true, Height = 32,
                FlatStyle = FlatStyle.Flat, BackColor = FireflyTheme.SecondaryButtonBack,
                ForeColor = FireflyTheme.ActionButtonText, UseVisualStyleBackColor = false, AccessibleName = text };
            button.FlatAppearance.BorderColor = FireflyTheme.SecondaryButtonBorder;
            button.FlatAppearance.MouseOverBackColor = FireflyTheme.SecondaryButtonHover;
            button.FlatAppearance.MouseDownBackColor = FireflyTheme.SecondaryButtonPressed;
            button.Click += (sender, args) =>
            {
                try { action(); }
                catch (Exception ex)
                {
                    // 辅助窗口错误不改变普通模型身份与已有显示资源。
                    Trace.TraceError(ex.ToString());
                    MessageBox.Show(this, ex.Message, text, MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
            };
            return button;
        }

        #endregion

        #region 启动诊断

        // 只读诊断信息供独立启动检查使用，不返回原生对象。
        internal bool ViewportReady => _viewer.RendererReady;
        internal long SuccessfulRenders => _viewer.SuccessfulRenders;
        internal long FailedRenders => _viewer.FailedRenders;
        internal string ViewportStatus => _viewer.StatusText;
        internal bool ViewportReleased => _viewer.IsDisposed;
        internal AggregateException ViewportCleanupError => _viewer.CleanupError;

        #endregion

        #region 窗口生命周期

        /// <summary>在窗口显示后请求一次初始化；控件自行拒绝重复创建 Renderer。</summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            // 原生子窗口随控件显示创建，不能在构造函数中假定其句柄有效。
            if (!IsDisposed && !_viewer.IsDisposed) _viewer.InitializeRenderer();
        }
        #endregion

    }
}
