using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Controls
{
    partial class StaticImagePreviewControl
    {
        #region 设计器字段

        /// <summary>顶部浏览命令、中间显示区及底部图片身份、操作反馈的四行布局。</summary>
        private TableLayoutPanel _layout;
        /// <summary>可自动换行的普通浏览命令栏。</summary>
        private FlowLayoutPanel _tools;
        /// <summary>支持固定倍率滚动显示的宿主。</summary>
        private Panel _pictureHost;
        /// <summary>本实例独占的缩略图显示控件。</summary>
        private PictureBox _picture;
        /// <summary>打开和清空普通图片的按钮。</summary>
        private SecondaryButton _openButton;
        private SecondaryButton _clearButton;
        /// <summary>适应窗口及缩略图自身尺寸的按钮。</summary>
        private SecondaryButton _fitButton;
        private SecondaryButton _actualButton;
        /// <summary>固定显示倍率的切换按钮。</summary>
        private SecondaryButton _zoomOut;
        private SecondaryButton _zoomIn;
        /// <summary>当前倍率及普通浏览状态。</summary>
        private MutedLabel _scaleLabel;
        /// <summary>当前图片身份；与错误和操作反馈分别显示。</summary>
        private MutedLabel _imageSummary;
        /// <summary>最近一次普通浏览操作反馈。</summary>
        private MutedLabel _status;

        #endregion

        #region 组件设计器生成的代码

        /// <summary>声明普通图片浏览的静态界面，不打开文件或创建位图。</summary>
        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._tools = new FlowLayoutPanel();
            this._pictureHost = new Panel();
            this._picture = new PictureBox();
            this._openButton = new SecondaryButton();
            this._clearButton = new SecondaryButton();
            this._fitButton = new SecondaryButton();
            this._actualButton = new SecondaryButton();
            this._zoomOut = new SecondaryButton();
            this._zoomIn = new SecondaryButton();
            this._scaleLabel = new MutedLabel();
            this._imageSummary = new MutedLabel();
            this._status = new MutedLabel();
            ((System.ComponentModel.ISupportInitialize)this._picture).BeginInit();
            this.SuspendLayout();
            this._layout.SuspendLayout();
            this._tools.SuspendLayout();
            this._pictureHost.SuspendLayout();

            // 四行布局：命令栏、图片显示区、图片身份、操作反馈。
            this._layout.Name = "imagePreviewLayout";
            this._layout.Dock = DockStyle.Fill;
            this._layout.BackColor = FireflyTheme.ContentBack;
            this._layout.Padding = new Padding(10);
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.RowCount = 4;
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            this._tools.Name = "imagePreviewTools";
            this._tools.Dock = DockStyle.Fill;
            this._tools.AutoSize = true;
            this._tools.WrapContents = true;

            this._openButton.Name = "openImage";
            this._openButton.Text = "打开图片（浏览）";
            this._openButton.AutoSize = true;
            this._openButton.AccessibleName = "打开图片（浏览）";

            this._clearButton.Name = "clearImage";
            this._clearButton.Text = "清空图片";
            this._clearButton.AutoSize = true;
            this._clearButton.AccessibleName = "清空图片";

            this._fitButton.Name = "fitImage";
            this._fitButton.Text = "适应窗口";
            this._fitButton.AutoSize = true;
            this._fitButton.Enabled = false;
            this._fitButton.AccessibleName = "适应窗口";

            this._actualButton.Name = "actualImage";
            this._actualButton.Text = "缩略图 1:1";
            this._actualButton.AutoSize = true;
            this._actualButton.Enabled = false;
            this._actualButton.AccessibleName = "缩略图 1:1";

            this._zoomOut.Name = "zoomOut";
            this._zoomOut.Text = "缩小";
            this._zoomOut.AutoSize = true;
            this._zoomOut.Enabled = false;
            this._zoomOut.AccessibleName = "缩小缩略图";

            this._zoomIn.Name = "zoomIn";
            this._zoomIn.Text = "放大";
            this._zoomIn.AutoSize = true;
            this._zoomIn.Enabled = false;
            this._zoomIn.AccessibleName = "放大缩略图";

            this._scaleLabel.Name = "imagePreviewScale";
            this._scaleLabel.Text = "适应窗口";
            this._scaleLabel.AutoSize = true;
            this._scaleLabel.Margin = new Padding(4, 8, 4, 4);

            this._tools.Controls.Add(this._openButton);
            this._tools.Controls.Add(this._clearButton);
            this._tools.Controls.Add(this._fitButton);
            this._tools.Controls.Add(this._actualButton);
            this._tools.Controls.Add(this._zoomOut);
            this._tools.Controls.Add(this._zoomIn);
            this._tools.Controls.Add(this._scaleLabel);

            this._pictureHost.Name = "imagePreviewHost";
            this._pictureHost.Dock = DockStyle.Fill;
            this._pictureHost.AutoScroll = true;
            this._pictureHost.BackColor = FireflyTheme.ReferenceCanvasBack;
            this._picture.Name = "ordinaryPicture";
            this._picture.Dock = DockStyle.Fill;
            this._picture.BackColor = FireflyTheme.ReferenceCanvasBack;
            this._picture.SizeMode = PictureBoxSizeMode.Zoom;
            this._picture.AccessibleName = "本地图片缩略图";
            this._pictureHost.Controls.Add(this._picture);

            this._imageSummary.Name = "imagePreviewSummary";
            this._imageSummary.Dock = DockStyle.Fill;
            this._imageSummary.UseMnemonic = false;
            this._imageSummary.Text = "未打开本地图片。";
            this._imageSummary.AccessibleName = "当前图片信息";

            this._status.Name = "imagePreviewStatus";
            this._status.Dock = DockStyle.Fill;
            this._status.UseMnemonic = false;
            this._status.Text = "暂无操作。";

            this._layout.Controls.Add(this._tools, 0, 0);
            this._layout.Controls.Add(this._pictureHost, 0, 1);
            this._layout.Controls.Add(this._imageSummary, 0, 2);
            this._layout.Controls.Add(this._status, 0, 3);
            this.Controls.Add(this._layout);
            this.Name = "StaticImagePreviewControl";
            this.Size = new Size(640, 420);
            this.Dock = DockStyle.Fill;
            this.BackColor = FireflyTheme.ContentBack;
            this.Font = FireflyTheme.UiFont;

            ((System.ComponentModel.ISupportInitialize)this._picture).EndInit();
            this._pictureHost.ResumeLayout(false);
            this._tools.ResumeLayout(false);
            this._tools.PerformLayout();
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion
    }
}
