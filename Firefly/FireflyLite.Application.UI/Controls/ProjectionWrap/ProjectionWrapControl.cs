using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Model.Projection;

namespace FireflyLite.Application.UI.Controls.ProjectionWrap
{
    /// <summary>
    /// 投影 / 包裹面板。编辑一个对象的 <see cref="ProjectionSettings"/>。
    /// 控件只做显示和输入；哪些参数可编辑、哪些要灰显、校验结果都来自
    /// <see cref="ProjectionUiCapabilities"/> 与 <see cref="ProjectionValidator"/>，控件里不另写一份规则。
    /// 所有参数始终可见：当前模式不适用的参数灰显（输入框只读、复选框禁用、标签变暗），但原有数值和勾选状态保留，
    /// 切换到其它模式再切回来会原样恢复。
    /// 程序写入（<see cref="LoadSettings"/>）不发出 <see cref="SettingsChanged"/>，只有用户编辑才会发出。
    /// 控件不接设备、不算几何。
    /// </summary>
    [DefaultEvent("SettingsChanged")]
    public partial class ProjectionWrapControl : UserControl
    {
        /// <summary>
        /// 灰显标签的文字颜色。
        /// </summary>
        private static readonly Color DisabledText = Color.FromArgb(105, 110, 132);

        /// <summary>
        /// 编辑中的工作副本。控件的全部数据都经它读写。
        /// </summary>
        private ProjectionSettings model = new ProjectionSettings();

        /// <summary>
        /// 正在由代码批量写入控件。这段时间内控件的变化不当成用户编辑。
        /// </summary>
        private bool updating;

        /// <summary>
        /// 全部数值输入框与它们对应的参数，用于灰显和汇总非法文字状态。
        /// </summary>
        private readonly Dictionary<DarkNumericUpDown, ProjectionParameter> numericParameters =
            new Dictionary<DarkNumericUpDown, ProjectionParameter>();

        /// <summary>
        /// 数值输入框对应的标签，参数灰显时标签一起变暗。
        /// </summary>
        private readonly Dictionary<DarkNumericUpDown, Label> numericLabels = new Dictionary<DarkNumericUpDown, Label>();

        /// <summary>
        /// 复选框与它们对应的参数。
        /// </summary>
        private readonly Dictionary<System.Windows.Forms.CheckBox, ProjectionParameter> checkParameters =
            new Dictionary<System.Windows.Forms.CheckBox, ProjectionParameter>();

        /// <summary>
        /// 创建投影 / 包裹面板。控件由设计器生成，这里补齐数值范围、参数映射和事件。
        /// </summary>
        public ProjectionWrapControl()
        {
            // 1、设计器已经摆好全部控件。
            InitializeComponent();

            // 2、参数与控件的对应关系。灰显、校验、收数都按这张表走。
            MapNumeric(_maxVerticalLine, _maxVerticalLineLabel, ProjectionParameter.MaxVerticalLine);
            MapNumeric(_zLimit, _zLimitLabel, ProjectionParameter.ZLimit);
            MapNumeric(_diameter, _diameterLabel, ProjectionParameter.Diameter);
            MapNumeric(_offset, _offsetLabel, ProjectionParameter.Offset);
            MapNumeric(_reduceTolerance, _reduceToleranceLabel, ProjectionParameter.ReduceTolerance);
            MapNumeric(_rotateX, _rotateXLabel, ProjectionParameter.RotateX);
            MapNumeric(_rotateY, _rotateYLabel, ProjectionParameter.RotateY);
            MapNumeric(_rotateZ, _rotateZLabel, ProjectionParameter.RotateZ);

            checkParameters[_wrapAlongY] = ProjectionParameter.WrapAlongY;
            checkParameters[_removeNoIntersection] = ProjectionParameter.RemoveNoIntersection;
            checkParameters[_projectToLowerSurface] = ProjectionParameter.ProjectToLowerSurface;
            checkParameters[_autoReduce] = ProjectionParameter.AutoReduce;
            checkParameters[_rotateEnabled] = ProjectionParameter.RotateEnabled;

            // 3、数值框的范围与步进。范围放宽，越界数据由 ProjectionValidator 报告，而不是被输入框静默夹紧。
            foreach (DarkNumericUpDown box in numericParameters.Keys)
            {
                box.Minimum = -1000000m;
                box.Maximum = 1000000m;
                box.Increment = 0.01m;
            }

            foreach (DarkNumericUpDown box in new[] { _rotateX, _rotateY, _rotateZ })
            {
                box.Increment = 1m;
            }

            // 4、把每个控件的用户编辑写回工作副本。
            WireEvents();

            // 5、用默认配置刷新一次，设计页和运行时的显示一致。
            RefreshFromModel();
        }

