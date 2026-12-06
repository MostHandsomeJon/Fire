using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>有限 HP-GL 文档子集的离线屏幕阅读器。
    /// 仅生成短生命周期显示图形，不发送命令、不输出设备数据。</summary>
    internal sealed class PltImageScreenDecoder : IImageScreenDecoder
    {
        private const int MaxSegments=20000;
        private const int MaxCommands=20000;
        private const int MaxBytes=1024*1024;
        private sealed class Unsupported:Exception{}
        private sealed class Limit:Exception{}
        private struct Segment { public PointF A,B; }

        public ImagePreviewStatus Check(Stream source,ImagePreviewRequest request)
        {
            Parse(source,request,out var status);return status;
        }

        public ImagePreviewStatus Draw(Stream source,ImagePreviewRequest request,Graphics graphics,RectangleF bounds)
        {
            var segments=Parse(source,request,out var status);
            if(segments==null)return status;
            if(bounds.Width<1||bounds.Height<1||bounds.Width>4096||bounds.Height>4096)
                return ImagePreviewStatus.ViewUnavailable;
            if(request.Display.Opacity==0||segments.Count==0)return ImagePreviewStatus.Drawn;
            float minX=segments[0].A.X,maxX=minX,minY=segments[0].A.Y,maxY=minY;
            foreach(var s in segments)
            {
                minX=Math.Min(minX,Math.Min(s.A.X,s.B.X));maxX=Math.Max(maxX,Math.Max(s.A.X,s.B.X));
                minY=Math.Min(minY,Math.Min(s.A.Y,s.B.Y));maxY=Math.Max(maxY,Math.Max(s.A.Y,s.B.Y));
            }
            try
            {
                int w=(int)Math.Ceiling(bounds.Width),h=(int)Math.Ceiling(bounds.Height);
                float margin=Math.Min(2,Math.Min(w,h)/4f);
                float scale=Math.Min((w-2*margin)/Math.Max(maxX-minX,0.000001f),
                    (h-2*margin)/Math.Max(maxY-minY,0.000001f));
                float cx=minX+(maxX-minX)/2,cy=minY+(maxY-minY)/2;
                using(var bitmap=new Bitmap(w,h,PixelFormat.Format32bppArgb))
                {
                    using(var g=Graphics.FromImage(bitmap))
                    using(var pen=new Pen(Color.Black,1))
                    {
                        g.Clear(Color.Transparent);
                        g.SmoothingMode=SmoothingMode.AntiAlias;
                        foreach(var s in segments)
                            g.DrawLine(pen,w/2f+(s.A.X-cx)*scale,h/2f-(s.A.Y-cy)*scale,
                                w/2f+(s.B.X-cx)*scale,h/2f-(s.B.Y-cy)*scale);
                    }
                    using(var attr=new ImageAttributes())
                    {
                        attr.SetColorMatrix(new ColorMatrix{Matrix33=(float)request.Display.Opacity});
                        attr.SetWrapMode(WrapMode.TileFlipXY);
                        graphics.CompositingMode=CompositingMode.SourceOver;
                        graphics.DrawImage(bitmap,new[]{new PointF(bounds.Left,bounds.Top),
                            new PointF(bounds.Right,bounds.Top),new PointF(bounds.Left,bounds.Bottom)},
                            new RectangleF(0,0,w,h),GraphicsUnit.Pixel,attr);
                    }
                }
                return ImagePreviewStatus.Drawn;
            }
            catch(OutOfMemoryException){return ImagePreviewStatus.ResourceLimitExceeded;}
        }

        private static List<Segment> Parse(Stream source,ImagePreviewRequest request,out ImagePreviewStatus status)
        {
            status=ImagePreviewStatus.UnsupportedOptions;
            if(request.SourceKind!=ImageSourceKind.Vector||request.Vector==null||!request.Vector.ShowAllLayers)
                return null;
            if(request.Asset.Format!=ImageAssetFormat.Plt)
            {status=ImagePreviewStatus.AdapterUnavailable;return null;}
            try
            {
                if(source.Length>MaxBytes)throw new Limit();
                string raw;
                using(var reader=new StreamReader(source,new UTF8Encoding(false,true),false,4096,true))
                    raw=reader.ReadToEnd();
                foreach(char c in raw)
                    if(c>127||(c<32&&c!='\r'&&c!='\n'&&c!='\t'))throw new Unsupported();
                if(string.IsNullOrWhiteSpace(raw)||!raw.TrimEnd().EndsWith(";",StringComparison.Ordinal))
                    throw new FormatException();
                var segments=new List<Segment>();
                var current=new PointF();
                bool down=false,relative=false;
                bool initialized=false;
                int commands=0;
                foreach(string entry in raw.Split(';'))
                {
                    string cmd=entry.Trim();
                    if(cmd.Length==0)continue;
                    if(++commands>MaxCommands)throw new Limit();
                    if(cmd.Length<2)throw new FormatException();
                    string op=cmd.Substring(0,2),tail=cmd.Substring(2).Trim();
                    if(op=="IN")
                    {
                        if(tail.Length!=0||initialized||commands!=1)throw new Unsupported();
                        initialized=true;current=PointF.Empty;down=false;relative=false;continue;
                    }
                    if(op=="SP")
                    {
                        // HP-GL 文件没有可靠的实际颜色表；仅接受单色笔语义。
                        if(tail!="1"&&tail!="0")throw new Unsupported();
                        if(tail=="0")down=false;
                        continue;
                    }
                    switch(op)
                    {
                        case "PA":relative=false;break;
                        case "PR":relative=true;break;
                        case "PU":down=false;break;
                        case "PD":down=true;break;
                        default:throw new Unsupported();
                    }
                    if(tail.Length==0)continue;
                    string[] args=tail.Split(',');
                    if(args.Length%2!=0)throw new FormatException();
                    for(int i=0;i<args.Length;i+=2)
                    {
                        float x=ReadNumber(args[i]),y=ReadNumber(args[i+1]);
                        if(relative){x+=current.X;y+=current.Y;}
                        if(Math.Abs(x)>1000000||Math.Abs(y)>1000000)throw new Limit();
                        var next=new PointF(x,y);
                        if(down&&next!=current)
                        {
                            if(segments.Count>=MaxSegments)throw new Limit();
                            segments.Add(new Segment{A=current,B=next});
                        }
                        current=next;
                    }
                }
                if(commands==0)throw new FormatException();
                status=ImagePreviewStatus.Ready;return segments;
            }
            catch(Unsupported){status=ImagePreviewStatus.UnsupportedOptions;}
            catch(Limit){status=ImagePreviewStatus.ResourceLimitExceeded;}
            catch(FormatException){status=ImagePreviewStatus.InvalidContent;}
            catch(DecoderFallbackException){status=ImagePreviewStatus.InvalidContent;}
            return null;
        }

        private static float ReadNumber(string s)
        {
            if(!float.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out float n)||
                float.IsNaN(n)||float.IsInfinity(n)||Math.Abs(n)>1000000)throw new FormatException();
            return n;
        }
    }
}
