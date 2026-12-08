using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 几何变换组合面板。五个参数页各占一个页签，底部是实时预览、重置、应用至副本和应用。
    /// 本控件只收集参数并发出意图，不变换对象，也不写撤销记录。
    /// 「应用」和「应用至副本」共用一个事件，参数里标明目标。
    /// </summary>
    [DefaultEvent("ApplyRequested")]
    public partial class GeometricTransformControl : UserControl
    {
        /// <summary>
        /// 页签与参数页的对应关系。用明确的引用登记，页签里再加别的控件也不会读错。
        /// </summary>
        private readonly Dictionary<TabPage, ITransformParameters> pages = new Dictionary<TabPage, ITransformParameters>();

        /// <summary>
        /// 创建组合面板。五个参数页由设计器放进页签，这里登记并接上事件。
        /// </summary>
        public GeometricTransformControl()
        {
            // 1、设计器已经把五个参数页放进各自的页签。
            InitializeComponent();

            // 2、登记页签和参数页。
            Register(moveTab, moveControl);
            Register(rotateTab, rotateControl);
            Register(scaleTab, scaleControl);
            Register(mirrorTab, mirrorControl);
            Register(skewTab, skewControl);

            // 3、切页签、勾选实时预览都算预览条件变化。
            tabs.SelectedIndexChanged += OnTabChanged;
            preview.CheckedChanged += OnOptionChanged;

            // 4、重置只改当前页。两个应用按钮各发出一次提交，目标不同。
            reset.Click += OnResetClick;
            apply.Click += OnApplyClick;
            applyToCopy.Click += OnApplyToCopyClick;
            UpdateApplyState();
        }

        /// <summary>
        /// 当前页签的参数发生变化，或切换了页签、勾选项。
        /// </summary>
        [Category("行为")]
        public event EventHandler PreviewChanged;

        /// <summary>包含非法输入在内的预览状态通知；不改变原 PreviewChanged 契约。</summary>
        public event EventHandler PreviewStateChanged;

        private DisplayTransformDraft _referenceBaseline;
        /// <summary>由正式宿主提供的只读候选校验；为空时保持原有参考预览限制。</summary>
        private Func<TransformParametersSnapshot,bool> _canApplyOriginal;
        /// <summary>副本目标的独立预检；仅正式双目标模式启用。</summary>
        private Func<TransformParametersSnapshot,bool> _canApplyCopy;

        /// <summary>配置独立参考框预览，关闭原稿及副本提交入口。</summary>
        /// <param name="baseline">只读对象位置快照。</param>
        public void UseReferencePreview(PlacementSnapshot baseline)
        {
            InitializeBaseline(baseline);
        }

        /// <summary>配置原对象编辑模式，沿用参考预览布局；副本及未支持操作不开放。</summary>
        /// <param name="baseline">当前正式位置快照。</param>
        /// <param name="canApply">宿主的只读候选校验。</param>
        /// <param name="forceUniformScale">对象自身比例锁定约束。</param>
        public void UseOriginalEditPreview(PlacementSnapshot baseline,Func<TransformParametersSnapshot,bool> canApply,
            bool forceUniformScale=false)
        {
            if(canApply==null)throw new ArgumentNullException(nameof(canApply));
            ConfigureEditPreview(baseline,canApply,null,forceUniformScale);
        }

        /// <summary>配置正式双目标编辑模式，两个按钮均由宿主真实候选能力决定。</summary>
        /// <param name="baseline">冻结位置快照。</param>
        /// <param name="canApply">针对指定目标的只读候选校验。</param>
        /// <param name="forceUniformScale">对象自身等比约束。</param>
        public void UseEditPreview(PlacementSnapshot baseline,
            Func<TransformParametersSnapshot,TransformApplyTarget,bool> canApply,bool forceUniformScale=false)
        {
            if(canApply==null)throw new ArgumentNullException(nameof(canApply));
            ConfigureEditPreview(baseline,p=>canApply(p,TransformApplyTarget.Original),
                p=>canApply(p,TransformApplyTarget.Copy),forceUniformScale);
        }

        /// <summary>共用基线初始化，兼容原对象专用模式和双目标模式。</summary>
        private void ConfigureEditPreview(PlacementSnapshot baseline,Func<TransformParametersSnapshot,bool> original,
            Func<TransformParametersSnapshot,bool> copy,bool forceUniformScale)
        {
            InitializeBaseline(baseline);
            _canApplyOriginal=original;
            _canApplyCopy=copy;
            apply.Visible=true;
            applyToCopy.Visible=copy!=null;
            scaleControl.ForceUniformScale=baseline.AspectForced||forceUniformScale;
            UpdateApplyState();
        }

        /// <summary>统一建立不可变基线和旋转中心联动，不重复注册参数页事件。</summary>
        private void InitializeBaseline(PlacementSnapshot baseline)
        {
            if (_referenceBaseline != null) throw new InvalidOperationException("参考预览已初始化。");
            _referenceBaseline = new DisplayTransformDraft(baseline);
            // 1、默认保持只读参考模式，正式原对象模式由宿主明确开启。
            apply.Visible = false;
            applyToCopy.Visible = false;
            preview.Checked = true;
            scaleControl.ForceUniformScale = baseline.AspectForced;
            // 2、九宫格与相对中心换算使用同一份只读参考快照。
            rotateControl.PivotRequested += OnReferencePivot;
            rotateControl.RelativeChanged += OnReferenceRelativeChanged;
            rotateControl.ResetParameters();
            UpdateApplyState();
        }

        /// <summary>切换已有公共参数页，供顶部及侧栏统一入口调用。</summary>
        /// <param name="kind">变换类型。</param>
        public void SelectKind(TransformKind kind)
        {
            foreach (var pair in pages)
                if (pair.Value.Kind == kind)
                {
                    tabs.SelectedTab = pair.Key;
                    // 未创建原生句柄时 SelectedIndexChanged 可能不触发；显式刷新按钮。
                    UpdateApplyState();
                    if(!tabs.IsHandleCreated)RaisePreviewChanged();
                    return;
                }
            throw new ArgumentOutOfRangeException(nameof(kind));
        }

        /// <summary>从同一原始参考框计算当前页预览，不累积上次参数或修改对象。</summary>
        /// <returns>独立显示草稿。</returns>
        public DisplayTransformDraft ReadReferencePreview()
        {
            var draft = _referenceBaseline ?? throw new InvalidOperationException("未配置参考预览。");
            if (ActiveParameters.HasInvalidInput) throw new ArgumentException("参数尚未输入完整。");
            if (!LivePreview) return draft;
            // 参考预览与后续正式请求共用冻结参数及基准解析规则。
            return CaptureParameters().ResolveReference(draft.Baseline, out _);
        }

        /// <summary>读取当前页的合法数值并冻结，不改变输入、页签或对象状态。</summary>
        /// <returns>与控件生命周期无关的不可变参数快照。</returns>
        public TransformParametersSnapshot CaptureParameters()
        {
            var page=ActiveParameters;
            if(page.HasInvalidInput)throw new ArgumentException("参数尚未输入完整。");
            // 五类页面仅在这里读取控件值，宿主不再自行拼装参数。
            switch(page)
            {
                case MoveControl move:
                    return TransformParametersSnapshot.Move((double)move.DeltaX,(double)move.DeltaY);
                case RotateControl rotate:
                    return TransformParametersSnapshot.Rotate((double)rotate.Angle,
                        new PlanarPoint((double)rotate.CenterX,(double)rotate.CenterY),rotate.RelativeToCenter);
                case ScaleControl scale:
                    return TransformParametersSnapshot.Scale((double)scale.PercentX,(double)scale.PercentY,
                        (int)scale.Pivot,scale.LockRatio);
                case MirrorControl mirror:
                    return TransformParametersSnapshot.Mirror(mirror.FlipLeftRight,(int)mirror.Pivot);
                case SkewControl skew:
                    return TransformParametersSnapshot.Skew(skew.AlongX,(double)skew.Angle,(int)skew.Pivot);
                default:throw new NotSupportedException("未知几何变换参数页。");
            }
        }

        /// <summary>根据当前九宫格回填旋转中心；无已知边界时只使用原稿参考点。</summary>
        private void OnReferencePivot(object sender, EventArgs e)
        {
            if (_referenceBaseline == null) return;
            int index = _referenceBaseline.HasAnchors ? (int)rotateControl.Pivot : 4;
            var point = _referenceBaseline.GetPivot(index);
            var center = _referenceBaseline.GetPivot(4);
            rotateControl.SetCentre((decimal)(point.X - (rotateControl.RelativeToCenter ? center.X : 0)),
                (decimal)(point.Y - (rotateControl.RelativeToCenter ? center.Y : 0)));
        }

        /// <summary>切换绝对/相对中心时转换显示坐标，保持预览中心不变。</summary>
        private void OnReferenceRelativeChanged(object sender, RotateControl.RelativeChangedEventArgs e)
        {
            if (_referenceBaseline == null) return;
            var center = _referenceBaseline.GetPivot(4);
            decimal sign = e.WasRelative ? 1m : -1m;
            rotateControl.SetCentre(rotateControl.CenterX + sign * (decimal)center.X,
                rotateControl.CenterY + sign * (decimal)center.Y);
        }

        /// <summary>
        /// 用户点了「应用」或「应用至副本」，且当前页输入全部合法。每次点击只发出一次，参数标明目标。
        /// </summary>
        [Category("行为")]
        public event EventHandler<TransformApplyEventArgs> ApplyRequested;

        /// <summary>
        /// 当前页签对应的参数页。
        /// </summary>
        [Browsable(false)]
        public ITransformParameters ActiveParameters
        {
            get
            {
                // 1、按当前选中的页签找参数页。
                ITransformParameters page;
                if (tabs.SelectedTab != null && pages.TryGetValue(tabs.SelectedTab, out page))
                {
                    return page;
                }

                // 2、没有选中页签时，用第一页。
                return moveControl;
            }
        }

        /// <summary>
        /// 当前页签的变换种类。
        /// </summary>
        [Browsable(false)]
        public TransformKind ActiveKind
        {
            get
            {
                return ActiveParameters.Kind;
            }
        }

        /// <summary>
        /// 是否勾选了实时预览。
        /// </summary>
        [Browsable(false)]
        public bool LivePreview
        {
            get
            {
                return preview.Checked;
            }
        }

        /// <summary>
        /// 登记一个页签和它的参数页，并转发参数变化。
        /// </summary>
        private void Register(TabPage tab, ITransformParameters page)
        {
            pages[tab] = page;
            page.ParametersChanged += OnPageParametersChanged;
        }

        /// <summary>
        /// 某个参数页变化。只有当前页的变化才影响应用按钮和预览。
        /// </summary>
        private void OnPageParametersChanged(object sender, EventArgs e)
        {
            if (!ReferenceEquals(sender, ActiveParameters))
            {
                return;
            }

            UpdateApplyState();
            RaisePreviewChanged();
        }

        /// <summary>
        /// 切换页签。
        /// </summary>
        private void OnTabChanged(object sender, EventArgs e)
        {
            UpdateApplyState();
            RaisePreviewChanged();
        }

        /// <summary>
        /// 勾选项变化。
        /// </summary>
        private void OnOptionChanged(object sender, EventArgs e)
        {
            RaisePreviewChanged();
        }

        /// <summary>
        /// 重置当前页。
        /// </summary>
        private void OnResetClick(object sender, EventArgs e)
        {
            ActiveParameters.ResetParameters();
        }

        /// <summary>
        /// 点「应用」：对原对象提交一次。
        /// </summary>
        private void OnApplyClick(object sender, EventArgs e)
        {
            Submit(TransformApplyTarget.Original);
        }

        /// <summary>
        /// 点「应用至副本」：对副本提交一次，原对象不动。
        /// </summary>
        private void OnApplyToCopyClick(object sender, EventArgs e)
        {
            Submit(TransformApplyTarget.Copy);
        }

        /// <summary>
        /// 两个应用按钮的共同流程：先收文字，再检查合法性，最后按目标发出一次提交。
        /// </summary>
        /// <param name="target">提交目标。</param>
        private void Submit(TransformApplyTarget target)
        {
            // 1、先把正在输入的文字收成数值。收不进去就不提交。
            // 独立参考框预览禁止发布任何提交请求，即使通过代码触发旧按钮。
            if(!Enum.IsDefined(typeof(TransformApplyTarget),target))return;
            var validate=target==TransformApplyTarget.Copy?_canApplyCopy:_canApplyOriginal;
            if(_referenceBaseline!=null&&validate==null)return;
            ITransformParameters page = ActiveParameters;
            if (!page.TryAccept())
            {
                UpdateApplyState();
                return;
            }

            // 2、收下后仍有非法文字，同样不提交。
            UpdateApplyState();
            if (page.HasInvalidInput)
            {
                return;
            }

            // 3、只发一次，目标由按钮决定。对象怎么变换、复制不复制，由编辑器决定。
            if (ApplyRequested != null)
            {
                // 输入已收下，冻结当前页数值；事件处理方无需再次读取活动控件。
                TransformParametersSnapshot parameters;
                try { parameters=CaptureParameters(); }
                catch(ArgumentException) { return; }
                // 目标分别验证，禁止通过直接调用绕过隐藏按钮或版本校验。
                if(validate!=null&&!validate(parameters))return;
                ApplyRequested(this, new TransformApplyEventArgs(target, parameters));
            }
        }

        /// <summary>
        /// 当前页有不合法的文字时，两个应用按钮都禁用。
        /// </summary>
        private void UpdateApplyState()
        {
            bool enabled=!ActiveParameters.HasInvalidInput;
            if(_referenceBaseline==null)
            {
                apply.Enabled=applyToCopy.Enabled=enabled;
                return;
            }
            // 从同一次输入冻结快照分别检查目标；仅参考模式不会发布任何应用。
            bool original=false,copy=false;
            if(enabled&&(_canApplyOriginal!=null||_canApplyCopy!=null))
            {
                try
                {
                    var parameters=CaptureParameters();
                    original=_canApplyOriginal?.Invoke(parameters)==true;
                    copy=_canApplyCopy?.Invoke(parameters)==true;
                }
                catch(ArgumentException){original=copy=false;}
            }
            apply.Enabled=original;
            applyToCopy.Enabled=copy;
        }

        /// <summary>
        /// 发出预览变化。输入还不合法时不发，避免 Presenter 拿到旧值去预览。
        /// </summary>
        private void RaisePreviewChanged()
        {
            PreviewStateChanged?.Invoke(this, EventArgs.Empty);
            if (ActiveParameters.HasInvalidInput)
            {
                return;
            }

            if (PreviewChanged != null)
            {
                PreviewChanged(this, EventArgs.Empty);
            }
        }
    }
}
