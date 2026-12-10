using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using Newtonsoft.Json;
using Newtonsoft.Json.Linq;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.Settings.ROI.Views
{
    /// <summary>
    /// 单相机、单 ROI 的正式设置页。仅负责显示及布局，不连接设备或工件处理。
    /// </summary>
    internal sealed partial class RoiSettingsPage : UserControl
    {
        #region 字段

        /// <summary>独立显示开关；仅控制界面属性分组是否可见。</summary>
        private CheckBox _showProperties;

        /// <summary>独立显示开关；仅控制界面调整分组是否可见。</summary>
        private CheckBox _showAdjustments;

        /// <summary>各项 ROI 本地草稿输入控件；不绑定三维模型或设备。</summary>
        private readonly Dictionary<string, NumberInput> _draftInputs =
            new Dictionary<string, NumberInput>(StringComparer.Ordinal);

        /// <summary>正在导入或重置草稿时抑制重复的用户编辑反馈。</summary>
        private bool _restoringDraft;

        /// <summary>本地 ROI 配置导入按钮，不代表导入点云。</summary>
        private SecondaryButton _importConfigButton;

        #endregion

        #region 构造方法

        /// <summary>初始化独立页面，并明确标识尚未接入的三维显示及操作状态。</summary>
        public RoiSettingsPage()
        {
            // 1、在 Designer 中集中维护静态控件，避免布局与业务混杂。
            InitializeComponent();

            // 2、只显示真实可用状态；不构造模拟点云、参数或成功结果。
            viewportNotice.SetMessage("三维视口尚未接入", "暂无点云；此页仅展示界面布局。");
            InitializeModelViewport();

            // 3、仅初始化界面显示控制，不改变区域数据或任何设备状态。
            propertyHint.Text = "单相机 / 单 ROI · 本地草稿可编辑 · 尚未关联点云或视觉服务";
            InitializeDisplayOptions();
            InitializeRoiDraftEditor();
            viewOnly.CheckedChanged += OnViewOnlyChanged;

            // 只有本地草稿管理入口可用；相机采集、点云导入和三维模型应用仍保持禁用。
            roiResetButton.Text = "重置草稿";
            roiResetButton.AccessibleName = "重置本地 ROI 草稿";
            roiResetButton.Enabled = true;
            saveButton.Text = "保存草稿";
            saveButton.AccessibleName = "保存本地 ROI 草稿";
            saveButton.Enabled = true;
            roiResetButton.Click += (sender, args) => ResetRoiDraft();
            saveButton.Click += (sender, args) => SaveRoiDraftWithDialog();
            _importConfigButton = new SecondaryButton
            {
                Name = "importRoiConfigButton", Text = "导入 ROI 配置",
                AccessibleName = "导入本地 ROI 配置 JSON", AutoSize = true, Enabled = true
            };
            _importConfigButton.Click += (sender, args) => LoadRoiDraftWithDialog();
            roiToolbar.Controls.Add(_importConfigButton);
            roiStatus.Text = "相机未接入 · 点云未加载 · 本地 ROI 草稿可编辑（未应用到三维模型）";
        }

        #endregion

        #region 普通显示逻辑

        /// <summary>挂载独立离线浏览视口，保留未接入时的静态布局。</summary>
        private void InitializeModelViewport()
        {
            // 1、浏览器独立持有本地显示模型，不读取区域或设备数据。
            var view = SettingsModelViewport.Create("ordinaryVtkRoi");
            if (view == null)
            {
                return;
            }

            // 2、只替换中间显示单元，右侧属性及禁用状态保持不变。
            viewportLayout.SuspendLayout();
            try
            {
                viewportLayout.Controls.Remove(viewportNotice);
                viewportNotice.Dispose();
                viewportLayout.Controls.Add(view, 0, 1);
                viewportTitle.Text = "独立离线模型浏览";
                modelInfo.Text = "普通模型浏览不参与区域处理。";
            }
            finally
            {
                viewportLayout.ResumeLayout(true);
            }
        }

        /// <summary>切换普通视口独占布局，恢复时保留原来的属性分组和滚动宿主。</summary>
        /// <param name="sender">工具栏显示开关。</param>
        /// <param name="e">显示状态变化事件。</param>
        private void OnViewOnlyChanged(object sender, EventArgs e)
        {
            roiLayout.SuspendLayout();
            try
            {
                // 1、只修改界面列宽与可见性，不重新创建视口或清空任何显示资料。
                bool expand = viewOnly.Checked;
                roiPropertyScroll.Visible = !expand;
                roiLayout.ColumnStyles[1].Width = expand ? 0F : 340F;
                roiViewport.Margin = expand ? new Padding(0, 4, 0, 4) : new Padding(0, 4, 8, 4);
                // 2、原有两个分组显示开关保持各自状态；不改变设备及区域命令的可用性。
            }
            finally
            {
                roiLayout.ResumeLayout(true);
            }
        }

        #region ROI 本地草稿编辑

        /// <summary>
        /// 将只读占位数值替换为深色数值输入，并把轴向标签替换为步进命令。
        /// 所有编辑仅更新本地草稿，不修改 VTK 场景、点云或设备状态。
        /// </summary>
        private void InitializeRoiDraftEditor()
        {
            _restoringDraft = true;
            try
            {
                // 1、尺寸使用非负范围；位置与旋转允许正负值；所有单位在标签中明确。
                ReplaceValueWithInput(dimensionsGroup, lengthValue, "length", 0m, 100000m, 0.1m, 3, 0m);
                ReplaceValueWithInput(dimensionsGroup, widthValue, "width", 0m, 100000m, 0.1m, 3, 0m);
                ReplaceValueWithInput(dimensionsGroup, heightValue, "height", 0m, 100000m, 0.1m, 3, 0m);
                ReplaceValueWithInput(positionGroup, centerXValue, "centerX", -100000m, 100000m, 0.1m, 3, 0m);
                ReplaceValueWithInput(positionGroup, centerYValue, "centerY", -100000m, 100000m, 0.1m, 3, 0m);
                ReplaceValueWithInput(positionGroup, centerZValue, "centerZ", -100000m, 100000m, 0.1m, 3, 0m);
                ReplaceValueWithInput(orientationGroup, rotationXValue, "rotationX", -360000m, 360000m, 0.1m, 3, 0m);
                ReplaceValueWithInput(orientationGroup, rotationYValue, "rotationY", -360000m, 360000m, 0.1m, 3, 0m);
                ReplaceValueWithInput(orientationGroup, rotationZValue, "rotationZ", -360000m, 360000m, 0.1m, 3, 0m);

                // 2、步长是本地交互设置，不代表当前设备或工件的实际精度。
                ReplaceValueWithInput(stepsGroup, translationStepValue, "translationStep", 0.001m, 10000m, 0.1m, 3, 1m);
                ReplaceValueWithInput(stepsGroup, rotationStepValue, "rotationStep", 0.001m, 3600m, 0.1m, 3, 1m);
                ReplaceValueWithInput(stepsGroup, stretchStepValue, "stretchStep", 0.001m, 10000m, 0.1m, 3, 1m);

                // 3、每个轴向的加减按钮只改变对应数值输入，不假装已操作三维包围盒。
                ReplaceAxisWithCommands(translationGroup, translationAxis0, "X", "move", "centerX", "translationStep", true, true);
                ReplaceAxisWithCommands(translationGroup, translationAxis1, "Y", "move", "centerY", "translationStep", true, true);
                ReplaceAxisWithCommands(translationGroup, translationAxis2, "Z", "move", "centerZ", "translationStep", true, true);
                ReplaceAxisWithCommands(rotationGroup, rotationAxis0, "RX", "rotate", "rotationX", "rotationStep", true, true);
                ReplaceAxisWithCommands(rotationGroup, rotationAxis1, "RY", "rotate", "rotationY", "rotationStep", true, true);
                ReplaceAxisWithCommands(rotationGroup, rotationAxis2, "RZ", "rotate", "rotationZ", "rotationStep", true, true);
                ReplaceAxisWithCommands(positiveStretchGroup, positiveStretchAxis0, "X", "stretch", "length", "stretchStep", false, true);
                ReplaceAxisWithCommands(positiveStretchGroup, positiveStretchAxis1, "Y", "stretch", "width", "stretchStep", false, true);
                ReplaceAxisWithCommands(positiveStretchGroup, positiveStretchAxis2, "Z", "stretch", "height", "stretchStep", false, true);
                ReplaceAxisWithCommands(negativeStretchGroup, negativeStretchAxis0, "X", "stretch", "length", "stretchStep", true, false);
                ReplaceAxisWithCommands(negativeStretchGroup, negativeStretchAxis1, "Y", "stretch", "width", "stretchStep", true, false);
                ReplaceAxisWithCommands(negativeStretchGroup, negativeStretchAxis2, "Z", "stretch", "height", "stretchStep", true, false);
            }
            finally
            {
                _restoringDraft = false;
            }
        }

        /// <summary>将旧只读标签替换为统一主题的 NumericUpDown 控件。</summary>
        /// <param name="parent">原属性分组。</param>
        /// <param name="oldControl">设计器创建的只读标签。</param>
        /// <param name="key">稳定草稿字段键。</param>
        /// <param name="minimum">允许的最小值。</param>
        /// <param name="maximum">允许的最大值。</param>
        /// <param name="increment">键盘及旋钮步进。</param>
        /// <param name="decimalPlaces">显示小数位数。</param>
        /// <param name="initialValue">本地草稿初始值。</param>
        private void ReplaceValueWithInput(TableLayoutPanel parent, Control oldControl, string key,
            decimal minimum, decimal maximum, decimal increment, int decimalPlaces, decimal initialValue)
        {
            TableLayoutPanelCellPosition cell = parent.GetCellPosition(oldControl);
            string name = oldControl.Name;
            parent.Controls.Remove(oldControl);
            oldControl.Dispose();

            var input = new NumberInput
            {
                Name = name,
                AccessibleName = name + " 本地草稿值",
                Dock = DockStyle.Fill,
                Minimum = minimum,
                Maximum = maximum,
                DecimalPlaces = decimalPlaces,
                Increment = increment,
                ThousandsSeparator = false,
                TextAlign = HorizontalAlignment.Right,
                Height = 28,
                Value = initialValue
            };
            input.ValueChanged += OnRoiDraftValueChanged;
            parent.Controls.Add(input, cell.Column, cell.Row);
            _draftInputs.Add(key, input);
        }

        /// <summary>将一个轴向静态标签替换为本地数值步进命令。</summary>
        /// <param name="parent">原调整分组。</param>
        /// <param name="oldControl">原轴向标签。</param>
        /// <param name="axis">显示轴名。</param>
        /// <param name="operation">move、rotate 或 stretch。</param>
        /// <param name="targetKey">被调整的本地草稿字段。</param>
        /// <param name="stepKey">使用的步长字段。</param>
        /// <param name="allowMinus">是否提供负向按钮。</param>
        /// <param name="allowPlus">是否提供正向按钮。</param>
        private void ReplaceAxisWithCommands(TableLayoutPanel parent, Control oldControl, string axis,
            string operation, string targetKey, string stepKey, bool allowMinus, bool allowPlus)
        {
            TableLayoutPanelCellPosition cell = parent.GetCellPosition(oldControl);
            parent.Controls.Remove(oldControl);
            oldControl.Dispose();

            var commands = new FlowLayoutPanel
            {
                Name = operation + axis + "Commands",
                Dock = DockStyle.Fill,
                AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink,
                WrapContents = false,
                FlowDirection = FlowDirection.LeftToRight,
                Margin = new Padding(2)
            };
            if (allowMinus)
                commands.Controls.Add(CreateAxisButton(operation, axis, targetKey, stepKey, -1, "−"));
            if (allowPlus)
                commands.Controls.Add(CreateAxisButton(operation, axis, targetKey, stepKey, 1, "+"));
            parent.Controls.Add(commands, cell.Column, cell.Row);
        }

        /// <summary>创建一个明确方向的本地数值调整按钮。</summary>
        private SecondaryButton CreateAxisButton(string operation, string axis, string targetKey,
            string stepKey, int direction, string caption)
        {
            string directionName = direction < 0 ? "负向" : "正向";
            var button = new SecondaryButton
            {
                Name = operation + axis + (direction < 0 ? "Minus" : "Plus"),
                Text = caption,
                AccessibleName = axis + directionName + "本地草稿调整",
                AutoSize = false,
                Width = 34,
                Height = 26,
                Margin = new Padding(1)
            };
            button.Click += (sender, args) => ApplyDraftStep(targetKey, stepKey, direction);
            return button;
        }

        /// <summary>按当前步长调整单个数值，并保持尺寸字段非负。</summary>
        /// <param name="targetKey">被调整的草稿字段。</param>
        /// <param name="stepKey">对应步长字段。</param>
        /// <param name="direction">正向或负向。</param>
        private void ApplyDraftStep(string targetKey, string stepKey, int direction)
        {
            NumberInput target = _draftInputs[targetKey];
            decimal step = _draftInputs[stepKey].Value;
            decimal next = target.Value + step * direction;
            if (next < target.Minimum) next = target.Minimum;
            if (next > target.Maximum) next = target.Maximum;
            target.Value = next;
            roiStatus.Text = "本地 ROI 草稿已调整；未连接点云，尚未应用到三维模型。";
        }

        /// <summary>数值发生变化后标记草稿状态，不触发模型或设备操作。</summary>
        private void OnRoiDraftValueChanged(object sender, EventArgs e)
        {
            if (_restoringDraft) return;
            roiStatus.Text = "本地 ROI 草稿已修改；当前未关联点云，数值不会改变三维模型。";
        }

        /// <summary>将当前本地草稿组织成版本化 JSON；不写入工程或设备配置。</summary>
        private JObject CreateRoiDraftDocument()
        {
            return new JObject
            {
                ["schemaVersion"] = 1,
                ["mode"] = "AABB",
                ["units"] = new JObject { ["length"] = "mm", ["angle"] = "deg" },
                ["size"] = new JObject
                {
                    ["length"] = JToken.FromObject(_draftInputs["length"].Value),
                    ["width"] = JToken.FromObject(_draftInputs["width"].Value),
                    ["height"] = JToken.FromObject(_draftInputs["height"].Value)
                },
                ["center"] = new JObject
                {
                    ["x"] = JToken.FromObject(_draftInputs["centerX"].Value),
                    ["y"] = JToken.FromObject(_draftInputs["centerY"].Value),
                    ["z"] = JToken.FromObject(_draftInputs["centerZ"].Value)
                },
                ["rotation"] = new JObject
                {
                    ["rx"] = JToken.FromObject(_draftInputs["rotationX"].Value),
                    ["ry"] = JToken.FromObject(_draftInputs["rotationY"].Value),
                    ["rz"] = JToken.FromObject(_draftInputs["rotationZ"].Value)
                },
                ["steps"] = new JObject
                {
                    ["translation"] = JToken.FromObject(_draftInputs["translationStep"].Value),
                    ["rotation"] = JToken.FromObject(_draftInputs["rotationStep"].Value),
                    ["stretch"] = JToken.FromObject(_draftInputs["stretchStep"].Value)
                }
            };
        }

        /// <summary>将版本化 ROI JSON 写入用户指定的本地文件。</summary>
        /// <param name="path">目标 JSON 文件路径。</param>
        /// <returns>写入成功返回 true；失败保留当前草稿并返回 false。</returns>
        internal bool SaveDraftToFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                File.WriteAllText(path, CreateRoiDraftDocument().ToString(Formatting.Indented), new UTF8Encoding(false));
                roiStatus.Text = "本地 ROI 草稿已保存；未应用到三维模型。";
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is System.Security.SecurityException)
            {
                roiStatus.Text = "保存本地 ROI 草稿失败：" + ex.Message;
                return false;
            }
        }

        /// <summary>读取并校验本地 ROI JSON，完整验证通过后才整体更新输入控件。</summary>
        /// <param name="path">来源 JSON 文件路径。</param>
        /// <returns>读取成功返回 true；失败不改变任何现有输入。</returns>
        internal bool LoadDraftFromFile(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return false;
            try
            {
                var info = new FileInfo(path);
                if (!info.Exists || info.Length <= 0 || info.Length > 64 * 1024)
                    throw new InvalidDataException("ROI 配置文件不存在、为空或超过 64 KB。");

                JObject root = JObject.Parse(File.ReadAllText(path, Encoding.UTF8));
                if (root["schemaVersion"] == null || root["schemaVersion"].Type != JTokenType.Integer ||
                    root["schemaVersion"].Value<int>() != 1 || root["mode"] == null ||
                    root["mode"].Type != JTokenType.String || (string)root["mode"] != "AABB")
                    throw new InvalidDataException("不支持的 ROI 配置版本或模式。");

                // 1、单位是几何数值解释的一部分；禁止把英寸、米等单位误当毫米导入。
                JObject units = root["units"] as JObject;
                if (units == null || units["length"] == null || units["length"].Type != JTokenType.String ||
                    units["angle"] == null || units["angle"].Type != JTokenType.String ||
                    !string.Equals((string)units["length"], "mm", StringComparison.Ordinal) ||
                    !string.Equals((string)units["angle"], "deg", StringComparison.Ordinal))
                    throw new InvalidDataException("ROI 配置单位必须明确为 mm 和 deg。");

                JObject size = root["size"] as JObject;
                JObject center = root["center"] as JObject;
                JObject rotation = root["rotation"] as JObject;
                JObject steps = root["steps"] as JObject;
                if (size == null || center == null || rotation == null || steps == null)
                    throw new InvalidDataException("ROI 配置缺少 size、center、rotation 或 steps。");

                // 1、先把所有字段解析到临时集合；任何一个字段非法都不污染当前编辑值。
                var values = new Dictionary<string, decimal>(StringComparer.Ordinal)
                {
                    ["length"] = ReadDraftNumber(size, "length", 0m, 100000m),
                    ["width"] = ReadDraftNumber(size, "width", 0m, 100000m),
                    ["height"] = ReadDraftNumber(size, "height", 0m, 100000m),
                    ["centerX"] = ReadDraftNumber(center, "x", -100000m, 100000m),
                    ["centerY"] = ReadDraftNumber(center, "y", -100000m, 100000m),
                    ["centerZ"] = ReadDraftNumber(center, "z", -100000m, 100000m),
                    ["rotationX"] = ReadDraftNumber(rotation, "rx", -360000m, 360000m),
                    ["rotationY"] = ReadDraftNumber(rotation, "ry", -360000m, 360000m),
                    ["rotationZ"] = ReadDraftNumber(rotation, "rz", -360000m, 360000m),
                    ["translationStep"] = ReadDraftNumber(steps, "translation", 0.001m, 10000m),
                    ["rotationStep"] = ReadDraftNumber(steps, "rotation", 0.001m, 3600m),
                    ["stretchStep"] = ReadDraftNumber(steps, "stretch", 0.001m, 10000m)
                };

                // 2、全部校验通过后一次性更新，避免出现半份 ROI 草稿。
                _restoringDraft = true;
                try
                {
                    foreach (var pair in values) _draftInputs[pair.Key].Value = pair.Value;
                }
                finally { _restoringDraft = false; }
                roiStatus.Text = "本地 ROI 草稿已导入；未应用到三维模型。";
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is InvalidDataException || ex is JsonException ||
                ex is System.Security.SecurityException || ex is OverflowException)
            {
                roiStatus.Text = "导入 ROI 配置失败：" + ex.Message + "；原草稿保持不变。";
                return false;
            }
        }

        /// <summary>读取 JSON 数值并检查字段类型、有限范围与目标控件约束。</summary>
        private static decimal ReadDraftNumber(JObject parent, string key, decimal minimum, decimal maximum)
        {
            JToken token = parent[key];
            if (token == null || (token.Type != JTokenType.Integer && token.Type != JTokenType.Float))
                throw new InvalidDataException("ROI 数值字段缺失或类型错误：" + key);
            decimal value = token.Value<decimal>();
            if (value < minimum || value > maximum)
                throw new InvalidDataException("ROI 数值超出允许范围：" + key);
            return value;
        }

        /// <summary>重置本地草稿数值与步长，不清空点云或操作任何设备。</summary>
        private void ResetRoiDraft()
        {
            _restoringDraft = true;
            try
            {
                foreach (var pair in _draftInputs)
                    pair.Value.Value = pair.Key.EndsWith("Step", StringComparison.Ordinal) ? 1m : 0m;
            }
            finally { _restoringDraft = false; }
            roiStatus.Text = "本地 ROI 草稿已重置；当前没有点云或三维区域可供应用。";
        }

        /// <summary>显示保存对话框；仅保存本地 ROI 参数草稿。</summary>
        private void SaveRoiDraftWithDialog()
        {
            using (var dialog = new SaveFileDialog
            {
                Filter = "ROI 配置 JSON (*.json)|*.json",
                DefaultExt = "json",
                AddExtension = true,
                FileName = "roi-config.json",
                OverwritePrompt = true
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) SaveDraftToFile(dialog.FileName);
            }
        }

        /// <summary>显示导入对话框；只读取受限的本地 ROI JSON 文件。</summary>
        private void LoadRoiDraftWithDialog()
        {
            using (var dialog = new OpenFileDialog
            {
                Filter = "ROI 配置 JSON (*.json)|*.json",
                CheckFileExists = true,
                Multiselect = false,
                RestoreDirectory = true
            })
            {
                if (dialog.ShowDialog(this) == DialogResult.OK) LoadDraftFromFile(dialog.FileName);
            }
        }

        #endregion

        /// <summary>在属性区顶部加入两个独立的分组显示开关。</summary>
        private void InitializeDisplayOptions()
        {
            var header = new TableLayoutPanel
            {
                Name = "roiDisplayOptions", Dock = DockStyle.Top, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, RowCount = 3
            };
            header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            for (int i = 0; i < 3; i++) header.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            _showProperties = CreateDisplayOption("showProperties", "展开属性信息");
            _showAdjustments = CreateDisplayOption("showAdjustments", "展开调整区域");

            // 保留原有提示，将开关放入同一布局单元，不增加右栏固定宽度。
            propertyStack.SuspendLayout();
            try
            {
                propertyStack.Controls.Remove(propertyHint);
                header.Controls.Add(propertyHint, 0, 0);
                header.Controls.Add(_showProperties, 0, 1);
                header.Controls.Add(_showAdjustments, 0, 2);
                propertyStack.Controls.Add(header, 0, 0);
            }
            finally { propertyStack.ResumeLayout(true); }
            _showProperties.CheckedChanged += OnDisplayOptionsChanged;
            _showAdjustments.CheckedChanged += OnDisplayOptionsChanged;
        }

        /// <summary>建立原生键盘可访问的普通界面显示开关。</summary>
        /// <param name="name">控件唯一名称。</param>
        /// <param name="caption">显示文字。</param>
        /// <returns>默认展开的普通复选框。</returns>
        private static CheckBox CreateDisplayOption(string name, string caption)
        {
            return new CheckBox
            {
                Name = name, Text = caption, AccessibleName = caption, Checked = true,
                AutoSize = true, Dock = DockStyle.Fill, Font = FireflyTheme.UiFont,
                ForeColor = FireflyTheme.Text, Margin = new Padding(4)
            };
        }

        /// <summary>根据两个显示开关更新右栏可见性，保留其他区域和数据原状。</summary>
        /// <param name="sender">发生变化的显示开关。</param>
        /// <param name="e">显示变化事件。</param>
        private void OnDisplayOptionsChanged(object sender, EventArgs e)
        {
            propertyStack.SuspendLayout();
            try
            {
                // 属性与调整区域独立，隐藏只影响布局，不清空显示值。
                dimensionsGroup.Visible = positionGroup.Visible = orientationGroup.Visible = _showProperties.Checked;
                stepsGroup.Visible = translationGroup.Visible = rotationGroup.Visible =
                    positiveStretchGroup.Visible = negativeStretchGroup.Visible = _showAdjustments.Checked;
            }
            finally { propertyStack.ResumeLayout(true); }
        }

        #endregion
    }
}
