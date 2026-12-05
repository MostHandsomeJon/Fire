using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 倾斜参数页。选择 X 或 Y 方向，输入倾斜角度，选择基准点。
    /// </summary>
    [DefaultEvent("ParametersChanged")]
    public partial class SkewControl : TransformPageBase, ITransformParameters
    {
        /// <summary>
        /// 正在由代码批量改参数。这段时间不向外报变化。
        /// </summary>
        private bool updating;

        /// <summary>
        /// 创建倾斜页。控件由设计器生成，这里接上变化通知。
        /// </summary>
        public SkewControl()
        {
            // 1、设计器已经摆好方向、角度和九宫格。
            InitializeComponent();

            // 高度不足时的滚动由公共基类处理。
            UseScrollLayout(layout);

            // 2、方向、角度、文字合法性和基准点变化都向外报。
            directionInput.SelectedIndexChanged += OnInputChanged;
            angleInput.ValueChanged += OnInputChanged;
            angleInput.ValidityChanged += OnInputChanged;
            pivotInput.AnchorChanged += OnInputChanged;
        }

        /// <summary>
        /// 参数变化。
        /// </summary>
        [Category("行为")]
        public event EventHandler ParametersChanged;

        /// <summary>
        /// 这一页是倾斜。
        /// </summary>
        [Browsable(false)]
        public TransformKind Kind
        {
            get
            {
                return TransformKind.Skew;
            }
        }

        /// <summary>
        /// 是否沿 X 方向倾斜。为 false 时沿 Y 方向。
        /// </summary>
        [Browsable(false)]
        public bool AlongX
        {
            get
            {
                return directionInput.SelectedIndex == 0;
            }
        }

        /// <summary>
        /// 倾斜角度，单位度。
        /// </summary>
        [Browsable(false)]
        public decimal Angle
        {
            get
            {
                return angleInput.Value;
            }
        }

        /// <summary>
        /// 倾斜基准点。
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
        /// 是否有输入框里的文字不是合法数字。
        /// </summary>
        [Browsable(false)]
        public bool HasInvalidInput
        {
            get
            {
                return angleInput.HasInvalidText;
            }
        }

        /// <summary>
        /// 把正在输入的文字收成数值。
        /// </summary>
        public bool TryAccept()
        {
            return angleInput.TryAccept();
        }

        /// <summary>
        /// 恢复成默认：X 方向，角度 0，基准点在正中。
        /// </summary>
        public void ResetParameters()
        {
            updating = true;
            try
            {
                directionInput.SelectedIndex = 0;
                angleInput.Value = 0m;
                pivotInput.SelectedAnchor = AnchorPoint.MiddleCenter;
            }
            finally
            {
                updating = false;
            }

            NotifyChanged();
        }

        /// <summary>
        /// 任一输入变化。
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
