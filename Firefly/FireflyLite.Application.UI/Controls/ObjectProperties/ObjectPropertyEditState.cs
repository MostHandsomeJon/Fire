using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>正式离线属性提交的分类通知；不包含可修改对象或派生显示结果。</summary>
    public sealed class ObjectPropertyCommittedEventArgs : EventArgs
    {
        /// <summary>提交前的独立对象版本。</summary>
        public ObjectVersionStamp Before { get; }
        /// <summary>提交后的独立对象版本。</summary>
        public ObjectVersionStamp After { get; }
        /// <summary>已提交的属性分组。</summary>
        public ObjectPropertySections Section { get; }
        /// <summary>集合操作记录。</summary>
        public ObjectCollectionChange Change { get; }
        /// <summary>构造不可变通知。</summary>
        internal ObjectPropertyCommittedEventArgs(ObjectVersionStamp before, ObjectVersionStamp after,
            ObjectPropertySections section, ObjectCollectionChange change)
        {
            Before = before;
            After = after;
            Section = section;
            Change = change;
        }
    }

    /// <summary>
    /// 捕获实际编辑输入，不触发校验、不结束编辑、不调用应用。
    /// 只用于保护未提交草稿；不是工程序列化或属性差异计算器。
    /// </summary>
    internal sealed class PropertyInputSnapshot
    {
        #region 字段

        /// <summary>快照所属的编辑器根控件；仅在所属 UI 线程读取。</summary>
        private readonly Control _root;

        /// <summary>建立基线时的输入控件身份及各自的值。</summary>
        private readonly Dictionary<Control, string[]> _values = new Dictionary<Control, string[]>();

        #endregion

        #region 公共方法

        /// <summary>读取指定专属编辑器当前输入；忽略提示及只读显示框。</summary>
        /// <param name="root">当前编辑器根控件。</param>
        internal PropertyInputSnapshot(Control root)
        {
            _root = root ?? throw new ArgumentNullException(nameof(root));

            // 按控件实例建立基线，不改变输入值、焦点或页签。
            foreach (Control input in EnumerateInputs(_root))
                _values.Add(input, Read(input));
        }

        /// <summary>检查当前输入结构和值是否仍与基线一致，不改变编辑状态。</summary>
        /// <returns>存在结构变化、未接受输入或值差异时返回 true。</returns>
        internal bool IsChanged()
        {
            // 1、动态页签可能移除、替换或新增输入。只检查旧字典会漏掉新输入；
            //    结构不一致时保守地保留待处理状态，直到宿主明确应用或放弃。
            if (_root.IsDisposed) return true;
            var current = new HashSet<Control>(EnumerateInputs(_root));
            if (current.Count != _values.Count || !_values.Keys.All(current.Contains))
                return true;

            // 2、结构一致后才比较原始输入。活动表格编辑和无效数字仍需保护。
            foreach (var pair in _values)
            {
                if (pair.Key.IsDisposed ||
                    (pair.Key is DataGridView grid && grid.IsCurrentCellInEditMode) ||
                    (pair.Key is DarkNumericUpDown number && number.HasInvalidText) ||
                    !pair.Value.SequenceEqual(Read(pair.Key), StringComparer.Ordinal))
                    return true;
            }
            return false;
        }

        #endregion

        #region 私有方法

        /// <summary>枚举当前挂载的实际输入控件，保留禁用但有意义的配置。</summary>
        /// <param name="control">递归读取的控件。</param>
        /// <returns>输入控件实例；不包含只读文本提示。</returns>
        private static IEnumerable<Control> EnumerateInputs(Control control)
        {
            // 自定义数字框作为整体读取，不重复登记内部文本框。
            if (control is DarkNumericUpDown || control is ComboBox ||
                control is CheckBox || control is DataGridView ||
                (control is TextBox box && !box.ReadOnly))
            {
                yield return control;
                yield break;
            }

            // 当前挂载的未选中页签同样参与检查，不因 Visible 或 Enabled 而忽略。
            foreach (Control child in control.Controls)
                foreach (Control input in EnumerateInputs(child))
                    yield return input;
        }

        /// <summary>按顺序读取表格和标量输入；不将文本转换为模型。</summary>
        private static string[] Read(Control control)
        {
            if (control is DarkNumericUpDown n) return new[] { n.Value.ToString(), n.Blank.ToString(), n.HasInvalidText.ToString() };
            if (control is ComboBox combo) return combo.DropDownStyle == ComboBoxStyle.DropDownList
                ? new[] { combo.SelectedIndex.ToString() } : new[] { combo.SelectedIndex.ToString(), combo.Text };
            if (control is CheckBox check) return new[] { check.CheckState.ToString() };
            if (control is DataGridView grid)
            {
                var values = new List<string> { grid.Columns.Count.ToString() };
                foreach (DataGridViewRow row in grid.Rows)
                {
                    if (row.IsNewRow) continue;
                    foreach (DataGridViewCell cell in row.Cells) values.Add(Convert.ToString(cell.Value));
                }
                return values.ToArray();
            }
            return new[] { control.Text };
        }

        #endregion
    }
}
