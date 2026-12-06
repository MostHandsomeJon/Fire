using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Globalization;
using System.IO;
using System.Text.RegularExpressions;
using System.Xml;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>受限 SVG 静态屏幕预览；仅解析明确支持的本地图元和路径。
    /// 不访问外部资源，不执行脚本，不生成或保存加工几何。</summary>
    internal sealed class SvgImageScreenDecoder : IImageScreenDecoder
    {
        private const int MaxElements = 2048;
        private const int MaxDepth = 24;
        private const int MaxTokens = 32768;
        private const int MaxDimension = 4096;
        private const string Ns = "http://www.w3.org/2000/svg";
        private static readonly Regex Token = new Regex(
            @"[A-Za-z]|[-+]?(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)(?:[eE][-+]?[0-9]+)?",
            RegexOptions.CultureInvariant);
        private static readonly Regex NumberPattern = new Regex(
            @"^[-+]?(?:[0-9]+(?:\.[0-9]*)?|\.[0-9]+)(?:[eE][-+]?[0-9]+)?$",
            RegexOptions.CultureInvariant);

        private sealed class Unsupported : Exception { }
        private sealed class Limit : Exception { }

        private sealed class Style
        {
            public Color? Fill = Color.Black;
            public Color? Stroke;
            public float StrokeWidth = 1;
            public FillMode Rule = FillMode.Winding;
            public Style Copy() => (Style)MemberwiseClone();
        }

        private sealed class Shape : IDisposable
        {
            public GraphicsPath Path;
            public Style Style;
            public void Dispose() => Path.Dispose();
        }

        private sealed class Document : IDisposable
        {
            public RectangleF View;
            public bool Stretch;
            public readonly List<Shape> Shapes = new List<Shape>();
            public void Dispose() { foreach (var s in Shapes) s.Dispose(); }
        }

        public ImagePreviewStatus Check(Stream source, ImagePreviewRequest request)
        {
            using (var doc = Parse(source,request,out var status)) return status;
        }

        public ImagePreviewStatus Draw(Stream source, ImagePreviewRequest request,
            Graphics graphics, RectangleF bounds)
        {
            using (var doc = Parse(source,request,out var status))
            {
                if (doc == null) return status;
                if (bounds.Width <= 0 || bounds.Height <= 0 ||
                    bounds.Width > MaxDimension || bounds.Height > MaxDimension)
                    return ImagePreviewStatus.ViewUnavailable;
                if (request.Display.Opacity == 0) return ImagePreviewStatus.Drawn;
                try
                {
                    // 透明图层合成一次，避免整体不透明度在重叠图元上重复叠加。
                    int w = (int)Math.Ceiling(bounds.Width), h = (int)Math.Ceiling(bounds.Height);
                    using (var bitmap = new Bitmap(w,h,PixelFormat.Format32bppArgb))
                    {
                        using (var g = Graphics.FromImage(bitmap))
                        {
                            g.Clear(Color.Transparent);
                            g.SmoothingMode = SmoothingMode.AntiAlias;
                            float sx = w/doc.View.Width, sy = h/doc.View.Height;
                            if (!doc.Stretch) sx = sy = Math.Min(sx,sy);
                            float tx = (w-doc.View.Width*sx)/2-doc.View.X*sx;
                            float ty = (h-doc.View.Height*sy)/2-doc.View.Y*sy;
                            using (var matrix = new Matrix(sx,0,0,sy,tx,ty)) g.Transform = matrix;
                            foreach (var shape in doc.Shapes)
                            {
                                var style = shape.Style;
                                if (style.Fill.HasValue)
                                    using (var brush = new SolidBrush(DisplayColor(style.Fill.Value,request)))
                                        g.FillPath(brush,shape.Path);
                                if (style.Stroke.HasValue && style.StrokeWidth > 0)
                                    using (var pen = new Pen(DisplayColor(style.Stroke.Value,request),style.StrokeWidth))
                                        g.DrawPath(pen,shape.Path);
                            }
                        }
                        using (var attr = new ImageAttributes())
                        {
                            attr.SetColorMatrix(new ColorMatrix { Matrix33 = (float)request.Display.Opacity });
                            attr.SetWrapMode(WrapMode.TileFlipXY);
                            graphics.CompositingMode = CompositingMode.SourceOver;
                            graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
                            graphics.DrawImage(bitmap,new[]{new PointF(bounds.Left,bounds.Top),
                                new PointF(bounds.Right,bounds.Top),new PointF(bounds.Left,bounds.Bottom)},
                                new RectangleF(0,0,w,h),GraphicsUnit.Pixel,attr);
                        }
                    }
                    return ImagePreviewStatus.Drawn;
                }
                catch (OutOfMemoryException) { return ImagePreviewStatus.ResourceLimitExceeded; }
            }
        }

        private static Color DisplayColor(Color color,ImagePreviewRequest request) =>
            request.Vector.PreserveSourceColors ? color : Color.FromArgb(color.A,0,0,0);

        private static Document Parse(Stream source,ImagePreviewRequest request,out ImagePreviewStatus status)
        {
            status = ImagePreviewStatus.UnsupportedOptions;
            if (request.SourceKind != ImageSourceKind.Vector || request.Vector == null ||
                !request.Vector.ShowAllLayers) return null;
            if (request.Asset.Format != ImageAssetFormat.Svg)
            { status = ImagePreviewStatus.AdapterUnavailable; return null; }
            var options = new XmlReaderSettings
            {
                DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, CloseInput = false,
                MaxCharactersInDocument = 1024*1024, IgnoreComments = true, IgnoreWhitespace = true
            };
            Document doc = null;
            try
            {
                // 先限深、限元素数量，再加载 XML；任何 DTD 均拒绝。
                int count = 0;
                using (var reader = XmlReader.Create(source,options))
                    while (reader.Read())
                    {
                        if (reader.Depth > MaxDepth) throw new Limit();
                        if (reader.NodeType == XmlNodeType.Element && ++count > MaxElements) throw new Limit();
                        if (reader.NodeType == XmlNodeType.ProcessingInstruction) throw new Unsupported();
                    }
                source.Position = 0;
                var xml = new XmlDocument { XmlResolver = null };
                using (var reader = XmlReader.Create(source,options)) xml.Load(reader);
                var root = xml.DocumentElement;
                if (root == null || root.LocalName != "svg" || root.NamespaceURI != Ns)
                { status = ImagePreviewStatus.FormatMismatch; return null; }
                ValidateAttributes(root,"viewBox width height preserveAspectRatio");
                doc = new Document();
                if (root.HasAttribute("viewBox"))
                {
                    var v = Numbers(root.GetAttribute("viewBox"));
                    if (v.Count != 4 || v[2] <= 0 || v[3] <= 0) throw new FormatException();
                    doc.View = new RectangleF(v[0],v[1],v[2],v[3]);
                }
                else
                {
                    float w = Length(root,"width",0),h = Length(root,"height",0);
                    if (w <= 0 || h <= 0) throw new FormatException();
                    doc.View = new RectangleF(0,0,w,h);
                }
                if (root.HasAttribute("width") && Length(root,"width",0)<=0 ||
                    root.HasAttribute("height") && Length(root,"height",0)<=0) throw new FormatException();
                string aspect = root.GetAttribute("preserveAspectRatio").Trim();
                if (aspect != "" && aspect != "xMidYMid" && aspect != "xMidYMid meet" && aspect != "none")
                    throw new Unsupported();
                doc.Stretch = aspect == "none";
                ReadChildren(root,ReadStyle(root,new Style()),doc);
                status = ImagePreviewStatus.Ready;
                var result = doc; doc = null; return result;
            }
            catch (Unsupported) { status = ImagePreviewStatus.UnsupportedOptions; }
            catch (Limit) { status = ImagePreviewStatus.ResourceLimitExceeded; }
            catch (XmlException) { status = ImagePreviewStatus.InvalidContent; }
            catch (FormatException) { status = ImagePreviewStatus.InvalidContent; }
            catch (OverflowException) { status = ImagePreviewStatus.InvalidContent; }
            catch (ArgumentException) { status = ImagePreviewStatus.InvalidContent; }
            catch (OutOfMemoryException) { status = ImagePreviewStatus.ResourceLimitExceeded; }
            finally { doc?.Dispose(); }
            return null;
        }

        private static void ReadChildren(XmlElement parent,Style inherited,Document doc)
        {
            foreach (XmlNode node in parent.ChildNodes)
            {
                if (node.NodeType == XmlNodeType.Whitespace || node.NodeType == XmlNodeType.Comment) continue;
                var e = node as XmlElement;
                if (e == null || e.NamespaceURI != Ns) throw new Unsupported();
                if (e.LocalName == "g")
                {
                    ValidateAttributes(e,"");
                    ReadChildren(e,ReadStyle(e,inherited),doc);
                    continue;
                }
                if (e.LocalName == "title" || e.LocalName == "desc")
                {
                    ValidateAttributes(e,"");
                    foreach (XmlNode child in e.ChildNodes)
                        if (child.NodeType != XmlNodeType.Text && child.NodeType != XmlNodeType.Whitespace)
                            throw new Unsupported();
                    continue;
                }
                var style = ReadStyle(e,inherited);
                GraphicsPath path = new GraphicsPath(style.Rule);
                try
                {
                    switch (e.LocalName)
                    {
                        case "rect":
                            ValidateAttributes(e,"x y width height");
                            float rw = Length(e,"width",0),rh = Length(e,"height",0);
                            if (rw < 0 || rh < 0) throw new FormatException();
                            if (rw > 0 && rh > 0) path.AddRectangle(new RectangleF(
                                Length(e,"x",0),Length(e,"y",0),rw,rh));
                            break;
                        case "circle":
                        case "ellipse":
                            bool circle = e.LocalName == "circle";
                            ValidateAttributes(e,circle?"cx cy r":"cx cy rx ry");
                            float rx = Length(e,circle?"r":"rx",0);
                            float ry = circle ? rx : Length(e,"ry",0);
                            if (rx < 0 || ry < 0) throw new FormatException();
                            if (rx > 0 && ry > 0) path.AddEllipse(Length(e,"cx",0)-rx,
                                Length(e,"cy",0)-ry,2*rx,2*ry);
                            break;
                        case "line":
                            ValidateAttributes(e,"x1 y1 x2 y2");
                            path.AddLine(Length(e,"x1",0),Length(e,"y1",0),
                                Length(e,"x2",0),Length(e,"y2",0));
                            style.Fill = null;
                            break;
                        case "polygon":
                        case "polyline":
                            ValidateAttributes(e,"points");
                            var coords = Numbers(e.GetAttribute("points"));
                            if (coords.Count < 4 || coords.Count % 2 != 0) throw new FormatException();
                            var points = new PointF[coords.Count/2];
                            for (int i=0;i<points.Length;i++) points[i]=new PointF(coords[i*2],coords[i*2+1]);
                            if (e.LocalName == "polygon")
                            { if (points.Length<3) throw new FormatException(); path.AddPolygon(points); }
                            else path.AddLines(points);
                            break;
                        case "path":
                            ValidateAttributes(e,"d");
                            ReadPath(e.GetAttribute("d"),path);
                            break;
                        default: throw new Unsupported();
                    }
                    foreach (XmlNode child in e.ChildNodes)
                        if (child.NodeType != XmlNodeType.Whitespace) throw new Unsupported();
                    if (path.PointCount > 0)
                    {
                        doc.Shapes.Add(new Shape { Path=path,Style=style });
                        path=null;
                    }
                }
                finally { path?.Dispose(); }
            }
        }

        private static void ValidateAttributes(XmlElement e,string local)
        {
            string allowed = " id fill stroke stroke-width fill-rule " + local + " ";
            foreach (XmlAttribute a in e.Attributes)
            {
                if (a.Name == "xmlns") { if(a.Value!=Ns) throw new Unsupported(); continue; }
                if (a.NamespaceURI.Length != 0 || !allowed.Contains(" "+a.Name+" ")) throw new Unsupported();
            }
        }

        private static Style ReadStyle(XmlElement e,Style inherited)
        {
            var s = inherited.Copy();
            if(e.HasAttribute("fill")) s.Fill=Paint(e.GetAttribute("fill"));
            if(e.HasAttribute("stroke")) s.Stroke=Paint(e.GetAttribute("stroke"));
            if(e.HasAttribute("stroke-width"))
            {
                s.StrokeWidth=Length(e,"stroke-width",1);
                if(s.StrokeWidth<0) throw new FormatException();
            }
            if(e.HasAttribute("fill-rule"))
            {
                string rule=e.GetAttribute("fill-rule").Trim();
                if(rule=="evenodd") s.Rule=FillMode.Alternate;
                else if(rule=="nonzero") s.Rule=FillMode.Winding;
                else throw new Unsupported();
            }
            return s;
        }

        private static Color? Paint(string raw)
        {
            string value=raw.Trim();
            if(value=="none") return null;
            if(value=="transparent") return Color.Transparent;
            if(value.StartsWith("#",StringComparison.Ordinal))
            {
                string hex=value.Substring(1);
                if(hex.Length==3) hex=new string(new[]{hex[0],hex[0],hex[1],hex[1],hex[2],hex[2]});
                if(hex.Length!=6 || !int.TryParse(hex,NumberStyles.HexNumber,CultureInfo.InvariantCulture,out int rgb))
                    throw new FormatException();
                return Color.FromArgb(255,(rgb>>16)&255,(rgb>>8)&255,rgb&255);
            }
            var named=Color.FromName(value);
            if(!named.IsKnownColor || named.IsSystemColor) throw new Unsupported();
            return named;
        }

        private static float Length(XmlElement e,string name,float fallback)
        {
            if(!e.HasAttribute(name)) return fallback;
            string s=e.GetAttribute(name).Trim();
            if(s.EndsWith("px",StringComparison.Ordinal)) s=s.Substring(0,s.Length-2);
            return Number(s);
        }

        private static float Number(string s)
        {
            if(!NumberPattern.IsMatch(s) ||
                !float.TryParse(s,NumberStyles.Float,CultureInfo.InvariantCulture,out float n) ||
                float.IsInfinity(n) || float.IsNaN(n) || Math.Abs(n)>1000000) throw new FormatException();
            return n;
        }

        private static List<string> Tokens(string s)
        {
            var result=new List<string>();
            int end=0;
            foreach(Match match in Token.Matches(s))
            {
                if(!Separators(s,end,match.Index-end)) throw new FormatException();
                if(result.Count>=MaxTokens) throw new Limit();
                result.Add(match.Value);
                end=match.Index+match.Length;
            }
            if(!Separators(s,end,s.Length-end)) throw new FormatException();
            return result;
        }

        private static bool Separators(string s,int start,int length)
        {
            for(int i=start;i<start+length;i++)
                if(!char.IsWhiteSpace(s[i]) && s[i]!=',') return false;
            return true;
        }

        private static List<float> Numbers(string s)
        {
            var result=new List<float>();
            foreach(string token in Tokens(s)) result.Add(Number(token));
            return result;
        }

        private static bool Command(string s) => s.Length==1 && char.IsLetter(s[0]);
        private static float Next(List<string> tokens,ref int i)
        {
            if(i>=tokens.Count || Command(tokens[i])) throw new FormatException();
            return Number(tokens[i++]);
        }
        private static PointF Point(List<string> tokens,ref int i,PointF origin,bool relative)
        {
            float x=Next(tokens,ref i), y=Next(tokens,ref i);
            return new PointF(x+(relative?origin.X:0),y+(relative?origin.Y:0));
        }
        private static void ReadPath(string d,GraphicsPath path)
        {
            var tokens=Tokens(d);
            int i=0;
            char cmd='\0';
            var p=new PointF();
            var start=p;
            bool begun=false;
            while(i<tokens.Count)
            {
                if(Command(tokens[i])) cmd=tokens[i++][0];
                if(cmd=='\0') throw new FormatException();
                bool relative=char.IsLower(cmd);
                char upper=char.ToUpperInvariant(cmd);
                if(!begun && upper!='M') throw new FormatException();
                PointF next;
                switch(upper)
                {
                    case 'M':
                        p=Point(tokens,ref i,p,relative); start=p;
                        path.StartFigure(); begun=true; cmd=relative?'l':'L'; break;
                    case 'L':
                        next=Point(tokens,ref i,p,relative); path.AddLine(p,next); p=next; break;
                    case 'H':
                        float x=Next(tokens,ref i)+(relative?p.X:0);
                        next=new PointF(x,p.Y); path.AddLine(p,next); p=next; break;
                    case 'V':
                        float y=Next(tokens,ref i)+(relative?p.Y:0);
                        next=new PointF(p.X,y); path.AddLine(p,next); p=next; break;
                    case 'C':
                        var a=Point(tokens,ref i,p,relative);
                        var b=Point(tokens,ref i,p,relative);
                        next=Point(tokens,ref i,p,relative);
                        path.AddBezier(p,a,b,next); p=next; break;
                    case 'Q':
                        var q=Point(tokens,ref i,p,relative);
                        next=Point(tokens,ref i,p,relative);
                        path.AddBezier(p,new PointF(p.X+2f/3*(q.X-p.X),p.Y+2f/3*(q.Y-p.Y)),
                            new PointF(next.X+2f/3*(q.X-next.X),next.Y+2f/3*(q.Y-next.Y)),next);
                        p=next; break;
                    case 'Z':
                        path.CloseFigure(); p=start; cmd='\0'; break;
                    default: throw new Unsupported();
                }
                if(Math.Abs(p.X)>1000000 || Math.Abs(p.Y)>1000000) throw new Limit();
            }
        }
    }
}
