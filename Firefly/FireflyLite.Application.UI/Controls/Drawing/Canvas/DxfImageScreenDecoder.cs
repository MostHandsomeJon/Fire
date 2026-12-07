using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>受限 ASCII DXF 离线屏幕预览。仅处理二维模型空间基础实体，
    /// 不解析块引用、外部资源或加工路径；不改变原始资源字节。</summary>
    internal sealed class DxfImageScreenDecoder : IImageScreenDecoder
    {
        private const int MaxPairs = 100000;
        private const int MaxEntities = 4096;
        private const int MaxDimension = 4096;
        private sealed class Unsupported : Exception { }
        private sealed class Limit : Exception { }

        private sealed class Pair
        {
            public int Code;
            public string Value;
        }

        private sealed class Layer
        {
            public int Aci = 7;
            public int? TrueColor;
            public bool Hidden;
            public string LineType = "CONTINUOUS";
        }

        private sealed class Shape : IDisposable
        {
            public GraphicsPath Path;
            public Color Color;
            public string Layer;
            public bool Selected;
            public void Dispose() => Path.Dispose();
        }

        private sealed class Document : IDisposable
        {
            public readonly Dictionary<string,Layer> Layers =
                new Dictionary<string,Layer>(StringComparer.OrdinalIgnoreCase)
                { {"0",new Layer()} };
            public readonly List<Shape> Shapes = new List<Shape>();
            public void Dispose() { foreach (var s in Shapes) s.Dispose(); }
        }

        public ImagePreviewStatus Check(Stream source,ImagePreviewRequest request)
        {
            using (var doc = Parse(source,request,out var status)) return status;
        }

        public ImagePreviewStatus Draw(Stream source,ImagePreviewRequest request,
            Graphics graphics,RectangleF bounds)
        {
            using (var doc = Parse(source,request,out var status))
            {
                if (doc == null) return status;
                if (bounds.Width < 1 || bounds.Height < 1 ||
                    bounds.Width > MaxDimension || bounds.Height > MaxDimension)
                    return ImagePreviewStatus.ViewUnavailable;
                if (request.Display.Opacity == 0 || !doc.Shapes.Any(s => s.Selected)) return ImagePreviewStatus.Drawn;
                try
                {
                    int w=(int)Math.Ceiling(bounds.Width),h=(int)Math.Ceiling(bounds.Height);
                    var view=doc.Shapes[0].Path.GetBounds();
                    foreach(var shape in doc.Shapes) view=RectangleF.Union(view,shape.Path.GetBounds());
                    // 以源文件中全部原本可见实体的稳定范围居中；图层筛选仅影响显示。
                    float margin=Math.Min(2,Math.Min(w,h)/4f);
                    float spanX=Math.Max(view.Width,0.000001f),spanY=Math.Max(view.Height,0.000001f);
                    float scale=Math.Min((w-2*margin)/spanX,(h-2*margin)/spanY);
                    if (float.IsNaN(scale)||float.IsInfinity(scale)||scale<=0)
                        return ImagePreviewStatus.ViewUnavailable;
                    using(var bitmap=new Bitmap(w,h,PixelFormat.Format32bppArgb))
                    {
                        using(var g=Graphics.FromImage(bitmap))
                        {
                            g.Clear(Color.Transparent);
                            g.SmoothingMode=SmoothingMode.AntiAlias;
                            // 变换至屏幕空间后使用固定 1px 预览描边，避免缩放导致线宽失控。
                            float tx=w/2f-(view.Left+view.Width/2)*scale;
                            float ty=h/2f+(view.Top+view.Height/2)*scale;
                            using(var matrix=new Matrix(scale,0,0,-scale,tx,ty))
                            foreach(var shape in doc.Shapes.Where(s => s.Selected))
                            using(var path=(GraphicsPath)shape.Path.Clone())
                            using(var pen=new Pen(request.Vector.PreserveSourceColors?shape.Color:Color.Black,1))
                            {
                                path.Transform(matrix);
                                g.DrawPath(pen,path);
                            }
                        }
                        using(var attr=new ImageAttributes())
                        {
                            attr.SetColorMatrix(new ColorMatrix{Matrix33=(float)request.Display.Opacity});
                            attr.SetWrapMode(WrapMode.TileFlipXY);
                            graphics.CompositingMode=CompositingMode.SourceOver;
                            graphics.InterpolationMode=InterpolationMode.HighQualityBilinear;
                            graphics.DrawImage(bitmap,new[]{new PointF(bounds.Left,bounds.Top),
                                new PointF(bounds.Right,bounds.Top),new PointF(bounds.Left,bounds.Bottom)},
                                new RectangleF(0,0,w,h),GraphicsUnit.Pixel,attr);
                        }
                    }
                    return ImagePreviewStatus.Drawn;
                }
                catch(OutOfMemoryException){return ImagePreviewStatus.ResourceLimitExceeded;}
            }
        }

        private static Document Parse(Stream source,ImagePreviewRequest request,out ImagePreviewStatus status)
        {
            status=ImagePreviewStatus.UnsupportedOptions;
            if(request.SourceKind!=ImageSourceKind.Vector||request.Vector==null)return null;
            if(request.Asset.Format!=ImageAssetFormat.Dxf)
            {status=ImagePreviewStatus.AdapterUnavailable;return null;}
            Document doc=null;
            try
            {
                var pairs=ReadPairs(source);
                doc=new Document();
                var entities=new List<List<Pair>>();
                bool eof=false,entitySection=false;
                int i=0;
                while(i<pairs.Count)
                {
                    if(Is(pairs[i],0,"EOF")){eof=true;i++;break;}
                    if(!Is(pairs[i++],0,"SECTION")||i>=pairs.Count||pairs[i].Code!=2)
                        throw new FormatException();
                    string section=pairs[i++].Value;
                    int start=i;
                    while(i<pairs.Count&&!Is(pairs[i],0,"ENDSEC"))i++;
                    if(i==pairs.Count)throw new FormatException();
                    if(section=="TABLES")ReadLayers(pairs,start,i,doc);
                    else if(section=="ENTITIES")
                    {
                        if(entitySection)throw new FormatException();
                        entitySection=true;
                        foreach(var record in Records(pairs,start,i))
                        {
                            if(entities.Count>=MaxEntities)throw new Limit();
                            entities.Add(record);
                        }
                    }
                    // HEADER, BLOCKS 等不参与本次模型空间实体预览。
                    // 实际 INSERT 等引用在实体检查时明确拒绝。
                    else if(section!="HEADER"&&section!="BLOCKS"&&section!="CLASSES"&&
                        section!="OBJECTS"&&section!="THUMBNAILIMAGE")throw new Unsupported();
                    i++;
                }
                if(!eof||!entitySection||i!=pairs.Count)throw new FormatException();

                var selected=new HashSet<string>(request.Vector.SelectedLayers,StringComparer.OrdinalIgnoreCase);
                if(!request.Vector.ShowAllLayers)
                    foreach(string name in selected)
                        if(!doc.Layers.ContainsKey(name))throw new Unsupported();

                foreach(var record in entities)
                {
                    string layerName=Text(record,8,"0");
                    if(!doc.Layers.TryGetValue(layerName,out var layer))throw new Unsupported();
                    if(Int(record,67,0)!=0||Text(record,410,"Model")!="Model")throw new Unsupported();
                    if(layer.Hidden||Int(record,60,0)==1)continue;
                    string lineType=Text(record,6,"BYLAYER");
                    if(lineType=="BYLAYER")lineType=layer.LineType;
                    if(lineType!="CONTINUOUS")throw new Unsupported();
                    if(Number(record,39,0)!=0||Number(record,210,0)!=0||
                        Number(record,220,0)!=0||Number(record,230,1)!=1)throw new Unsupported();
                    var color=EntityColor(record,layer);
                    var path=MakePath(record);
                    if(path!=null)doc.Shapes.Add(new Shape{Path=path,Color=color,Layer=layerName,
                        Selected=request.Vector.ShowAllLayers||selected.Contains(layerName)});
                }
                status=ImagePreviewStatus.Ready;
                var result=doc;doc=null;return result;
            }
            catch(Unsupported){status=ImagePreviewStatus.UnsupportedOptions;}
            catch(Limit){status=ImagePreviewStatus.ResourceLimitExceeded;}
            catch(DecoderFallbackException){status=ImagePreviewStatus.InvalidContent;}
            catch(FormatException){status=ImagePreviewStatus.InvalidContent;}
            catch(OverflowException){status=ImagePreviewStatus.InvalidContent;}
            catch(ArgumentException){status=ImagePreviewStatus.InvalidContent;}
            catch(OutOfMemoryException){status=ImagePreviewStatus.ResourceLimitExceeded;}
            finally{doc?.Dispose();}
            return null;
        }

        private static List<Pair> ReadPairs(Stream source)
        {
            var result=new List<Pair>();
            using(var reader=new StreamReader(source,new UTF8Encoding(false,true),true,4096,true))
            {
                string code;
                while((code=reader.ReadLine())!=null)
                {
                    if(result.Count>=MaxPairs)throw new Limit();
                    string value=reader.ReadLine();
                    if(value==null||code.Length>16||value.Length>4096||
                        !int.TryParse(code.Trim(),NumberStyles.Integer,CultureInfo.InvariantCulture,out int c))
                        throw new FormatException();
                    if(c==999)continue;
                    result.Add(new Pair{Code=c,Value=value.Trim()});
                }
            }
            return result;
        }

        private static IEnumerable<List<Pair>> Records(List<Pair> pairs,int start,int end)
        {
            int i=start;
            while(i<end)
            {
                if(pairs[i].Code!=0)throw new FormatException();
                int next=i+1;
                while(next<end&&pairs[next].Code!=0)next++;
                yield return pairs.GetRange(i,next-i);
                i=next;
            }
        }

        private static void ReadLayers(List<Pair> pairs,int start,int end,Document doc)
        {
            bool inLayer=false;
            foreach(var record in Records(pairs,start,end))
            {
                string kind=record[0].Value;
                if(kind=="TABLE"){inLayer=Text(record,2,"")=="LAYER";continue;}
                if(kind=="ENDTAB"){inLayer=false;continue;}
                if(!inLayer)continue;
                if(kind!="LAYER")throw new FormatException();
                string name=Text(record,2,"");
                if(string.IsNullOrWhiteSpace(name))throw new FormatException();
                int aci=Int(record,62,7);
                int flags=Int(record,70,0);
                if(aci==0||aci < -255||aci>255)throw new FormatException();
                var layer=new Layer{Aci=Math.Abs(aci),Hidden=aci<0||(flags&1)!=0,
                    TrueColor=OptionalInt(record,420),LineType=Text(record,6,"CONTINUOUS")};
                if(doc.Layers.ContainsKey(name)&&name!="0")throw new FormatException();
                doc.Layers[name]=layer;
            }
        }

        private static Color EntityColor(List<Pair> r,Layer l)
        {
            // 本阶段只实现明确真彩色及 ACI 1-7，避免近似调色板造成颜色误解。
            int? trueColor=OptionalInt(r,420);
            int aci=Int(r,62,256);
            if(trueColor.HasValue)return Rgb(trueColor.Value);
            if(aci==256)
            {
                if(l.TrueColor.HasValue)return Rgb(l.TrueColor.Value);
                aci=l.Aci;
            }
            if(aci==0)throw new Unsupported(); // BYBLOCK 无块上下文。
            switch(aci)
            {
                case 1:return Color.Red;
                case 2:return Color.Yellow;
                case 3:return Color.Lime;
                case 4:return Color.Cyan;
                case 5:return Color.Blue;
                case 6:return Color.Magenta;
                case 7:return Color.Black; // 白色背景语义的 ACI 7。
                default:throw new Unsupported();
            }
        }

        private static Color Rgb(int value)
        {
            if(value<0||value>0xffffff)throw new FormatException();
            return Color.FromArgb(255,(value>>16)&255,(value>>8)&255,value&255);
        }

        private static GraphicsPath MakePath(List<Pair> r)
        {
            // 非平面实体不默默投影。
            foreach(var p in r)
                if((p.Code>=30&&p.Code<=38)&&ParseNumber(p.Value)!=0)throw new Unsupported();
            var path=new GraphicsPath();
            try
            {
                switch(r[0].Value)
                {
                    case "LINE":
                        path.AddLine(Required(r,10),Required(r,20),Required(r,11),Required(r,21));
                        break;
                    case "CIRCLE":
                    case "ARC":
                        float x=Required(r,10),y=Required(r,20),radius=Required(r,40);
                        if(radius<=0)throw new FormatException();
                        var box=new RectangleF(x-radius,y-radius,2*radius,2*radius);
                        if(r[0].Value=="CIRCLE")path.AddEllipse(box);
                        else
                        {
                            float start=Required(r,50),end=Required(r,51);
                            float sweep=((end-start)%360+360)%360;
                            if(sweep==0)throw new Unsupported();
                            path.AddArc(box,start,sweep);
                        }
                        break;
                    case "LWPOLYLINE":
                        int flags=Int(r,70,0);
                        if((flags&~129)!=0||Number(r,43,0)!=0)throw new Unsupported();
                        var points=new List<PointF>();
                        float? px=null;
                        foreach(var p in r)
                        {
                            if((p.Code==40||p.Code==41||p.Code==42)&&ParseNumber(p.Value)!=0)
                                throw new Unsupported();
                            if(p.Code==10)
                            {
                                if(px.HasValue)throw new FormatException();
                                px=ParseNumber(p.Value);
                            }
                            else if(p.Code==20)
                            {
                                if(!px.HasValue)throw new FormatException();
                                points.Add(new PointF(px.Value,ParseNumber(p.Value)));px=null;
                            }
                        }
                        if(px.HasValue||points.Count<2||Int(r,90,-1)!=points.Count)throw new FormatException();
                        path.AddLines(points.ToArray());
                        if((flags&1)!=0)path.CloseFigure();
                        break;
                    default:throw new Unsupported();
                }
                var result=path;path=null;return result;
            }
            finally{path?.Dispose();}
        }

        private static bool Is(Pair p,int code,string value)=>p.Code==code&&p.Value==value;
        private static string Text(List<Pair> r,int code,string fallback)=>
            r.FirstOrDefault(p=>p.Code==code)?.Value??fallback;
        private static int? OptionalInt(List<Pair> r,int code)
        {
            string s=Text(r,code,null);
            if(s==null)return null;
            if(!int.TryParse(s,NumberStyles.Integer,CultureInfo.InvariantCulture,out int i))
                throw new FormatException();
            return i;
        }
        private static int Int(List<Pair> r,int code,int fallback)=>OptionalInt(r,code)??fallback;
        private static float Number(List<Pair> r,int code,float fallback)
        {
            string s=Text(r,code,null);return s==null?fallback:ParseNumber(s);
        }
        private static float Required(List<Pair> r,int code)
        {
            string s=Text(r,code,null);
            if(s==null)throw new FormatException();
            return ParseNumber(s);
        }
        private static float ParseNumber(string s)
        {
            if(!float.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out float n)||
                float.IsNaN(n)||float.IsInfinity(n)||Math.Abs(n)>1000000)throw new FormatException();
            return n;
        }
    }
}
