using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class RvbHdrControl
    {
        private TableLayoutPanel _layout;
        private Label _title;
        private Label _status;
        private Label _extraExposureCountLabel;
        private DarkComboBox _extraExposureCount;
        private DataTableGrid _exposureGroups;
        private Label _footerHint;
        private DataGridViewTextBoxColumn _colGroup;
        private DataGridViewTextBoxColumn _colExposure;
        private DataGridViewTextBoxColumn _colGain;
        private DataGridViewTextBoxColumn _colScan;
        private DataGridViewTextBoxColumn _colBrightness;
        private DataGridViewTextBoxColumn _colStatus;

        private void InitializeComponent()
        {
            DataGridViewCellStyle altRow = new DataGridViewCellStyle();
            DataGridViewCellStyle header = new DataGridViewCellStyle();
            DataGridViewCellStyle cell = new DataGridViewCellStyle();
            this._layout = new TableLayoutPanel();
            this._title = new Label();
            this._status = new Label();
            this._extraExposureCountLabel = new Label();
            this._extraExposureCount = new DarkComboBox();
            this._exposureGroups = new DataTableGrid();
            this._colGroup = new DataGridViewTextBoxColumn();
            this._colExposure = new DataGridViewTextBoxColumn();
            this._colGain = new DataGridViewTextBoxColumn();
            this._colScan = new DataGridViewTextBoxColumn();
            this._colBrightness = new DataGridViewTextBoxColumn();
            this._colStatus = new DataGridViewTextBoxColumn();
            this._footerHint = new Label();
            this._layout.SuspendLayout();
            ((System.ComponentModel.ISupportInitialize)(this._exposureGroups)).BeginInit();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.ColumnCount = 2;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            this._layout.Controls.Add(this._title, 0, 0);
            this._layout.Controls.Add(this._status, 1, 0);
            this._layout.Controls.Add(this._extraExposureCountLabel, 0, 1);
            this._layout.Controls.Add(this._extraExposureCount, 0, 2);
            this._layout.Controls.Add(this._exposureGroups, 0, 3);
            this._layout.Controls.Add(this._footerHint, 0, 4);
            this._layout.Dock = DockStyle.Fill;
            this._layout.Name = "_layout";
            this._layout.Padding = new Padding(4, 0, 4, 0);
            this._layout.RowCount = 5;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 22F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 24F));
            // 
            // _title
            // 
            this._title.Dock = DockStyle.Fill;
            this._title.Font = new Font("Microsoft YaHei UI", 10F, FontStyle.Bold);
            this._title.ForeColor = Color.FromArgb(238, 238, 238);
            this._title.Name = "_title";
            this._title.Text = "HDR 参数";
            this._title.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _status
            // 
            this._status.AutoSize = true;
            this._status.Dock = DockStyle.Fill;
            this._status.ForeColor = Color.FromArgb(160, 165, 180);
            this._status.Name = "_status";
            this._status.Padding = new Padding(12, 0, 0, 0);
            this._status.Text = "未启用额外曝光";
            this._status.TextAlign = ContentAlignment.MiddleRight;
            // 
            // _extraExposureCountLabel
            // 
            this._layout.SetColumnSpan(this._extraExposureCountLabel, 2);
            this._extraExposureCountLabel.Dock = DockStyle.Fill;
            this._extraExposureCountLabel.ForeColor = Color.FromArgb(160, 165, 180);
            this._extraExposureCountLabel.Margin = new Padding(0, 4, 0, 0);
            this._extraExposureCountLabel.Name = "_extraExposureCountLabel";
            this._extraExposureCountLabel.Text = "额外曝光次数";
            this._extraExposureCountLabel.TextAlign = ContentAlignment.BottomLeft;
            // 
            // _extraExposureCount
            // 
            this._layout.SetColumnSpan(this._extraExposureCount, 2);
            this._extraExposureCount.Dock = DockStyle.Left;
            this._extraExposureCount.Enabled = false;
            this._extraExposureCount.Margin = new Padding(0, 2, 0, 4);
            this._extraExposureCount.MinimumSize = new Size(160, 32);
            this._extraExposureCount.Name = "_extraExposureCount";
            this._extraExposureCount.Width = 200;
            // 
            // _exposureGroups
            // 
            this._layout.SetColumnSpan(this._exposureGroups, 2);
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
                this._colGain,
                this._colScan,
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
            this._colExposure.FillWeight = 90F;
            this._colExposure.HeaderText = "曝光 ms";
            this._colExposure.Name = "_colExposure";
            this._colExposure.ReadOnly = true;
            this._colGain.FillWeight = 70F;
            this._colGain.HeaderText = "增益";
            this._colGain.Name = "_colGain";
            this._colGain.ReadOnly = true;
            this._colScan.FillWeight = 70F;
            this._colScan.HeaderText = "扫描";
            this._colScan.Name = "_colScan";
            this._colScan.ReadOnly = true;
            this._colBrightness.FillWeight = 70F;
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
            this._layout.SetColumnSpan(this._footerHint, 2);
            this._footerHint.Dock = DockStyle.Fill;
            this._footerHint.ForeColor = Color.FromArgb(160, 165, 180);
            this._footerHint.Margin = new Padding(0, 4, 0, 0);
            this._footerHint.Name = "_footerHint";
            this._footerHint.Text = "额外曝光次数决定前几组是否启用，不执行设备操作。";
            this._footerHint.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // RvbHdrControl
            // 关闭 AutoSize：设计器里 Percent 列会把宽度压成十几像素（截图里的竖条）。
            // 
            this.AutoScaleMode = AutoScaleMode.Font;
            this.BackColor = Color.FromArgb(42, 44, 70);
            this.Controls.Add(this._layout);
            this.ForeColor = Color.Gainsboro;
            this.MinimumSize = new Size(560, 240);
            this.Name = "RvbHdrControl";
            this.Padding = new Padding(8, 6, 8, 8);
            this.Size = new Size(620, 280);
            ((System.ComponentModel.ISupportInitialize)(this._exposureGroups)).EndInit();
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
