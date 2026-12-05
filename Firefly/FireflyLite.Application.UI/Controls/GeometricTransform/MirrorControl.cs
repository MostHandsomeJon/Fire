using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 镜像参数页。选择左右翻转或上下翻转，以及镜像基准点。
    /// </summary>
    [DefaultEvent("ParametersChanged")]
    public partial class MirrorControl : TransformPageBase, ITransformParameters
    {
        /// <summary>
        /// 正在由代码批量改参数。这段时间不向外报变化。
        /// </summary>
        private bool updating;

        /// <summary>
        /// 创建镜像页。控件由设计器生成，这里接上变化通知。
        /// </summary>
        public MirrorControl()
        {
            // 1、设计器已经摆好翻转方向和九宫格。
            InitializeComponent();

            // 高度不足时的滚动由公共基类处理。
            UseScrollLayout(layout);

            // 2、方向或基准点变化都向外报。
            directionInput.SelectedIndexChanged += OnInputChanged;
            pivotInput.AnchorChanged += OnInputChanged;
        }

        /// <summary>
        /// 参数变化。
        /// </summary>
        [Category("行为")]
        public event EventHandler ParametersChanged;

        /// <summary>
        /// 这一页是镜像。
        /// </summary>
        [Browsable(false)]
        public TransformKind Kind
        {
            get
            {
                return TransformKind.Mirror;
            }
        }

        /// <summary>
        /// 是否左右翻转。为 false 时上下翻转。
        /// </summary>
        [Browsable(false)]
        public bool FlipLeftRight
        {
            get
            {
                return directionInput.SelectedIndex == 0;
            }
        }

        /// <summary>
        /// 镜像基准点。
        /// </summary>
        [Browsable(false)]
        public AnchorPoint Pivot
        {
            get
            {
                return pivotInput.SelectedAnchor;
            }
        }

        /// <summary>
        /// 镜像页没有文字输入，永远不会有非法输入。
        /// </summary>
        [Browsable(false)]
        public bool HasInvalidInput
        {
            get
            {
                return false;
            }
        }

        /// <summary>
        /// 没有需要收下的文字。
        /// </summary>
        public bool TryAccept()
        {
            return true;
        }

        /// <summary>
        /// 恢复成默认：左右翻转，基准点在正中。
        /// </summary>
        public void ResetParameters()
        {
            updating = true;
            try
            {
                directionInput.SelectedIndex = 0;
                pivotInput.SelectedAnchor = AnchorPoint.MiddleCenter;
            }
            finally
            {
                updating = false;
            }

            NotifyChanged();
        }

        /// <summary>
        /// 方向或基准点变化。
        /// </summary>
        private void OnInputChanged(object sender, EventArgs e)
        {
            NotifyChanged();
        }

        /// <summary>
        /// 批量改参数期间不报，其余时间向外报。
        /// </summary>
        private void NotifyChanged()
        {
            if (updating)
            {
                return;
            }

            if (ParametersChanged != null)
            {
                ParametersChanged(this, EventArgs.Empty);
            }
        }
    }
}
