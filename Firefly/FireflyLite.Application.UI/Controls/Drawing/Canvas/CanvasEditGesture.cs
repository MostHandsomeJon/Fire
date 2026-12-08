using System;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    public enum CanvasEditTool { Select, Point, Line, Rectangle, Circle, Ellipse, Move, Resize, LineStart, LineEnd,
        ResizeTopLeft, ResizeTop, ResizeLeft, ResizeRight, ResizeBottomLeft, ResizeBottom, ResizeBottomRight, Rotate }
    public enum CanvasEditPhase { Idle, Dragging, AwaitingConfirmation }

    /// <summary>离线编辑意图，仅记录二维用户输入及正式快照身份。</summary>
    public sealed class CanvasEditRequest : EventArgs
    {
        public CanvasEditTool Tool { get; }
        public long Revision { get; }
        public ObjectVersionStamp Version { get; }
        public PlanarPoint Start { get; }
        public PlanarPoint End { get; }
        public bool Accepted { get; internal set; }

        public CanvasEditRequest(CanvasEditTool tool,long revision,ObjectVersionStamp version,
            PlanarPoint start,PlanarPoint end)
        {
            if(!Enum.IsDefined(typeof(CanvasEditTool),tool)||tool==CanvasEditTool.Select)
                throw new ArgumentException("无效编辑工具。",nameof(tool));
            bool editing=tool==CanvasEditTool.Move||tool==CanvasEditTool.Rotate||CanvasEditCandidate.TryResizeAnchor(tool,out _)||
                tool==CanvasEditTool.LineStart||tool==CanvasEditTool.LineEnd;
            if(editing!=(version!=null))throw new ArgumentException("编辑版本凭据不匹配。",nameof(version));
            Tool=tool;Revision=revision;Version=version;Start=start;End=end;
        }
    }

    /// <summary>独立拖动状态；正式集合仅由宿主在明确应用时修改。</summary>
    public sealed class CanvasEditGesture
    {
        public CanvasEditPhase Phase { get; private set; }
        public CanvasEditRequest Pending { get; private set; }
        private CanvasEditTool _tool;
        /// <summary>当前内部手势类型，与用户工具栏选中状态分离。</summary>
        public CanvasEditTool ActiveTool => _tool;
        private long _revision;
        private ObjectVersionStamp _version;
        public PlanarPoint Start { get; private set; }
        public PlanarPoint End { get; private set; }

        public void Begin(CanvasEditTool tool,long revision,ObjectVersionStamp version,PlanarPoint start)
        {
            if(Phase!=CanvasEditPhase.Idle)throw new InvalidOperationException("请先结束当前草稿。");
            // 借构造器先校验工具及版本。
            new CanvasEditRequest(tool,revision,version,start,start);
            _tool=tool;_revision=revision;_version=version;Start=End=start;
            Phase=CanvasEditPhase.Dragging;
        }

        public void Update(PlanarPoint end)
        {
            if(Phase==CanvasEditPhase.Dragging)End=end;
        }

        public bool Finish(PlanarPoint end)
        {
            if(Phase!=CanvasEditPhase.Dragging)return false;
            End=end;
            if(_tool!=CanvasEditTool.Point&&Start.Equals(End)){Cancel();return false;}
            Pending=new CanvasEditRequest(_tool,_revision,_version,Start,End);
            Phase=CanvasEditPhase.AwaitingConfirmation;return true;
        }

        /// <summary>读取当前拖动意图；不结束手势，也不发布正式编辑事件。</summary>
        /// <returns>当前独立预览请求；空闲时为空。</returns>
        internal CanvasEditRequest CapturePreviewRequest()
        {
            if(Phase==CanvasEditPhase.AwaitingConfirmation)return Pending;
            if(Phase!=CanvasEditPhase.Dragging)return null;
            return new CanvasEditRequest(_tool,_revision,_version,Start,End);
        }

        public void Cancel()
        {
            Pending=null;_version=null;Phase=CanvasEditPhase.Idle;
        }
    }

    /// <summary>复用原有对象模型生成普通二维编辑候选，不写入集合。</summary>
    internal static class CanvasEditCandidate
    {
        internal static IGeometryObject Create(CanvasEditRequest r)
        {
            double x=Math.Min(r.Start.X,r.End.X),y=Math.Min(r.Start.Y,r.End.Y);
            double w=Math.Abs(r.End.X-r.Start.X),h=Math.Abs(r.End.Y-r.Start.Y);
            switch(r.Tool)
            {
                case CanvasEditTool.Point:return new PointObject(r.End.X,r.End.Y,0);
                case CanvasEditTool.Line:return new LineObject(r.Start,r.End,0);
                case CanvasEditTool.Rectangle:return new RectangleObject(x,y,0,w,h);
                case CanvasEditTool.Circle:
                    double diameter=Math.Max(w,h);
                    return new CircleObject(new PlanarPoint(r.Start.X+(r.End.X>=r.Start.X?diameter:-diameter)/2,
                        r.Start.Y+(r.End.Y>=r.Start.Y?diameter:-diameter)/2),0,diameter/2);
                case CanvasEditTool.Ellipse:return new EllipseObject(new PlanarPoint(x+w/2,y+h/2),0,w/2,h/2);
                default:throw new NotSupportedException("不是基础图形绘制工具。");
            }
        }

        internal static IGeometryObject Edit(IGeometryObject original,CanvasEditRequest r)
        {
            if(r.Tool==CanvasEditTool.LineStart||r.Tool==CanvasEditTool.LineEnd)
            {
                if(!(original is LineObject line))throw new NotSupportedException("仅直线支持当前端点编辑。");
                var copy=(LineObject)line.CloneForEdit();
                copy.SetEndpoints(r.Tool==CanvasEditTool.LineStart?r.End:line.Start,
                    r.Tool==CanvasEditTool.LineEnd?r.End:line.End,line.Z);
                return copy;
            }
            var p=ObjectPlacementAdapter.Read(original);
            if(r.Tool==CanvasEditTool.Rotate)
                return Rotate(original,p.GetAnchor(4),RotationDegrees(p.GetAnchor(4),r.Start,r.End));
            if(r.Tool==CanvasEditTool.Move)
                return ObjectPlacementAdapter.MoveTo(original,6,
                    new PlanarPoint(p.MinX+r.End.X-r.Start.X,p.MinY+r.End.Y-r.Start.Y),p.Z);
            if(!TryResizeAnchor(r.Tool,out int dragged)||!p.CanResize)
                throw new NotSupportedException("当前对象不支持公共尺寸编辑。");
            bool locked=original is ImageObject image&&image.Display.LockAspectRatio;
            // 对侧九宫格定位点固定，提交与预览共享尺寸规则。
            ResizeDimensions(p,r.End,locked,dragged,out double w,out double h);
            return ObjectPlacementAdapter.Resize(original,8-dragged,w,h);
        }

        /// <summary>仅开放具备无损旋转原稿表达的对象类型，不改变其他对象的数据格式。</summary>
        internal static bool CanRotate(GeometryObjectType type) =>
            type==GeometryObjectType.Line||type==GeometryObjectType.Ellipse||type==GeometryObjectType.Polygon;

        /// <summary>计算起止径向的有符号最短夹角，世界坐标逆时针为正。</summary>
        /// <param name="pivot">固定旋转中心。</param>
        /// <param name="start">初始手柄位置。</param>
        /// <param name="end">当前手柄位置。</param>
        /// <returns>相对旋转角，度。</returns>
        internal static double RotationDegrees(PlanarPoint pivot,PlanarPoint start,PlanarPoint end)
        {
            // 1、以同一中心计算两条径向，拒绝中心附近无法定义方向的输入。
            double ax=start.X-pivot.X,ay=start.Y-pivot.Y;
            double bx=end.X-pivot.X,by=end.Y-pivot.Y;
            if(ax*ax+ay*ay<1e-12||bx*bx+by*by<1e-12)
                throw new ArgumentException("旋转手柄不能与旋转中心重合。");
            // 2、叉积和点积共同确定方向，跨越零度时不出现整圈跳变。
            return Math.Atan2(ax*by-ay*bx,ax*bx+ay*by)*180/Math.PI;
        }

        /// <summary>创建同身份的独立旋转候选，保留对象类型及未参与变换的属性。</summary>
        private static IGeometryObject Rotate(IGeometryObject original,PlanarPoint pivot,double degrees)
        {
            if(!CanRotate(original.ObjectType))
                throw new NotSupportedException("当前对象尚不支持持久化旋转。");
            if(Math.Abs(degrees)<1e-9)throw new ArgumentException("旋转角度没有变化。");
            // 1、复用已有二维旋转坐标映射，只将结果写入独立编辑候选。
            var transform=PreviewTransform2D.Rotate(degrees,pivot);
            var copy=original.CloneForEdit();
            switch(copy)
            {
                case LineObject line:
                    line.SetEndpoints(transform.Map(line.Start),transform.Map(line.End),line.Z);
                    break;
                case EllipseObject ellipse:
                    // 2、局部轴旋转不改变半轴、局部起始角及扫掠角。
                    ellipse.SetArc(ellipse.RotationAngle+degrees,ellipse.StartAngle,ellipse.SweepAngle);
                    break;
                case PolygonObject polygon:
                    if(polygon.IsRegular)
                    {
                        var old=polygon.RegularSettings;
                        polygon.SetRegular(new RegularPolygonSettings(old.Center,old.SideCount,old.Radius,
                            old.ReferenceCircle,old.RotationAngle+degrees),polygon.Z);
                    }
                    else polygon.SetVertices(polygon.Vertices.Select(transform.Map),polygon.Z);
                    break;
                default:throw new NotSupportedException("当前对象尚不支持持久化旋转。");
            }
            return copy;
        }

        /// <summary>将八类内部尺寸手势映射到原九宫格索引；中心不是尺寸手柄。</summary>
        internal static bool TryResizeAnchor(CanvasEditTool tool,out int index)
        {
            switch(tool)
            {
                case CanvasEditTool.ResizeTopLeft:index=0;return true;
                case CanvasEditTool.ResizeTop:index=1;return true;
                case CanvasEditTool.Resize:index=2;return true;
                case CanvasEditTool.ResizeLeft:index=3;return true;
                case CanvasEditTool.ResizeRight:index=5;return true;
                case CanvasEditTool.ResizeBottomLeft:index=6;return true;
                case CanvasEditTool.ResizeBottom:index=7;return true;
                case CanvasEditTool.ResizeBottomRight:index=8;return true;
                default:index=-1;return false;
            }
        }

        /// <summary>从原始快照计算目标尺寸，边手柄只读取活动轴，禁止穿过固定对侧。</summary>
        /// <param name="p">原对象位置快照。</param>
        /// <param name="end">拖动结束的世界坐标。</param>
        /// <param name="locked">是否锁定宽高比。</param>
        /// <param name="dragged">拖动的九宫格索引。</param>
        /// <param name="w">目标宽度。</param>
        /// <param name="h">目标高度。</param>
        internal static void ResizeDimensions(PlacementSnapshot p,PlanarPoint end,bool locked,int dragged,out double w,out double h)
        {
            if(dragged<0||dragged>8||dragged==4||!p.CanResize)
                throw new ArgumentException("无效尺寸控制点。");
            // 1、对边中心或对角为固定点；世界 Y 向上。
            var fixedPoint=p.GetAnchor(8-dragged);
            int col=dragged%3,row=dragged/3;
            double oldW=p.Width.Value,oldH=p.Height.Value;
            w=col==1?oldW:(end.X-fixedPoint.X)*(col==0?-1:1);
            h=row==1?oldH:(end.Y-fixedPoint.Y)*(row==2?-1:1);
            if(w<=0||h<=0)throw new ArgumentException("尺寸必须为正，不能跨过固定对侧。");
            // 2、圆形保持等宽高；图片角点保留既有宽度驱动规则。
            // 边点由活动轴驱动，另一轴围绕固定边中心对称变化。
            if(p.AspectForced)
                w=h=col==1?h:row==1?w:Math.Max(w,h);
            else if(locked)
            {
                if(col==1)w=h*oldW/oldH;
                else h=w*oldH/oldW;
            }
            // 3、沿用属性面板允许范围，非法草稿不能提交。
            if(w<0.001||h<0.001||w>100000||h>100000)
                throw new ArgumentException("尺寸超出属性面板范围。");
        }

        internal static void ValidatePlacement(IGeometryObject item)
        {
            var p=ObjectPlacementAdapter.Read(item);
            p.GetAnchor(6);
            if(p.Width>100000||p.Height>100000||
                (p.CanResize&&(p.Width<0.001||p.Height<0.001)))
                throw new ArgumentException("对象尺寸超出属性面板范围。");
        }
    }
}
