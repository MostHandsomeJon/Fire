using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    partial class ResourceHeaderControl
    {
        private System.ComponentModel.IContainer components = null;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }

            base.Dispose(disposing);
        }

        private Panel _card;
        private TableLayoutPanel _layout;
        private BodyLabel _keyCaption;
        private RoundedTextBox _resourceKey;
        private BodyLabel _pathCaption;
        private RoundedTextBox _resourcePath;
        private SecondaryButton _copyPathButton;

        private void InitializeComponent()
        {
            this._card = new Panel();
            this._layout = new TableLayoutPanel();
            this._keyCaption = new BodyLabel();
            this._resourceKey = new RoundedTextBox();
            this._pathCaption = new BodyLabel();
            this._resourcePath = new RoundedTextBox();
            this._copyPathButton = new SecondaryButton();
            this._card.SuspendLayout();
            this._layout.SuspendLayout();
            this.SuspendLayout();
            // 
            // _card
            // 
            this._card.BackColor = Color.FromArgb(42, 44, 70);
            this._card.BorderStyle = BorderStyle.FixedSingle;
            this._card.Controls.Add(this._layout);
            this._card.Dock = DockStyle.Fill;
            this._card.Location = new Point(0, 0);
            this._card.Margin = new Padding(0);
            this._card.Name = "_card";
            this._card.Padding = new Padding(10, 8, 10, 8);
            this._card.Size = new Size(640, 52);
            this._card.TabIndex = 0;
            // 
            // _layout
            // 
            this._layout.ColumnCount = 5;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 44F));
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 32F));
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 48F));
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 68F));
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72F));
            this._layout.Controls.Add(this._keyCaption, 0, 0);
            this._layout.Controls.Add(this._resourceKey, 1, 0);
            this._layout.Controls.Add(this._pathCaption, 2, 0);
            this._layout.Controls.Add(this._resourcePath, 3, 0);
            this._layout.Controls.Add(this._copyPathButton, 4, 0);
            this._layout.Dock = DockStyle.Fill;
            this._layout.Location = new Point(10, 8);
            this._layout.Margin = new Padding(0);
            this._layout.Name = "_layout";
            this._layout.RowCount = 1;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._layout.Size = new Size(618, 34);
            this._layout.TabIndex = 0;
            // 
            // _keyCaption
            // 
            this._keyCaption.Dock = DockStyle.Fill;
            this._keyCaption.BackColor = Color.Transparent;
            this._keyCaption.Font = new Font("Microsoft YaHei UI", 9F);
            this._keyCaption.ForeColor = Color.FromArgb(160, 165, 180);
            this._keyCaption.Margin = new Padding(0, 0, 4, 0);
            this._keyCaption.Name = "_keyCaption";
            this._keyCaption.TabIndex = 0;
            this._keyCaption.Text = "Key:";
            this._keyCaption.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _resourceKey
            // 
            this._resourceKey.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            this._resourceKey.Font = new Font("Microsoft YaHei UI", 9F);
            this._resourceKey.ForeColor = Color.FromArgb(238, 238, 238);
            this._resourceKey.Margin = new Padding(0, 1, 8, 1);
            this._resourceKey.MinimumSize = new Size(40, 32);
            this._resourceKey.Name = "_resourceKey";
            this._resourceKey.ReadOnly = true;
            this._resourceKey.Size = new Size(152, 32);
            this._resourceKey.TabIndex = 1;
            // 
            // _pathCaption
            // 
            this._pathCaption.Dock = DockStyle.Fill;
            this._pathCaption.BackColor = Color.Transparent;
            this._pathCaption.Font = new Font("Microsoft YaHei UI", 9F);
            this._pathCaption.ForeColor = Color.FromArgb(160, 165, 180);
            this._pathCaption.Margin = new Padding(0, 0, 4, 0);
            this._pathCaption.Name = "_pathCaption";
            this._pathCaption.TabIndex = 2;
            this._pathCaption.Text = "路径:";
            this._pathCaption.TextAlign = ContentAlignment.MiddleLeft;
            // 
            // _resourcePath
            // 
            this._resourcePath.Anchor = AnchorStyles.Left | AnchorStyles.Right;
            this._resourcePath.Font = new Font("Microsoft YaHei UI", 9F);
            this._resourcePath.ForeColor = Color.FromArgb(238, 238, 238);
            this._resourcePath.Margin = new Padding(0, 1, 8, 1);
            this._resourcePath.MinimumSize = new Size(80, 32);
            this._resourcePath.Name = "_resourcePath";
            this._resourcePath.ReadOnly = true;
            this._resourcePath.Size = new Size(308, 32);
            this._resourcePath.TabIndex = 3;
            // 
            // _copyPathButton
            // 
            this._copyPathButton.Anchor = AnchorStyles.None;
            this._copyPathButton.Cursor = Cursors.Hand;
            this._copyPathButton.FlatStyle = FlatStyle.Flat;
            this._copyPathButton.Font = new Font("Microsoft YaHei UI", 9F);
            this._copyPathButton.Margin = new Padding(0);
            this._copyPathButton.Name = "_copyPathButton";
            this._copyPathButton.Size = new Size(72, 32);
            this._copyPathButton.TabIndex = 4;
            this._copyPathButton.Text = "复制";
            this._copyPathButton.UseVisualStyleBackColor = false;
            // 
            // ResourceHeaderControl
            // 
            this.AutoScaleMode = AutoScaleMode.None;
            this.BackColor = Color.FromArgb(42, 44, 70);
            this.Controls.Add(this._card);
            this.ForeColor = Color.Gainsboro;
            this.MinimumSize = new Size(0, 52);
            this.Name = "ResourceHeaderControl";
            this.Padding = new Padding(0);
            this.Size = new Size(640, 52);
            this._card.ResumeLayout(false);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
