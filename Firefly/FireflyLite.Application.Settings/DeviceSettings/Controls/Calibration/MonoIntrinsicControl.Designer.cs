using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class MonoIntrinsicControl
    {
        private TableLayoutPanel _layout;
        private Label _pageTitle;
        private Panel _infoCard;
        private TableLayoutPanel _infoLayout;
        private Label _infoTitle;
        private Label _brandLabel;
        private RoundedTextBox _brand;
        private Label _cameraTypeLabel;
        private RoundedTextBox _cameraType;
        private Label _unitSectionTitle;
        private CameraIntrinsicUnitControl _mainUnit;

        private void InitializeComponent()
        {
            this._layout = new System.Windows.Forms.TableLayoutPanel();
            this._pageTitle = new System.Windows.Forms.Label();
            this._infoCard = new System.Windows.Forms.Panel();
            this._infoLayout = new System.Windows.Forms.TableLayoutPanel();
            this._infoTitle = new System.Windows.Forms.Label();
            this._brandLabel = new System.Windows.Forms.Label();
            this._cameraTypeLabel = new System.Windows.Forms.Label();
            this._brand = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._cameraType = new FireflyLite.Application.UI.ControlStyle.RoundedTextBox();
            this._unitSectionTitle = new System.Windows.Forms.Label();
            this._mainUnit = new FireflyLite.Application.Settings.DeviceSettings.CameraIntrinsicUnitControl();
            this._layout.SuspendLayout();
            this._infoCard.SuspendLayout();
            this._infoLayout.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.AutoSize = true;
            this._layout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._layout.Controls.Add(this._pageTitle, 0, 0);
            this._layout.Controls.Add(this._infoCard, 0, 1);
            this._layout.Controls.Add(this._unitSectionTitle, 0, 2);
            this._layout.Controls.Add(this._mainUnit, 0, 3);
            this._layout.Dock = System.Windows.Forms.DockStyle.Top;
            this._layout.Location = new System.Drawing.Point(0, 0);
            this._layout.Name = "_layout";
            this._layout.Padding = new System.Windows.Forms.Padding(0, 4, 0, 8);
            this._layout.RowCount = 4;
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.Size = new System.Drawing.Size(619, 782);
            this._layout.TabIndex = 0;
            // 
            // _pageTitle
            // 
            this._pageTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._pageTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 11F, System.Drawing.FontStyle.Bold);
            this._pageTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._pageTitle.Location = new System.Drawing.Point(11, 4);
            this._pageTitle.Name = "_pageTitle";
            this._pageTitle.Size = new System.Drawing.Size(597, 36);
            this._pageTitle.TabIndex = 0;
            this._pageTitle.Text = "内参标定";
            this._pageTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _infoCard
            // 
            this._infoCard.AutoSize = true;
            this._infoCard.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._infoCard.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._infoCard.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._infoCard.Controls.Add(this._infoLayout);
            this._infoCard.Dock = System.Windows.Forms.DockStyle.Top;
            this._infoCard.Location = new System.Drawing.Point(8, 40);
            this._infoCard.Margin = new System.Windows.Forms.Padding(0, 0, 0, 12);
            this._infoCard.Name = "_infoCard";
            this._infoCard.Padding = new System.Windows.Forms.Padding(12, 10, 12, 12);
            this._infoCard.Size = new System.Drawing.Size(603, 110);
            this._infoCard.TabIndex = 1;
            // 
            // _infoLayout
            // 
            this._infoLayout.AutoSize = true;
            this._infoLayout.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._infoLayout.ColumnCount = 2;
            this._infoLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._infoLayout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._infoLayout.Controls.Add(this._infoTitle, 0, 0);
            this._infoLayout.Controls.Add(this._brandLabel, 0, 1);
            this._infoLayout.Controls.Add(this._cameraTypeLabel, 1, 1);
            this._infoLayout.Controls.Add(this._brand, 0, 2);
            this._infoLayout.Controls.Add(this._cameraType, 1, 2);
            this._infoLayout.Dock = System.Windows.Forms.DockStyle.Top;
            this._infoLayout.Location = new System.Drawing.Point(12, 10);
            this._infoLayout.Name = "_infoLayout";
            this._infoLayout.RowCount = 3;
            this._infoLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._infoLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 22F));
            this._infoLayout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._infoLayout.Size = new System.Drawing.Size(577, 86);
            this._infoLayout.TabIndex = 0;
            // 
            // _infoTitle
            // 
            this._infoTitle.AutoSize = true;
            this._infoLayout.SetColumnSpan(this._infoTitle, 2);
            this._infoTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._infoTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold);
            this._infoTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._infoTitle.Location = new System.Drawing.Point(0, 0);
            this._infoTitle.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this._infoTitle.Name = "_infoTitle";
            this._infoTitle.Size = new System.Drawing.Size(577, 24);
            this._infoTitle.TabIndex = 0;
            this._infoTitle.Text = "基本信息";
            this._infoTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _brandLabel
            // 
            this._brandLabel.AutoSize = true;
            this._brandLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._brandLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._brandLabel.Location = new System.Drawing.Point(0, 32);
            this._brandLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._brandLabel.Name = "_brandLabel";
            this._brandLabel.Size = new System.Drawing.Size(280, 18);
            this._brandLabel.TabIndex = 1;
            this._brandLabel.Text = "品牌";
            this._brandLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _cameraTypeLabel
            // 
            this._cameraTypeLabel.AutoSize = true;
            this._cameraTypeLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._cameraTypeLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._cameraTypeLabel.Location = new System.Drawing.Point(288, 32);
            this._cameraTypeLabel.Margin = new System.Windows.Forms.Padding(0, 4, 8, 0);
            this._cameraTypeLabel.Name = "_cameraTypeLabel";
            this._cameraTypeLabel.Size = new System.Drawing.Size(281, 18);
            this._cameraTypeLabel.TabIndex = 2;
            this._cameraTypeLabel.Text = "类型";
            this._cameraTypeLabel.TextAlign = System.Drawing.ContentAlignment.BottomLeft;
            // 
            // _brand
            // 
            this._brand.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._brand.Dock = System.Windows.Forms.DockStyle.Fill;
            this._brand.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._brand.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._brand.Location = new System.Drawing.Point(0, 52);
            this._brand.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._brand.MinimumSize = new System.Drawing.Size(40, 32);
            this._brand.Name = "_brand";
            this._brand.ReadOnly = true;
            this._brand.Size = new System.Drawing.Size(280, 30);
            this._brand.TabIndex = 3;
            // 
            // _cameraType
            // 
            this._cameraType.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._cameraType.Dock = System.Windows.Forms.DockStyle.Fill;
            this._cameraType.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._cameraType.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._cameraType.Location = new System.Drawing.Point(288, 52);
            this._cameraType.Margin = new System.Windows.Forms.Padding(0, 2, 8, 4);
            this._cameraType.MinimumSize = new System.Drawing.Size(40, 32);
            this._cameraType.Name = "_cameraType";
            this._cameraType.ReadOnly = true;
            this._cameraType.Size = new System.Drawing.Size(281, 30);
            this._cameraType.TabIndex = 4;
            // 
            // _unitSectionTitle
            // 
            this._unitSectionTitle.AutoSize = true;
            this._unitSectionTitle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._unitSectionTitle.Font = new System.Drawing.Font("Microsoft YaHei UI", 10F, System.Drawing.FontStyle.Bold);
            this._unitSectionTitle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._unitSectionTitle.Location = new System.Drawing.Point(8, 162);
            this._unitSectionTitle.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this._unitSectionTitle.Name = "_unitSectionTitle";
            this._unitSectionTitle.Size = new System.Drawing.Size(603, 24);
            this._unitSectionTitle.TabIndex = 2;
            this._unitSectionTitle.Text = "主相机";
            this._unitSectionTitle.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _mainUnit
            // 
            this._mainUnit.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(42)))), ((int)(((byte)(61)))));
            this._mainUnit.Dock = System.Windows.Forms.DockStyle.Top;
            this._mainUnit.ForeColor = System.Drawing.Color.Gainsboro;
            this._mainUnit.Location = new System.Drawing.Point(11, 193);
            this._mainUnit.MinimumSize = new System.Drawing.Size(640, 400);
            this._mainUnit.Name = "_mainUnit";
            this._mainUnit.Size = new System.Drawing.Size(640, 578);
            this._mainUnit.TabIndex = 3;
            // 
            // MonoIntrinsicControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(8F, 15F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.AutoScroll = true;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(39)))), ((int)(((byte)(42)))), ((int)(((byte)(61)))));
            this.Controls.Add(this._layout);
            this.ForeColor = System.Drawing.Color.Gainsboro;
            this.Name = "MonoIntrinsicControl";
            this.Size = new System.Drawing.Size(619, 720);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this._infoCard.ResumeLayout(false);
            this._infoCard.PerformLayout();
            this._infoLayout.ResumeLayout(false);
            this._infoLayout.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();

        }
    }
}