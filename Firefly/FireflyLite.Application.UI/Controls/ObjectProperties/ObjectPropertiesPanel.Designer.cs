namespace FireflyLite.Application.UI.Controls
{
    partial class ObjectPropertiesPanel
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.Panel _header;
        private FireflyLite.Application.UI.ControlStyle.BodyLabel _title;
        private System.Windows.Forms.Label _typeBadge;
        private FireflyLite.Application.UI.ControlStyle.PageTabControl _tabControl;
        private System.Windows.Forms.Label _offlineStatus;
        private System.Windows.Forms.TabPage _basicTab;
        private System.Windows.Forms.TabPage _transformTab;
        private System.Windows.Forms.TabPage _specificTab;
        private System.Windows.Forms.Button _specificCancel;
        private RectangleCornersControl _rectangleCorners;
        private ArcPropertiesControl _arcProperties;
        private PrimitiveDetailsControl _primitiveDetails;
        private TextPropertiesControl _textProperties;
        private BarcodePropertiesControl _barcodeProperties;
        private ImagePropertiesControl _imageProperties;
        private System.Windows.Forms.TabPage _hatchTab;
        private System.Windows.Forms.TabPage _projectionTab;
        private System.Windows.Forms.TabPage _laserTab;
        private System.Windows.Forms.Panel _basicCard;
        private System.Windows.Forms.TableLayoutPanel _basicBody;
        private FireflyLite.Application.UI.ControlStyle.BodyLabel _basicHeader;
        private FireflyLite.Application.UI.ControlStyle.MutedLabel _nameLabel;
        private FireflyLite.Application.UI.ControlStyle.InputTextBox _nameBox;
        private FireflyLite.Application.UI.ControlStyle.FlatCheckBox _showBox;
        private FireflyLite.Application.UI.ControlStyle.FlatCheckBox _simulateBox;
        private System.Windows.Forms.Button _basicApplyButton;
        private System.Windows.Forms.Button _basicCancelButton;
        private FireflyLite.Application.UI.Controls.PositionAndDimensionsControl _position;
        private FireflyLite.Application.UI.Controls.Hatch.HatchControl _hatch;
        private FireflyLite.Application.UI.Controls.ProjectionWrap.ProjectionWrapControl _projection;
        private FireflyLite.Application.UI.ControlStyle.MutedLabel _laserHint;

        protected override void Dispose(bool disposing)
        {
            if (disposing)
            {
                // 运行时移除的页签不由 TabControl 负责释放。
                foreach (var pair in _sectionTabs)
                {
                    if (pair.Value.Parent == null) pair.Value.Dispose();
                }
                if (components != null) components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        private void InitializeComponent()
        {
            this._offlineStatus = new System.Windows.Forms.Label();
            this._header = new System.Windows.Forms.Panel();
            this._title = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._typeBadge = new System.Windows.Forms.Label();
            this._tabControl = new FireflyLite.Application.UI.ControlStyle.PageTabControl();
            this._basicTab = new System.Windows.Forms.TabPage();
            this._transformTab = new System.Windows.Forms.TabPage();
            this._specificTab = new System.Windows.Forms.TabPage();
            this._specificCancel = new System.Windows.Forms.Button();
            this._rectangleCorners = new RectangleCornersControl();
            this._arcProperties = new ArcPropertiesControl();
            this._primitiveDetails = new PrimitiveDetailsControl();
            this._textProperties = new TextPropertiesControl();
            this._barcodeProperties = new BarcodePropertiesControl();
            this._imageProperties = new ImagePropertiesControl();
            this._hatchTab = new System.Windows.Forms.TabPage();
            this._projectionTab = new System.Windows.Forms.TabPage();
            this._laserTab = new System.Windows.Forms.TabPage();
            this._basicCard = new System.Windows.Forms.Panel();
            this._basicBody = new System.Windows.Forms.TableLayoutPanel();
            this._basicHeader = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._nameLabel = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._nameBox = new FireflyLite.Application.UI.ControlStyle.InputTextBox();
            this._showBox = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._simulateBox = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._basicApplyButton = new System.Windows.Forms.Button();
            this._basicCancelButton = new System.Windows.Forms.Button();
            this._position = new FireflyLite.Application.UI.Controls.PositionAndDimensionsControl();
            this._hatch = new FireflyLite.Application.UI.Controls.Hatch.HatchControl();
            this._projection = new FireflyLite.Application.UI.Controls.ProjectionWrap.ProjectionWrapControl();
            this._laserHint = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._header.SuspendLayout();
            this._tabControl.SuspendLayout();
            this._basicTab.SuspendLayout();
            this._transformTab.SuspendLayout();
            this._specificTab.SuspendLayout();
            this._hatchTab.SuspendLayout();
            this._projectionTab.SuspendLayout();
            this._laserTab.SuspendLayout();
            this._basicCard.SuspendLayout();
            this._basicBody.SuspendLayout();
            this.SuspendLayout();
            // 
            // _header
            // 
            this._header.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._header.Controls.Add(this._typeBadge);
            this._header.Controls.Add(this._title);
            this._header.Dock = System.Windows.Forms.DockStyle.Top;
            this._header.Location = new System.Drawing.Point(0, 0);
            this._header.Name = "_header";
            this._header.Size = new System.Drawing.Size(460, 42);
            this._header.TabIndex = 1;
            // 
            // _title
            // 
            // 标题固定在类型标签左侧，长名称只省略显示，不改变名称输入值。
            this._title.AutoSize = false;
            this._title.AutoEllipsis = true;
            this._title.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Left | System.Windows.Forms.AnchorStyles.Right;
            this._title.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            this._title.Font = new System.Drawing.Font("Microsoft YaHei UI", 10.5F, System.Drawing.FontStyle.Bold);
            this._title.Location = new System.Drawing.Point(12, 10);
            this._title.Name = "_title";
            this._title.Size = new System.Drawing.Size(344, 22);
            this._title.TabIndex = 0;
            this._title.Text = "点_7";
            // 
            // _typeBadge
            // 
            this._typeBadge.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._typeBadge.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(56)))), ((int)(((byte)(60)))), ((int)(((byte)(92)))));
            this._typeBadge.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(214)))), ((int)(((byte)(218)))), ((int)(((byte)(236)))));
            // 为多字类型名称预留宽度，右侧始终保留边距。
            this._typeBadge.Location = new System.Drawing.Point(368, 10);
            this._typeBadge.Name = "_typeBadge";
            this._typeBadge.Size = new System.Drawing.Size(80, 22);
            this._typeBadge.AutoEllipsis = true;
            this._typeBadge.TabIndex = 1;
            this._typeBadge.Text = "点";
            this._typeBadge.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // _tabControl
            // 
            this._tabControl.Controls.Add(this._basicTab);
            this._tabControl.Controls.Add(this._transformTab);
            this._tabControl.Controls.Add(this._specificTab);
            this._tabControl.Controls.Add(this._hatchTab);
            this._tabControl.Controls.Add(this._projectionTab);
            this._tabControl.Controls.Add(this._laserTab);
            this._tabControl.Dock = System.Windows.Forms.DockStyle.Fill;
            this._tabControl.ItemSize = new System.Drawing.Size(76, 28);
            this._tabControl.Location = new System.Drawing.Point(0, 42);
            this._tabControl.Name = "_tabControl";
            this._tabControl.SelectedIndex = 0;
            this._tabControl.Size = new System.Drawing.Size(460, 518);
            this._tabControl.TabIndex = 0;
            // 
            // _basicTab
            // 
            this._basicTab.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._basicTab.Controls.Add(this._basicCard);
            this._basicTab.Location = new System.Drawing.Point(4, 32);
            this._basicTab.Name = "_basicTab";
            this._basicTab.Padding = new System.Windows.Forms.Padding(12);
            this._basicTab.Size = new System.Drawing.Size(452, 482);
            this._basicTab.TabIndex = 0;
            this._basicTab.Text = "属性";
            // 
            // _transformTab
            // 
            this._transformTab.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._transformTab.Controls.Add(this._position);
            this._transformTab.Location = new System.Drawing.Point(4, 32);
            this._transformTab.Name = "_transformTab";
            this._transformTab.Padding = new System.Windows.Forms.Padding(8);
            this._transformTab.Size = new System.Drawing.Size(452, 482);
            this._transformTab.TabIndex = 1;
            this._transformTab.Text = "变换";
            // 
            // _specificTab
            //
            this._specificTab.BackColor = System.Drawing.Color.FromArgb(42, 44, 70);
            this._specificTab.AutoScroll = true;
            this._specificTab.Padding = new System.Windows.Forms.Padding(8);
            this._specificTab.Name = "_specificTab";
            this._specificTab.Text = "专属属性";
            this._specificTab.Controls.Add(this._imageProperties);
            this._specificTab.Controls.Add(this._barcodeProperties);
            this._specificTab.Controls.Add(this._textProperties);
            this._specificTab.Controls.Add(this._primitiveDetails);
            this._specificTab.Controls.Add(this._arcProperties);
            this._specificTab.Controls.Add(this._rectangleCorners);
            this._specificTab.Controls.Add(this._specificCancel);
            this._specificCancel.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._specificCancel.Height = 32;
            this._specificCancel.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._specificCancel.ForeColor = System.Drawing.Color.White;
            this._specificCancel.BackColor = System.Drawing.Color.FromArgb(50, 53, 82);
            this._specificCancel.Name = "_specificCancel";
            this._specificCancel.Text = "取消专属属性修改";
            this._specificCancel.UseVisualStyleBackColor = false;
            this._rectangleCorners.Dock = System.Windows.Forms.DockStyle.Top;
            this._rectangleCorners.Height = 280;
            this._rectangleCorners.Name = "_rectangleCorners";
            this._arcProperties.Dock = System.Windows.Forms.DockStyle.Top;
            this._arcProperties.Height = 210;
            this._arcProperties.Name = "_arcProperties";
            this._arcProperties.Visible = false;
            this._primitiveDetails.Dock = System.Windows.Forms.DockStyle.Top;
            this._primitiveDetails.Height = 340;
            this._primitiveDetails.Name = "_primitiveDetails";
            this._primitiveDetails.Visible = false;
            this._textProperties.Dock = System.Windows.Forms.DockStyle.Top;
            this._textProperties.Height = 440;
            this._textProperties.Name = "_textProperties";
            this._textProperties.Visible = false;
            this._barcodeProperties.Dock = System.Windows.Forms.DockStyle.Top;
            this._barcodeProperties.Height = 460;
            this._barcodeProperties.Name = "_barcodeProperties";
            this._barcodeProperties.Visible = false;
            this._imageProperties.Dock = System.Windows.Forms.DockStyle.Top;
            this._imageProperties.Height = 460;
            this._imageProperties.Name = "_imageProperties";
            this._imageProperties.Visible = false;
            //
            // _hatchTab
            // 
            this._hatchTab.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._hatchTab.Controls.Add(this._hatch);
            this._hatchTab.Location = new System.Drawing.Point(4, 32);
            this._hatchTab.Name = "_hatchTab";
            this._hatchTab.Size = new System.Drawing.Size(452, 482);
            this._hatchTab.TabIndex = 2;
            this._hatchTab.Text = "对象处理";
            // 
            // _projectionTab
            // 
            this._projectionTab.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._projectionTab.Controls.Add(this._projection);
            this._projectionTab.Location = new System.Drawing.Point(4, 32);
            this._projectionTab.Name = "_projectionTab";
            this._projectionTab.Size = new System.Drawing.Size(452, 482);
            this._projectionTab.TabIndex = 3;
            this._projectionTab.Text = "曲面贴合";
            // 
            // _laserTab
            // 
            this._laserTab.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._laserTab.Controls.Add(this._laserHint);
            this._laserTab.Location = new System.Drawing.Point(4, 32);
            this._laserTab.Name = "_laserTab";
            this._laserTab.Padding = new System.Windows.Forms.Padding(12);
            this._laserTab.Size = new System.Drawing.Size(452, 482);
            this._laserTab.TabIndex = 4;
            this._laserTab.Text = "激光参数";
            // 
            // _basicCard
            // 
            this._basicCard.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(50)))), ((int)(((byte)(53)))), ((int)(((byte)(82)))));
            this._basicCard.Controls.Add(this._basicBody);
            this._basicCard.Controls.Add(this._basicHeader);
            this._basicCard.Dock = System.Windows.Forms.DockStyle.Top;
            this._basicCard.Location = new System.Drawing.Point(12, 12);
            this._basicCard.Name = "_basicCard";
            this._basicCard.Size = new System.Drawing.Size(428, 180);
            this._basicCard.TabIndex = 0;
            // 
            // _basicHeader
            // 
            this._basicHeader.AutoSize = false;
            this._basicHeader.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(56)))), ((int)(((byte)(60)))), ((int)(((byte)(92)))));
            this._basicHeader.Dock = System.Windows.Forms.DockStyle.Top;
            this._basicHeader.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this._basicHeader.Location = new System.Drawing.Point(0, 0);
            this._basicHeader.Name = "_basicHeader";
            this._basicHeader.Padding = new System.Windows.Forms.Padding(12, 0, 0, 0);
            this._basicHeader.Size = new System.Drawing.Size(428, 34);
            this._basicHeader.TabIndex = 1;
            this._basicHeader.Text = "▾ 基本信息";
            this._basicHeader.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _basicBody
            // 
            this._basicBody.ColumnCount = 2;
            this._basicBody.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._basicBody.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._basicBody.Controls.Add(this._nameLabel, 0, 0);
            this._basicBody.Controls.Add(this._nameBox, 0, 1);
            this._basicBody.Controls.Add(this._showBox, 0, 2);
            this._basicBody.Controls.Add(this._simulateBox, 1, 2);
            this._basicBody.Controls.Add(this._basicApplyButton, 0, 3);
            this._basicBody.Controls.Add(this._basicCancelButton, 1, 3);
            this._basicBody.Dock = System.Windows.Forms.DockStyle.Fill;
            this._basicBody.Location = new System.Drawing.Point(0, 34);
            this._basicBody.Name = "_basicBody";
            this._basicBody.Padding = new System.Windows.Forms.Padding(12, 6, 12, 8);
            this._basicBody.RowCount = 4;
            this._basicBody.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 24F));
            this._basicBody.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 34F));
            this._basicBody.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 30F));
            this._basicBody.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._basicBody.Size = new System.Drawing.Size(428, 146);
            this._basicBody.TabIndex = 0;
            this._basicBody.SetColumnSpan(this._nameLabel, 2);
            this._basicBody.SetColumnSpan(this._nameBox, 2);
            // 
            // _nameLabel
            // 
            this._nameLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._nameLabel.AutoSize = true;
            this._nameLabel.Location = new System.Drawing.Point(12, 9);
            this._nameLabel.Margin = new System.Windows.Forms.Padding(0);
            this._nameLabel.Name = "_nameLabel";
            this._nameLabel.Size = new System.Drawing.Size(56, 17);
            this._nameLabel.TabIndex = 0;
            this._nameLabel.Text = "对象名称";
            // 
            // _nameBox
            // 
            this._nameBox.Dock = System.Windows.Forms.DockStyle.Fill;
            this._nameBox.Location = new System.Drawing.Point(12, 30);
            this._nameBox.Margin = new System.Windows.Forms.Padding(0, 2, 0, 4);
            this._nameBox.Name = "_nameBox";
            this._nameBox.Size = new System.Drawing.Size(404, 23);
            this._nameBox.TabIndex = 1;
            this._nameBox.Text = "点_7";
            // 
            // _showBox
            // 
            this._showBox.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._showBox.AutoSize = true;
            this._showBox.BackColor = System.Drawing.Color.Transparent;
            this._showBox.Checked = true;
            this._showBox.Cursor = System.Windows.Forms.Cursors.Hand;
            this._showBox.Margin = new System.Windows.Forms.Padding(0);
            this._showBox.Name = "_showBox";
            this._showBox.Padding = new System.Windows.Forms.Padding(0);
            this._showBox.TabIndex = 2;
            this._showBox.Text = "显示";
            // 
            // _simulateBox
            // 
            this._simulateBox.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._simulateBox.AutoSize = true;
            this._simulateBox.BackColor = System.Drawing.Color.Transparent;
            this._simulateBox.Checked = true;
            this._simulateBox.Cursor = System.Windows.Forms.Cursors.Hand;
            this._simulateBox.Margin = new System.Windows.Forms.Padding(0);
            this._simulateBox.Name = "_simulateBox";
            this._simulateBox.Padding = new System.Windows.Forms.Padding(0);
            this._simulateBox.TabIndex = 3;
            this._simulateBox.Text = "参与模拟演示";
            //
            // _basicApplyButton
            //
            this._basicApplyButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this._basicApplyButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._basicApplyButton.ForeColor = System.Drawing.Color.White;
            this._basicApplyButton.BackColor = System.Drawing.Color.FromArgb(57, 101, 143);
            this._basicApplyButton.Name = "_basicApplyButton";
            this._basicApplyButton.TabIndex = 4;
            this._basicApplyButton.Text = "应用";
            this._basicApplyButton.UseVisualStyleBackColor = false;
            //
            // _basicCancelButton
            //
            this._basicCancelButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this._basicCancelButton.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._basicCancelButton.ForeColor = System.Drawing.Color.White;
            this._basicCancelButton.BackColor = System.Drawing.Color.FromArgb(50, 53, 82);
            this._basicCancelButton.Name = "_basicCancelButton";
            this._basicCancelButton.TabIndex = 5;
            this._basicCancelButton.Text = "取消";
            this._basicCancelButton.UseVisualStyleBackColor = false;
            // 
            // _position
            // 
            this._position.Dock = System.Windows.Forms.DockStyle.Top;
            this._position.HasSize = false;
            this._position.Location = new System.Drawing.Point(8, 8);
            this._position.Name = "_position";
            this._position.Size = new System.Drawing.Size(436, 247);
            this._position.TabIndex = 0;
            // 
            // _hatch
            // 
            this._hatch.Dock = System.Windows.Forms.DockStyle.Fill;
            this._hatch.Location = new System.Drawing.Point(0, 0);
            this._hatch.Name = "_hatch";
            this._hatch.Size = new System.Drawing.Size(452, 482);
            this._hatch.TabIndex = 0;
            // 
            // _projection
            // 
            this._projection.Dock = System.Windows.Forms.DockStyle.Fill;
            this._projection.Location = new System.Drawing.Point(0, 0);
            this._projection.Name = "_projection";
            this._projection.Size = new System.Drawing.Size(452, 482);
            this._projection.TabIndex = 0;
            // 
            // _laserHint
            // 
            this._laserHint.AutoSize = true;
            this._laserHint.Location = new System.Drawing.Point(12, 12);
            this._laserHint.Name = "_laserHint";
            this._laserHint.Size = new System.Drawing.Size(128, 17);
            this._laserHint.TabIndex = 0;
            this._laserHint.Text = "激光参数面板待接入。";
            // 
            // ObjectPropertiesPanel
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._offlineStatus.Dock = System.Windows.Forms.DockStyle.Bottom;
            this._offlineStatus.Height = 48;
            this._offlineStatus.ForeColor = System.Drawing.Color.FromArgb(225, 182, 118);
            this._offlineStatus.BackColor = System.Drawing.Color.FromArgb(32, 43, 62);
            this._offlineStatus.Padding = new System.Windows.Forms.Padding(6);
            this._offlineStatus.Name = "_offlineStatus";
            this._offlineStatus.Visible = false;
            this.Controls.Add(this._tabControl);
            this.Controls.Add(this._offlineStatus);
            this.Controls.Add(this._header);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this.Name = "ObjectPropertiesPanel";
            this.Size = new System.Drawing.Size(460, 560);
            this._header.ResumeLayout(false);
            this._header.PerformLayout();
            this._tabControl.ResumeLayout(false);
            this._basicTab.ResumeLayout(false);
            this._transformTab.ResumeLayout(false);
            this._specificTab.ResumeLayout(false);
            this._hatchTab.ResumeLayout(false);
            this._projectionTab.ResumeLayout(false);
            this._laserTab.ResumeLayout(false);
            this._laserTab.PerformLayout();
            this._basicCard.ResumeLayout(false);
            this._basicBody.ResumeLayout(false);
            this._basicBody.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion
    }
}
