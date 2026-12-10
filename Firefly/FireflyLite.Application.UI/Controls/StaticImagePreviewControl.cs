using System;
using System.ComponentModel;
using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>普通本地静态图片浏览控件；仅持有显示缩略图，不参与任何设备或图像处理流程。</summary>
    [System.ComponentModel.ToolboxItem(true)]
    public sealed partial class StaticImagePreviewControl : UserControl
    {
        #region 字段

        /// <summary>固定的显示倍率档位，仅针对已经生成的缩略图。</summary>
        private static readonly int[] DisplayScales = { 25, 50, 100, 200, 400 };

        /// <summary>当前显示模式和缩略图倍率，各实例独立。</summary>
        private bool _fit = true;
        private int _scale = 100;

        #endregion

        #region 只读显示状态

        /// <summary>当前缩略图的文件名及原图尺寸说明；失败的打开操作不会改变此信息。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string ImageSummary => _imageSummary.Text;

        /// <summary>最近一次普通浏览操作的反馈，与当前图片身份独立。</summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public string StatusText => _status.Text;

        #endregion

        #region 构造与浏览

        /// <summary>初始化 Designer 声明的布局，绑定独立的普通图片浏览命令。</summary>
        public StaticImagePreviewControl()
        {
            InitializeComponent();
            // 1、设计器只维护控件布局；浏览行为及事件绑定集中于主文件。
            _openButton.Click += OnOpen;
            _clearButton.Click += (sender, args) => ClearPicture();
            _fitButton.Click += (sender, args) => SetFit(true);
            _actualButton.Click += (sender, args) => SetFit(false);
            _zoomOut.Click += (sender, args) => StepScale(-1);
            _zoomIn.Click += (sender, args) => StepScale(1);

            // 2、初始状态和清空状态使用同一入口，保证工具栏显示一致。
            SetFit(true);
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
                // 4、分别提交图片身份与操作反馈；后续失败仅更新反馈。
                _imageSummary.Text = caption;
                _imageSummary.AccessibleDescription = caption;
                _status.Text = "图片已打开。";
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
            // 清空只影响当前浏览实例，同时重置图片身份与操作反馈。
            _imageSummary.Text = "未打开本地图片。";
            _imageSummary.AccessibleDescription = _imageSummary.Text;
            _status.Text = "暂无操作。";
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
