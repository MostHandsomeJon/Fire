using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>独立屏幕像素外观处理，不修改原始资源或输出加工数据。</summary>
    internal static class RasterScreenAppearance
    {
        // 4×4 Bayer 阈值矩阵，固定在源图像素坐标中，与画布缩放无关。
        private static readonly int[,] Bayer =
        {
            { 0, 8, 2, 10 },
            { 12, 4, 14, 6 },
            { 3, 11, 1, 9 },
            { 15, 7, 13, 5 }
        };

        internal static bool IsIdentity(RasterImageSettings settings) =>
            settings.Mode == RasterPreviewMode.Color && !settings.InvertColors &&
            settings.Brightness == 0 && settings.Contrast == 0;

        /// <summary>创建独立的 32bpp ARGB 外观副本；调用方负责释放。</summary>
        internal static Bitmap Apply(Image source, RasterImageSettings settings)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            if (settings == null) throw new ArgumentNullException(nameof(settings));
            var result = new Bitmap(source.Width, source.Height, PixelFormat.Format32bppArgb);
            try
            {
                using (var g = Graphics.FromImage(result))
                {
                    g.CompositingMode = CompositingMode.SourceCopy;
                    g.DrawImage(source, new Rectangle(0,0,result.Width,result.Height),
                        0,0,source.Width,source.Height,GraphicsUnit.Pixel);
                }

                // 先调整亮度/对比度，再按互斥模式转换，最后反色；alpha 不参与。
                var lut = new byte[256];
                for (int i = 0; i < lut.Length; i++)
                    lut[i] = Clamp((i - 127.5) * (1 + settings.Contrast) +
                        127.5 + settings.Brightness * 255);

                var data = result.LockBits(new Rectangle(0,0,result.Width,result.Height),
                    ImageLockMode.ReadWrite,PixelFormat.Format32bppArgb);
                try
                {
                    var row = new byte[result.Width * 4];
                    for (int y = 0; y < result.Height; y++)
                    {
                        var address = IntPtr.Add(data.Scan0,checked(y * data.Stride));
                        Marshal.Copy(address,row,0,row.Length);
                        for (int x = 0; x < result.Width; x++)
                        {
                            int i = x * 4;
                            byte b = lut[row[i]], green = lut[row[i+1]], r = lut[row[i+2]];
                            if (settings.Mode != RasterPreviewMode.Color)
                            {
                                byte gray = Clamp(0.299 * r + 0.587 * green + 0.114 * b);
                                byte v = gray;
                                if (settings.Mode == RasterPreviewMode.Binary)
                                    v = gray >= settings.Threshold ? (byte)255 : (byte)0;
                                else if (settings.Mode == RasterPreviewMode.Halftone)
                                    v = gray >= (Bayer[y % 4,x % 4] + 0.5) * 255 / 16
                                        ? (byte)255 : (byte)0;
                                b = green = r = v;
                            }
                            if (settings.InvertColors)
                            {
                                b = (byte)(255-b);
                                green = (byte)(255-green);
                                r = (byte)(255-r);
                            }
                            row[i] = b;
                            row[i+1] = green;
                            row[i+2] = r;
                            // row[i+3] 为原始 alpha，保持不变。
                        }
                        Marshal.Copy(row,0,address,row.Length);
                    }
                }
                finally { result.UnlockBits(data); }
                return result;
            }
            catch
            {
                result.Dispose();
                throw;
            }
        }

        private static byte Clamp(double value) =>
            (byte)Math.Round(Math.Max(0,Math.Min(255,value)),MidpointRounding.AwayFromZero);
    }
}
