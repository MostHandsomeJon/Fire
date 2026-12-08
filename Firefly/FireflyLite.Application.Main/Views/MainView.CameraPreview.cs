using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Main.Views
{
    public partial class MainView
    {
        private Image[] _frames = new Image[3];
        private DateTime? _capturedAt;
        private int _selected;
        private IconButton[] CameraTabs => new[] { brightnessButton, depthButton, heightButton };

        private void OnCameraTabClicked(object sender, EventArgs e)
        {
            SelectImage(Array.IndexOf(CameraTabs, sender as IconButton));
        }

        private void OnExpandCameraImage(object sender, EventArgs e)
        {
            ShowLargeImage();
        }

        /// <summary>
        /// 在 UI 线程更新同一次采集的三种图像。控件保存副本，调用方可以释放原始图像。
        /// </summary>
        public void SetLatestFrame(Image brightness, Image depth, Image height, DateTime capturedAt)
        {
            // 1、迟到的离线预览通知不再创建图片副本，也不接管调用方原图。
            if (IsDisposed || Disposing || _frames == null) return;
            var sources = new[] { brightness, depth, height };
            var next = new Image[sources.Length];
            try
            {
                for (int i = 0; i < sources.Length; i++)
                {
                    if (sources[i] != null)
                    {
                        next[i] = new Bitmap(sources[i]);
                    }
                }
            }
            catch
            {
                DisposeFrames(next);
                throw;
            }

            // 2、先替换本次预览副本，再更新控件；即使展示异常也释放上一批副本。
            Image[] previous = _frames;
            _frames = next;
            _capturedAt = capturedAt;
            try { SelectImage(_selected); }
            finally { DisposeFrames(previous); }
        }

        /// <summary>在子控件释放前解除预览事件、清除图片引用并释放页面拥有的副本。</summary>
        private void ReleaseCameraPreview()
        {
            // 1、先撤销当前缓存所有权，使重复释放和迟到更新都成为无操作。
            Image[] previous = _frames;
            if (previous == null) return;
            _frames = null;
            _capturedAt = null;

            // 2、解除原有控件事件，避免后续事件读取已经失效的图片数组。
            foreach (var tab in CameraTabs)
                if (tab != null) tab.Click -= OnCameraTabClicked;
            if (_expand != null) _expand.Click -= OnExpandCameraImage;

            // 3、先清除控件对副本的引用，再释放资源；不释放调用者传入的原始图片。
            try
            {
                if (_image != null && !_image.IsDisposed) _image.Image = null;
            }
            finally { DisposeFrames(previous); }
        }

        private static IconButton CreateButton(string text, int width)
        {
            return new IconButton
            {
                Text = text,
                Size = new Size(width, 30),
                MinimumSize = new Size(48, 30),
                Margin = new Padding(0, 0, 5, 4),
                Padding = new Padding(2)
            };
        }

        private void SelectImage(int index)
        {
            // 无效事件索引或已释放缓存不能进入图像数组访问。
            if (_frames == null || IsDisposed || Disposing || index < 0 || index >= _frames.Length) return;
            var tabs = CameraTabs;
            _selected = index;
            for (int i = 0; i < tabs.Length; i++)
            {
                tabs[i].Variant = i == index ? IconButtonVariant.Accent : IconButtonVariant.Secondary;
            }

            Image frame = _frames[index];
            _image.Image = frame;
            _expand.Enabled = frame != null;
            _empty.Visible = frame == null;
            _empty.Text = _capturedAt.HasValue ? "本次采集未提供" + tabs[index].Text : "等待拍照";
            _status.Text = frame == null
                ? (_capturedAt.HasValue ? $"最新一帧  {_capturedAt:HH:mm:ss}  ·  无{tabs[index].Text}" : "尚未采集")
                : $"最新一帧  {_capturedAt:HH:mm:ss}";
            resolutionLabel.Text = frame == null ? "分辨率：—" : $"分辨率：{frame.Width} × {frame.Height}";
        }

        private void ShowLargeImage()
        {
            // 释放后的迟到交互不再读取预览控件。
            if (_frames == null || IsDisposed || Disposing) return;
            Image frame = _image.Image;
            if (frame == null)
            {
                return;
            }

            using (var snapshot = new Bitmap(frame))
            using (var window = new Form())
            {
                window.Text = "相机拍照预览 · " + CameraTabs[_selected].Text;
                window.StartPosition = FormStartPosition.CenterParent;
                window.ClientSize = new Size(900, 620);
                window.BackColor = BackColor;
                var toolbar = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 35 };
                var surface = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Color.FromArgb(22, 25, 36) };
                var picture = new PictureBox { Image = snapshot, Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom };
                var fit = CreateButton("适应窗口", 94);
                var actual = CreateButton("原始大小", 94);
                fit.Click += (sender, args) => { picture.Dock = DockStyle.Fill; };
                actual.Click += (sender, args) =>
                {
                    picture.Dock = DockStyle.None;
                    surface.AutoScrollPosition = Point.Empty;
                    picture.Location = Point.Empty;
                    picture.Size = snapshot.Size;
                };
                toolbar.Controls.Add(fit);
                toolbar.Controls.Add(actual);
                surface.Controls.Add(picture);
                window.Controls.Add(surface);
                window.Controls.Add(toolbar);
                window.ShowDialog(this);
            }
        }

        private static void DisposeFrames(Image[] frames)
        {
            foreach (Image frame in frames)
            {
                frame?.Dispose();
            }
        }
    }
}
