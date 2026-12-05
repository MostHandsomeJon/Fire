using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Model.Hatch;

namespace FireflyLite.Application.UI.Controls.Hatch
{
    /// <summary>
    /// 背景曲线配置对话框：预览被填充对象与背景实例，调整背景实例的位置和尺寸，检查包围盒是否重叠。
    /// 控件布局在设计器中调整（HatchBackgroundEditorForm.Designer.cs）；这里只负责绑定数据和响应输入。
    /// 所有规则在 <see cref="HatchBackgroundEditState"/> 中。
    /// 确定后通过 <see cref="Result"/> 取回变换；工程中的原始曲线不会被修改。
    /// 包围盒不重叠只显示提示，不阻止确定。
    /// </summary>
    public sealed partial class HatchBackgroundEditorForm : Form
    {
        /// <summary>
        /// 坐标与尺寸的绝对上限（mm），超出范围的输入会被夹紧。
        /// </summary>
        private static readonly decimal MaxCoordinate = (decimal)HatchBackgroundEditState.MaxCoordinate;

        /// <summary>
        /// 尺寸的下限（mm）。宽度和高度必须大于 0。
        /// </summary>
        private static readonly decimal MinSize = (decimal)HatchBackgroundEditState.MinSize;

        /// <summary>
        /// 编辑状态。设计器打开时为空，由 <see cref="Bind"/> 设置。
        /// </summary>
        private HatchBackgroundEditState state;

        /// <summary>
        /// 程序回填输入框时为 true，此时不回写编辑状态。
        /// </summary>
        private bool refreshing;

        /// <summary>
        /// 设计器使用的无参构造。窗体需要无参构造才能在设计器中打开；运行时请使用带参数的构造函数。
        /// </summary>
        public HatchBackgroundEditorForm()
        {
            // 1、布局来自设计器；数值范围和事件在代码中设置。
            InitializeComponent();
            ConfigureInputs();
            WireEvents();
        }

        /// <summary>
        /// 运行时使用的构造函数，绑定编辑状态后显示。
        /// </summary>
        /// <param name="editState">编辑状态，由调用方根据能否读到包围盒构造。</param>
        /// <param name="sourceName">背景曲线的显示名称。</param>
        public HatchBackgroundEditorForm(HatchBackgroundEditState editState, string sourceName)
            : this()
        {
            // 1、绑定数据并刷新显示。
            Bind(editState, sourceName);
        }

        /// <summary>
        /// 确定后的背景变换。对话框取消时不应读取它。
        /// </summary>
        public HatchBackgroundSource Result
        {
            get
            {
                if (state == null)
                {
                    return null;
                }

                return state.Placement;
            }
        }

        /// <summary>
        /// 绑定编辑状态与曲线名称，并刷新显示。
        /// </summary>
        /// <param name="editState">编辑状态。</param>
        /// <param name="sourceName">背景曲线的显示名称。</param>
        public void Bind(HatchBackgroundEditState editState, string sourceName)
        {
            // 1、参数检查。
            if (editState == null)
            {
                throw new ArgumentNullException("editState");
            }

            // 2、保存状态，显示名称，刷新。
            state = editState;
            subtitle.Text = sourceName ?? string.Empty;
            RefreshView();
        }

        /// <summary>
        /// 设置数字框的范围与步长。范围写在代码里，避免设计器中写 decimal 字面量。
        /// </summary>
        private void ConfigureInputs()
        {
            xInput.Minimum = -MaxCoordinate;
            xInput.Maximum = MaxCoordinate;
            xInput.Increment = 0.1m;

            yInput.Minimum = -MaxCoordinate;
            yInput.Maximum = MaxCoordinate;
            yInput.Increment = 0.1m;

            widthInput.Minimum = MinSize;
            widthInput.Maximum = MaxCoordinate;
            widthInput.Increment = 0.1m;

            heightInput.Minimum = MinSize;
            heightInput.Maximum = MaxCoordinate;
            heightInput.Increment = 0.1m;
        }

        /// <summary>
        /// 确认关闭前提交数字输入，非法输入留在窗口中供用户更正。
        /// </summary>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            if (DialogResult == DialogResult.OK && state != null && state.CanEditSize)
            {
                var inputs = new[] { xInput, yInput, widthInput, heightInput };
                var invalid = Array.Find(inputs, input => input.HasInvalidText);
                if (invalid == null)
                {
                    invalid = Array.Find(inputs, input => !input.TryAccept());
                }

                if (invalid != null)
                {
                    DialogResult = DialogResult.None;
                    e.Cancel = true;
                    invalid.Focus();
                }
            }

            base.OnFormClosing(e);
        }

        /// <summary>
        /// 连接控件事件。用户输入写回编辑状态，程序回填时由 <see cref="refreshing"/> 挡住。
        /// </summary>
        private void WireEvents()
        {
            xInput.ValueChanged += OnXChanged;
            yInput.ValueChanged += OnYChanged;
            widthInput.ValueChanged += OnWidthChanged;
            heightInput.ValueChanged += OnHeightChanged;
            lockAspect.CheckedChanged += OnLockChanged;
            centerButton.Click += OnCenterClick;
            fitButton.Click += OnFitClick;
            resetButton.Click += OnResetClick;
        }