        /// <summary>
        /// 运行时用扁平滚动条替换表格自带的系统滚动条。
        /// 设计页面不替换，避免保存时把表格的父级改写成滚动容器。
        /// </summary>
        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            if (!DesignMode)
            {
                FlatScrollHost.Adopt(this, _layout);
            }
        }

        /// <summary>
        /// 用户编辑了任一参数、模式或启用状态。Presenter 应重新读取 <see cref="Issues"/> 并刷新预览。
        /// 程序写入不触发。
        /// </summary>
        [Category("行为")]
        [Description("用户编辑了投影 / 包裹参数时触发。程序写入不触发。")]
        public event EventHandler SettingsChanged;

        /// <summary>
        /// 载入一份配置。传入的配置不会被修改，控件使用它的副本。
        /// 不适用于当前模式的参数也会载入并保留，只是灰显。
        /// </summary>
        /// <param name="settings">要编辑的配置。</param>
        public void LoadSettings(ProjectionSettings settings)
        {
            // 1、参数检查。
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            // 2、取工作副本，再写到控件上。
            model = settings.Clone();
            RefreshFromModel();
        }

        /// <summary>
        /// 当前编辑结果的副本。有非法数字时抛出异常，请先调用 <see cref="TryAccept"/> 并处理。
        /// </summary>
        public ProjectionSettings BuildSettings()
        {
            // 1、输入框里有非法文字时，不能提交。
            if (HasInvalidInput)
            {
                throw new InvalidOperationException("有输入框的文字不是合法数字，请先修正。");
            }

            // 2、返回副本，外部修改不影响编辑状态。
            return model.Clone();
        }

        /// <summary>
        /// 当前编辑结果的全部校验问题。空列表表示没有问题。
        /// 非法数字文字不在这里报告，见 <see cref="HasInvalidInput"/>。
        /// </summary>
        [Browsable(false)]
        public IReadOnlyList<ProjectionIssue> Issues
        {
            get
            {
                // 1、委托给 Model 的校验。
                return ProjectionValidator.Validate(model);
            }
        }

        /// <summary>
        /// 是否有可编辑的输入框里的文字不是合法数字。灰显输入框里的文字不算。
        /// </summary>
        [Browsable(false)]
        public bool HasInvalidInput
        {
            get
            {
                foreach (DarkNumericUpDown box in numericParameters.Keys)
                {
                    if (IsInputActive(box) && box.HasInvalidText)
                    {
                        return true;
                    }
                }

                return false;
            }
        }

        /// <summary>
        /// 把正在输入的文字收成数值。返回 false 表示有文字不合法。
        /// </summary>
        public bool TryAccept()
        {
            // 1、逐个收，不能在第一个失败时跳过后面的框。
            bool ok = true;
            foreach (DarkNumericUpDown box in numericParameters.Keys)
            {
                // 灰显的框不参与收数，它们的文字不能阻止提交。
                if (!IsInputActive(box))
                {
                    continue;
                }

                if (!box.TryAccept())
                {
                    ok = false;
                }
            }

            return ok;
        }

        /// <summary>
        /// 登记一个数值框、它的标签和对应参数。
        /// </summary>
        private void MapNumeric(DarkNumericUpDown box, Label label, ProjectionParameter parameter)
        {
            // 1、同一个参数只登记一次。
            numericParameters[box] = parameter;
            numericLabels[box] = label;
        }

