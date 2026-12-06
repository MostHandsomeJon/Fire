using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    partial class ObjectListControl
    {
        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel _layout;
        private FlowLayoutPanel _tools;
        private ComboBox _type;
        private DetailListView _list;
        private ImageList _icons;
        private ColumnHeader _number;
        private ColumnHeader _name;
        private ColumnHeader _kind;
        private ColumnHeader _visible;
        private ColumnHeader _version;
        private Label _status;
        private Button _add;
        private Button _duplicate;
        private Button _remove;
        private Button _up;
        private Button _down;
        private Button _top;
        private Button _bottom;
        private Button _visibility;
        private Button _clear;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            if (disposing)
            {
                foreach (var icon in _ownedIcons) icon.Dispose();
                _ownedIcons.Clear();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this._layout = new TableLayoutPanel();
            this._tools = new FlowLayoutPanel();
            this._type = new ComboBox();
            this._list = new DetailListView();
            this._icons = new ImageList(this.components);
            this._number = new ColumnHeader();
            this._name = new ColumnHeader();
            this._kind = new ColumnHeader();
            this._visible = new ColumnHeader();
            this._version = new ColumnHeader();
            this._status = new Label();
            this._add = new Button();
            this._duplicate = new Button();
            this._remove = new Button();
            this._up = new Button();
            this._down = new Button();
            this._top = new Button();
            this._bottom = new Button();
            this._visibility = new Button();
            this._clear = new Button();
            this.SuspendLayout();
            this._layout.SuspendLayout();
            this._tools.SuspendLayout();
            this._layout.Dock = DockStyle.Fill;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.RowCount = 3;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 112F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 44F));
            this._layout.Controls.Add(this._tools, 0, 0);
            this._layout.Controls.Add(this._list, 0, 1);
            this._layout.Controls.Add(this._status, 0, 2);
            this._tools.Dock = DockStyle.Fill;
            this._tools.WrapContents = true;
            this._tools.AutoScroll = true;
            this._tools.Controls.Add(this._type);
            this._type.DropDownStyle = ComboBoxStyle.DropDownList;
            this._type.Width = 116;
            this._type.BackColor = Color.FromArgb(32,43,62);
            this._type.ForeColor = Color.White;
            this._add.Name = "_add";
            this._add.Text = "添加";
            this._add.AutoSize = true;
            this._add.FlatStyle = FlatStyle.Flat;
            this._add.BackColor = Color.FromArgb(50,53,82);
            this._add.ForeColor = Color.White;
            this._add.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._add);
            this._duplicate.Name = "_duplicate";
            this._duplicate.Text = "复制";
            this._duplicate.AutoSize = true;
            this._duplicate.FlatStyle = FlatStyle.Flat;
            this._duplicate.BackColor = Color.FromArgb(50,53,82);
            this._duplicate.ForeColor = Color.White;
            this._duplicate.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._duplicate);
            this._remove.Name = "_remove";
            this._remove.Text = "删除";
            this._remove.AutoSize = true;
            this._remove.FlatStyle = FlatStyle.Flat;
            this._remove.BackColor = Color.FromArgb(50,53,82);
            this._remove.ForeColor = Color.White;
            this._remove.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._remove);
            this._up.Name = "_up";
            this._up.Text = "上移";
            this._up.AutoSize = true;
            this._up.FlatStyle = FlatStyle.Flat;
            this._up.BackColor = Color.FromArgb(50,53,82);
            this._up.ForeColor = Color.White;
            this._up.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._up);
            this._down.Name = "_down";
            this._down.Text = "下移";
            this._down.AutoSize = true;
            this._down.FlatStyle = FlatStyle.Flat;
            this._down.BackColor = Color.FromArgb(50,53,82);
            this._down.ForeColor = Color.White;
            this._down.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._down);
            this._top.Name = "_top";
            this._top.Text = "置顶";
            this._top.AutoSize = true;
            this._top.FlatStyle = FlatStyle.Flat;
            this._top.BackColor = Color.FromArgb(50,53,82);
            this._top.ForeColor = Color.White;
            this._top.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._top);
            this._bottom.Name = "_bottom";
            this._bottom.Text = "置底";
            this._bottom.AutoSize = true;
            this._bottom.FlatStyle = FlatStyle.Flat;
            this._bottom.BackColor = Color.FromArgb(50,53,82);
            this._bottom.ForeColor = Color.White;
            this._bottom.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._bottom);
            this._visibility.Name = "_visibility";
            this._visibility.Text = "显示/隐藏";
            this._visibility.AutoSize = true;
            this._visibility.FlatStyle = FlatStyle.Flat;
            this._visibility.BackColor = Color.FromArgb(50,53,82);
            this._visibility.ForeColor = Color.White;
            this._visibility.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._visibility);
            this._clear.Name = "_clear";
            this._clear.Text = "取消选择";
            this._clear.AutoSize = true;
            this._clear.FlatStyle = FlatStyle.Flat;
            this._clear.BackColor = Color.FromArgb(50,53,82);
            this._clear.ForeColor = Color.White;
            this._clear.UseVisualStyleBackColor = false;
            this._tools.Controls.Add(this._clear);
            this._icons.ImageSize = new Size(18,18);
            this._icons.ColorDepth = ColorDepth.Depth32Bit;
            this._list.Dock = DockStyle.Fill;
            this._list.MultiSelect = false;
            this._list.LabelEdit = false;
            this._list.Sorting = SortOrder.None;
            this._list.HeaderStyle = ColumnHeaderStyle.Nonclickable;
            this._list.SmallImageList = this._icons;
            this._number.Text = "序号";
            this._number.Width = 58;
            this._name.Text = "对象名称";
            this._name.Width = 125;
            this._kind.Text = "类型";
            this._kind.Width = 66;
            this._visible.Text = "状态";
            this._visible.Width = 54;
            this._version.Text = "版本";
            this._version.Width = 54;
            this._list.Columns.AddRange(new[] { this._number, this._name, this._kind, this._visible, this._version });
            this._status.Dock = DockStyle.Fill;
            this._status.ForeColor = Color.FromArgb(213,222,232);
            this._status.Text = "对象数量：0";
            this.BackColor = Color.FromArgb(42,44,70);
            this.ForeColor = Color.White;
            this.AutoScaleMode = AutoScaleMode.Font;
            this.Controls.Add(this._layout);
            this.Name = "ObjectListControl";
            this.Size = new Size(390,500);
            this._tools.ResumeLayout(false);
            this._tools.PerformLayout();
            this._layout.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
