using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    partial class PrimitiveDetailsControl
    {
        private System.ComponentModel.IContainer components = null;
        private TableLayoutPanel _layout;
        private ComboBox _mode;
        private Label _hint;
        private DataGridView _grid;
        private Button _apply;

        protected override void Dispose(bool disposing)
        {
            if (disposing && components != null) components.Dispose();
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._mode = new ComboBox();
            this._hint = new Label();
            this._grid = new DataGridView();
            this._apply = new Button();
            ((System.ComponentModel.ISupportInitialize)(this._grid)).BeginInit();
            this._layout.SuspendLayout();
            this.SuspendLayout();
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.RowCount = 4;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 54F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._layout.Dock = DockStyle.Fill;
            this._layout.Padding = new Padding(6);
            this._layout.Controls.Add(this._mode, 0, 0);
            this._layout.Controls.Add(this._hint, 0, 1);
            this._layout.Controls.Add(this._grid, 0, 2);
            this._layout.Controls.Add(this._apply, 0, 3);
            this._mode.Dock = DockStyle.Fill;
            this._mode.DropDownStyle = ComboBoxStyle.DropDownList;
            this._mode.Name = "_mode";
            this._mode.BackColor = Color.FromArgb(32, 43, 62);
            this._mode.ForeColor = Color.White;
            this._hint.Dock = DockStyle.Fill;
            this._hint.ForeColor = Color.FromArgb(210, 220, 230);
            this._grid.Dock = DockStyle.Fill;
            this._grid.Name = "_grid";
            this._grid.BackgroundColor = Color.FromArgb(32, 43, 62);
            this._grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
            this._grid.RowHeadersWidth = 36;
            this._grid.AllowUserToOrderColumns = false;
            this._grid.AllowUserToAddRows = false;
            this._grid.AllowUserToDeleteRows = false;
            this._grid.DefaultCellStyle.BackColor = Color.FromArgb(42, 44, 70);
            this._grid.DefaultCellStyle.ForeColor = Color.White;
            this._apply.Dock = DockStyle.Fill;
            this._apply.Name = "_apply";
            this._apply.Text = "应用";
            this._apply.FlatStyle = FlatStyle.Flat;
            this._apply.BackColor = Color.FromArgb(57, 101, 143);
            this._apply.ForeColor = Color.White;
            this._apply.UseVisualStyleBackColor = false;
            this.BackColor = Color.FromArgb(42, 44, 70);
            this.ForeColor = Color.White;
            this.AutoScaleMode = AutoScaleMode.Font;
            this.Controls.Add(this._layout);
            this.Name = "PrimitiveDetailsControl";
            this.Size = new Size(420, 340);
            ((System.ComponentModel.ISupportInitialize)(this._grid)).EndInit();
            this._layout.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
