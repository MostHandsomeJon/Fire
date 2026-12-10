using System;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>普通本地静态图片浏览控件；仅持有显示缩略图，不参与任何设备或图像处理流程。</summary>
    [System.ComponentModel.ToolboxItem(true)]
    public sealed class StaticImagePreviewControl : UserControl
    {
        #region 字段

        /// <summary>本控件独占的显示位图，由替换、清空或释放路径统一清理。</summary>
        private readonly PictureBox _picture;

        /// <summary>文件名称、原图像素尺寸及普通预览状态。</summary>
        private readonly MutedLabel _status;

        /// <summary>两个显示方式按钮，仅影响控件显示，不重新计算像素。</summary>
        private readonly SecondaryButton _fitButton, _actualButton;

        /// <summary>普通缩略图的缩放命令及倍率显示；不改变原始位图。</summary>
        private readonly SecondaryButton _zoomOut, _zoomIn;
        private readonly MutedLabel _scaleLabel;

        /// <summary>固定的显示倍率档位，仅针对已经生成的缩略图。</summary>
        private static readonly int[] DisplayScales = { 25, 50, 100, 200, 400 };

        /// <summary>当前显示模式和缩略图倍率，各实例独立。</summary>
        private bool _fit = true;
        private int _scale = 100;

        /// <summary>支持缩略图原尺寸显示的滚动宿主。</summary>
        private readonly Panel _pictureHost;

        #endregion

        #region 构造与浏览

        /// <summary>复用公共主题、按钮和现有图片资源读取组件。</summary>
        public StaticImagePreviewControl()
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
            // 缩放只改变屏幕显示尺寸，保持候选位图和原图身份不变。
            _zoomOut = new SecondaryButton { Name = "zoomOut", Text = "缩小", AutoSize = true, Enabled = false };
            _zoomIn = new SecondaryButton { Name = "zoomIn", Text = "放大", AutoSize = true, Enabled = false };
            _scaleLabel = new MutedLabel { Text = "适应窗口", AutoSize = true, Margin = new Padding(4, 8, 4, 4) };
            _zoomOut.AccessibleName = _zoomOut.Text + "缩略图";
            _zoomIn.AccessibleName = _zoomIn.Text + "缩略图";
            _zoomOut.Click += (sender, args) => StepScale(-1);
            _zoomIn.Click += (sender, args) => StepScale(1);
            tools.Controls.Add(_zoomOut);
            tools.Controls.Add(_zoomIn);
            tools.Controls.Add(_scaleLabel);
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
        public bool TryPreviewImage(string path)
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
        public void ClearPicture()
        {
            var previous = _picture.Image;
            _picture.Image = null;
            previous?.Dispose();
            _status.Text = "未打开本地图片。";
            SetFit(true);
        }

        #endregion

        #region 普通显示方式

        /// <summary>切换适应窗口或缩略图自身像素尺寸，不改变源位图。</summary>
        /// <param name="fit">true 为适应窗口；false 为缩略图 1:1。</param>
        public void SetFit(bool fit)
        {
            ApplyDisplay(fit, 100);
        }

        /// <summary>按固定倍率显示当前缩略图，不生成新的图片资源。</summary>
        /// <param name="percent">缩略图显示倍率，支持 25、50、100、200、400。</param>
        public void SetThumbnailScale(int percent)
        {
            if (Array.IndexOf(DisplayScales, percent) < 0)
                throw new ArgumentOutOfRangeException(nameof(percent));
            if (_picture.Image == null)
                return;

            ApplyDisplay(false, percent);
        }

        /// <summary>在当前档位基础上切换到相邻倍率。</summary>
        /// <param name="direction">负数缩小，正数放大。</param>
        private void StepScale(int direction)
        {
            if (_picture.Image == null)
                return;
            // 适应窗口时以缩略图 100% 为基准；所有档位均有确定上限。
            int index = Array.IndexOf(DisplayScales, _fit ? 100 : _scale);
            int next = Math.Max(0, Math.Min(DisplayScales.Length - 1, index + direction));
            SetThumbnailScale(DisplayScales[next]);
        }

        /// <summary>统一更新滚动宿主、显示倍率及按钮状态。</summary>
        /// <param name="fit">是否跟随窗口大小。</param>
        /// <param name="percent">固定倍率下的显示百分比。</param>
        private void ApplyDisplay(bool fit, int percent)
        {
            bool hasImage = _picture.Image != null;
            _fit = fit || !hasImage;
            _scale = _fit ? 100 : percent;
            _pictureHost.SuspendLayout();
            try
            {
                // 1、恢复滚动起点；适应窗口时由 PictureBox 负责等比例显示。
                _pictureHost.AutoScrollPosition = Point.Empty;
                _picture.Dock = _fit ? DockStyle.Fill : DockStyle.None;
                _picture.SizeMode = !_fit && _scale == 100 ? PictureBoxSizeMode.Normal : PictureBoxSizeMode.Zoom;
                if (!_fit)
                {
                    // 2、固定倍率只调整控件尺寸，未复制或重新计算图片像素。
                    // 缩略图边长受现有解码器限制，400% 时最大显示边长为 2048。
                    _picture.Location = Point.Empty;
                    _picture.Size = new Size(
                        Math.Max(1, _picture.Image.Width * _scale / 100),
                        Math.Max(1, _picture.Image.Height * _scale / 100));
                }

                // 3、统一禁用空图命令，明确区别缩略图倍率和原始图片分辨率。
                _fitButton.Enabled = hasImage && !_fit;
                _actualButton.Enabled = hasImage && (_fit || _scale != 100);
                _zoomOut.Enabled = hasImage && (_fit || _scale > DisplayScales[0]);
                _zoomIn.Enabled = hasImage && (_fit || _scale < DisplayScales[DisplayScales.Length - 1]);
                _scaleLabel.Text = _fit ? "适应窗口" : "缩略图 " + _scale + "%";
            }
            finally { _pictureHost.ResumeLayout(true); }
        }

        #endregion

        #region 资源释放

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
