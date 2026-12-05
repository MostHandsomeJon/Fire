using System;
using System.ComponentModel;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 缩放参数页。输入 X、Y 百分比，支持比例锁、快捷比例和九宫格缩放中心。
    /// </summary>
    [DefaultEvent("ParametersChanged")]
    public partial class ScaleControl : TransformPageBase, ITransformParameters
    {
        /// <summary>
        /// 正在由代码批量改参数。这段时间不向外报变化，也不触发比例联动。
        /// </summary>
        private bool updating;

        /// <summary>
        /// 创建缩放页。控件由设计器生成，这里接上联动和通知。
        /// </summary>
        public ScaleControl()
        {
            // 1、设计器已经摆好百分比输入、比例锁、快捷比例和九宫格。
            InitializeComponent();

            // 高度不足时的滚动由公共基类处理。
            UseScrollLayout(layout);

            // 2、Locked 与设计器的“锁定控件”重名，不能写进 InitializeComponent，否则设计页报属性不存在。
            lockInput.Locked = true;

            // 3、改 X 或 Y 时，锁定比例就把另一边同步成同一个百分比。
            percentXInput.ValueChanged += OnPercentChanged;
            percentYInput.ValueChanged += OnPercentChanged;
            percentXInput.ValidityChanged += OnValidityChanged;
            percentYInput.ValidityChanged += OnValidityChanged;
            lockInput.LockedChanged += OnLockChanged;

            // 4、三个快捷比例。
            preset0.Tag = 50m;
            preset1.Tag = 100m;
            preset2.Tag = 200m;
            preset0.Click += OnPresetClick;
            preset1.Click += OnPresetClick;
            preset2.Click += OnPresetClick;
            pivotInput.AnchorChanged += OnValidityChanged;
        }

        /// <summary>
        /// 参数变化。
        /// </summary>
        [Category("行为")]
        public event EventHandler ParametersChanged;

        /// <summary>
        /// 这一页是缩放。
        /// </summary>
        [Browsable(false)]
        public TransformKind Kind
        {
            get
            {
                return TransformKind.Scale;
            }
        }

        /// <summary>
        /// X 方向缩放百分比。
        /// </summary>
        [Browsable(false)]
        public decimal PercentX
        {
            get
            {
                return percentXInput.Value;
            }
        }

        /// <summary>
        /// Y 方向缩放百分比。
        /// </summary>
        [Browsable(false)]
        public decimal PercentY
        {
            get
            {
                return percentYInput.Value;
            }
        }

        /// <summary>
        /// 是否锁定 X、Y 比例。对象强制等比时始终为 true。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool LockRatio
        {
            get
            {
                return lockInput.Locked;
            }
            set
            {
                lockInput.Locked = value;
            }
        }

        /// <summary>
        /// 对象是否强制等比缩放，例如圆和方形二维码。为 true 时锁不能解开，X、Y 立即规整成同一个百分比。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public bool ForceUniformScale
        {
            get
            {
                return lockInput.Forced;
            }
            set
            {
                // 1、先改强制状态。比例锁只显示锁定，不改用户自己的锁定状态。
                lockInput.Forced = value;

                // 2、强制等比时，以 X 为准把 Y 对齐，避免上一个对象的不等比参数留下来。
                if (value)
                {
                    SetUniformValue(percentXInput.Value);
                }
            }
        }

        /// <summary>
        /// 缩放中心的九宫格基准点。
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
                return percentXInput.HasInvalidText || percentYInput.HasInvalidText;
            }
        }

        /// <summary>
        /// 把正在输入的文字收成数值。
        /// </summary>
        public bool TryAccept()
        {
            // 1、两个框都要收。锁定比例时，收下的值还要同步到另一边。
            bool x = percentXInput.TryAccept();
            bool y = percentYInput.TryAccept();
            return x && y;
        }

        /// <summary>
        /// 恢复成默认：100%、锁定比例、九宫格正中。强制等比的对象保持锁定。
        /// </summary>
        public void ResetParameters()
        {
            updating = true;
            try
            {
                percentXInput.Value = 100m;
                percentYInput.Value = 100m;
                lockInput.Locked = true;
                pivotInput.SelectedAnchor = AnchorPoint.MiddleCenter;
            }
            finally
            {
                updating = false;
            }

            NotifyChanged();
        }

        /// <summary>
        /// X 或 Y 的百分比被用户改了。
        /// </summary>
        private void OnPercentChanged(object sender, EventArgs e)
        {
            // 1、批量改参数期间不联动。
            if (updating)
            {
                return;
            }

            // 2、锁定比例时，把被改的这一边同步给另一边。
            DarkNumericUpDown source = (DarkNumericUpDown)sender;
            if (LockRatio)
            {
                SetUniformValue(source.Value);
                return;
            }

            NotifyChanged();
        }

        /// <summary>
        /// 用户点了比例锁。刚锁上时以 X 为准把 Y 对齐。
        /// </summary>
        private void OnLockChanged(object sender, EventArgs e)
        {
            if (updating)
            {
                return;
            }

            if (LockRatio)
            {
                SetUniformValue(percentXInput.Value);
                return;
            }

            NotifyChanged();
        }

        /// <summary>
        /// 点快捷比例。X、Y 一起设成这个百分比。
        /// </summary>
        private void OnPresetClick(object sender, EventArgs e)
        {
            Button button = (Button)sender;
            SetUniformValue((decimal)button.Tag);
        }

        /// <summary>
        /// 输入文字合法性或基准点变化。
        /// </summary>
        private void OnValidityChanged(object sender, EventArgs e)
        {
            NotifyChanged();
        }

        /// <summary>
        /// X、Y 同时写成一个百分比，只向外报一次。
        /// </summary>
        private void SetUniformValue(decimal value)
        {
            updating = true;
            try
            {
                percentXInput.Value = value;
                percentYInput.Value = value;
            }
            finally
            {
                updating = false;
            }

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