        /// <summary>
        /// 绑定全部控件的用户编辑事件。
        /// </summary>
        private void WireEvents()
        {
            // 1、启用与模式。
            BindCheck(_enabled, v => model.Enabled = v);
            _modeSelector.SelectedTypeChanged += OnModeChanged;

            // 2、投影参数。
            BindCheck(_wrapAlongY, v => model.WrapAlongY = v);
            BindCheck(_removeNoIntersection, v => model.RemoveNoIntersection = v);
            BindDouble(_maxVerticalLine, v => model.MaxVerticalLine = v);
            BindCheck(_projectToLowerSurface, v => model.ProjectToLowerSurface = v);
            BindDouble(_zLimit, v => model.ZLimit = v);
            BindDouble(_diameter, v => model.Diameter = v);
            BindDouble(_offset, v => model.Offset = v);

            // 3、路径简化。
            BindCheck(_autoReduce, v => model.Reduce.Enabled = v);
            BindDouble(_reduceTolerance, v => model.Reduce.Tolerance = v);

            // 4、旋转。
            BindCheck(_rotateEnabled, v => model.Rotation.Enabled = v);
            BindDouble(_rotateX, v => model.Rotation.X = v);
            BindDouble(_rotateY, v => model.Rotation.Y = v);
            BindDouble(_rotateZ, v => model.Rotation.Z = v);
        }

        /// <summary>
        /// 绑定一个复选框：用户切换时写回，并通知外部。
        /// </summary>
        private void BindCheck(System.Windows.Forms.CheckBox box, Action<bool> store)
        {
            box.CheckedChanged += (sender, args) =>
            {
                if (updating)
                {
                    return;
                }

                store(box.Checked);
                OnEdited();
            };
        }

        /// <summary>
        /// 绑定一个小数输入框：用户改动数值时写回，合法性变化时只刷新状态。
        /// </summary>
        private void BindDouble(DarkNumericUpDown box, Action<double> store)
        {
            box.ValueChanged += (sender, args) =>
            {
                if (updating)
                {
                    return;
                }

                store((double)box.Value);
                OnEdited();
            };
            box.ValidityChanged += OnValidityChanged;
        }

        /// <summary>
        /// 用户改变了投影 / 包裹模式。只改模式，其它参数的值和勾选状态原样保留。
        /// </summary>
        private void OnModeChanged(object sender, EventArgs e)
        {
            if (updating)
            {
                return;
            }

            model.Type = _modeSelector.SelectedType;
            OnEdited();
        }

        /// <summary>
        /// 合法性变化：只刷新状态，不改配置。
        /// </summary>
        private void OnValidityChanged(object sender, EventArgs e)
        {
            if (!updating)
            {
                RefreshState();
            }
        }

