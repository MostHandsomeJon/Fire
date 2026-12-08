using System;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 五类公共参数页的不可变离线输入快照。数值与方向均在读取时冻结，
    /// 不持有控件引用，不修改对象，也不声明对象已经支持持久化变换。
    /// </summary>
    public sealed class TransformParametersSnapshot
    {
        /// <summary>唯一有效的参数组类型。</summary>
        public TransformKind Kind { get; }
        /// <summary>移动相对 X 位移，毫米。</summary>
        public double DeltaX { get; }
        /// <summary>移动相对 Y 位移，毫米。</summary>
        public double DeltaY { get; }
        /// <summary>旋转或倾斜角，度。</summary>
        public double AngleDegrees { get; }
        /// <summary>旋转输入中心；相对模式下表示偏移量。</summary>
        public PlanarPoint Center { get; }
        /// <summary>旋转中心是否相对原始参考框中心。</summary>
        public bool RelativeToCenter { get; }
        /// <summary>缩放、镜像、倾斜采用的九宫格索引，0 至 8。</summary>
        public int AnchorIndex { get; }
        /// <summary>X 缩放百分比。</summary>
        public double PercentX { get; }
        /// <summary>Y 缩放百分比。</summary>
        public double PercentY { get; }
        /// <summary>缩放参数页是否锁定比例；不替代对象自身约束。</summary>
        public bool LockRatio { get; }
        /// <summary>镜像方向：true 为左右，false 为上下。</summary>
        public bool FlipLeftRight { get; }
        /// <summary>倾斜方向：true 为沿 X，false 为沿 Y。</summary>
        public bool AlongX { get; }

        /// <summary>由类型专属工厂创建快照，不允许调用方拼装不相关参数。</summary>
        private TransformParametersSnapshot(TransformKind kind, double dx=0, double dy=0,
            double angle=0, PlanarPoint center=default(PlanarPoint), bool relative=false,
            int anchor=4, double px=100, double py=100, bool locked=false,
            bool flip=false, bool alongX=false)
        {
            if(anchor<0||anchor>8)throw new ArgumentOutOfRangeException(nameof(anchor));
            Kind=kind;DeltaX=dx;DeltaY=dy;AngleDegrees=angle;Center=center;
            RelativeToCenter=relative;AnchorIndex=anchor;PercentX=px;PercentY=py;
            LockRatio=locked;FlipLeftRight=flip;AlongX=alongX;
        }

        /// <summary>冻结相对移动参数。</summary>
        public static TransformParametersSnapshot Move(double dx,double dy)
        {
            PreviewTransform2D.Move(dx,dy); // 复用现有有限值及坐标范围规则。
            return new TransformParametersSnapshot(TransformKind.Move,dx:dx,dy:dy);
        }

        /// <summary>冻结旋转角与输入中心；相对中心在绑定基线后解析。</summary>
        public static TransformParametersSnapshot Rotate(double degrees,PlanarPoint center,bool relative)
        {
            PreviewTransform2D.Rotate(degrees,default(PlanarPoint));
            return new TransformParametersSnapshot(TransformKind.Rotate,angle:degrees,center:center,relative:relative);
        }

        /// <summary>冻结缩放百分比、定位点及比例锁；锁定时必须等比。</summary>
        public static TransformParametersSnapshot Scale(double px,double py,int anchor,bool locked)
        {
            PreviewTransform2D.Scale(px,py,default(PlanarPoint));
            if(locked&&px!=py)throw new ArgumentException("锁定比例时 X、Y 缩放百分比必须相等。");
            return new TransformParametersSnapshot(TransformKind.Scale,anchor:anchor,px:px,py:py,locked:locked);
        }

        /// <summary>冻结镜像方向与定位点。</summary>
        public static TransformParametersSnapshot Mirror(bool flipLeftRight,int anchor) =>
            new TransformParametersSnapshot(TransformKind.Mirror,anchor:anchor,flip:flipLeftRight);

        /// <summary>冻结倾斜方向、角度及定位点。</summary>
        public static TransformParametersSnapshot Skew(bool alongX,double degrees,int anchor)
        {
            PreviewTransform2D.Skew(alongX,degrees,default(PlanarPoint));
            return new TransformParametersSnapshot(TransformKind.Skew,angle:degrees,anchor:anchor,alongX:alongX);
        }

        /// <summary>从同一原始位置快照解析绝对基准并生成参考预览，不累计前次输入。</summary>
        /// <param name="baseline">本次编辑的不可变位置快照。</param>
        /// <param name="pivot">已解析绝对基准，移动时为空。</param>
        /// <returns>独立参考显示草稿，不是实际轮廓或正式对象。</returns>
        public DisplayTransformDraft ResolveReference(PlacementSnapshot baseline,out PlanarPoint? pivot)
        {
            // 1、从单位变换开始，沿用未知边界、强制等比和坐标范围检查。
            var draft=new DisplayTransformDraft(baseline);
            pivot=null;
            // 2、九宫格及相对中心只在此处解析；提交请求可直接读取绝对坐标。
            switch(Kind)
            {
                case TransformKind.Move:return draft.Move(DeltaX,DeltaY);
                case TransformKind.Rotate:
                    var center=RelativeToCenter?draft.ResolveRelativeCenter(Center):Center;
                    pivot=center;
                    return draft.Rotate(AngleDegrees,center);
                case TransformKind.Scale:
                    pivot=draft.GetPivot(AnchorIndex);
                    return draft.Scale(PercentX,PercentY,pivot.Value);
                case TransformKind.Mirror:
                    pivot=draft.GetPivot(AnchorIndex);
                    return draft.Mirror(FlipLeftRight,pivot.Value);
                case TransformKind.Skew:
                    pivot=draft.GetPivot(AnchorIndex);
                    return draft.Skew(AlongX,AngleDegrees,pivot.Value);
                default:throw new NotSupportedException("未知几何变换类型。");
            }
        }
    }

    /// <summary>
    /// 一次公共几何变换的不可变离线请求。冻结对象身份、集合修订、参数及目标；
    /// 仅建立请求与参考预览，正式提交仍须由对象协调器校验真实版本与对象能力。
    /// </summary>
    public sealed class GeometricTransformRequest
    {
        /// <summary>请求建立时的集合修订号。</summary>
        public long Revision { get; }
        /// <summary>原对象版本凭据，必须由所属集合在提交时重新核验。</summary>
        public ObjectVersionStamp Version { get; }
        /// <summary>冻结的公共参数。</summary>
        public TransformParametersSnapshot Parameters { get; }
        /// <summary>原对象或副本目标。</summary>
        public TransformApplyTarget Target { get; }
        /// <summary>已解析的绝对旋转、缩放、镜像或倾斜基准；移动为空。</summary>
        public PlanarPoint? ResolvedPivot { get; }
        /// <summary>参考框验证结果，不代表正式对象变换可用。</summary>
        public DisplayTransformDraft ReferencePreview { get; }

        /// <summary>绑定当前版本及基线，并冻结一次可校验的变换意图。</summary>
        /// <param name="revision">集合修订号。</param>
        /// <param name="version">选中对象版本。</param>
        /// <param name="baseline">同次读取的位置快照。</param>
        /// <param name="parameters">不可变参数快照。</param>
        /// <param name="target">应用目标。</param>
        public GeometricTransformRequest(long revision,ObjectVersionStamp version,
            PlacementSnapshot baseline,TransformParametersSnapshot parameters,TransformApplyTarget target)
        {
            // 1、拒绝缺失或不匹配的身份；真实集合的引用凭据核验留给正式协调器。
            if(revision<0)throw new ArgumentOutOfRangeException(nameof(revision));
            if(version==null)throw new ArgumentNullException(nameof(version));
            if(baseline==null)throw new ArgumentNullException(nameof(baseline));
            if(version.ObjectId!=baseline.ObjectId)throw new ArgumentException("变换基线与对象版本身份不一致。");
            if(parameters==null)throw new ArgumentNullException(nameof(parameters));
            if(!Enum.IsDefined(typeof(TransformApplyTarget),target))throw new ArgumentOutOfRangeException(nameof(target));
            // 2、先验证完整参考候选，成功后一次性发布不可变请求。
            ReferencePreview=parameters.ResolveReference(baseline,out var pivot);
            ResolvedPivot=pivot;Revision=revision;Version=version;Parameters=parameters;Target=target;
        }
    }
}
