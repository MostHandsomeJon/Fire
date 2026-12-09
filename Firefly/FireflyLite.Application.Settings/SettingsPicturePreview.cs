using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.Settings
{
    /// <summary>普通本地静态图片浏览控件；仅持有显示缩略图，不参与任何设备或图像处理流程。</summary>
    internal sealed class SettingsPicturePreview : UserControl
    {
        #region 字段

        /// <summary>本控件独占的显示位图，由替换、清空或释放路径统一清理。</summary>
        private readonly PictureBox _picture;

        /// <summary>文件名称、原图像素尺寸及普通预览状态。</summary>
        private readonly MutedLabel _status;

        /// <summary>两个显示方式按钮，仅影响控件显示，不重新计算像素。</summary>
        private readonly SecondaryButton _fitButton, _actualButton;

        /// <summary>支持缩略图原尺寸显示的滚动宿主。</summary>
        private readonly Panel _pictureHost;

        #endregion

        #region 构造与浏览

        /// <summary>复用公共主题、按钮和现有图片资源读取组件。</summary>
        internal SettingsPicturePreview()
        {
            Dock = DockStyle.Fill;
            BackColor = FireflyTheme.ContentBack;
            Font = FireflyTheme.UiFont;
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
                BackColor = FireflyTheme.ContentBack, Padding = new Padding(10)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var tools = new FlowLayoutPanel { Dock = DockStyle.Fill, AutoSize = true, WrapContents = true };
            var open = new SecondaryButton { Text = "打开图片（浏览）", AutoSize = true };
            open.AccessibleName = open.Text;
            open.Click += OnOpen;
            var clear = new SecondaryButton { Text = "清空图片", AutoSize = true };
            clear.AccessibleName = clear.Text;
            clear.Click += (sender, args) => ClearPicture();
            tools.Controls.Add(open);
            tools.Controls.Add(clear);
            _fitButton = new SecondaryButton { Text = "适应窗口", AutoSize = true, Enabled = false };
            _actualButton = new SecondaryButton { Text = "缩略图 1:1", AutoSize = true, Enabled = false };
            _fitButton.AccessibleName = _fitButton.Text;
            _actualButton.AccessibleName = _actualButton.Text;
            _fitButton.Click += (sender, args) => SetFit(true);
            _actualButton.Click += (sender, args) => SetFit(false);
            tools.Controls.Add(_fitButton);
            tools.Controls.Add(_actualButton);
            _picture = new PictureBox
            {
                Name = "ordinaryPicture", Dock = DockStyle.Fill, BackColor = FireflyTheme.ReferenceCanvasBack,
                SizeMode = PictureBoxSizeMode.Zoom, AccessibleName = "本地图片缩略图"
            };
            _status = new MutedLabel { Dock = DockStyle.Fill, UseMnemonic = false, Text = "未打开本地图片。" };
            layout.Controls.Add(tools, 0, 0);
            _pictureHost = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = FireflyTheme.ReferenceCanvasBack };
            _pictureHost.Controls.Add(_picture);
            layout.Controls.Add(_pictureHost, 0, 1);
            layout.Controls.Add(_status, 0, 2);
            Controls.Add(layout);
        }

        /// <summary>选择本地普通静态图片；取消不改变当前显示。</summary>
        /// <param name="sender">打开按钮。</param>
        /// <param name="e">点击事件。</param>
        private void OnOpen(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog
            {
                Filter = "静态图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.tga",
                CheckFileExists = true, Multiselect = false, RestoreDirectory = true
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) TryPreviewImage(dialog.FileName);
            }
        }

        /// <summary>复用现有图片库和缩略图能力，仅生成供人阅读的静态预览，不保存文档。</summary>
        /// <param name="path">用户选择的本地普通图片。</param>
        /// <returns>显示成功为 true；失败保留原图为 false。</returns>
        internal bool TryPreviewImage(string path)
        {
            Bitmap candidate = null;
            try
            {
                // 1、临时单文件内存资源集合；不创建工程、文件包或长期缓存。
                var library = new OfflineImageLibrary();
                library.New("普通图片预览");
                var status = library.Import(path, out _);
                if (status != ImagePreviewStatus.Ready || library.Session.Current.Resources.Count != 1)
                {
                    _status.Text = "图片读取失败：" + status + "；保留原预览。";
                    return false;
                }
                // 2、复用受限静态缩略图解码；源文件、原始像素和显示位图不传给业务对象。
                status = OfflineImageThumbnail.Create(library.Session.Current.Resources[0],
                    OfflineImageThumbnail.MaxSide, out candidate, out Size originalSize);
                if (status != ImagePreviewStatus.Drawn || candidate == null)
                {
                    _status.Text = "图片预览失败：" + status + "；保留原预览。";
                    return false;
                }
                string caption = Path.GetFileName(path) + " · 原图 " + originalSize.Width + " × " +
                    originalSize.Height + " px · 仅显示缩略图";
                // 3、候选成功后再替换，释放旧图；当前显示不占用源文件。
                var previous = _picture.Image;
                _picture.Image = candidate;
                candidate = null;
                previous?.Dispose();
                _status.Text = caption;
                SetFit(true);
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is NotSupportedException || ex is System.Security.SecurityException)
            {
                _status.Text = "图片读取失败；保留原预览。";
                return false;
            }
            finally { candidate?.Dispose(); }
        }

        /// <summary>清空当前普通图片，释放本控件拥有的位图。</summary>
        private void ClearPicture()
        {
            var previous = _picture.Image;
            _picture.Image = null;
            previous?.Dispose();
            _status.Text = "未打开本地图片。";
            SetFit(true);
        }

        /// <summary>切换普通缩略图的显示方式，不改变位图、源文件或原始像素。</summary>
        /// <param name="fit">true 为适应窗口；false 为缩略图自身像素尺寸。</param>
        private void SetFit(bool fit)
        {
            bool hasImage = _picture.Image != null;
            // 无图片时恢复默认布局并禁用显示切换，避免残留滚动位置。
            _pictureHost.SuspendLayout();
            try
            {
                _pictureHost.AutoScrollPosition = Point.Empty;
                _picture.Dock = fit || !hasImage ? DockStyle.Fill : DockStyle.None;
                _picture.SizeMode = fit || !hasImage ? PictureBoxSizeMode.Zoom : PictureBoxSizeMode.Normal;
                if (!fit && hasImage)
                {
                    _picture.Location = Point.Empty;
                    _picture.Size = _picture.Image.Size;
                }
                _fitButton.Enabled = hasImage && !fit;
                _actualButton.Enabled = hasImage && fit;
            }
            finally { _pictureHost.ResumeLayout(true); }
        }

        /// <summary>释放本控件拥有的位图，再释放子控件。</summary>
        /// <param name="disposing">是否释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && _picture != null && !_picture.IsDisposed)
                ClearPicture();
            base.Dispose(disposing);
        }

        #endregion
    }
}