        /// <summary>
        /// 用户编辑后的统一处理：刷新状态，再通知外部。
        /// </summary>
        private void OnEdited()
        {
            if (updating)
            {
                return;
            }

            RefreshState();
            if (SettingsChanged != null)
            {
                SettingsChanged(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 把工作副本整体写到控件上，再刷新灰显和状态。
        /// </summary>
        private void RefreshFromModel()
        {
            ProjectionSettings s = model;
            WithUpdating(() =>
            {
                _enabled.Checked = s.Enabled;

                // 模式不在界面可选范围内时保留原选择，由状态栏提示。
                if (ProjectionUiCapabilities.IsSelectable(s.Type))
                {
                    _modeSelector.SelectedType = s.Type;
                }

                _wrapAlongY.Checked = s.WrapAlongY;
                _removeNoIntersection.Checked = s.RemoveNoIntersection;
                SetDouble(_maxVerticalLine, s.MaxVerticalLine);
                _projectToLowerSurface.Checked = s.ProjectToLowerSurface;
                SetDouble(_zLimit, s.ZLimit);
                SetDouble(_diameter, s.Diameter);
                SetDouble(_offset, s.Offset);

                _autoReduce.Checked = s.Reduce.Enabled;
                SetDouble(_reduceTolerance, s.Reduce.Tolerance);

                _rotateEnabled.Checked = s.Rotation.Enabled;
                SetDouble(_rotateX, s.Rotation.X);
                SetDouble(_rotateY, s.Rotation.Y);
                SetDouble(_rotateZ, s.Rotation.Z);
            });

            RefreshState();
        }

        /// <summary>
        /// 按能力规则判断输入是否参与校验，与控件是否显示无关。
        /// </summary>
        private bool IsInputActive(DarkNumericUpDown box)
        {
            ProjectionParameter parameter;
            return numericParameters.TryGetValue(box, out parameter)
                && ProjectionUiCapabilities.IsEditable(model, parameter);
        }

        /// <summary>
        /// 按当前配置刷新灰显、页脚和状态栏。不改配置，也不清空任何值。
        /// </summary>
        private void RefreshState()
        {
            WithUpdating(() =>
            {
                // 1、启用开关始终可点；关闭后模式选择也禁用。
                _modeSelector.Enabled = model.Enabled;

                // 2、复选框：不可编辑就禁用，勾选状态不动。
                foreach (KeyValuePair<System.Windows.Forms.CheckBox, ProjectionParameter> pair in checkParameters)
                {
                    pair.Key.Enabled = ProjectionUiCapabilities.IsEditable(model, pair.Value);
                }

                // 3、数值框：不可编辑就只读并把标签变暗，数值不动。
                foreach (KeyValuePair<DarkNumericUpDown, ProjectionParameter> pair in numericParameters)
                {
                    bool editable = ProjectionUiCapabilities.IsEditable(model, pair.Value);
                    pair.Key.ReadOnly = !editable;
                    numericLabels[pair.Key].ForeColor = editable ? Theming.FireflyTheme.Text : DisabledText;

                    // 灰显框里残留的非法文字恢复为当前值，避免它阻止提交。
                    if (!editable)
                    {
                        pair.Key.DiscardInvalidText();
                    }
                }

                // 4、页脚：当前模式与 SDK 编号。
                RefreshFooter();

                // 5、状态栏。
                RefreshStatus();
            });
        }

        /// <summary>
        /// 刷新页脚：「当前模式：名称」和「SDK = 编号」。模式不可用时显示占位。
        /// </summary>
        private void RefreshFooter()
        {
            if (ProjectionUiCapabilities.IsSelectable(model.Type))
            {
                _modeLabel.Text = "当前模式：" + GetTypeName(model.Type);
                _sdkLabel.Text = "SDK = " + ProjectionUiCapabilities.GetSdkMode(model.Type);
            }
            else
            {
                _modeLabel.Text = "当前模式：不可用";
                _sdkLabel.Text = "SDK = —";
            }
        }

        /// <summary>
        /// 状态栏：先报非法数字，再报第一条校验问题。
        /// </summary>
        private void RefreshStatus()
        {
            string message = null;

            if (HasInvalidInput)
            {
                message = "有输入框的文字不是合法数字。";
            }
            else
            {
                IReadOnlyList<ProjectionIssue> issues = ProjectionValidator.Validate(model);
                if (issues.Count > 0)
                {
                    message = issues[0].Message;
                    if (issues.Count > 1)
                    {
                        message += "（另有 " + (issues.Count - 1) + " 项问题）";
                    }
                }
            }

            _status.Text = message ?? string.Empty;
            _status.Visible = message != null;
        }

        /// <summary>
        /// 模式的界面名称。
        /// </summary>
        private static string GetTypeName(ProjectionType type)
        {
            switch (type)
            {
                case ProjectionType.Projection:
                    return "投影";
                case ProjectionType.Wrap:
                    return "包裹";
                case ProjectionType.WrapXY:
                    return "包裹 XY";
                case ProjectionType.CylinderWrap:
                    return "圆柱包裹";
                case ProjectionType.SphereWrap:
                    return "球面包裹";
                case ProjectionType.RevolutionWrap:
                    return "旋转体包裹";
                default:
                    return type.ToString();
            }
        }

        /// <summary>
        /// 把浮点数写进数值框。非有限值显示为 0，但不写回配置；只有用户再次编辑该框时才会覆盖。
        /// </summary>
        private static void SetDouble(DarkNumericUpDown box, double value)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                box.Value = 0m;
                return;
            }

            // 限制在 decimal 可表示的范围内，超出部分由控件按范围显示。
            double clamped = Math.Max(-1e9, Math.Min(1e9, value));
            box.Value = (decimal)clamped;
        }

        /// <summary>
        /// 在批量写入期间屏蔽用户编辑事件。支持嵌套。
        /// </summary>
        private void WithUpdating(Action action)
        {
            bool previous = updating;
            updating = true;
            try
            {
                action();
            }
            finally
            {
                updating = previous;
            }
        }
    }
}
