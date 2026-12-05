using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Model.Hatch;

namespace FireflyLite.Application.UI.Controls.Hatch
{
    /// <summary>
    /// 填充面板。编辑一个对象的 <see cref="HatchSettings"/>。
    /// 控件只做显示、输入和显隐；显隐、可编辑和校验都来自 <see cref="HatchUiCapabilities"/> 与 <see cref="HatchValidator"/>。
    /// 背景来源只提供选择入口：点「选择背景曲线」时发出 <see cref="SelectBackgroundSourcesRequested"/>，
    /// 选择结果由外部通过 <see cref="BackgroundSources"/> 写回。控件不计算裁剪、不处理重叠。
    /// 程序写入（<see cref="Load"/>、<see cref="BackgroundSources"/>）不发出 <see cref="SettingsChanged"/>。
    /// </summary>
    [DefaultEvent("SettingsChanged")]
    public partial class HatchControl : UserControl
    {
        /// <summary>
        /// 编辑状态。控件的全部数据都经它读写。
        /// </summary>
        private readonly HatchViewModel model = new HatchViewModel();

        /// <summary>
        /// 正在由代码批量写入控件。这段时间内控件的变化不当成用户编辑。
        /// </summary>
        private bool updating;

        /// <summary>
        /// 全部数值输入框，用于汇总非法文字状态。
        /// </summary>
        private DarkNumericUpDown[] numericBoxes;

