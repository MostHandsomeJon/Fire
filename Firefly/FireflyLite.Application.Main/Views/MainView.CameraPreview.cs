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

            Image[] previous = _frames;
            _frames = next;
            _capturedAt = capturedAt;
            SelectImage(_selected);
            DisposeFrames(previous);
        }

        private void OnCameraPreviewDisposed(object sender, EventArgs e)
        {
            DisposeFrames(_frames);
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
