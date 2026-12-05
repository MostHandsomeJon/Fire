using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class GalvoCorrectionControl
    {
        private TableLayoutPanel _layout;
        private Label _pageTitle;
        private Panel _fileCard;
        private TableLayoutPanel _fileLayout;
        private Label _fileTitle;
        private Label _correctionPathLabel;
        private RoundedTextBox _correctionPath;
        private Label _footerHint;

        private void InitializeComponent()
        {
            this._layout = new System.Windows.Forms.TableLayoutPanel();
            this._pageTitle = new System.Windows.Forms.Label();
            this._fileCard = new System.Windows.Forms.Panel();
            this._fileLayout = new System.Windows.Forms.TableLayoutPanel();
            this._fileTitle = new System.Windows.Forms.Label();
            this._correctionPathLabel = new System.Windows.Forms.Label();
            this._correctionPath = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._footerHint = new System.Windows.Forms.Label();
            this._layout.SuspendLayout();
            this._fileCard.SuspendLayout();
            this._fileLayout.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.AutoSize = true;
            this._layout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._layout.Controls.Add(this._pageTitle, 0, 0);
            this._layout.Controls.Add(this._fileCard, 0, 1);
            this._layout.Controls.Add(this._footerHint, 0, 2);
            this._layout.Dock = System.Windows.Forms.DockStyle.Top;
            this._layout.Location = new System.Drawing.Point(0, 0);
            this._layout.Name = "_layout";
            this._layout.Padding = new System.Windows.Forms.Padding(0, 4, 0, 8);
            this._layout.RowCount = 3;
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 24F));
            this._layout.Size = new System.Drawing.Size(640, 160);
            this._layout.TabIndex = 0;
            // 
            // _pageTitle
            // 
            this._pageTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._pageTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 11F, System.Drawing.FontStyle.Bold);
            this._pageTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._pageTitle.Location = new System.Drawing.Point(11, 4);
            this._pageTitle.Name = "_pageTitle";
            this._pageTitle.Size = new System.Drawing.Size(618, 26);
            this._pageTitle.TabIndex = 0;
            this._pageTitle.Text = "振镜校正文件";
            this._pageTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _fileCard
            // 
            this._fileCard.AutoSize = true;
            this._fileCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._fileCard.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._fileCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._fileCard.Controls.Add(this._fileLayout);
            this._fileCard.Dock = System.Windows.Forms.DockStyle.Top;
            this._fileCard.Location = new System.Drawing.Point(8, 30);
            this._fileCard.Margin = new System.Windows.Forms.Padding(0, 0, 0, 8);
            this._fileCard.Name = "_fileCard";
            this._fileCard.Padding = new System.Windows.Forms.Padding(10, 8, 10, 8);
            this._fileCard.Size = new System.Drawing.Size(624, 90);
            this._fileCard.TabIndex = 1;
            // 
            // _fileLayout
            // 
            this._fileLayout.AutoSize = true;
            this._fileLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._fileLayout.ColumnCount = 1;
            this._fileLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._fileLayout.Controls.Add(this._fileTitle, 0, 0);
            this._fileLayout.Controls.Add(this._correctionPathLabel, 0, 1);
            this._fileLayout.Controls.Add(this._correctionPath, 0, 2);
            this._fileLayout.Dock = System.Windows.Forms.DockStyle.Top;
            this._fileLayout.Location = new System.Drawing.Point(10, 8);
            this._fileLayout.Name = "_fileLayout";
            this._fileLayout.RowCount = 3;
            this._fileLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 24F));
            this._fileLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 22F));
            this._fileLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._fileLayout.Size = new System.Drawing.Size(602, 72);
            this._fileLayout.TabIndex = 0;
            // 
            // _fileTitle
            // 
            this._fileTitle.AutoSize = true;
            this._fileTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._fileTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold);
            this._fileTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._fileTitle.Location = new System.Drawing.Point(0, 0);
            this._fileTitle.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this._fileTitle.Name = "_fileTitle";
            this._fileTitle.Size = new System.Drawing.Size(602, 20);
            this._fileTitle.TabIndex = 0;
            this._fileTitle.Text = "校正文件";
            this._fileTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _correctionPathLabel
            // 
            this._correctionPathLabel.AutoSize = true;
            this._correctionPathLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._correctionPathLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._correctionPathLabel.Location = new System.Drawing.Point(0, 28);
            this._correctionPathLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._correctionPathLabel.Name = "_correctionPathLabel";
            this._correctionPathLabel.Size = new System.Drawing.Size(594, 18);
            this._correctionPathLabel.TabIndex = 1;
            this._correctionPathLabel.Text = "完整路径";
            this._correctionPathLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _correctionPath
            // 
            this._correctionPath.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._correctionPath.Dock = System.Windows.Forms.DockStyle.Fill;
            this._correctionPath.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._correctionPath.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._correctionPath.Location = new System.Drawing.Point(0, 48);
            this._correctionPath.Margin = new System.Windows.Forms.Padding(0, 2, 0, 4);
            this._correctionPath.MinimumSize = new System.Drawing.Size(40, 32);
            this._correctionPath.Name = "_correctionPath";
            this._correctionPath.ReadOnly = true;
            this._correctionPath.Size = new System.Drawing.Size(602, 24);
            this._correctionPath.TabIndex = 2;
            // 
            // _footerHint
            // 
            this._footerHint.Dock = System.Windows.Forms.DockStyle.Fill;
            this._footerHint.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._footerHint.Location = new System.Drawing.Point(11, 128);
            this._footerHint.Name = "_footerHint";
            this._footerHint.Size = new System.Drawing.Size(618, 24);
            this._footerHint.TabIndex = 2;
            this._footerHint.Text = "COR 为二进制文件，此处仅展示完整路径。";
            this._footerHint.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // GalvoCorrectionControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(42)))), ((int)(((byte)(61)))));
            this.Controls.Add(this._layout);
            this.ForeColor = System.Drawing.Color.Gainsboro;
            this.Name = "GalvoCorrectionControl";
            this.Size = new System.Drawing.Size(640, 200);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this._fileCard.ResumeLayout(false);
            this._fileCard.PerformLayout();
            this._fileLayout.ResumeLayout(false);
            this._fileLayout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }
    }
}