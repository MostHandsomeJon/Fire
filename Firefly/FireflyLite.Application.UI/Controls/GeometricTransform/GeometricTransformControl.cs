using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;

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
                ApplyRequested(this, new TransformApplyEventArgs(target));
            }
        }

        /// <summary>
        /// 当前页有不合法的文字时，两个应用按钮都禁用。
        /// </summary>
        private void UpdateApplyState()
        {
            bool enabled = !ActiveParameters.HasInvalidInput;
            apply.Enabled = enabled;
            applyToCopy.Enabled = enabled;
        }

        /// <summary>
        /// 发出预览变化。输入还不合法时不发，避免 Presenter 拿到旧值去预览。
        /// </summary>
        private void RaisePreviewChanged()
        {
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
