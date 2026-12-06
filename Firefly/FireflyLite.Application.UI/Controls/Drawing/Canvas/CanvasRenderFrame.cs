using System;
using System.Drawing;
using System.Collections.Generic;
using System.Drawing.Drawing2D;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 一次屏幕绘制的只读显示输入。复用正式参考快照，并冻结视图和选择；
    /// 不持有 Graphics、设备句柄、加工数据或可修改对象。
    /// </summary>
    public sealed class CanvasRenderFrame
    {
        #region 字段与属性

        /// <summary>私有视图副本，避免原视图平移或缩放影响已创建的帧。</summary>
        private readonly CanvasViewport _viewport = new CanvasViewport();

        /// <summary>当前正式参考场景。</summary>
        public CanvasScene Scene { get; }

        /// <summary>本次绘制的客户区尺寸（像素）。</summary>
        public Size Size { get; }

        /// <summary>当前正式选中对象。</summary>
        public Guid? SelectedId { get; }

        /// <summary>当前显示缩放（像素/mm）。</summary>
        public double Scale => _viewport.Scale;

        // 本帧临时屏幕命中数据；不持有 Graphics 或路径对象。
        private readonly Dictionary<Guid,List<RectangleF>> _display =
            new Dictionary<Guid,List<RectangleF>>();
        private struct ScreenStroke
        {
            public PointF A,B;
            public RectangleF Bounds => RectangleF.FromLTRB(Math.Min(A.X,B.X),Math.Min(A.Y,B.Y),
                Math.Max(A.X,B.X),Math.Max(A.Y,B.Y));
            public bool Contains(PointF p)
            {
                double dx=B.X-A.X,dy=B.Y-A.Y;
                double len=dx*dx+dy*dy;
                double t=len==0?0:Math.Max(0,Math.Min(1,((p.X-A.X)*dx+(p.Y-A.Y)*dy)/len));
                double x=p.X-(A.X+t*dx),y=p.Y-(A.Y+t*dy);
                return x*x+y*y<=36;
            }
        }
        private readonly Dictionary<Guid,List<ScreenStroke>> _strokes =
            new Dictionary<Guid,List<ScreenStroke>>();
        // 闭合图形使用屏幕多边形的内部及轮廓命中，不使用整个外接框。
        private readonly Dictionary<Guid,PointF[]> _closed = new Dictionary<Guid,PointF[]>();
        private Guid? _active;
        private bool _complete;

        #endregion

        #region 构造函数

        /// <summary>冻结一次显示所需的场景、视图及选择。</summary>
        /// <param name="scene">不可变正式参考快照。</param>
        /// <param name="viewport">当前可变视图。</param>
        /// <param name="size">有效客户区尺寸。</param>
        /// <param name="selectedId">正式选中对象，允许为空或隐藏。</param>
        public CanvasRenderFrame(CanvasScene scene, CanvasViewport viewport, Size size, Guid? selectedId)
        {
            Scene = scene ?? throw new ArgumentNullException(nameof(scene));
            if (viewport == null) throw new ArgumentNullException(nameof(viewport));
            if (size.Width <= 0 || size.Height <= 0) throw new ArgumentOutOfRangeException(nameof(size));
            Size = size;
            SelectedId = selectedId;
            _viewport.Set(viewport.CenterX, viewport.CenterY, viewport.Scale);
        }

        #endregion

        #region 公共方法

        /// <summary>读取对象在本帧中的参考框，不代表真实形状边界。</summary>
        /// <param name="item">正式参考对象。</param>
        /// <returns>屏幕参考框。</returns>
        public RectangleF GetReferenceFrame(CanvasReference item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            return item.ScreenFrame(_viewport, Size);
        }

        /// <summary>内部屏幕坐标映射，仅供屏幕渲染实现。</summary>
        internal PointF ToScreen(double x, double y) => _viewport.ToScreen(x, y, Size);

        internal void BeginDrawing()
        {
            _complete=false;
            _display.Clear();
            _strokes.Clear();
            _closed.Clear();
            _active=null;
        }

        internal void BeginItem(CanvasReference item) => _active=item.Id;

        internal void EndItem(CanvasReference item)
        {
            if(!_display.ContainsKey(item.Id)&&!_strokes.ContainsKey(item.Id)&&!_closed.ContainsKey(item.Id)) RecordBounds(GetReferenceFrame(item));
            _active=null;
        }

        internal void CompleteDrawing() { _active=null; _complete=true; }

        internal void RecordBounds(RectangleF bounds)
        {
            if(!_active.HasValue||!Finite(bounds.Left)||!Finite(bounds.Top)||
                !Finite(bounds.Right)||!Finite(bounds.Bottom)||bounds.Width<0||bounds.Height<0)return;
            if(!_display.TryGetValue(_active.Value,out var boxes))
            {
                boxes=new List<RectangleF>();_display.Add(_active.Value,boxes);
            }
            // 限制单对象区域数；超限时合并为保守外接框。
            if(boxes.Count>=4096)
            {
                boxes[0]=RectangleF.Union(boxes[0],bounds);
                return;
            }
            boxes.Add(bounds);
        }

        internal void RecordStroke(PointF a,PointF b)
        {
            if(!_active.HasValue||!Finite(a.X)||!Finite(a.Y)||!Finite(b.X)||!Finite(b.Y))return;
            if(!_strokes.TryGetValue(_active.Value,out var strokes))
            {
                strokes=new List<ScreenStroke>();_strokes.Add(_active.Value,strokes);
            }
            var stroke=new ScreenStroke{A=a,B=b};
            if(strokes.Count>=4096){RecordBounds(stroke.Bounds);return;}
            strokes.Add(stroke);
        }

        // 从同一次原生屏幕图元绘制取得临时命中近似，非业务几何。
        internal void RecordStrokePath(GraphicsPath source,Matrix transform=null)
        {
            if(!_active.HasValue||source.PointCount==0)return;
            using(var path=(GraphicsPath)source.Clone())
            {
                path.Flatten(transform,0.5f);
                if(path.PointCount>4096){RecordBounds(source.GetBounds(transform));return;}
                var points=path.PathPoints;
                var types=path.PathTypes;
                PointF start=PointF.Empty,previous=PointF.Empty;
                for(int i=0;i<points.Length;i++)
                {
                    if((types[i]&7)==0){start=previous=points[i];continue;}
                    RecordStroke(previous,points[i]);
                    previous=points[i];
                    if((types[i]&128)!=0)RecordStroke(previous,start);
                }
            }
        }

        internal void RecordClosedPolygon(PointF[] points)
        {
            if(!_active.HasValue||points==null||points.Length<3)return;
            if(points.Length>4096)
            {
                float l=points[0].X,r=l,t=points[0].Y,b=t;
                foreach(var p in points){l=Math.Min(l,p.X);r=Math.Max(r,p.X);t=Math.Min(t,p.Y);b=Math.Max(b,p.Y);}
                RecordBounds(RectangleF.FromLTRB(l,t,r,b));return;
            }
            foreach(var p in points)if(!Finite(p.X)||!Finite(p.Y))return;
            _closed[_active.Value]=(PointF[])points.Clone();
        }

        internal void RecordClosedPath(GraphicsPath source,Matrix transform)
        {
            using(var path=(GraphicsPath)source.Clone())
            {
                path.Flatten(transform,0.5f);
                RecordClosedPolygon(path.PathPoints);
            }
        }

        private static bool ContainsPolygon(PointF[] points,PointF p)
        {
            bool inside=false;
            for(int i=0,j=points.Length-1;i<points.Length;j=i++)
            {
                var a=points[j];var b=points[i];
                if(new ScreenStroke{A=a,B=b}.Contains(p))return true;
                if((a.Y>p.Y)!=(b.Y>p.Y)&&
                    p.X<(double)(b.X-a.X)*(p.Y-a.Y)/(b.Y-a.Y)+a.X)inside=!inside;
            }
            return inside;
        }

        internal void RecordTransformedBounds(Graphics g,RectangleF bounds)
        {
            var p=new[]{new PointF(bounds.Left,bounds.Top),new PointF(bounds.Right,bounds.Top),
                new PointF(bounds.Left,bounds.Bottom),new PointF(bounds.Right,bounds.Bottom)};
            using(var m=g.Transform)m.TransformPoints(p);
            float l=p[0].X,r=l,t=p[0].Y,b=t;
            foreach(var v in p){l=Math.Min(l,v.X);r=Math.Max(r,v.X);t=Math.Min(t,v.Y);b=Math.Max(b,v.Y);}
            RecordBounds(RectangleF.FromLTRB(l,t,r,b));
        }

        public bool TryGetDisplayBounds(Guid id,out RectangleF bounds)
        {
            bounds=RectangleF.Empty;
            if(!_complete)return false;
            bool found=false;
            if(_display.TryGetValue(id,out var boxes))
                foreach(var box in boxes){bounds=found?RectangleF.Union(bounds,box):box;found=true;}
            if(_strokes.TryGetValue(id,out var strokes))
                foreach(var stroke in strokes){bounds=found?RectangleF.Union(bounds,stroke.Bounds):stroke.Bounds;found=true;}
            if(_closed.TryGetValue(id,out var polygon))
                foreach(var p in polygon)
                {
                    var point=new RectangleF(p.X,p.Y,0,0);
                    bounds=found?RectangleF.Union(bounds,point):point;found=true;
                }
            return found;
        }

        public Guid? HitTestDisplay(PointF point)
        {
            if(!_complete||!Finite(point.X)||!Finite(point.Y)||point.X<0||point.Y<0||
                point.X>=Size.Width||point.Y>=Size.Height)return null;
            for(int i=Scene.Items.Count-1;i>=0;i--)
            {
                var item=Scene.Items[i];
                if(!item.Visible)continue;
                if(_display.TryGetValue(item.Id,out var boxes))
                    foreach(var raw in boxes)
                    {
                        var box=raw;box.Inflate(6,6);
                        if(box.Contains(point))return item.Id;
                    }
                if(_closed.TryGetValue(item.Id,out var polygon)&&ContainsPolygon(polygon,point))return item.Id;
                if(_strokes.TryGetValue(item.Id,out var strokes))
                    foreach(var stroke in strokes)
                        if(stroke.Contains(point))return item.Id;
            }
            return null;
        }

        internal bool Matches(CanvasScene scene,CanvasViewport view,Size size,Guid? selected) =>
            _complete&&ReferenceEquals(Scene,scene)&&Size==size&&SelectedId==selected&&
            _viewport.Scale==view.Scale&&_viewport.CenterX==view.CenterX&&_viewport.CenterY==view.CenterY;

        private static bool Finite(float x)=>!float.IsNaN(x)&&!float.IsInfinity(x);

        /// <summary>判断对象是否为本帧选中身份。</summary>
        /// <param name="item">正式参考对象。</param>
        /// <returns>选中时为 true。</returns>
        public bool IsSelected(CanvasReference item) => item != null && item.Id == SelectedId;

        #endregion
    }
}
