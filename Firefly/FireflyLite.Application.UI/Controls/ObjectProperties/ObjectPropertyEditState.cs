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

        private readonly Dictionary<Control, string[]> _values = new Dictionary<Control, string[]>();

        #endregion

        #region 公共方法

        /// <summary>读取指定专属编辑器当前输入；忽略提示及只读显示框。</summary>
        internal PropertyInputSnapshot(Control root)
        {
            Capture(root);
        }

        /// <summary>存在尚未接受的单元格编辑或输入差异时返回 true。</summary>
        internal bool IsChanged()
        {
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

        /// <summary>仅登记实际编辑器输入，保留禁用但有意义的配置。</summary>
        private void Capture(Control control)
        {
            if (control is DarkNumericUpDown || control is ComboBox ||
                control is CheckBox || control is DataGridView ||
                (control is TextBox box && !box.ReadOnly))
            {
                _values.Add(control, Read(control));
                return;
            }
            // 图片的动态子页及未选中的 TabPage 也必须在基线中；
            // 当前已挂载子页由递归读取，换资源另由引用差异检测。
            foreach (Control child in control.Controls) Capture(child);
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
