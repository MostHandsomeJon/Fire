namespace FireflyLite.Application.UI.Controls
{
    partial class PositionAndDimensionsControl
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.ToolTip _tips;
        private System.Windows.Forms.TableLayoutPanel _table;
        private System.Windows.Forms.Panel _titleBar;
        private ControlStyle.BodyLabel _titleLabel;
        private ControlStyle.MutedLabel _unitLabel;
        private ControlStyle.MutedLabel _positionHeader;
        private ControlStyle.MutedLabel _sizeHeader;
        private ControlStyle.BodyLabel _xLabel;
        private ControlStyle.BodyLabel _yLabel;
        private ControlStyle.BodyLabel _zLabel;
        private ControlStyle.DarkNumericUpDown _x;
        private ControlStyle.DarkNumericUpDown _y;
        private ControlStyle.DarkNumericUpDown _z;
        private ControlStyle.DarkNumericUpDown _width;
        private ControlStyle.DarkNumericUpDown _height;
        private ControlStyle.DarkNumericUpDown _depth;
        private System.Windows.Forms.Panel _side;
        private ControlStyle.FlatCheckBox _keepRatio;
        private AnchorSelector _anchor;
        private ControlStyle.BodyLabel _anchorCaption;
        private ControlStyle.MutedLabel _ratioLabel;
        private ControlStyle.SecondaryButton _resetButton;
        private System.Windows.Forms.Panel _separator;
        private System.Windows.Forms.Panel _actions;
        private ControlStyle.SecondaryButton _cancelButton;
        private ControlStyle.PrimaryButton _applyButton;

        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        private void InitializeComponent()
        {
            this.components = new System.ComponentModel.Container();
            this._tips = new System.Windows.Forms.ToolTip(this.components);
            this._table = new System.Windows.Forms.TableLayoutPanel();
            this._titleBar = new System.Windows.Forms.Panel();
            this._titleLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._unitLabel = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._positionHeader = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._sizeHeader = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._xLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._yLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._zLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._x = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._y = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._z = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._width = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._height = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._depth = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._side = new System.Windows.Forms.Panel();
            this._keepRatio = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._anchor = new FireflyLite.Application.UI.Controls.AnchorSelector();
            this._anchorCaption = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._ratioLabel = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._resetButton = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._separator = new System.Windows.Forms.Panel();
            this._actions = new System.Windows.Forms.Panel();
            this._cancelButton = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._applyButton = new FireflyLite.Application.UI.ControlStyle.PrimaryButton();
            this._table.SuspendLayout();
            this._titleBar.SuspendLayout();
            this._side.SuspendLayout();
            this._actions.SuspendLayout();
            this.SuspendLayout();
            // 
            // _table
            // 
            this._table.ColumnCount = 4;
            this._table.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 28F));
            this._table.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._table.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this._table.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Absolute, 84F));
            this._table.Controls.Add(this._titleBar, 0, 0);
            this._table.Controls.Add(this._positionHeader, 1, 1);
            this._table.Controls.Add(this._sizeHeader, 2, 1);
            this._table.Controls.Add(this._xLabel, 0, 2);
            this._table.Controls.Add(this._yLabel, 0, 3);
            this._table.Controls.Add(this._zLabel, 0, 4);
            this._table.Controls.Add(this._x, 1, 2);
            this._table.Controls.Add(this._y, 1, 3);
            this._table.Controls.Add(this._z, 1, 4);
            this._table.Controls.Add(this._width, 2, 2);
            this._table.Controls.Add(this._height, 2, 3);
            this._table.Controls.Add(this._depth, 2, 4);
            this._table.Controls.Add(this._side, 3, 1);
            this._table.Controls.Add(this._keepRatio, 0, 5);
            this._table.Controls.Add(this._ratioLabel, 2, 5);
            this._table.Controls.Add(this._resetButton, 3, 5);
            this._table.Controls.Add(this._separator, 0, 6);
            this._table.Controls.Add(this._actions, 0, 7);
            this._table.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._table.Dock = System.Windows.Forms.DockStyle.Fill;
            this._table.Location = new System.Drawing.Point(12, 12);
            this._table.Name = "_table";
            this._table.RowCount = 8;
            this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 28F));
            this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 24F));
            this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 33F));
            this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 33F));
            this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 33F));
            this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 32F));
            this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 8F));
            this._table.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 36F));
            this._table.Size = new System.Drawing.Size(356, 227);
            this._table.TabIndex = 0;
            this._table.SetColumnSpan(this._titleBar, 4);
            this._table.SetRowSpan(this._side, 4);
            this._table.SetColumnSpan(this._keepRatio, 2);
            this._table.SetColumnSpan(this._separator, 4);
            this._table.SetColumnSpan(this._actions, 4);
            // 
            // _titleBar
            // 
            this._titleBar.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._titleBar.Controls.Add(this._unitLabel);
            this._titleBar.Controls.Add(this._titleLabel);
            this._titleBar.Dock = System.Windows.Forms.DockStyle.Fill;
            this._titleBar.Location = new System.Drawing.Point(0, 0);
            this._titleBar.Margin = new System.Windows.Forms.Padding(0);
            this._titleBar.Name = "_titleBar";
            this._titleBar.Size = new System.Drawing.Size(356, 28);
            this._titleBar.TabIndex = 0;
            // 
            // _titleLabel
            // 
            this._titleLabel.AutoSize = true;
            this._titleLabel.Location = new System.Drawing.Point(0, 4);
            this._titleLabel.Name = "_titleLabel";
            this._titleLabel.Size = new System.Drawing.Size(68, 17);
            this._titleLabel.TabIndex = 0;
            this._titleLabel.Text = "位置与尺寸";
            // 
            // _unitLabel
            // 
            this._unitLabel.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._unitLabel.AutoSize = true;
            this._unitLabel.Location = new System.Drawing.Point(321, 4);
            this._unitLabel.Name = "_unitLabel";
            this._unitLabel.Size = new System.Drawing.Size(23, 17);
            this._unitLabel.TabIndex = 1;
            this._unitLabel.Text = "mm";
            // 
            // _positionHeader
            // 
            this._positionHeader.AutoSize = false;
            this._positionHeader.Dock = System.Windows.Forms.DockStyle.Fill;
            this._positionHeader.Location = new System.Drawing.Point(31, 28);
            this._positionHeader.Margin = new System.Windows.Forms.Padding(3, 0, 8, 0);
            this._positionHeader.Name = "_positionHeader";
            this._positionHeader.Size = new System.Drawing.Size(113, 24);
            this._positionHeader.TabIndex = 2;
            this._positionHeader.Text = "位置";
            this._positionHeader.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // _sizeHeader
            // 
            this._sizeHeader.AutoSize = false;
            this._sizeHeader.Dock = System.Windows.Forms.DockStyle.Fill;
            this._sizeHeader.Location = new System.Drawing.Point(155, 28);
            this._sizeHeader.Margin = new System.Windows.Forms.Padding(0, 0, 8, 0);
            this._sizeHeader.Name = "_sizeHeader";
            this._sizeHeader.Size = new System.Drawing.Size(109, 24);
            this._sizeHeader.TabIndex = 3;
            this._sizeHeader.Text = "尺寸";
            this._sizeHeader.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // _xLabel
            // 
            this._xLabel.AutoSize = false;
            this._xLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._xLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 5);
            this._xLabel.Name = "_xLabel";
            this._xLabel.Size = new System.Drawing.Size(28, 28);
            this._xLabel.TabIndex = 4;
            this._xLabel.Text = "X";
            this._xLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _yLabel
            // 
            this._yLabel.AutoSize = false;
            this._yLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._yLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 5);
            this._yLabel.Name = "_yLabel";
            this._yLabel.Size = new System.Drawing.Size(28, 28);
            this._yLabel.TabIndex = 5;
            this._yLabel.Text = "Y";
            this._yLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _zLabel
            // 
            this._zLabel.AutoSize = false;
            this._zLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._zLabel.Margin = new System.Windows.Forms.Padding(0, 0, 0, 5);
            this._zLabel.Name = "_zLabel";
            this._zLabel.Size = new System.Drawing.Size(28, 28);
            this._zLabel.TabIndex = 6;
            this._zLabel.Text = "Z";
            this._zLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _x
            // 
            this._x.DecimalPlaces = 3;
            this._x.Dock = System.Windows.Forms.DockStyle.Fill;
            this._x.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            this._x.Margin = new System.Windows.Forms.Padding(3, 0, 8, 5);
            this._x.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            this._x.Minimum = new decimal(new int[] { 100000, 0, 0, -2147483648 });
            this._x.Name = "_x";
            this._x.Size = new System.Drawing.Size(113, 28);
            this._x.TabIndex = 7;
            this._x.ValueChanged += new System.EventHandler(this.OnPositionValueChanged);
            this._x.CommitRequested += new System.EventHandler(this.OnCommitRequested);
            this._x.ValidityChanged += new System.EventHandler(this.OnValidityChanged);
            // 
            // _y
            // 
            this._y.DecimalPlaces = 3;
            this._y.Dock = System.Windows.Forms.DockStyle.Fill;
            this._y.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            this._y.Margin = new System.Windows.Forms.Padding(3, 0, 8, 5);
            this._y.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            this._y.Minimum = new decimal(new int[] { 100000, 0, 0, -2147483648 });
            this._y.Name = "_y";
            this._y.Size = new System.Drawing.Size(113, 28);
            this._y.TabIndex = 8;
            this._y.ValueChanged += new System.EventHandler(this.OnPositionValueChanged);
            this._y.CommitRequested += new System.EventHandler(this.OnCommitRequested);
            this._y.ValidityChanged += new System.EventHandler(this.OnValidityChanged);
            // 
            // _z
            // 
            this._z.DecimalPlaces = 3;
            this._z.Dock = System.Windows.Forms.DockStyle.Fill;
            this._z.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            this._z.Margin = new System.Windows.Forms.Padding(3, 0, 8, 5);
            this._z.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            this._z.Minimum = new decimal(new int[] { 100000, 0, 0, -2147483648 });
            this._z.Name = "_z";
            this._z.Size = new System.Drawing.Size(113, 28);
            this._z.TabIndex = 9;
            this._z.ValueChanged += new System.EventHandler(this.OnPositionValueChanged);
            this._z.CommitRequested += new System.EventHandler(this.OnCommitRequested);
            this._z.ValidityChanged += new System.EventHandler(this.OnValidityChanged);
            // 
            // _width
            // 
            this._width.DecimalPlaces = 3;
            this._width.Dock = System.Windows.Forms.DockStyle.Fill;
            this._width.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            this._width.Margin = new System.Windows.Forms.Padding(0, 0, 8, 5);
            this._width.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            this._width.Minimum = new decimal(new int[] { 1, 0, 0, 196608 });
            this._width.Name = "_width";
            this._width.Size = new System.Drawing.Size(109, 28);
            this._width.TabIndex = 10;
            this._width.ValueChanged += new System.EventHandler(this.OnSizeValueChanged);
            this._width.CommitRequested += new System.EventHandler(this.OnCommitRequested);
            this._width.ValidityChanged += new System.EventHandler(this.OnValidityChanged);
            // 
            // _height
            // 
            this._height.DecimalPlaces = 3;
            this._height.Dock = System.Windows.Forms.DockStyle.Fill;
            this._height.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            this._height.Margin = new System.Windows.Forms.Padding(0, 0, 8, 5);
            this._height.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            this._height.Minimum = new decimal(new int[] { 1, 0, 0, 196608 });
            this._height.Name = "_height";
            this._height.Size = new System.Drawing.Size(109, 28);
            this._height.TabIndex = 11;
            this._height.ValueChanged += new System.EventHandler(this.OnSizeValueChanged);
            this._height.CommitRequested += new System.EventHandler(this.OnCommitRequested);
            this._height.ValidityChanged += new System.EventHandler(this.OnValidityChanged);
            // 
            // _depth
            // 
            this._depth.DecimalPlaces = 3;
            this._depth.Dock = System.Windows.Forms.DockStyle.Fill;
            this._depth.Increment = new decimal(new int[] { 1, 0, 0, 65536 });
            this._depth.Margin = new System.Windows.Forms.Padding(0, 0, 8, 5);
            this._depth.Maximum = new decimal(new int[] { 100000, 0, 0, 0 });
            this._depth.Minimum = new decimal(new int[] { 0, 0, 0, 0 });
            this._depth.Name = "_depth";
            this._depth.Size = new System.Drawing.Size(109, 28);
            this._depth.TabIndex = 12;
            this._tips.SetToolTip(this._depth, "平面对象没有厚度时显示破折号，不能编辑。");
            this._depth.ValueChanged += new System.EventHandler(this.OnSizeValueChanged);
            this._depth.CommitRequested += new System.EventHandler(this.OnCommitRequested);
            this._depth.ValidityChanged += new System.EventHandler(this.OnValidityChanged);
            // 
            // _side
            // 
            this._side.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._side.Controls.Add(this._anchorCaption);
            this._side.Controls.Add(this._anchor);
            this._side.Dock = System.Windows.Forms.DockStyle.Fill;
            this._side.Location = new System.Drawing.Point(272, 28);
            this._side.Margin = new System.Windows.Forms.Padding(0);
            this._side.Name = "_side";
            this._side.Size = new System.Drawing.Size(84, 123);
            this._side.TabIndex = 13;
            // 
            // _anchor
            // 
            this._anchor.Location = new System.Drawing.Point(6, 24);
            this._anchor.Name = "_anchor";
            this._anchor.Size = new System.Drawing.Size(72, 72);
            this._anchor.TabIndex = 1;
            this._tips.SetToolTip(this._anchor, "切换定位点只改读数，不移动对象。改位置会移动对象；改尺寸时定位点不动。");
            this._anchor.AnchorChanged += new System.EventHandler(this.OnAnchorChanged);
            // 
            // _anchorCaption
            // 
            this._anchorCaption.AutoSize = false;
            this._anchorCaption.Location = new System.Drawing.Point(0, 98);
            this._anchorCaption.Name = "_anchorCaption";
            this._anchorCaption.Size = new System.Drawing.Size(84, 17);
            this._anchorCaption.TabIndex = 2;
            this._anchorCaption.Text = "左下";
            this._anchorCaption.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            // 
            // _keepRatio
            // 
            this._keepRatio.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._keepRatio.AutoSize = true;
            this._keepRatio.BackColor = System.Drawing.Color.Transparent;
            this._keepRatio.Cursor = System.Windows.Forms.Cursors.Hand;
            this._keepRatio.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this._keepRatio.Name = "_keepRatio";
            this._keepRatio.Padding = new System.Windows.Forms.Padding(0);
            this._keepRatio.TabIndex = 14;
            this._keepRatio.Text = "保持比例";
            this._tips.SetToolTip(this._keepRatio, "勾选后修改宽或高，另一边按勾选时的比例变化。圆和方形二维码由对象强制等宽高，不能取消。");
            this._keepRatio.CheckedChanged += new System.EventHandler(this.OnKeepRatioChanged);
            // 
            // _ratioLabel
            // 
            this._ratioLabel.AutoSize = false;
            this._ratioLabel.Dock = System.Windows.Forms.DockStyle.Fill;
            this._ratioLabel.Margin = new System.Windows.Forms.Padding(0, 4, 0, 0);
            this._ratioLabel.Name = "_ratioLabel";
            this._ratioLabel.Size = new System.Drawing.Size(98, 28);
            this._ratioLabel.TabIndex = 15;
            this._ratioLabel.Text = "宽高比：—";
            this._ratioLabel.TextAlign = System.Drawing.ContentAlignment.MiddleLeft;
            // 
            // _resetButton
            // 
            this._resetButton.Dock = System.Windows.Forms.DockStyle.Fill;
            this._resetButton.Location = new System.Drawing.Point(272, 151);
            this._resetButton.Margin = new System.Windows.Forms.Padding(0, 4, 0, 2);
            this._resetButton.Name = "_resetButton";
            this._resetButton.Size = new System.Drawing.Size(84, 26);
            this._resetButton.TabIndex = 16;
            this._resetButton.Text = "恢复比例";
            this._tips.SetToolTip(this._resetButton, "把宽高比恢复成上次应用时的比例：最后改的那一边不变，另一边跟着变。定位点不动。不是取消本次编辑。");
            this._resetButton.Click += new System.EventHandler(this.OnResetClick);
            // 
            // _separator
            // 
            this._separator.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._separator.Dock = System.Windows.Forms.DockStyle.Fill;
            this._separator.Location = new System.Drawing.Point(0, 183);
            this._separator.Margin = new System.Windows.Forms.Padding(0, 4, 0, 3);
            this._separator.Name = "_separator";
            this._separator.Size = new System.Drawing.Size(356, 1);
            this._separator.TabIndex = 17;
            // 
            // _actions
            // 
            this._actions.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._actions.Controls.Add(this._applyButton);
            this._actions.Controls.Add(this._cancelButton);
            this._actions.Dock = System.Windows.Forms.DockStyle.Fill;
            this._actions.Location = new System.Drawing.Point(0, 191);
            this._actions.Margin = new System.Windows.Forms.Padding(0);
            this._actions.Name = "_actions";
            this._actions.Size = new System.Drawing.Size(356, 36);
            this._actions.TabIndex = 18;
            // 
            // _cancelButton
            // 
            this._cancelButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._cancelButton.Location = new System.Drawing.Point(204, 4);
            this._cancelButton.Name = "_cancelButton";
            this._cancelButton.Size = new System.Drawing.Size(72, 28);
            this._cancelButton.TabIndex = 0;
            this._cancelButton.Text = "取消";
            this._tips.SetToolTip(this._cancelButton, "放弃尚未应用的位置和尺寸修改，恢复到上次提交的数值。");
            this._cancelButton.Click += new System.EventHandler(this.OnCancelClick);
            // 
            // _applyButton
            // 
            this._applyButton.Anchor = ((System.Windows.Forms.AnchorStyles)((System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right)));
            this._applyButton.Location = new System.Drawing.Point(284, 4);
            this._applyButton.Name = "_applyButton";
            this._applyButton.Size = new System.Drawing.Size(72, 28);
            this._applyButton.TabIndex = 1;
            this._applyButton.Text = "应用";
            this._applyButton.Click += new System.EventHandler(this.OnApplyClick);
            // 
            // PositionAndDimensionsControl
            // 
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.Controls.Add(this._table);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this.MinimumSize = new System.Drawing.Size(340, 247);
            this.Name = "PositionAndDimensionsControl";
            this.Padding = new System.Windows.Forms.Padding(12, 12, 20, 8);
            this.Size = new System.Drawing.Size(384, 247);
            this._table.ResumeLayout(false);
            this._titleBar.ResumeLayout(false);
            this._titleBar.PerformLayout();
            this._side.ResumeLayout(false);
            this._actions.ResumeLayout(false);
            this._table.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion
    }
}
