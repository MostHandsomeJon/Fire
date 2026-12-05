using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 移动参数页。输入相对位移 ΔX、ΔY，单位毫米。
    /// </summary>
    [DefaultEvent("ParametersChanged")]
    public partial class MoveControl : TransformPageBase, ITransformParameters
    {
        /// <summary>
        /// 正在由代码批量改参数。这段时间不向外报变化。
        /// </summary>
        private bool updating;

        /// <summary>
        /// 创建移动页。输入框由设计器生成，这里接上变化通知。
        /// </summary>
        public MoveControl()
        {
            // 1、设计器已经摆好两个增量输入框。
            InitializeComponent();

            // 高度不足时的滚动由公共基类处理。
            UseScrollLayout(layout);

            // 2、数值变化和文字合法性变化都向外报。
            deltaXInput.ValueChanged += OnInputChanged;
            deltaYInput.ValueChanged += OnInputChanged;
            deltaXInput.ValidityChanged += OnInputChanged;
            deltaYInput.ValidityChanged += OnInputChanged;
        }

        /// <summary>
        /// 参数变化。
        /// </summary>
        [Category("行为")]
        public event EventHandler ParametersChanged;

        /// <summary>
        /// 这一页是移动。
        /// </summary>
        [Browsable(false)]
        public TransformKind Kind
        {
            get
            {
                return TransformKind.Move;
            }
        }

        /// <summary>
        /// X 方向相对位移，单位毫米。
        /// </summary>
        [Browsable(false)]
        public decimal DeltaX
        {
            get
            {
                return deltaXInput.Value;
            }
        }

        /// <summary>
        /// Y 方向相对位移，单位毫米。Y 向上。
        /// </summary>
        [Browsable(false)]
        public decimal DeltaY
        {
            get
            {
                return deltaYInput.Value;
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
                return deltaXInput.HasInvalidText || deltaYInput.HasInvalidText;
            }
        }

        /// <summary>
        /// 把正在输入的文字收成数值。
        /// </summary>
        public bool TryAccept()
        {
            // 1、两个框都要收，不能第一个失败就跳过第二个。
            bool x = deltaXInput.TryAccept();
            bool y = deltaYInput.TryAccept();
            return x && y;
        }

        /// <summary>
        /// 两个增量恢复成 0。
        /// </summary>
        public void ResetParameters()
        {
            updating = true;
            try
            {
                deltaXInput.Value = 0m;
                deltaYInput.Value = 0m;
            }
            finally
            {
                updating = false;
            }

            NotifyChanged();
        }

        /// <summary>
        /// 任一输入框变化。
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
