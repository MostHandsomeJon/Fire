using System;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    public enum CanvasEditTool { Select, Point, Line, Rectangle, Circle, Ellipse, Move, Resize, LineStart, LineEnd }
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
            bool editing=tool==CanvasEditTool.Move||tool==CanvasEditTool.Resize||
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
            if(r.Tool==CanvasEditTool.Move)
                return ObjectPlacementAdapter.MoveTo(original,6,
                    new PlanarPoint(p.MinX+r.End.X-r.Start.X,p.MinY+r.End.Y-r.Start.Y),p.Z);
            if(r.Tool!=CanvasEditTool.Resize||!p.CanResize)throw new NotSupportedException("当前对象不支持公共尺寸编辑。");
            bool locked=original is ImageObject image&&image.Display.LockAspectRatio;
            ResizeDimensions(p,r.End,locked,out double w,out double h);
            return ObjectPlacementAdapter.Resize(original,6,w,h);
        }

        internal static void ResizeDimensions(PlacementSnapshot p,PlanarPoint end,bool locked,out double w,out double h)
        {
            w=end.X-p.MinX;h=end.Y-p.MinY;
            if(w<=0||h<=0)throw new ArgumentException("尺寸必须为正，不能跨过固定左下角。");
            if(p.AspectForced)w=h=Math.Max(w,h);
            else if(locked)h=w*p.Height.Value/p.Width.Value;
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
