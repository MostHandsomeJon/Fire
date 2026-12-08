using System.Drawing;
using System.IO;
using System.Windows.Forms;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>独立的普通二维图片查看器，无 VTK 依赖。</summary>
    internal static class OfflineImageViewer
    {
        /// <summary>选择本地图片并预览，关闭时确定性释放资源。</summary>
        public static void ShowImage(IWin32Window owner)
        {
            using (var dialog = new OpenFileDialog
            {
                Filter = "图片 (*.png;*.jpg;*.jpeg;*.bmp)|*.png;*.jpg;*.jpeg;*.bmp",
                CheckFileExists = true,
                Multiselect = false
            })
            {
                if (dialog.ShowDialog(owner) != DialogResult.OK) return;
                var file = new FileInfo(dialog.FileName);
                if (file.Length == 0 || file.Length > 32L * 1024 * 1024)
                    throw new InvalidDataException("请选择非空且不超过 32 MiB 的图片。");
                // 文件流在解码、复制和预览期间保持有效；关闭窗口后解除所有引用。
                using (var stream = file.OpenRead())
                using (var source = Image.FromStream(stream, false, true))
                {
                    if ((long)source.Width * source.Height > 16000000L)
                        throw new InvalidDataException("图片超过 1600 万像素浏览限制。");
                    using (var bitmap = new Bitmap(source))
                    using (var window = new Form
                    {
                        Text = file.Name + " — " + bitmap.Width + " × " + bitmap.Height,
                        ClientSize = new Size(800, 600),
                        BackColor = Color.FromArgb(42, 44, 70),
                        StartPosition = FormStartPosition.CenterParent
                    })
                    {
                        var picture = new PictureBox
                        {
                            Dock = DockStyle.Fill,
                            SizeMode = PictureBoxSizeMode.Zoom,
                            Image = bitmap,
                            BackColor = Color.FromArgb(31, 43, 61)
                        };
                        window.Controls.Add(picture);
                        try { window.ShowDialog(owner); }
                        finally { picture.Image = null; }
                    }
                }
            }
        }
    }
}
