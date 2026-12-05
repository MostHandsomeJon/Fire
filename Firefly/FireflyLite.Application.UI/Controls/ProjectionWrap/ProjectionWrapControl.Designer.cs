using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls.ProjectionWrap
{
    partial class ProjectionWrapControl
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        private System.Windows.Forms.TableLayoutPanel _layout;
        private System.Windows.Forms.CheckBox _enabled;
        private ProjectionModeSelector _modeSelector;
        private System.Windows.Forms.CheckBox _wrapAlongY;
        private System.Windows.Forms.Panel _divider1;
        private MutedLabel _headerProjection;
        private System.Windows.Forms.CheckBox _removeNoIntersection;
        private BodyLabel _maxVerticalLineLabel;
        private DarkNumericUpDown _maxVerticalLine;
        private System.Windows.Forms.CheckBox _projectToLowerSurface;
        private BodyLabel _zLimitLabel;
        private DarkNumericUpDown _zLimit;
        private BodyLabel _diameterLabel;
        private DarkNumericUpDown _diameter;
        private BodyLabel _offsetLabel;
        private DarkNumericUpDown _offset;
        private System.Windows.Forms.Panel _divider2;
        private MutedLabel _headerReduce;
        private System.Windows.Forms.CheckBox _autoReduce;
        private BodyLabel _reduceToleranceLabel;
        private DarkNumericUpDown _reduceTolerance;
        private System.Windows.Forms.Panel _divider3;
        private MutedLabel _headerRotate;
        private System.Windows.Forms.CheckBox _rotateEnabled;
        private System.Windows.Forms.TableLayoutPanel _rotateGrid;
        private BodyLabel _rotateXLabel;
        private BodyLabel _rotateYLabel;
        private BodyLabel _rotateZLabel;
        private DarkNumericUpDown _rotateX;
        private DarkNumericUpDown _rotateY;
        private DarkNumericUpDown _rotateZ;
        private System.Windows.Forms.Panel _divider4;
        private System.Windows.Forms.TableLayoutPanel _footer;
        private MutedLabel _modeLabel;
        private MutedLabel _sdkLabel;
        private BodyLabel _status;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">如果应释放托管资源，为 true；否则为 false。</param>
        protected override void Dispose(bool disposing)
        {
            if (disposing && (components != null))
            {
                components.Dispose();
            }
            base.Dispose(disposing);
        }

        #region 组件设计器生成的代码

        /// <summary>
        /// 设计器支持所需的方法 - 不要修改
        /// 使用代码编辑器修改此方法的内容。
        /// </summary>
        private void InitializeComponent()
        {
            this._layout = new System.Windows.Forms.TableLayoutPanel();
            this._modeSelector = new FireflyLite.Application.UI.Controls.ProjectionWrap.ProjectionModeSelector();
            this._wrapAlongY = new System.Windows.Forms.CheckBox();
            this._divider1 = new System.Windows.Forms.Panel();
            this._headerProjection = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._removeNoIntersection = new System.Windows.Forms.CheckBox();
            this._maxVerticalLineLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._maxVerticalLine = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._projectToLowerSurface = new System.Windows.Forms.CheckBox();
            this._zLimitLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._zLimit = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._diameterLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._diameter = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._offsetLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._offset = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._divider2 = new System.Windows.Forms.Panel();
            this._headerReduce = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._autoReduce = new System.Windows.Forms.CheckBox();
            this._reduceToleranceLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._reduceTolerance = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._divider3 = new System.Windows.Forms.Panel();
            this._headerRotate = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._rotateEnabled = new System.Windows.Forms.CheckBox();
            this._rotateGrid = new System.Windows.Forms.TableLayoutPanel();
            this._rotateXLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._rotateYLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._rotateZLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._rotateX = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._rotateY = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._rotateZ = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._divider4 = new System.Windows.Forms.Panel();
            this._footer = new System.Windows.Forms.TableLayoutPanel();
            this._modeLabel = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._sdkLabel = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._status = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._enabled = new System.Windows.Forms.CheckBox();
            this._layout.SuspendLayout();
            this._rotateGrid.SuspendLayout();
            this._footer.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.AutoScroll = true;
            this._layout.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._layout.ColumnCount = 2;
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._layout.Controls.Add(this._modeSelector, 0, 1);
            this._layout.Controls.Add(this._wrapAlongY, 0, 2);
            this._layout.Controls.Add(this._divider1, 0, 3);
            this._layout.Controls.Add(this._headerProjection, 0, 4);
            this._layout.Controls.Add(this._removeNoIntersection, 0, 5);
            this._layout.Controls.Add(this._maxVerticalLineLabel, 0, 6);
            this._layout.Controls.Add(this._maxVerticalLine, 1, 6);
            this._layout.Controls.Add(this._projectToLowerSurface, 0, 7);
            this._layout.Controls.Add(this._zLimitLabel, 0, 8);
            this._layout.Controls.Add(this._zLimit, 1, 8);
            this._layout.Controls.Add(this._diameterLabel, 0, 9);
            this._layout.Controls.Add(this._diameter, 1, 9);
            this._layout.Controls.Add(this._offsetLabel, 0, 10);
            this._layout.Controls.Add(this._offset, 1, 10);
            this._layout.Controls.Add(this._divider2, 0, 11);
            this._layout.Controls.Add(this._headerReduce, 0, 12);
            this._layout.Controls.Add(this._autoReduce, 0, 13);
            this._layout.Controls.Add(this._reduceToleranceLabel, 0, 14);
            this._layout.Controls.Add(this._reduceTolerance, 1, 14);
            this._layout.Controls.Add(this._divider3, 0, 15);
            this._layout.Controls.Add(this._headerRotate, 0, 16);
            this._layout.Controls.Add(this._rotateEnabled, 0, 17);
            this._layout.Controls.Add(this._rotateGrid, 0, 18);
            this._layout.Controls.Add(this._divider4, 0, 19);
            this._layout.Controls.Add(this._footer, 0, 20);
            this._layout.Controls.Add(this._status, 0, 21);
            this._layout.Controls.Add(this._enabled, 0, 0);
            this._layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this._layout.Location = new System.Drawing.Point(0, 0);
            this._layout.Name = "_layout";
            this._layout.Padding = new System.Windows.Forms.Padding(8);
            this._layout.RowCount = 22;
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 20F));
            this._layout.Size = new System.Drawing.Size(422, 759);
            this._layout.TabIndex = 0;
            // 
            // _modeSelector
            // 
            this._modeSelector.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._layout.SetColumnSpan(this._modeSelector, 2);
            this._modeSelector.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeSelector.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeSelector.Location = new System.Drawing.Point(8, 42);
            this._modeSelector.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this._modeSelector.MinimumSize = new System.Drawing.Size(0, 136);
            this._modeSelector.Name = "_modeSelector";
            this._modeSelector.Size = new System.Drawing.Size(406, 136);
            this._modeSelector.TabIndex = 2;
            // 
            // _wrapAlongY
            // 
            this._wrapAlongY.AutoSize = true;
            this._wrapAlongY.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._layout.SetColumnSpan(this._wrapAlongY, 2);
            this._wrapAlongY.Cursor = System.Windows.Forms.Cursors.Hand;
            this._wrapAlongY.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._wrapAlongY.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._wrapAlongY.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._wrapAlongY.Location = new System.Drawing.Point(11, 187);
            this._wrapAlongY.Name = "_wrapAlongY";
            this._wrapAlongY.Size = new System.Drawing.Size(100, 24);
            this._wrapAlongY.TabIndex = 3;
            this._wrapAlongY.Text = "Y 方向包裹";
            this._wrapAlongY.UseVisualStyleBackColor = false;
            // 
            // _divider1
            // 
            this._divider1.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._layout.SetColumnSpan(this._divider1, 2);
            this._divider1.Dock = System.Windows.Forms.DockStyle.Fill;
            this._divider1.Location = new System.Drawing.Point(8, 222);
            this._divider1.Margin = new System.Windows.Forms.Padding(0, 8, 0, 4);
            this._divider1.MaximumSize = new System.Drawing.Size(0, 1);
            this._divider1.MinimumSize = new System.Drawing.Size(0, 1);
            this._divider1.Name = "_divider1";
            this._divider1.Size = new System.Drawing.Size(406, 1);
            this._divider1.TabIndex = 4;
            // 
            // _headerProjection
            // 
            this._headerProjection.AutoSize = true;
            this._headerProjection.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._headerProjection, 2);
            this._headerProjection.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this._headerProjection.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._headerProjection.Location = new System.Drawing.Point(11, 231);
            this._headerProjection.Margin = new System.Windows.Forms.Padding(3, 4, 3, 2);
            this._headerProjection.Name = "_headerProjection";
            this._headerProjection.Size = new System.Drawing.Size(69, 19);
            this._headerProjection.TabIndex = 5;
            this._headerProjection.Text = "投影参数";
            // 
            // _removeNoIntersection
            // 
            this._removeNoIntersection.AutoSize = true;
            this._removeNoIntersection.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._layout.SetColumnSpan(this._removeNoIntersection, 2);
            this._removeNoIntersection.Cursor = System.Windows.Forms.Cursors.Hand;
            this._removeNoIntersection.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._removeNoIntersection.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._removeNoIntersection.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._removeNoIntersection.Location = new System.Drawing.Point(11, 255);
            this._removeNoIntersection.Name = "_removeNoIntersection";
            this._removeNoIntersection.Size = new System.Drawing.Size(132, 24);
            this._removeNoIntersection.TabIndex = 6;
            this._removeNoIntersection.Text = "移除未相交线段";
            this._removeNoIntersection.UseVisualStyleBackColor = false;
            // 
            // _maxVerticalLineLabel
            // 
            this._maxVerticalLineLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._maxVerticalLineLabel.AutoSize = true;
            this._maxVerticalLineLabel.BackColor = System.Drawing.Color.Transparent;
            this._maxVerticalLineLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._maxVerticalLineLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._maxVerticalLineLabel.Location = new System.Drawing.Point(11, 291);
            this._maxVerticalLineLabel.Margin = new System.Windows.Forms.Padding(3, 3, 6, 3);
            this._maxVerticalLineLabel.Name = "_maxVerticalLineLabel";
            this._maxVerticalLineLabel.Size = new System.Drawing.Size(126, 20);
            this._maxVerticalLineLabel.TabIndex = 7;
            this._maxVerticalLineLabel.Text = "最大垂直线 (mm)";
            // 
            // _maxVerticalLine
            // 
            this._maxVerticalLine.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._maxVerticalLine.Dock = System.Windows.Forms.DockStyle.Fill;
            this._maxVerticalLine.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._maxVerticalLine.Location = new System.Drawing.Point(146, 285);
            this._maxVerticalLine.MinimumSize = new System.Drawing.Size(64, 24);
            this._maxVerticalLine.Name = "_maxVerticalLine";
            this._maxVerticalLine.Size = new System.Drawing.Size(265, 32);
            this._maxVerticalLine.TabIndex = 8;
            this._maxVerticalLine.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // _projectToLowerSurface
            // 
            this._projectToLowerSurface.AutoSize = true;
            this._projectToLowerSurface.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._layout.SetColumnSpan(this._projectToLowerSurface, 2);
            this._projectToLowerSurface.Cursor = System.Windows.Forms.Cursors.Hand;
            this._projectToLowerSurface.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._projectToLowerSurface.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._projectToLowerSurface.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._projectToLowerSurface.Location = new System.Drawing.Point(11, 323);
            this._projectToLowerSurface.Name = "_projectToLowerSurface";
            this._projectToLowerSurface.Size = new System.Drawing.Size(102, 24);
            this._projectToLowerSurface.TabIndex = 9;
            this._projectToLowerSurface.Text = "下曲面投影";
            this._projectToLowerSurface.UseVisualStyleBackColor = false;
            // 
            // _zLimitLabel
            // 
            this._zLimitLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._zLimitLabel.AutoSize = true;
            this._zLimitLabel.BackColor = System.Drawing.Color.Transparent;
            this._zLimitLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._zLimitLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._zLimitLabel.Location = new System.Drawing.Point(11, 359);
            this._zLimitLabel.Margin = new System.Windows.Forms.Padding(3, 3, 6, 3);
            this._zLimitLabel.Name = "_zLimitLabel";
            this._zLimitLabel.Size = new System.Drawing.Size(109, 20);
            this._zLimitLabel.TabIndex = 10;
            this._zLimitLabel.Text = "Z 极限值 (mm)";
            // 
            // _zLimit
            // 
            this._zLimit.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._zLimit.Dock = System.Windows.Forms.DockStyle.Fill;
            this._zLimit.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._zLimit.Location = new System.Drawing.Point(146, 353);
            this._zLimit.MinimumSize = new System.Drawing.Size(64, 24);
            this._zLimit.Name = "_zLimit";
            this._zLimit.Size = new System.Drawing.Size(265, 32);
            this._zLimit.TabIndex = 11;
            this._zLimit.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // _diameterLabel
            // 
            this._diameterLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._diameterLabel.AutoSize = true;
            this._diameterLabel.BackColor = System.Drawing.Color.Transparent;
            this._diameterLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._diameterLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._diameterLabel.Location = new System.Drawing.Point(11, 397);
            this._diameterLabel.Margin = new System.Windows.Forms.Padding(3, 3, 6, 3);
            this._diameterLabel.Name = "_diameterLabel";
            this._diameterLabel.Size = new System.Drawing.Size(81, 20);
            this._diameterLabel.TabIndex = 12;
            this._diameterLabel.Text = "直径 (mm)";
            // 
            // _diameter
            // 
            this._diameter.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._diameter.Dock = System.Windows.Forms.DockStyle.Fill;
            this._diameter.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._diameter.Location = new System.Drawing.Point(146, 391);
            this._diameter.MinimumSize = new System.Drawing.Size(64, 24);
            this._diameter.Name = "_diameter";
            this._diameter.Size = new System.Drawing.Size(265, 32);
            this._diameter.TabIndex = 13;
            this._diameter.Value = 400m;
            // 
            // _offsetLabel
            // 
            this._offsetLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._offsetLabel.AutoSize = true;
            this._offsetLabel.BackColor = System.Drawing.Color.Transparent;
            this._offsetLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._offsetLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._offsetLabel.Location = new System.Drawing.Point(11, 435);
            this._offsetLabel.Margin = new System.Windows.Forms.Padding(3, 3, 6, 3);
            this._offsetLabel.Name = "_offsetLabel";
            this._offsetLabel.Size = new System.Drawing.Size(81, 20);
            this._offsetLabel.TabIndex = 14;
            this._offsetLabel.Text = "偏移 (mm)";
            // 
            // _offset
            // 
            this._offset.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._offset.Dock = System.Windows.Forms.DockStyle.Fill;
            this._offset.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._offset.Location = new System.Drawing.Point(146, 429);
            this._offset.MinimumSize = new System.Drawing.Size(64, 24);
            this._offset.Name = "_offset";
            this._offset.Size = new System.Drawing.Size(265, 32);
            this._offset.TabIndex = 15;
            this._offset.Value = -150m;
            // 
            // _divider2
            // 
            this._divider2.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._layout.SetColumnSpan(this._divider2, 2);
            this._divider2.Dock = System.Windows.Forms.DockStyle.Fill;
            this._divider2.Location = new System.Drawing.Point(8, 472);
            this._divider2.Margin = new System.Windows.Forms.Padding(0, 8, 0, 4);
            this._divider2.MaximumSize = new System.Drawing.Size(0, 1);
            this._divider2.MinimumSize = new System.Drawing.Size(0, 1);
            this._divider2.Name = "_divider2";
            this._divider2.Size = new System.Drawing.Size(406, 1);
            this._divider2.TabIndex = 16;
            // 
            // _headerReduce
            // 
            this._headerReduce.AutoSize = true;
            this._headerReduce.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._headerReduce, 2);
            this._headerReduce.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this._headerReduce.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._headerReduce.Location = new System.Drawing.Point(11, 481);
            this._headerReduce.Margin = new System.Windows.Forms.Padding(3, 4, 3, 2);
            this._headerReduce.Name = "_headerReduce";
            this._headerReduce.Size = new System.Drawing.Size(69, 19);
            this._headerReduce.TabIndex = 17;
            this._headerReduce.Text = "路径简化";
            // 
            // _autoReduce
            // 
            this._autoReduce.AutoSize = true;
            this._autoReduce.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._layout.SetColumnSpan(this._autoReduce, 2);
            this._autoReduce.Cursor = System.Windows.Forms.Cursors.Hand;
            this._autoReduce.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._autoReduce.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._autoReduce.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._autoReduce.Location = new System.Drawing.Point(11, 505);
            this._autoReduce.Name = "_autoReduce";
            this._autoReduce.Size = new System.Drawing.Size(87, 24);
            this._autoReduce.TabIndex = 18;
            this._autoReduce.Text = "自动减点";
            this._autoReduce.UseVisualStyleBackColor = false;
            // 
            // _reduceToleranceLabel
            // 
            this._reduceToleranceLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._reduceToleranceLabel.AutoSize = true;
            this._reduceToleranceLabel.BackColor = System.Drawing.Color.Transparent;
            this._reduceToleranceLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._reduceToleranceLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._reduceToleranceLabel.Location = new System.Drawing.Point(11, 541);
            this._reduceToleranceLabel.Margin = new System.Windows.Forms.Padding(3, 3, 6, 3);
            this._reduceToleranceLabel.Name = "_reduceToleranceLabel";
            this._reduceToleranceLabel.Size = new System.Drawing.Size(111, 20);
            this._reduceToleranceLabel.TabIndex = 19;
            this._reduceToleranceLabel.Text = "减点精度 (mm)";
            // 
            // _reduceTolerance
            // 
            this._reduceTolerance.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._reduceTolerance.Dock = System.Windows.Forms.DockStyle.Fill;
            this._reduceTolerance.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._reduceTolerance.Location = new System.Drawing.Point(146, 535);
            this._reduceTolerance.MinimumSize = new System.Drawing.Size(64, 24);
            this._reduceTolerance.Name = "_reduceTolerance";
            this._reduceTolerance.Size = new System.Drawing.Size(265, 32);
            this._reduceTolerance.TabIndex = 20;
            this._reduceTolerance.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // _divider3
            // 
            this._divider3.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._layout.SetColumnSpan(this._divider3, 2);
            this._divider3.Dock = System.Windows.Forms.DockStyle.Fill;
            this._divider3.Location = new System.Drawing.Point(8, 578);
            this._divider3.Margin = new System.Windows.Forms.Padding(0, 8, 0, 4);
            this._divider3.MaximumSize = new System.Drawing.Size(0, 1);
            this._divider3.MinimumSize = new System.Drawing.Size(0, 1);
            this._divider3.Name = "_divider3";
            this._divider3.Size = new System.Drawing.Size(406, 1);
            this._divider3.TabIndex = 21;
            // 
            // _headerRotate
            // 
            this._headerRotate.AutoSize = true;
            this._headerRotate.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._headerRotate, 2);
            this._headerRotate.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this._headerRotate.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._headerRotate.Location = new System.Drawing.Point(11, 587);
            this._headerRotate.Margin = new System.Windows.Forms.Padding(3, 4, 3, 2);
            this._headerRotate.Name = "_headerRotate";
            this._headerRotate.Size = new System.Drawing.Size(69, 19);
            this._headerRotate.TabIndex = 22;
            this._headerRotate.Text = "旋转设置";
            // 
            // _rotateEnabled
            // 
            this._rotateEnabled.AutoSize = true;
            this._rotateEnabled.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._layout.SetColumnSpan(this._rotateEnabled, 2);
            this._rotateEnabled.Cursor = System.Windows.Forms.Cursors.Hand;
            this._rotateEnabled.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._rotateEnabled.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._rotateEnabled.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._rotateEnabled.Location = new System.Drawing.Point(11, 611);
            this._rotateEnabled.Name = "_rotateEnabled";
            this._rotateEnabled.Size = new System.Drawing.Size(87, 24);
            this._rotateEnabled.TabIndex = 23;
            this._rotateEnabled.Text = "旋转角度";
            this._rotateEnabled.UseVisualStyleBackColor = false;
            // 
            // _rotateGrid
            // 
            this._rotateGrid.AutoSize = true;
            this._rotateGrid.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._rotateGrid.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._rotateGrid.ColumnCount = 3;
            this._layout.SetColumnSpan(this._rotateGrid, 2);
            this._rotateGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this._rotateGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this._rotateGrid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33333F));
            this._rotateGrid.Controls.Add(this._rotateXLabel, 0, 0);
            this._rotateGrid.Controls.Add(this._rotateYLabel, 1, 0);
            this._rotateGrid.Controls.Add(this._rotateZLabel, 2, 0);
            this._rotateGrid.Controls.Add(this._rotateX, 0, 1);
            this._rotateGrid.Controls.Add(this._rotateY, 1, 1);
            this._rotateGrid.Controls.Add(this._rotateZ, 2, 1);
            this._rotateGrid.Dock = System.Windows.Forms.DockStyle.Fill;
            this._rotateGrid.Location = new System.Drawing.Point(8, 638);
            this._rotateGrid.Margin = new System.Windows.Forms.Padding(0);
            this._rotateGrid.Name = "_rotateGrid";
            this._rotateGrid.RowCount = 2;
            this._rotateGrid.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._rotateGrid.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._rotateGrid.Size = new System.Drawing.Size(406, 61);
            this._rotateGrid.TabIndex = 24;
            // 
            // _rotateXLabel
            // 
            this._rotateXLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._rotateXLabel.AutoSize = true;
            this._rotateXLabel.BackColor = System.Drawing.Color.Transparent;
            this._rotateXLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._rotateXLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._rotateXLabel.Location = new System.Drawing.Point(3, 4);
            this._rotateXLabel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 2);
            this._rotateXLabel.Name = "_rotateXLabel";
            this._rotateXLabel.Size = new System.Drawing.Size(39, 20);
            this._rotateXLabel.TabIndex = 25;
            this._rotateXLabel.Text = "X (°)";
            // 
            // _rotateYLabel
            // 
            this._rotateYLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._rotateYLabel.AutoSize = true;
            this._rotateYLabel.BackColor = System.Drawing.Color.Transparent;
            this._rotateYLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._rotateYLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._rotateYLabel.Location = new System.Drawing.Point(138, 4);
            this._rotateYLabel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 2);
            this._rotateYLabel.Name = "_rotateYLabel";
            this._rotateYLabel.Size = new System.Drawing.Size(38, 20);
            this._rotateYLabel.TabIndex = 26;
            this._rotateYLabel.Text = "Y (°)";
            // 
            // _rotateZLabel
            // 
            this._rotateZLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._rotateZLabel.AutoSize = true;
            this._rotateZLabel.BackColor = System.Drawing.Color.Transparent;
            this._rotateZLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._rotateZLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._rotateZLabel.Location = new System.Drawing.Point(273, 4);
            this._rotateZLabel.Margin = new System.Windows.Forms.Padding(3, 4, 3, 2);
            this._rotateZLabel.Name = "_rotateZLabel";
            this._rotateZLabel.Size = new System.Drawing.Size(38, 20);
            this._rotateZLabel.TabIndex = 27;
            this._rotateZLabel.Text = "Z (°)";
            // 
            // _rotateX
            // 
            this._rotateX.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._rotateX.DecimalPlaces = 1;
            this._rotateX.Dock = System.Windows.Forms.DockStyle.Fill;
            this._rotateX.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._rotateX.Location = new System.Drawing.Point(3, 26);
            this._rotateX.Margin = new System.Windows.Forms.Padding(3, 0, 3, 3);
            this._rotateX.MinimumSize = new System.Drawing.Size(64, 24);
            this._rotateX.Name = "_rotateX";
            this._rotateX.Size = new System.Drawing.Size(129, 32);
            this._rotateX.TabIndex = 28;
            this._rotateX.Value = new decimal(new int[] {
            0,
            0,
            0,
            65536});
            // 
            // _rotateY
            // 
            this._rotateY.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._rotateY.DecimalPlaces = 1;
            this._rotateY.Dock = System.Windows.Forms.DockStyle.Fill;
            this._rotateY.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._rotateY.Location = new System.Drawing.Point(138, 26);
            this._rotateY.Margin = new System.Windows.Forms.Padding(3, 0, 3, 3);
            this._rotateY.MinimumSize = new System.Drawing.Size(64, 24);
            this._rotateY.Name = "_rotateY";
            this._rotateY.Size = new System.Drawing.Size(129, 32);
            this._rotateY.TabIndex = 29;
            this._rotateY.Value = new decimal(new int[] {
            0,
            0,
            0,
            65536});
            // 
            // _rotateZ
            // 
            this._rotateZ.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._rotateZ.DecimalPlaces = 1;
            this._rotateZ.Dock = System.Windows.Forms.DockStyle.Fill;
            this._rotateZ.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._rotateZ.Location = new System.Drawing.Point(273, 26);
            this._rotateZ.Margin = new System.Windows.Forms.Padding(3, 0, 3, 3);
            this._rotateZ.MinimumSize = new System.Drawing.Size(64, 24);
            this._rotateZ.Name = "_rotateZ";
            this._rotateZ.Size = new System.Drawing.Size(130, 32);
            this._rotateZ.TabIndex = 30;
            this._rotateZ.Value = new decimal(new int[] {
            0,
            0,
            0,
            65536});
            // 
            // _divider4
            // 
            this._divider4.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(70)))), ((int)(((byte)(74)))), ((int)(((byte)(100)))));
            this._layout.SetColumnSpan(this._divider4, 2);
            this._divider4.Dock = System.Windows.Forms.DockStyle.Fill;
            this._divider4.Location = new System.Drawing.Point(8, 707);
            this._divider4.Margin = new System.Windows.Forms.Padding(0, 8, 0, 4);
            this._divider4.MaximumSize = new System.Drawing.Size(0, 1);
            this._divider4.MinimumSize = new System.Drawing.Size(0, 1);
            this._divider4.Name = "_divider4";
            this._divider4.Size = new System.Drawing.Size(406, 1);
            this._divider4.TabIndex = 31;
            // 
            // _footer
            // 
            this._footer.AutoSize = true;
            this._footer.AutoSizeMode = System.Windows.Forms.AutoSizeMode.GrowAndShrink;
            this._footer.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._footer.ColumnCount = 2;
            this._layout.SetColumnSpan(this._footer, 2);
            this._footer.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._footer.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this._footer.Controls.Add(this._modeLabel, 0, 0);
            this._footer.Controls.Add(this._sdkLabel, 1, 0);
            this._footer.Dock = System.Windows.Forms.DockStyle.Fill;
            this._footer.Location = new System.Drawing.Point(8, 712);
            this._footer.Margin = new System.Windows.Forms.Padding(0);
            this._footer.Name = "_footer";
            this._footer.RowCount = 1;
            this._footer.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._footer.Size = new System.Drawing.Size(406, 20);
            this._footer.TabIndex = 32;
            // 
            // _modeLabel
            // 
            this._modeLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._modeLabel.AutoSize = true;
            this._modeLabel.BackColor = System.Drawing.Color.Transparent;
            this._modeLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._modeLabel.Location = new System.Drawing.Point(3, 0);
            this._modeLabel.Name = "_modeLabel";
            this._modeLabel.Size = new System.Drawing.Size(114, 20);
            this._modeLabel.TabIndex = 33;
            this._modeLabel.Text = "当前模式：投影";
            // 
            // _sdkLabel
            // 
            this._sdkLabel.Anchor = System.Windows.Forms.AnchorStyles.Right;
            this._sdkLabel.AutoSize = true;
            this._sdkLabel.BackColor = System.Drawing.Color.Transparent;
            this._sdkLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._sdkLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._sdkLabel.Location = new System.Drawing.Point(336, 0);
            this._sdkLabel.Name = "_sdkLabel";
            this._sdkLabel.Size = new System.Drawing.Size(67, 20);
            this._sdkLabel.TabIndex = 34;
            this._sdkLabel.Text = "SDK = 0";
            // 
            // _status
            // 
            this._status.AutoSize = true;
            this._status.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._status, 2);
            this._status.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._status.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this._status.Location = new System.Drawing.Point(11, 740);
            this._status.Margin = new System.Windows.Forms.Padding(3, 8, 3, 3);
            this._status.MaximumSize = new System.Drawing.Size(320, 0);
            this._status.Name = "_status";
            this._status.Size = new System.Drawing.Size(0, 20);
            this._status.TabIndex = 35;
            this._status.Visible = false;
            // 
            // _enabled
            // 
            this._enabled.AutoSize = true;
            this._enabled.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._layout.SetColumnSpan(this._enabled, 2);
            this._enabled.Cursor = System.Windows.Forms.Cursors.Hand;
            this._enabled.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._enabled.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this._enabled.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._enabled.Location = new System.Drawing.Point(11, 11);
            this._enabled.Margin = new System.Windows.Forms.Padding(3, 3, 3, 8);
            this._enabled.Name = "_enabled";
            this._enabled.Size = new System.Drawing.Size(87, 23);
            this._enabled.TabIndex = 1;
            this._enabled.Text = "启用投影";
            this._enabled.UseVisualStyleBackColor = false;
            // 
            // ProjectionWrapControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.Controls.Add(this._layout);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.Name = "ProjectionWrapControl";
            this.Size = new System.Drawing.Size(422, 759);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this._rotateGrid.ResumeLayout(false);
            this._rotateGrid.PerformLayout();
            this._footer.ResumeLayout(false);
            this._footer.PerformLayout();
            this.ResumeLayout(false);

        }

        #endregion
    }
}