        /// <summary>
        /// 把编辑状态整体写到控件上：数值、按钮可用性、预览和说明文字。没有状态时不做任何事。
        /// </summary>
        private void RefreshView()
        {
            // 1、没有状态（设计器中）时不刷新。
            if (state == null)
            {
                return;
            }

            refreshing = true;
            try
            {
                // 2、数值：有源包围盒时回填，否则保持当前值。
                bool editable = state.CanEditSize;
                if (state.HasSource)
                {
                    HatchBounds c = state.Current;
                    xInput.Value = ToDecimal(c.X, -MaxCoordinate);
                    yInput.Value = ToDecimal(c.Y, -MaxCoordinate);
                    widthInput.Value = ToDecimal(c.Width, MinSize);
                    heightInput.Value = ToDecimal(c.Height, MinSize);
                }

                // 3、只读状态：不能编辑时数字框只读。
                xInput.ReadOnly = !editable;
                yInput.ReadOnly = !editable;
                widthInput.ReadOnly = !editable;
                heightInput.ReadOnly = !editable;
                lockAspect.Enabled = editable;
                lockAspect.Checked = state.LockAspect;

                // 4、按钮可用性由状态类决定。
                centerButton.Enabled = state.CanCenter;
                fitButton.Enabled = state.CanFit;
                resetButton.Enabled = state.HasSource;

                // 5、预览与说明文字。
                preview.SetShapes(state.TargetBounds, state.HasSource ? (HatchBounds?)state.Current : null);
                RefreshRelationText();
            }
            finally
            {
                refreshing = false;
            }
        }

        /// <summary>
        /// 刷新说明文字：缺少数据、无面积，或包围盒关系。
        /// </summary>
        private void RefreshRelationText()
        {
            // 1、缺少数据时说明原因。
            if (!state.HasSource)
            {
                relationLabel.ForeColor = Color.FromArgb(170, 178, 198);
                relationLabel.Text = "无法读取该曲线的位置尺寸（工程几何数据尚未接入），暂不能调整。";
                return;
            }

            if (!state.CanEditSize)
            {
                relationLabel.ForeColor = Color.FromArgb(170, 178, 198);
                relationLabel.Text = "该曲线的包围盒没有面积，无法缩放。";
                return;
            }

            if (!state.HasTarget)
            {
                relationLabel.ForeColor = Color.FromArgb(170, 178, 198);
                relationLabel.Text = "无法读取被填充对象的位置尺寸，暂不能检查重叠。";
                return;
            }

            // 2、有两个包围盒时，按关系给出提示。注意这只是包围盒预检查。
            if (state.Relation == HatchBoundsRelation.PossiblyOverlapping)
            {
                relationLabel.ForeColor = Color.FromArgb(120, 200, 150);
                relationLabel.Text = "包围盒有交叠。是否真的产生填充结果，以裁剪结果为准。";
            }
            else
            {
                relationLabel.ForeColor = Color.FromArgb(232, 190, 90);
                relationLabel.Text = "包围盒不重叠，背景填充结果可能为空。仍可以确定应用。";
            }
        }

        /// <summary>
        /// 把数值夹紧到允许范围，并转为输入框的类型。
        /// </summary>
        private static decimal ToDecimal(double value, decimal minimum)
        {
            // 1、NaN 取下限；超出范围的夹紧。
            if (double.IsNaN(value))
            {
                return minimum;
            }

            double clamped = Math.Max((double)minimum, Math.Min((double)MaxCoordinate, value));
            return (decimal)clamped;
        }

        /// <summary>
        /// 对输入做修改：只有有状态、可编辑且不是程序回填时才写回，然后刷新。
        /// </summary>
        private void ApplyEdit(Action change)
        {
            if (refreshing || state == null || !state.CanEditSize)
            {
                return;
            }

            change();
            RefreshView();
        }

        /// <summary>
        /// X 输入变化。
        /// </summary>
        private void OnXChanged(object sender, EventArgs e)
        {
            ApplyEdit(() => state.SetX((double)xInput.Value));
        }

        /// <summary>
        /// Y 输入变化。
        /// </summary>
        private void OnYChanged(object sender, EventArgs e)
        {
            ApplyEdit(() => state.SetY((double)yInput.Value));
        }

        /// <summary>
        /// 宽度输入变化。锁定宽高比时高度联动。
        /// </summary>
        private void OnWidthChanged(object sender, EventArgs e)
        {
            ApplyEdit(() => state.SetWidth((double)widthInput.Value));
        }

        /// <summary>
        /// 高度输入变化。锁定宽高比时宽度联动。
        /// </summary>
        private void OnHeightChanged(object sender, EventArgs e)
        {
            ApplyEdit(() => state.SetHeight((double)heightInput.Value));
        }

        /// <summary>
        /// 锁定宽高比开关变化。
        /// </summary>
        private void OnLockChanged(object sender, EventArgs e)
        {
            if (refreshing || state == null)
            {
                return;
            }

            state.LockAspect = lockAspect.Checked;
        }

        /// <summary>
        /// 居中。
        /// </summary>
        private void OnCenterClick(object sender, EventArgs e)
        {
            if (state == null)
            {
                return;
            }

            state.Center();
            RefreshView();
        }

        /// <summary>
        /// 适配目标。
        /// </summary>
        private void OnFitClick(object sender, EventArgs e)
        {
            if (state == null)
            {
                return;
            }

            state.FitToTarget();
            RefreshView();
        }

        /// <summary>
        /// 重置为工程中的原始位置和尺寸。
        /// </summary>
        private void OnResetClick(object sender, EventArgs e)
        {
            if (state == null)
            {
                return;
            }

            state.Reset();
            RefreshView();
        }
    }
}
