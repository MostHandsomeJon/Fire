using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 平面旋转参数页。输入角度，九宫格选点，中心 X/Y 表达旋转中心，「相对对象中心」决定 X/Y 用哪套坐标。
    /// 九宫格只发出选点意图，坐标由 Presenter 换算后用 <see cref="SetCentre"/> 回填。
    /// 本控件不知道对象在哪里，也不做坐标换算。
    /// </summary>
    [DefaultEvent("ParametersChanged")]
    public partial class RotateControl : TransformPageBase, ITransformParameters
    {
        /// <summary>
        /// 正在由代码批量改参数。这段时间不向外报变化，也不把手动修改当成偏离。
        /// </summary>
        private bool updating;

        /// <summary>
        /// 创建平面旋转页。控件由设计器生成，这里接上变化通知。
        /// </summary>
        public RotateControl()
        {
            // 1、设计器已经摆好角度、快捷按钮、九宫格、相对中心和中心 X/Y。
            InitializeComponent();

            // 2、角度的数值和文字合法性变化都向外报。
            angleInput.ValueChanged += OnInputChanged;
            angleInput.ValidityChanged += OnInputChanged;

            // 3、中心 X/Y 由用户改动时，要判断是否仍然在所选点上。
            centerXInput.ValueChanged += OnCentreChanged;
            centerYInput.ValueChanged += OnCentreChanged;
            centerXInput.ValidityChanged += OnCentreChanged;
            centerYInput.ValidityChanged += OnCentreChanged;

            // 4、九宫格每次选点（含点同一格）都发出选点意图，由 Presenter 回填坐标。
            pivotInput.AnchorPicked += OnPivotPicked;

            // 5、「相对对象中心」切换后，Presenter 要保持旋转中心位置不变。
            relativeInput.CheckedChanged += OnRelativeCheckedChanged;

            // 6、三个快捷角度。
            preset0.Click += OnPresetClick;
            preset1.Click += OnPresetClick;
            preset2.Click += OnPresetClick;
            preset0.Tag = 90m;
            preset1.Tag = -90m;
            preset2.Tag = 180m;

            // 7、高度不足时由基类负责滚动；左右排/上下排由设计器里的 centerBlock（AdaptivePairPanel）自己处理。
            UseScrollLayout(layout);
        }

        /// <summary>
        /// 参数变化：角度、中心 X/Y、相对中心、九宫格高亮，任一项变化都向外报。
        /// </summary>
        [Category("行为")]
        public event EventHandler ParametersChanged;

        /// <summary>
        /// 用户点了九宫格（含已选中的那一格）。Presenter 应按当前对象和 <see cref="RelativeToCenter"/> 算出坐标，再调用 <see cref="SetCentre"/> 回填。
        /// </summary>
        [Category("行为")]
        public event EventHandler PivotRequested;

        /// <summary>
        /// 用户切换了「相对对象中心」。Presenter 应先按旧模式算出世界中心，再按新模式换算 X/Y 并回填，保证旋转中心位置不变。
        /// </summary>
        [Category("行为")]
        public event EventHandler<RelativeChangedEventArgs> RelativeChanged;

        /// <summary>
        /// 这一页是旋转。
        /// </summary>
        [Browsable(false)]
        public TransformKind Kind
        {
            get
            {
                return TransformKind.Rotate;
            }
        }

        /// <summary>
        /// 旋转角度，单位度。逆时针为正，Y 轴向上。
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
        /// 中心 X/Y 是否相对对象中心。不勾选时为工程绝对坐标，勾选时为相对对象中心的偏移，沿工程 X/Y 轴。
        /// 代码设置不发出 <see cref="RelativeChanged"/>，也不发 <see cref="ParametersChanged"/>，由调用方自行回填。
        /// </summary>
        [Browsable(false)]
        public bool RelativeToCenter
        {
            get
            {
                // 1、返回复选框的当前状态。
                return relativeInput.Checked;
            }
            set
            {
                // 1、代码设置时加上 updating，避免勾选事件把它当成用户操作。
                updating = true;
                try
                {
                    relativeInput.Checked = value;
                }
                finally
                {
                    updating = false;
                }
            }
        }

        /// <summary>
        /// 九宫格当前选中的基准点。只表示用户选的是哪一格，不代表 X/Y 仍然对得上。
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
        /// 九宫格是否高亮。为 false 表示 X/Y 已经偏离所选点，当前是自定义中心。
        /// </summary>
        [Browsable(false)]
        public bool PivotMarked
        {
            get
            {
                return pivotInput.ShowSelection;
            }
        }

        /// <summary>
        /// Presenter 最近一次回填的中心 X（显示值）。与 <see cref="centerXInput"/> 比较，判断用户是否手动改了它。
        /// </summary>
        private decimal syncedX;

        /// <summary>
        /// Presenter 最近一次回填的中心 Y（显示值）。与 <see cref="centerYInput"/> 比较，判断用户是否手动改了它。
        /// </summary>
        private decimal syncedY;

        /// <summary>
        /// 旋转中心 X，单位毫米。相对模式下为相对对象中心的偏移。
        /// </summary>
        [Browsable(false)]
        public decimal CenterX
        {
            get
            {
                return centerXInput.Value;
            }
        }

        /// <summary>
        /// 旋转中心 Y，单位毫米。相对模式下为相对对象中心的偏移。
        /// </summary>
        [Browsable(false)]
        public decimal CenterY
        {
            get
            {
                return centerYInput.Value;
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
                return angleInput.HasInvalidText || centerXInput.HasInvalidText || centerYInput.HasInvalidText;
            }
        }

        /// <summary>
        /// 把正在输入的文字收成数值。
        /// </summary>
        public bool TryAccept()
        {
            // 1、三个框都要收，不能第一个失败就跳过后面。
            bool angle = angleInput.TryAccept();
            bool x = centerXInput.TryAccept();
            bool y = centerYInput.TryAccept();
            return angle && x && y;
        }

        /// <summary>
        /// Presenter 回填中心坐标。写入的是显示值：相对模式下传偏移，绝对模式下传工程坐标。
        /// 回填后这组值就成为新的同步基准，九宫格高亮保持不变。
        /// </summary>
        /// <param name="x">中心 X，显示值。</param>
        /// <param name="y">中心 Y，显示值。</param>
        public void SetCentre(decimal x, decimal y)
        {
            // 1、写入时加上 updating，内部的 ValueChanged 不当成用户改动。
            updating = true;
            try
            {
                centerXInput.Value = x;
                centerYInput.Value = y;
            }
            finally
            {
                updating = false;
            }

            // 2、记下控件实际保存下来的值（已按小数位取整），作为之后判断偏离的基准。
            syncedX = centerXInput.Value;
            syncedY = centerYInput.Value;

            // 3、中心变了，预览要刷新。
            NotifyChanged();
        }

        /// <summary>
        /// 恢复成默认：角度 0，相对中心不勾选，九宫格回到正中，中心 X/Y 清零。
        /// 九宫格正中对应的坐标由 Presenter 按对象回填，所以这里会发出 <see cref="PivotRequested"/>。
        /// </summary>
        public void ResetParameters()
        {
            // 1、批量改参数期间不报变化，也不把这些改动当成偏离。
            updating = true;
            try
            {
                angleInput.Value = 0m;
                relativeInput.Checked = false;
                pivotInput.SelectedAnchor = AnchorPoint.MiddleCenter;
                pivotInput.ShowSelection = true;
                centerXInput.Value = 0m;
                centerYInput.Value = 0m;
                syncedX = centerXInput.Value;
                syncedY = centerYInput.Value;
            }
            finally
            {
                updating = false;
            }

            // 2、九宫格回到正中，请 Presenter 按对象回填坐标。
            RaisePivotRequested();

            // 3、通知外面参数已恢复。
            NotifyChanged();
        }

        /// <summary>
        /// 点快捷角度，把按钮上记的角度写进输入框。
        /// </summary>
        private void OnPresetClick(object sender, EventArgs e)
        {
            // 1、从按钮的 Tag 取角度。
            Button button = (Button)sender;

            // 2、写入角度并通知预览。快捷按钮只改角度，不提交。
            angleInput.Value = (decimal)button.Tag;
            NotifyChanged();
        }

        /// <summary>
        /// 用户点了九宫格。只发出选点意图，坐标由 Presenter 回填。
        /// </summary>
        private void OnPivotPicked(object sender, EventArgs e)
        {
            RaisePivotRequested();
        }

        /// <summary>
        /// 用户切换「相对对象中心」。代码设置时不发出。
        /// </summary>
        private void OnRelativeCheckedChanged(object sender, EventArgs e)
        {
            // 1、批量改参数时（例如 ResetParameters、RelativeToCenter 的代码设置）不发出。
            if (updating)
            {
                return;
            }

            // 2、复选框只会翻转一次，所以切换前的状态就是当前状态取反。
            bool now = relativeInput.Checked;
            RaiseRelativeChanged(!now);

            // 3、模式变了，X/Y 的含义也变了，预览要刷新。
            NotifyChanged();
        }

        /// <summary>
        /// 中心 X 或 Y 的数值、合法性变化。用户手动改动时，判断是否仍然在所选点上。
        /// </summary>
        private void OnCentreChanged(object sender, EventArgs e)
        {
            // 1、代码回填（SetCentre、ResetParameters）时不判断偏离。
            if (updating)
            {
                return;
            }

            // 2、用户手动改了 X/Y，检查是否仍和回填的基准一致，不一致就取消九宫格高亮。
            UpdatePivotMark();

            // 3、参数变化，向外报。
            NotifyChanged();
        }

        /// <summary>
        /// 高亮只在「文字合法」且「X/Y 与回填基准相同」时保留。不一致则取消高亮。
        /// 中心恢复到基准后，高亮会重新出现，但只在用户手动改动时检查，不会自动点亮。
        /// </summary>
        private void UpdatePivotMark()
        {
            // 1、文字不合法时，Value 还是上一次的有效值，不能拿来比较，直接取消高亮。
            bool invalid = centerXInput.HasInvalidText || centerYInput.HasInvalidText;
            if (invalid)
            {
                pivotInput.ShowSelection = false;
                return;
            }

            // 2、X/Y 与回填基准完全相等时保留高亮，否则取消高亮。
            bool onPivot = centerXInput.Value == syncedX && centerYInput.Value == syncedY;
            pivotInput.ShowSelection = onPivot;
        }

        /// <summary>
        /// 发出选点意图。
        /// </summary>
        private void RaisePivotRequested()
        {
            if (PivotRequested != null)
            {
                PivotRequested(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 发出相对中心切换。
        /// </summary>
        /// <param name="wasRelative">切换前是否相对对象中心。</param>
        private void RaiseRelativeChanged(bool wasRelative)
        {
            if (RelativeChanged != null)
            {
                RelativeChanged(this, new RelativeChangedEventArgs(wasRelative));
            }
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
            // 1、批量改参数期间不报。
            if (updating)
            {
                return;
            }

            // 2、向外报参数变化。
            if (ParametersChanged != null)
            {
                ParametersChanged(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 相对中心切换的事件参数。Presenter 需要知道切换前的模式，才能保持旋转中心位置不变。
        /// </summary>
        public sealed class RelativeChangedEventArgs : EventArgs
        {
            /// <summary>
            /// 创建参数。
            /// </summary>
            /// <param name="wasRelative">切换前是否相对对象中心。</param>
            public RelativeChangedEventArgs(bool wasRelative)
            {
                // 1、保存切换前的模式。切换后的模式读 RelativeToCenter 即可。
                WasRelative = wasRelative;
            }

            /// <summary>
            /// 切换前是否相对对象中心。切换后的模式是 <see cref="RotateControl.RelativeToCenter"/>。
            /// </summary>
            public bool WasRelative { get; private set; }
        }
    }
}
