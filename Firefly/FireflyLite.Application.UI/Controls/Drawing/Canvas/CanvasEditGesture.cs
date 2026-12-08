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
                return MoveBy(original,r.End.X-r.Start.X,r.End.Y-r.Start.Y);
            if(!TryResizeAnchor(r.Tool,out int dragged)||!p.CanResize)
                throw new NotSupportedException("当前对象不支持公共尺寸编辑。");
            bool locked=original is ImageObject image&&image.Display.LockAspectRatio;
            // 对侧九宫格定位点固定，提交与预览共享尺寸规则。
            ResizeDimensions(p,r.End,locked,dragged,out double w,out double h);
            return ObjectPlacementAdapter.Resize(original,8-dragged,w,h);
        }

        /// <summary>查询对象原稿是否具备指定变换表达；具体输入仍须经候选校验。</summary>
        internal static bool SupportsTransform(IGeometryObject original,TransformKind kind)
        {
            if(original==null||!original.Visible)return false;
            // 入口只反映对象能力，不以默认零参数是否可提交来决定可用状态。
            switch(kind)
            {
                case TransformKind.Move:return true;
                case TransformKind.Rotate:return CanRotate(original.ObjectType);
                case TransformKind.Scale:return ObjectPlacementAdapter.Read(original).CanResize;
                case TransformKind.Mirror:
                case TransformKind.Skew:
                    return original is LineObject||original is CurveObject||
                        (original is PolygonObject polygon&&!polygon.IsRegular)||
                        (kind==TransformKind.Mirror&&original is RectangleObject);
                default:return false;
            }
        }

        /// <summary>从当前正式原稿生成公共参数变换候选，不修改输入对象或集合。</summary>
        /// <param name="original">与请求版本一致的独立原稿。</param>
        /// <param name="request">已绑定的不可变几何变换意图。</param>
        /// <returns>同身份、同类型、经尺寸校验的独立候选。</returns>
        internal static IGeometryObject Edit(IGeometryObject original,GeometricTransformRequest request)
        {
            // 1、在实际原稿上重新解析基准，不直接相信调用方提供的同 ID 位置快照。
            var state=ObjectPlacementAdapter.Read(original);
            var baseline=request.ReferencePreview.Baseline;
            if(state.ObjectId!=baseline.ObjectId||state.BoundsKind!=baseline.BoundsKind||
                state.MinX!=baseline.MinX||state.MinY!=baseline.MinY||state.Z!=baseline.Z||
                state.Width!=baseline.Width||state.Height!=baseline.Height||
                state.CanResize!=baseline.CanResize||state.AspectForced!=baseline.AspectForced)
                throw new ArgumentException("几何变换基线与正式原稿不一致。");
            var p=request.Parameters;
            if(!SupportsTransform(original,p.Kind))
                throw new NotSupportedException("当前对象尚不支持此几何变换。");
            p.ResolveReference(state,out var pivot);
            IGeometryObject candidate;
            // 2、共享鼠标编辑已使用的位置和旋转适配器，保持原稿表达及对象身份。
            switch(p.Kind)
            {
                case TransformKind.Move:
                    if(p.DeltaX==0&&p.DeltaY==0)throw new ArgumentException("移动位移没有变化。");
                    candidate=MoveBy(original,p.DeltaX,p.DeltaY);
                    break;
                case TransformKind.Rotate:
                    candidate=Rotate(original,pivot.Value,p.AngleDegrees);
                    break;
                case TransformKind.Scale:
                    if(p.PercentX==100&&p.PercentY==100)throw new ArgumentException("缩放比例没有变化。");
                    if(original is ImageObject image&&image.Display.LockAspectRatio&&p.PercentX!=p.PercentY)
                        throw new ArgumentException("当前图片锁定宽高比，必须等比缩放。");
                    if(!state.CanResize)throw new NotSupportedException("当前对象尚不支持公共缩放。");
                    candidate=ObjectPlacementAdapter.Resize(original,p.AnchorIndex,
                        state.Width.Value*p.PercentX/100,state.Height.Value*p.PercentY/100);
                    break;
                case TransformKind.Mirror:
                    candidate=MapAffineShape(original,PreviewTransform2D.Mirror(p.FlipLeftRight,pivot.Value),
                        true,p.FlipLeftRight);
                    break;
                case TransformKind.Skew:
                    if(Math.Abs(p.AngleDegrees)<1e-9)throw new ArgumentException("倾斜角度没有变化。");
                    candidate=MapAffineShape(original,PreviewTransform2D.Skew(p.AlongX,p.AngleDegrees,pivot.Value),
                        false,false);
                    break;
                default:throw new NotSupportedException("未知公共几何变换类型。");
            }
            // 3、与画布正式编辑使用同一校验，失败不产生正式变更。
            ValidatePlacement(candidate);
            return candidate;
        }

        /// <summary>
        /// 生成可由现有原稿准确表达的二维镜像或倾斜候选。
        /// 不改变对象类型，不用轴对齐外框代替倾斜轮廓，也不改正式对象。
        /// </summary>
        /// <param name="original">独立原稿。</param>
        /// <param name="transform">已经解析绝对基准的仿射映射。</param>
        /// <param name="mirror">是否为镜像；否则为倾斜。</param>
        /// <param name="flipLeftRight">镜像时为左右方向，否则为上下方向。</param>
        /// <returns>同身份的独立原稿候选。</returns>
        private static IGeometryObject MapAffineShape(IGeometryObject original,PreviewTransform2D transform,
            bool mirror,bool flipLeftRight)
        {
            var copy=original.CloneForEdit();
            // 1、直线和自由顶点原稿可精确表达任意受支持的非奇异仿射变换。
            //    保留原始端点、顶点及曲线控制点顺序，不重排或采样替代。
            switch(copy)
            {
                case LineObject line:
                    line.SetEndpoints(transform.Map(line.Start),transform.Map(line.End),line.Z);
                    break;
                case PolygonObject polygon when !polygon.IsRegular:
                    polygon.SetVertices(polygon.Vertices.Select(transform.Map),polygon.Z);
                    break;
                case CurveObject curve:
                    curve.SetSegments(curve.Segments.Select(segment=>new BezierSegment(
                        transform.Map(segment.P0),transform.Map(segment.P1),
                        transform.Map(segment.P2),transform.Map(segment.P3))),curve.Z);
                    break;
                case RectangleObject rectangle when mirror:
                    // 2、轴向镜像保持矩形类型及宽高；左下角从映射后的两个对角重算。
                    var a=transform.Map(new PlanarPoint(rectangle.X,rectangle.Y));
                    var b=transform.Map(new PlanarPoint(rectangle.X+rectangle.Width,rectangle.Y+rectangle.Height));
                    double tl=rectangle.TopLeftRoundness,tr=rectangle.TopRightRoundness;
                    double br=rectangle.BottomRightRoundness,bl=rectangle.BottomLeftRoundness;
                    rectangle.SetBounds(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),rectangle.Z,
                        rectangle.Width,rectangle.Height);
                    // 圆角属于具体角点，必须随反射交换而不是保留原角标签。
                    if(flipLeftRight)rectangle.SetRoundness(tr,tl,bl,br);
                    else rectangle.SetRoundness(bl,br,tr,tl);
                    break;
                default:
                    // 3、不将规则多边形转为自由多边形，不将矩形倾斜结果伪装成矩形；
                    //    不修改尚缺少相应变换表达的文字、条码、图片等对象。
                    throw new NotSupportedException(mirror?"当前对象尚不支持无损镜像。":"当前对象尚不支持无损倾斜。");
            }
            return copy;
        }

        /// <summary>共享相对移动逻辑，保留高度和对象原稿类型。</summary>
        private static IGeometryObject MoveBy(IGeometryObject original,double dx,double dy)
        {
            var p=ObjectPlacementAdapter.Read(original);
            return ObjectPlacementAdapter.MoveTo(original,6,new PlanarPoint(p.MinX+dx,p.MinY+dy),p.Z);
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
            if(Math.Abs(degrees%360)<1e-9)throw new ArgumentException("旋转角度没有变化。");
            // 1、复用已有二维旋转坐标映射，只将结果写入独立编辑候选。
            var transform=PreviewTransform2D.Rotate(degrees,pivot);
            var copy=original.CloneForEdit();
            switch(copy)
            {
                case LineObject line:
                    line.SetEndpoints(transform.Map(line.Start),transform.Map(line.End),line.Z);
                    break;
                case EllipseObject ellipse:
                    // 2、非自身中心旋转同时映射中心；保留半轴、局部起始角及扫掠角。
                    if(!ellipse.Center.Equals(pivot))
                        ellipse.SetGeometry(transform.Map(ellipse.Center),ellipse.Z,ellipse.RadiusX,ellipse.RadiusY);
                    ellipse.SetArc(ellipse.RotationAngle+degrees,ellipse.StartAngle,ellipse.SweepAngle);
                    break;
                case PolygonObject polygon:
                    if(polygon.IsRegular)
                    {
                        var old=polygon.RegularSettings;
                        var center=old.Center.Equals(pivot)?old.Center:transform.Map(old.Center);
                        polygon.SetRegular(new RegularPolygonSettings(center,old.SideCount,old.Radius,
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
