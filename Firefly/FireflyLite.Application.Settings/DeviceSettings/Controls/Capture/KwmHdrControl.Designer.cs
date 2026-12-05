using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class KwmHdrControl
    {
        private TableLayoutPanel _layout;
        private Label _status;
        private Label _activeCountLabel;
        private DarkComboBox _activeCount;
        private DataTableGrid _exposureGroups;
        private Label _footerHint;
        private DataGridViewTextBoxColumn _colGroup;
        private DataGridViewTextBoxColumn _colExposure;
        private DataGridViewTextBoxColumn _colBrightness;
        private DataGridViewTextBoxColumn _colStatus;

        private void InitializeComponent()
        {
            DataGridViewCellStyle altRow = new DataGridViewCellStyle();
            DataGridViewCellStyle header = new DataGridViewCellStyle();
            DataGridViewCellStyle cell = new DataGridViewCellStyle();
            this._layout = new TableLayoutPanel();
            this._status = new Label();
            this._activeCountLabel = new Label();
            this._activeCount = new DarkComboBox();
            this._exposureGroups = new DataTableGrid();
            this._colGroup = new DataGridViewTextBoxColumn();
            this._colExposure = new DataGridViewTextBoxColumn();
            this._colBrightness = new DataGridViewTextBoxColumn();
            this._colStatus = new DataGridViewTextBoxColumn();
            this._footerHint = new Label();
            this._layout.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._exposureGroups)).BeginInit();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.Controls.Add(this._status, 0, 0);
            this._layout.Controls.Add(this._activeCountLabel, 0, 1);
            this._layout.Controls.Add(this._activeCount, 0, 2);
            this._layout.Controls.Add(this._exposureGroups, 0, 3);
            this._layout.Controls.Add(this._footerHint, 0, 4);
            this._layout.Dock = DockStyle.Fill;
            this._layout.Name = "_layout";
            this._layout.RowCount = 5;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            // 
            // _status
            // 
            this._status.Dock = DockStyle.Fill;
            this._status.ForeColor = Color.FromArgb(160, 165, 180);
            this._status.Name = "_status";
            this._status.Text = "未启用 HDR 组";
            this._status.TextAlign = ContentAlignment.MiddleRight;
            // 
            // _activeCountLabel
            // 
            this._activeCountLabel.Dock = DockStyle.Fill;
            this._activeCountLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._activeCountLabel.Margin = new Padding(0, 2, 0, 0);
            this._activeCountLabel.Name = "_activeCountLabel";
            this._activeCountLabel.Text = "有效组数";
            this._activeCountLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _activeCount
            // 
            this._activeCount.Dock = DockStyle.Left;
            this._activeCount.Enabled = false;
            this._activeCount.Margin = new Padding(0, 2, 0, 4);
            this._activeCount.MinimumSize = new Size(160, 32);
            this._activeCount.Name = "_activeCount";
            this._activeCount.Width = 200;
            // 
            // _exposureGroups
            // 
            this._exposureGroups.AllowUserToAddRows = false;
            this._exposureGroups.AllowUserToResizeRows = false;
            altRow.BackColor = Color.FromArgb(48, 50, 78);
            altRow.ForeColor = Color.FromArgb(238, 238, 238);
            altRow.SelectionBackColor = Color.FromArgb(64, 120, 192);
            altRow.SelectionForeColor = Color.White;
            this._exposureGroups.AlternatingRowsDefaultCellStyle = altRow;
            this._exposureGroups.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill;
            this._exposureGroups.BackgroundColor = Color.FromArgb(42, 44, 70);
            this._exposureGroups.BorderStyle = BorderStyle.None;
            this._exposureGroups.CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal;
            this._exposureGroups.ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None;
            header.Alignment = DataGridViewContentAlignment.MiddleLeft;
            header.BackColor = Color.FromArgb(42, 44, 70);
            header.Font = new Font("Microsoft YaHei UI", 9F);
            header.ForeColor = Color.FromArgb(160, 165, 180);
            header.SelectionBackColor = Color.FromArgb(42, 44, 70);
            header.SelectionForeColor = Color.FromArgb(160, 165, 180);
            header.WrapMode = DataGridViewTriState.False;
            this._exposureGroups.ColumnHeadersDefaultCellStyle = header;
            this._exposureGroups.ColumnHeadersHeight = 28;
            this._exposureGroups.ColumnHeadersHeightSizeMode = DataGridViewColumnHeadersHeightSizeMode.DisableResizing;
            this._exposureGroups.Columns.AddRange(new DataGridViewColumn[] {
                this._colGroup,
                this._colExposure,
                this._colBrightness,
                this._colStatus});
            cell.Alignment = DataGridViewContentAlignment.MiddleLeft;
            cell.BackColor = Color.FromArgb(42, 44, 70);
            cell.Font = new Font("Microsoft YaHei UI", 9F);
            cell.ForeColor = Color.FromArgb(220, 227, 241);
            cell.Padding = new Padding(4, 2, 4, 2);
            cell.SelectionBackColor = Color.FromArgb(64, 120, 192);
            cell.SelectionForeColor = Color.White;
            cell.WrapMode = DataGridViewTriState.False;
            this._exposureGroups.DefaultCellStyle = cell;
            this._exposureGroups.Dock = DockStyle.Fill;
            this._exposureGroups.EnableHeadersVisualStyles = false;
            this._exposureGroups.Font = new Font("Microsoft YaHei UI", 9F);
            this._exposureGroups.GridColor = Color.FromArgb(70, 74, 100);
            this._exposureGroups.Margin = new Padding(0, 6, 0, 0);
            this._exposureGroups.MultiSelect = false;
            this._exposureGroups.Name = "_exposureGroups";
            this._exposureGroups.ReadOnly = true;
            this._exposureGroups.RowHeadersVisible = false;
            this._exposureGroups.RowTemplate.Height = 28;
            this._exposureGroups.ScrollBars = ScrollBars.None;
            this._exposureGroups.SelectionMode = DataGridViewSelectionMode.FullRowSelect;
            // 
            // columns
            // 
            this._colGroup.FillWeight = 60F;
            this._colGroup.HeaderText = "组别";
            this._colGroup.Name = "_colGroup";
            this._colGroup.ReadOnly = true;
            this._colExposure.HeaderText = "曝光 μs";
            this._colExposure.Name = "_colExposure";
            this._colExposure.ReadOnly = true;
            this._colBrightness.FillWeight = 80F;
            this._colBrightness.HeaderText = "亮度";
            this._colBrightness.Name = "_colBrightness";
            this._colBrightness.ReadOnly = true;
            this._colStatus.FillWeight = 90F;
            this._colStatus.HeaderText = "状态";
            this._colStatus.Name = "_colStatus";
            this._colStatus.ReadOnly = true;
            // 
            // _footerHint
            // 
            this._footerHint.Dock = DockStyle.Fill;
            this._footerHint.ForeColor = Color.FromArgb(160, 165, 180);
            this._footerHint.Margin = new Padding(0, 4, 0, 0);
            this._footerHint.Name = "_footerHint";
            this._footerHint.Text = "有效组数决定前几组是否启用，不执行设备操作。";
            this._footerHint.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // KwmHdrControl
            // 关闭 AutoSize：设计器里 Percent 列会把 PreferredWidth 算成 0，表面变成一条黑线。
            // 
            this.AutoScaleMode = AutoScaleMode.Font;
            this.BackColor = Color.FromArgb(42, 44, 70);
            this.Controls.Add(this._layout);
            this.ForeColor = Color.Gainsboro;
            this.MinimumSize = new Size(560, 220);
            this.Name = "KwmHdrControl";
            this.Size = new Size(600, 240);
            ((System.ComponentModel.ISupportInitialize)(this._exposureGroups)).EndInit();
            this._layout.ResumeLayout(false);
            this.ResumeLayout(false);
        }
    }
}
