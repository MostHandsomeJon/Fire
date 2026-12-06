using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>受限 TGA 静态像素解码；支持无色表真彩色及灰度，含 RLE。</summary>
    internal static class TgaScreenReader
    {
        /// <summary>解码受限静态 TGA 图片。</summary>
        /// <param name="source">调用方拥有的可读源流或待排序集合。</param>
        /// <param name="status">图片处理状态。</param>
        /// <returns>解码后的图像，由调用方释放；失败时为空。</returns>
        internal static Bitmap Read(Stream source, out ImagePreviewStatus status)
        {
            status = ImagePreviewStatus.InvalidContent;
            Bitmap bitmap = null;
            try
            {
                using (var r = new BinaryReader(source,System.Text.Encoding.ASCII,true))
                {
                    // 读取头部并验证静态图片类型、尺寸和编码支持范围。
                    int id = r.ReadByte(), map = r.ReadByte(), type = r.ReadByte();
                    var mapInfo = r.ReadBytes(5);
                    if (mapInfo.Length != 5) return null;
                    r.ReadUInt16(); r.ReadUInt16(); // 原始图像坐标不作为对象位置。
                    int w = r.ReadUInt16(), h = r.ReadUInt16();
                    int depth = r.ReadByte(), descriptor = r.ReadByte();
                    if (w == 0 || h == 0) return null;
                    if (w > 4096 || h > 4096 || (long)w*h > 16L*1024*1024)
                    { status=ImagePreviewStatus.ResourceLimitExceeded; return null; }
                    bool gray = type == 3 || type == 11;
                    bool packed = type == 10 || type == 11;
                    int alpha = descriptor & 15;
                    if (map != 0 || (descriptor & 192) != 0 ||
                        (!gray && type != 2 && type != 10) ||
                        (gray ? depth != 8 || alpha != 0 :
                            (depth != 24 && depth != 32) || (depth == 24 && alpha != 0) ||
                            (depth == 32 && alpha != 0 && alpha != 8)))
                    { status=ImagePreviewStatus.UnsupportedOptions; return null; }
                    if (r.ReadBytes(id).Length != id) return null;

                    // 先验证像素数量及包边界；分配受限的 BGRA 缓冲。
                    int total = checked(w*h);
                    var bytes = new byte[checked(total*4)];
                    bool top = (descriptor & 32) != 0, right = (descriptor & 16) != 0;
                    int index=0;
                    while(index<total)
                    {
                        int header=packed?r.ReadByte():0;
                        int count=packed?(header&127)+1:1;
                        bool repeated=packed&&(header&128)!=0;
                        if(count>total-index)return null;
                        byte b=0,g=0,red=0,a=255;
                        for(int j=0;j<count;j++)
                        {
                            if(j==0||!repeated)
                            {
                                b=r.ReadByte();
                                if(gray){g=red=b;a=255;}
                                else
                                {
                                    g=r.ReadByte();red=r.ReadByte();
                                    a=depth==32?r.ReadByte():(byte)255;
                                    if(alpha==0)a=255;
                                }
                            }
                            int x=index%w,y=index/w;
                            if(right)x=w-1-x;
                            if(!top)y=h-1-y;
                            int p=(y*w+x)*4;
                            bytes[p]=b;bytes[p+1]=g;bytes[p+2]=red;bytes[p+3]=a;
                            index++;
                        }
                    }
                    // 全部像素有效后建立位图，失败释放临时对象。
                    bitmap=new Bitmap(w,h,PixelFormat.Format32bppArgb);
                    var data=bitmap.LockBits(new Rectangle(0,0,w,h),ImageLockMode.WriteOnly,PixelFormat.Format32bppArgb);
                    try
                    {
                        for(int y=0;y<h;y++)
                            Marshal.Copy(bytes,y*w*4,IntPtr.Add(data.Scan0,checked(y*data.Stride)),w*4);
                    }
                    finally{bitmap.UnlockBits(data);}
                    status=ImagePreviewStatus.Ready;
                    var result=bitmap;bitmap=null;return result;
                }
            }
            catch(EndOfStreamException){return null;}
            catch(OutOfMemoryException){status=ImagePreviewStatus.ResourceLimitExceeded;return null;}
            finally{bitmap?.Dispose();}
        }
    }
}