        /// <summary>
        /// 创建填充面板。控件由设计器生成，这里补齐数值范围和事件。
        /// </summary>
        public HatchControl()
        {
            // 1、设计器已经摆好全部控件。
            InitializeComponent();

            // 2、数值框的范围与步进。范围放宽，越界数据由 HatchValidator 报告，而不是被输入框静默夹紧。
            numericBoxes = new DarkNumericUpDown[]
            {
                _angle, _lineSpacing, _edgeMargin, _startOffset, _endOffset, _lineInset,
                _borderLoopCount, _loopSpacing, _penNumber, _markCount, _autoRotateAngle, _pointSpacing
            };
            foreach (DarkNumericUpDown box in numericBoxes)
            {
                box.Minimum = -1000000m;
                box.Maximum = 1000000m;
            }
            _angle.Increment = 1m;
            _autoRotateAngle.Increment = 1m;

            // 填充笔号固定为 0 到 255 的整数，不随通用范围放宽。
            _penNumber.Minimum = HatchProcessSettings.MinPenNumber;
            _penNumber.Maximum = HatchProcessSettings.MaxPenNumber;
            foreach (DarkNumericUpDown box in new[] { _borderLoopCount, _penNumber, _markCount })
            {
                box.DecimalPlaces = 0;
                box.Increment = 1m;
            }

            // 3、把每个控件的用户编辑写回工作副本。
            WireEvents();

            // 4、用空配置刷新一次，设计页和运行时的显示一致。
            RefreshFromModel(false);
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
        /// 用户编辑了任一参数、类型、启用状态或背景来源。Presenter 应重新读取 <see cref="Issues"/> 并刷新预览。
        /// 程序写入不触发。
        /// </summary>
        [Category("行为")]
        [Description("用户编辑了填充参数或背景来源时触发。程序写入不触发。")]
        public event EventHandler SettingsChanged;

        /// <summary>
        /// 几何信息提供者，背景配置对话框用它读取背景曲线与被填充对象的包围盒。由 Presenter 设置。
        /// 为 null 或读不到时，对话框显示为不可调整。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IHatchBackgroundGeometryProvider GeometryProvider { get; set; }

        /// <summary>
        /// 用户点了「选择背景曲线」。Presenter 应打开工程对象选择器，选完后把结果写回 <see cref="BackgroundSources"/>。
        /// </summary>
        [Category("行为")]
        [Description("用户请求选择背景曲线。选择结果由外部写回 BackgroundSources。")]
        public event EventHandler SelectBackgroundSourcesRequested;

        /// <summary>
        /// 载入一份配置。传入的配置不会被修改。
        /// </summary>
        /// <param name="settings">要编辑的配置。</param>
        /// <param name="catalog">工程中可用的背景候选对象，用于查找名称。允许为 null。</param>
        public void LoadSettings(HatchSettings settings, IEnumerable<HatchBackgroundSourceItem> catalog)
        {
            // 1、交给编辑状态载入，再把它写到控件上。
            model.Load(settings, catalog);
            RefreshFromModel(false);
        }

        /// <summary>
        /// 当前编辑结果的副本。有非法数字时抛出异常，请先调用 <see cref="TryAccept"/> 并处理。
        /// </summary>
        public HatchSettings BuildSettings()
        {
            // 1、输入框里有非法文字时，不能提交。
            if (HasInvalidInput)
            {
                throw new InvalidOperationException("有输入框的文字不是合法数字，请先修正。");
            }

            // 2、返回副本。
            return model.BuildSettings();
        }

        /// <summary>
        /// 当前编辑结果的全部校验问题。空列表表示没有问题。
        /// 非法数字文字不在这里报告，见 <see cref="HasInvalidInput"/>。
        /// </summary>
        [Browsable(false)]
        public IReadOnlyList<HatchIssue> Issues
        {
            get
            {
                // 1、委托给 Model 的校验。
                return model.Validate();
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
                foreach (DarkNumericUpDown box in numericBoxes)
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
            foreach (DarkNumericUpDown box in numericBoxes)
            {
                // 隐藏或灰显的框不参与收数，它们的文字不能阻止提交。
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
        /// 背景来源列表，顺序即汇总顺序。允许包含重复 ID，重复由 <see cref="Issues"/> 报告。
        /// 写入是程序行为：不发出 <see cref="SettingsChanged"/>，并将重复问题定位到列表中。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public IReadOnlyList<HatchBackgroundSourceItem> BackgroundSources
        {
            get
            {
                // 1、返回编辑状态中的列表，只读。
                return model.BackgroundSources;
            }
            set
            {
                // 1、写入编辑状态，然后刷新列表和状态。
                WithUpdating(() => model.SetBackgroundSources(value));
                RefreshSourceList();
                RefreshState(true);
            }
        }

        /// <summary>
        /// 绑定全部控件的用户编辑事件。
        /// </summary>
        private void WireEvents()
        {
            // 1、启用与类型。
            BindCheck(_enabled, v => model.Enabled = v);
            _modeSelector.SelectedTypeChanged += OnModeChanged;

            // 2、轮廓与顺序。
            BindCheck(_contourEnabled, v => model.Contour.ContourEnabled = v);
            BindCheck(_contourFirst, v => model.Contour.ContourFirst = v);
            BindCheck(_outlineOnce, v => model.Contour.OutlineOnce = v);
            BindCheck(_wholeObject, v => model.Process.WholeObjectCalc = v);

            // 3、几何参数。
            BindDouble(_angle, v => model.Geometry.Angle = v);
            BindDouble(_lineSpacing, v => model.Geometry.LineSpacing = v);
            BindDouble(_edgeMargin, v => model.Geometry.EdgeMargin = v);
            BindCheck(_evenDistribution, v => model.Geometry.EvenDistribution = v);
            BindDouble(_startOffset, v => model.Geometry.StartOffset = v);
            BindDouble(_endOffset, v => model.Geometry.EndOffset = v);
            BindDouble(_lineInset, v => model.Geometry.LineInset = v);
            BindInt(_borderLoopCount, v => model.Geometry.BorderLoopCount = v);
            BindDouble(_loopSpacing, v => model.Geometry.LoopSpacing = v);
            BindCheck(_crossHatch, v => model.CrossHatch = v);

            // 4、加工属性：填充笔号与加工次数，没有继承选项。
            BindInt(_penNumber, v => model.Process.PenNumber = v);
            BindInt(_markCount, v => model.Process.MarkCount = v);
            BindCheck(_autoRotate, v => model.Process.AutoRotateEnabled = v);
            BindDouble(_autoRotateAngle, v => model.Process.AutoRotateAngle = v);
            BindCheck(_pointMode, v => model.Process.PointModeEnabled = v);
            BindDouble(_pointSpacing, v => model.Process.PointSpacing = v);

            // 5、背景来源入口与列表操作。
            _pickSources.Click += OnPickSourcesClick;
            _editSource.Click += OnEditSourceClick;
            _removeSource.Click += OnRemoveSourceClick;
            _moveUpSource.Click += OnMoveUpSourceClick;
            _moveDownSource.Click += OnMoveDownSourceClick;
            _sourceList.SelectedIndexChanged += OnSourceSelectionChanged;
        }

        /// <summary>
        /// 绑定一个复选框：用户切换时写回，并通知外部。
        /// </summary>
        private void BindCheck(FlatCheckBox box, Action<bool> store)
        {
            box.CheckedChanged += (sender, args) =>
            {
                if (updating)
                {
                    return;
                }

                store(box.Checked);
                OnEdited(false);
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
                OnEdited(false);
            };
            box.ValidityChanged += OnValidityChanged;
        }

        /// <summary>
        /// 绑定一个整数输入框：用户改动数值时写回，合法性变化时只刷新状态。
        /// </summary>
        private void BindInt(DarkNumericUpDown box, Action<int> store)
        {
            box.ValueChanged += (sender, args) =>
            {
                if (updating)
                {
                    return;
                }

                store((int)box.Value);
                OnEdited(false);
            };
            box.ValidityChanged += OnValidityChanged;
        }

        /// <summary>
        /// 用户改变了填充类型。
        /// </summary>
        private void OnModeChanged(object sender, EventArgs e)
        {
            if (updating)
            {
                return;
            }

            model.Type = _modeSelector.SelectedType;
            OnEdited(false);
        }

        /// <summary>
        /// 合法性变化：只刷新状态，不改配置。
        /// </summary>
        private void OnValidityChanged(object sender, EventArgs e)
        {
            if (!updating)
            {
                RefreshState(false);
            }
        }

        /// <summary>
        /// 点「选择背景曲线」。只请求，不处理选择结果。
        /// </summary>
        private void OnPickSourcesClick(object sender, EventArgs e)
        {
            if (SelectBackgroundSourcesRequested != null)
            {
                SelectBackgroundSourcesRequested(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 点「位置尺寸…」：打开背景配置对话框，确定后把变换写回选中的来源。
        /// 几何信息只从 <see cref="GeometryProvider"/> 读取；读不到时对话框显示为不可调整。
        /// </summary>
        private void OnEditSourceClick(object sender, EventArgs e)
        {
            // 1、必须有选中的来源。
            int index = _sourceList.SelectedIndex;
            if (index < 0 || index >= model.BackgroundSources.Count)
            {
                return;
            }

            // 2、读取包围盒；没有提供者或读不到时保持为空。
            HatchBackgroundSourceItem item = model.BackgroundSources[index];
            HatchBounds? sourceBounds = null;
            HatchBounds? targetBounds = null;
            HatchBounds bounds;
            if (GeometryProvider != null)
            {
                if (GeometryProvider.TryGetSourceBounds(item.ObjectId, out bounds))
                {
                    sourceBounds = bounds;
                }

                if (GeometryProvider.TryGetTargetBounds(out bounds))
                {
                    targetBounds = bounds;
                }
            }

            // 3、打开对话框；取消则不改动。确定后写回变换。
            HatchBackgroundEditState state = new HatchBackgroundEditState(item.ObjectId, sourceBounds, targetBounds, item.Placement);
            using (HatchBackgroundEditorForm form = new HatchBackgroundEditorForm(state, item.DisplayName))
            {
                if (form.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                model.SetSourcePlacement(index, form.Result);
            }

            // 4、保持选中项，刷新列表并通知外部。
            RefreshSourceList();
            _sourceList.SelectedIndex = index;
            OnEdited(false);
        }

        /// <summary>
        /// 移除选中的来源。
        /// </summary>
        private void OnRemoveSourceClick(object sender, EventArgs e)
        {
            // 1、没有选中项时按钮本应禁用，这里再防一次。
            int index = _sourceList.SelectedIndex;
            if (index < 0)
            {
                return;
            }

            // 2、移除后选中原位置；原位置没有了就选中新的最后一项。
            model.RemoveSourceAt(index);
            RefreshSourceList();
            int next = Math.Min(index, model.BackgroundSources.Count - 1);
            if (next >= 0)
            {
                _sourceList.SelectedIndex = next;
            }

            OnEdited(true);
        }

        /// <summary>
        /// 选中项上移一位，选中项跟随移动。
        /// </summary>
        private void OnMoveUpSourceClick(object sender, EventArgs e)
        {
            int index = _sourceList.SelectedIndex;
            if (index <= 0)
            {
                return;
            }

            model.MoveSourceUp(index);
            RefreshSourceList();
            _sourceList.SelectedIndex = index - 1;
            OnEdited(true);
        }

        /// <summary>
        /// 选中项下移一位，选中项跟随移动。
        /// </summary>
        private void OnMoveDownSourceClick(object sender, EventArgs e)
        {
            int index = _sourceList.SelectedIndex;
            if (index < 0 || index >= model.BackgroundSources.Count - 1)
            {
                return;
            }

            model.MoveSourceDown(index);
            RefreshSourceList();
            _sourceList.SelectedIndex = index + 1;
            OnEdited(true);
        }

        /// <summary>
        /// 列表选中变化只刷新按钮，不移动选中项，否则用户无法离开重复项。
        /// </summary>
        private void OnSourceSelectionChanged(object sender, EventArgs e)
        {
            RefreshSourceButtons();
        }

        /// <summary>
        /// 用户编辑后的统一处理：刷新状态，再通知外部。
        /// </summary>
        /// <param name="locateIssue">是否把背景重复问题定位到列表。只有背景列表操作时为 true，
        /// 避免用户改数字时列表选中被跳走。</param>
        private void OnEdited(bool locateIssue)
        {
            if (updating)
            {
                return;
            }

            RefreshState(locateIssue);
            if (SettingsChanged != null)
            {
                SettingsChanged(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 把编辑状态整体写到控件上。
        /// </summary>
        /// <param name="locateIssue">是否把重复问题定位到列表中。</param>
        private void RefreshFromModel(bool locateIssue)
        {
            HatchSettings s = model.Settings;
            WithUpdating(() =>
            {
                _enabled.Checked = s.Enabled;

                // 类型不在界面可选范围内时保留原选择，由状态栏提示。
                if (HatchUiCapabilities.IsSelectable(s.Type))
                {
                    _modeSelector.SelectedType = s.Type;
                }

                _contourEnabled.Checked = s.Contour.ContourEnabled;
                _contourFirst.Checked = s.Contour.ContourFirst;
                _outlineOnce.Checked = s.Contour.OutlineOnce;
                _wholeObject.Checked = s.Process.WholeObjectCalc;

                SetDouble(_angle, s.Geometry.Angle);
                SetDouble(_lineSpacing, s.Geometry.LineSpacing);
                SetDouble(_edgeMargin, s.Geometry.EdgeMargin);
                _evenDistribution.Checked = s.Geometry.EvenDistribution;
                SetDouble(_startOffset, s.Geometry.StartOffset);
                SetDouble(_endOffset, s.Geometry.EndOffset);
                SetDouble(_lineInset, s.Geometry.LineInset);
                _borderLoopCount.Value = s.Geometry.BorderLoopCount;
                SetDouble(_loopSpacing, s.Geometry.LoopSpacing);
                _crossHatch.Checked = s.CrossHatch;

                // 笔号超出范围时显示为边界值；配置里的原值保留，由 HatchValidator 报告。
                _penNumber.Value = Math.Max(HatchProcessSettings.MinPenNumber, Math.Min(HatchProcessSettings.MaxPenNumber, s.Process.PenNumber));
                _markCount.Value = s.Process.MarkCount;
                _autoRotate.Checked = s.Process.AutoRotateEnabled;
                SetDouble(_autoRotateAngle, s.Process.AutoRotateAngle);
                _pointMode.Checked = s.Process.PointModeEnabled;
                SetDouble(_pointSpacing, s.Process.PointSpacing);

                RefreshSourceList();
            });

            RefreshState(locateIssue);
        }

        /// <summary>
        /// 按填充参数规则判断输入是否参与校验，与父容器的可见性无关。
        /// </summary>
        private bool IsInputActive(DarkNumericUpDown box)
        {
            HatchParameter parameter;
            return numericParameters.TryGetValue(box, out parameter) && model.IsEditable(parameter);
        }

        private readonly System.Collections.Generic.Dictionary<DarkNumericUpDown, HatchParameter> numericParameters =
            new System.Collections.Generic.Dictionary<DarkNumericUpDown, HatchParameter>();

        /// <summary>
        /// 按当前编辑状态刷新显隐、可编辑、按钮和状态栏。
        /// </summary>
        /// <param name="locateIssue">是否把背景重复问题定位到列表中。</param>
        private void RefreshState(bool locateIssue)
        {
            WithUpdating(() =>
            {
                // 1、启用开关始终可点；关闭填充时其余控件全部禁用。
                _modeSelector.Enabled = model.Enabled;

                // 2、轮廓与顺序。
                ShowRow(HatchParameter.ContourEnabled, null, _contourEnabled);
                ShowRow(HatchParameter.ContourFirst, null, _contourFirst);
                ShowRow(HatchParameter.OutlineOnce, null, _outlineOnce);
                ShowRow(HatchParameter.WholeObjectCalc, null, _wholeObject);
                _headerContour.Visible = AnyVisible(HatchParameter.ContourEnabled, HatchParameter.ContourFirst, HatchParameter.OutlineOnce, HatchParameter.WholeObjectCalc);

                // 3、几何参数。
                ShowRow(HatchParameter.Angle, _angleLabel, _angle);
                ShowRow(HatchParameter.LineSpacing, _lineSpacingLabel, _lineSpacing);
                ShowRow(HatchParameter.EdgeMargin, _edgeMarginLabel, _edgeMargin);
                ShowRow(HatchParameter.EvenDistribution, null, _evenDistribution);
                ShowRow(HatchParameter.StartOffset, _startOffsetLabel, _startOffset);
                ShowRow(HatchParameter.EndOffset, _endOffsetLabel, _endOffset);
                ShowRow(HatchParameter.LineInset, _lineInsetLabel, _lineInset);
                ShowRow(HatchParameter.BorderLoopCount, _borderLoopLabel, _borderLoopCount);
                ShowRow(HatchParameter.LoopSpacing, _loopSpacingLabel, _loopSpacing);
                ShowRow(HatchParameter.CrossHatch, null, _crossHatch);
                _headerGeometry.Visible = AnyVisible(
                    HatchParameter.Angle, HatchParameter.LineSpacing, HatchParameter.EdgeMargin,
                    HatchParameter.EvenDistribution, HatchParameter.StartOffset, HatchParameter.EndOffset,
                    HatchParameter.LineInset, HatchParameter.BorderLoopCount, HatchParameter.LoopSpacing,
                    HatchParameter.CrossHatch);

                // 4、加工属性：填充笔号与加工次数，显隐与可编辑都由模型决定。
                ShowRow(HatchParameter.PenNumber, _penNumberLabel, _penNumber);
                ShowRow(HatchParameter.MarkCount, _markCountLabel, _markCount);
                ShowRow(HatchParameter.AutoRotate, null, _autoRotate);
                ShowRow(HatchParameter.AutoRotateAngle, _autoRotateAngleLabel, _autoRotateAngle);
                ShowRow(HatchParameter.PointMode, null, _pointMode);
                ShowRow(HatchParameter.PointSpacing, null, _pointSpacing);
                _headerProcess.Visible = AnyVisible(
                    HatchParameter.PenNumber, HatchParameter.MarkCount,
                    HatchParameter.AutoRotate, HatchParameter.AutoRotateAngle);

                // 5、背景来源：只在背景填充下显示。
                bool backgroundVisible = model.IsVisible(HatchParameter.BackgroundSources);
                bool backgroundEditable = model.IsEditable(HatchParameter.BackgroundSources);
                _headerBackground.Visible = backgroundVisible;
                _sourceList.Visible = backgroundVisible;
                _sourceButtons.Visible = backgroundVisible;
                _sourceList.Enabled = backgroundEditable;
                _pickSources.Enabled = backgroundEditable;
                RefreshSourceButtons();

                // 6、隐藏或灰显的数字框若残留非法文字，恢复为当前值，避免它阻止提交。
                foreach (DarkNumericUpDown box in numericBoxes)
                {
                    if (!IsInputActive(box))
                    {
                        box.DiscardInvalidText();
                    }
                }

                // 7、状态栏。
                RefreshStatus(locateIssue);
            });
        }

        /// <summary>
        /// 显示或隐藏一行，并按可编辑状态设置输入框。数值框用只读，复选框用禁用。
        /// </summary>
        private void ShowRow(HatchParameter parameter, Control label, Control input)
        {
            bool visible = model.IsVisible(parameter);
            bool editable = model.IsEditable(parameter);

            if (label != null)
            {
                label.Visible = visible;
            }

            input.Visible = visible;
            DarkNumericUpDown box = input as DarkNumericUpDown;
            if (box != null)
            {
                numericParameters[box] = parameter;
                box.ReadOnly = !editable;
            }
            else
            {
                input.Enabled = editable;
            }
        }

        /// <summary>
        /// 任一参数在当前类型下可见，则它的分组标题可见。
        /// </summary>
        private bool AnyVisible(params HatchParameter[] parameters)
        {
            foreach (HatchParameter parameter in parameters)
            {
                if (model.IsVisible(parameter))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 按选中项和编辑状态刷新三个列表按钮。
        /// </summary>
        private void RefreshSourceButtons()
        {
            int index = _sourceList.SelectedIndex;
            int count = model.BackgroundSources.Count;
            bool editable = model.IsEditable(HatchParameter.BackgroundSources);

            _removeSource.Enabled = editable && index >= 0;
            _editSource.Enabled = editable && index >= 0;
            _moveUpSource.Enabled = editable && index > 0;
            _moveDownSource.Enabled = editable && index >= 0 && index < count - 1;
        }

        /// <summary>
        /// 把编辑状态里的背景来源重新填进列表，尽量保留原选中位置。
        /// </summary>
        private void RefreshSourceList()
        {
            int selected = _sourceList.SelectedIndex;

            _sourceList.BeginUpdate();
            _sourceList.Items.Clear();
            foreach (HatchBackgroundSourceItem item in model.BackgroundSources)
            {
                _sourceList.Items.Add(item);
            }
            _sourceList.EndUpdate();

            if (selected >= 0 && selected < _sourceList.Items.Count)
            {
                _sourceList.SelectedIndex = selected;
            }
        }

        /// <summary>
        /// 状态栏：先报非法数字，再报第一条校验问题。
        /// 背景重复时，若 <paramref name="locateIssue"/> 为 true，则选中第一个重复项。
        /// </summary>
        private void RefreshStatus(bool locateIssue)
        {
            string message = null;

            if (HasInvalidInput)
            {
                message = "有输入框的文字不是合法数字。";
            }
            else
            {
                IReadOnlyList<HatchIssue> issues = model.Validate();
                if (issues.Count > 0)
                {
                    message = issues[0].Message;
                    if (issues.Count > 1)
                    {
                        message += "（另有 " + (issues.Count - 1) + " 项问题）";
                    }

                    if (locateIssue && issues[0].SourceId != Guid.Empty)
                    {
                        IReadOnlyList<int> indexes = model.IndexesOfSource(issues[0].SourceId);
                        if (indexes.Count > 0)
                        {
                            _sourceList.SelectedIndex = indexes[0];
                        }
                    }
                }
            }

            _status.Text = message ?? string.Empty;
            _status.Visible = message != null;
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
