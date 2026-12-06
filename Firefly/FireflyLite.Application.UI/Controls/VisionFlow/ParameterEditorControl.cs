using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Vision.Operators;
using FireflyLite.Vision.Workflow;

namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    /// <summary>
    /// 通用算子参数编辑控件。固定表头和滚动区域由设计器维护，参数行根据元数据动态生成。
    /// 只读写独立草稿，不修改工程，不执行算子。
    /// </summary>
    [ToolboxItem(true)]
    public sealed partial class ParameterEditorControl : UserControl, IOperatorParameterEditor
    {
        #region 字段与属性

        /// <summary>当前参数草稿；未绑定时仅显示空白提示。</summary>
        private OperatorEditDraft _draft;

        /// <summary>稳定参数键到实际输入控件的索引。</summary>
        private readonly Dictionary<string, Control> _editors = new Dictionary<string, Control>(StringComparer.Ordinal);

        /// <summary>正在从草稿刷新界面时禁止将控件变化回写到草稿。</summary>
        private bool _refreshing;

        /// <summary>用户编辑草稿后通知宿主更新应用按钮与校验提示。</summary>
        public event EventHandler DraftChanged;

        #endregion

        #region 构造函数

        /// <summary>创建可在 WinForms 设计器中独立使用的空白参数控件。</summary>
        public ParameterEditorControl()
        {
            InitializeComponent();
            Font = FireflyTheme.UiFont;
        }

        #endregion

        #region 公共方法

        /// <summary>绑定草稿并根据参数定义创建输入行。</summary>
        /// <param name="draft">待编辑草稿；null 表示清空参数区。</param>
        public void BindDraft(OperatorEditDraft draft)
        {
            // 1、先释放上一份动态控件；设计器创建的静态容器仍然保留。
            _refreshing = true;
            parameterRows.SuspendLayout();
            try
            {
                ClearRows();
                _draft = draft;
                // Visible 会受父窗口尚未显示的影响，不能将它作为业务判断依据。
                bool empty = draft == null || draft.Definition.Parameters.Count == 0;
                emptyLabel.Visible = empty;
                if (empty)
                {
                    return;
                }

                // 2、以稳定键建立控件索引，显示名称只用于界面。
                foreach (VisionParameterDefinition definition in draft.Definition.Parameters)
                {
                    AddParameterRow(definition);
                }

                // 3、在抑制回写的状态下显示草稿当前值。
                WriteValues();
            }
            finally
            {
                parameterRows.ResumeLayout(true);
                _refreshing = false;
            }
        }

        /// <summary>重新显示草稿值；用于恢复默认和取消未应用修改。</summary>
        public void RefreshValues()
        {
            _refreshing = true;
            try
            {
                WriteValues();
            }
            finally
            {
                _refreshing = false;
            }
        }

        #endregion

        #region 私有方法

        /// <summary>释放所有动态参数行并清空索引，避免反复切换节点积累控件。</summary>
        private void ClearRows()
        {
            while (parameterRows.Controls.Count > 0)
            {
                parameterRows.Controls[0].Dispose();
            }

            parameterRows.RowStyles.Clear();
            parameterRows.RowCount = 0;
            _editors.Clear();
        }

        /// <summary>生成单个参数的名称、输入控件及约束说明。</summary>
        /// <param name="definition">算子声明的参数定义。</param>
        private void AddParameterRow(VisionParameterDefinition definition)
        {
            // 1、所有数值以文本编辑，允许暂时为空或仅输入负号；应用时由统一规则校验。
            //    布尔参数使用复选框，避免将非法布尔文本提交给草稿。
            Control input;
            if (definition.Type == VisionParameterType.Boolean)
            {
                CheckBox check = new CheckBox { AutoSize = true, Text = "启用", ForeColor = FireflyTheme.Text };
                check.CheckedChanged += delegate { OnValueChanged(definition.Key); };
                input = check;
            }
            else if (definition.Type == VisionParameterType.Choice)
            {
                ComboBox combo = new ComboBox
                {
                    Dock = DockStyle.Fill,
                    DropDownStyle = ComboBoxStyle.DropDownList,
                    BackColor = FireflyTheme.PrimaryButton,
                    ForeColor = FireflyTheme.Text,
                    DisplayMember = nameof(VisionParameterChoice.Name)
                };
                foreach (VisionParameterChoice choice in definition.Choices)
                {
                    combo.Items.Add(choice);
                }
                combo.SelectedIndexChanged += delegate { OnValueChanged(definition.Key); };
                input = combo;
            }
            else
            {
                TextBox text = new TextBox
                {
                    Dock = DockStyle.Fill,
                    BackColor = FireflyTheme.PrimaryButton,
                    ForeColor = FireflyTheme.Text,
                    BorderStyle = BorderStyle.FixedSingle
                };
                text.TextChanged += delegate { OnValueChanged(definition.Key); };
                input = text;
            }

            // 2、数值范围和单位仅作为提示，实际校验不依赖界面显示文字。
            string constraint = definition.Unit;
            if (definition.Minimum.HasValue || definition.Maximum.HasValue)
            {
                constraint += " " + (definition.Minimum.HasValue ? definition.Minimum.Value.ToString("G", CultureInfo.InvariantCulture) : "不限") +
                    " ～ " + (definition.Maximum.HasValue ? definition.Maximum.Value.ToString("G", CultureInfo.InvariantCulture) : "不限");
            }

            Label name = new Label { Text = definition.Name, AutoSize = true, Anchor = AnchorStyles.Left };
            Label hint = new Label { Text = constraint.Trim(), AutoSize = true, Anchor = AnchorStyles.Left, ForeColor = FireflyTheme.MutedText };
            int row = parameterRows.RowCount;
            parameterRows.RowCount++;
            parameterRows.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            parameterRows.Controls.Add(name, 0, row);
            parameterRows.Controls.Add(input, 1, row);
            parameterRows.Controls.Add(hint, 2, row);
            _editors.Add(definition.Key, input);
        }

        /// <summary>将草稿当前值显示到已创建的输入控件。</summary>
        private void WriteValues()
        {
            if (_draft == null)
            {
                return;
            }

            var values = _draft.Values;
            foreach (var pair in _editors)
            {
                string value = values[pair.Key];
                CheckBox check = pair.Value as CheckBox;
                if (check != null)
                {
                    bool state;
                    check.Checked = bool.TryParse(value, out state) && state;
                }
                else if (pair.Value is ComboBox)
                {
                    // 通过稳定值定位选项，界面显示名称变化不影响工程参数。
                    ComboBox combo = (ComboBox)pair.Value;
                    combo.SelectedIndex = -1;
                    for (int i = 0; i < combo.Items.Count; i++)
                    {
                        if (((VisionParameterChoice)combo.Items[i]).Value == value)
                        {
                            combo.SelectedIndex = i;
                            break;
                        }
                    }
                }
                else
                {
                    pair.Value.Text = value ?? string.Empty;
                }
            }
        }

        /// <summary>将单项输入写入草稿，并通知宿主重新计算校验状态。</summary>
        /// <param name="key">发生变化的稳定参数键。</param>
        private void OnValueChanged(string key)
        {
            // 1、程序刷新时不回写，避免恢复默认或取消触发重复通知。
            if (_refreshing || _draft == null)
            {
                return;
            }

            // 2、保留原始文本；数值采用不变区域语言，界面明确提示使用小数点。
            Control input = _editors[key];
            CheckBox check = input as CheckBox;
            ComboBox combo = input as ComboBox;
            string value = check != null ? check.Checked.ToString() :
                combo != null ? (combo.SelectedItem as VisionParameterChoice)?.Value : input.Text;
            _draft.SetValue(key, value);
            DraftChanged?.Invoke(this, EventArgs.Empty);
        }

        #endregion
    }
}
