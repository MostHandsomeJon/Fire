using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>独立的普通二维图片查看器，无 VTK 依赖，不与模型关联。</summary>
    internal static class OfflineImageViewer
    {
        private const long MaxFileBytes = 32L * 1024 * 1024;
        private const long MaxPixels = 16000000L;

        /// <summary>读取普通静态图片，返回由调用方独占的位图；返回前关闭源文件。</summary>
        /// <param name="path">普通本地图片路径。</param>
        /// <returns>不再依赖源流的独立位图，调用方负责释放。</returns>
        internal static Bitmap LoadImage(string path)
        {
            // 1、明确拒绝空路径及不支持的格式，不能仅凭文件选择框过滤判断真实编码。
            if (string.IsNullOrWhiteSpace(path))
                throw new ArgumentException("图片路径不能为空。", nameof(path));
            var extension = Path.GetExtension(path);
            Guid expected;
            switch (extension.ToLowerInvariant())
            {
                case ".png": expected = ImageFormat.Png.Guid; break;
                case ".jpg":
                case ".jpeg": expected = ImageFormat.Jpeg.Guid; break;
                case ".bmp": expected = ImageFormat.Bmp.Guid; break;
                default: throw new InvalidDataException("不支持的普通图片格式。");
            }

            // 2、检查实际打开的流长度；解码期间保持源流有效。
            //    像素限制在解码后检查，不宣称能够阻止所有解码器内存开销。
            using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
            {
                if (stream.Length == 0 || stream.Length > MaxFileBytes)
                    throw new InvalidDataException("请选择非空且不超过 32 MiB 的图片。");
                using (var source = DecodeImage(stream))
                {
                    if (source.RawFormat.Guid != expected)
                        throw new InvalidDataException("图片扩展名与实际编码不一致。");
                    if ((long)source.Width * source.Height > MaxPixels)
                        throw new InvalidDataException("图片超过 1600 万像素浏览限制。");
                    // 3、复制后退出两个 using，预览期间不继续锁定源文件。
                    return new Bitmap(source);
                }
            }
        }

        /// <summary>将解码器明确报告的非法图像参数转换为普通文件格式错误。</summary>
        /// <param name="stream">已经通过长度校验的源流；所有权仍由调用方负责。</param>
        private static Image DecodeImage(Stream stream)
        {
            try { return Image.FromStream(stream, false, true); }
            catch (ArgumentException ex)
            {
                // 保留原始异常；不将真正的内存耗尽或其他运行时错误伪装成格式错误。
                throw new InvalidDataException("图片内容损坏或无法解码。", ex);
            }
        }

        /// <summary>选择本地图片并预览，关闭时确定性释放窗口与位图。</summary>
        /// <param name="owner">拥有普通图片对话框的窗口。</param>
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
                using (var bitmap = LoadImage(dialog.FileName))
                using (var window = new Form
                {
                    Text = Path.GetFileName(dialog.FileName) + " — " + bitmap.Width + " × " + bitmap.Height,
                    ClientSize = new Size(800, 600),
                    BackColor = FireflyTheme.WindowBack,
                    StartPosition = FormStartPosition.CenterParent
                })
                {
                    FireflyTheme.Apply(window);
                    var picture = new PictureBox
                    {
                        Dock = DockStyle.Fill,
                        SizeMode = PictureBoxSizeMode.Zoom,
                        Image = bitmap,
                        BackColor = FireflyTheme.ReferenceCanvasBack,
                        AccessibleName = "普通图片预览",
                        AccessibleDescription = window.Text
                    };
                    window.Controls.Add(picture);
                    try { window.ShowDialog(owner); }
                    finally { picture.Image = null; }
                }
            }
        }
    }
}
