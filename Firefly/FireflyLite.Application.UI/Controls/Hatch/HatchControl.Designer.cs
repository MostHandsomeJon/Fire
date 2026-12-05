using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls.Hatch
{
    partial class HatchControl
    {
        /// <summary> 
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        private TableLayoutPanel _layout;
        private FlatCheckBox _enabled;
        private HatchModeSelector _modeSelector;

        private MutedLabel _headerContour;
        private FlatCheckBox _contourEnabled;
        private FlatCheckBox _contourFirst;
        private FlatCheckBox _wholeObject;

        private MutedLabel _headerGeometry;
        private BodyLabel _angleLabel;
        private DarkNumericUpDown _angle;
        private BodyLabel _lineSpacingLabel;
        private DarkNumericUpDown _lineSpacing;
        private BodyLabel _edgeMarginLabel;
        private DarkNumericUpDown _edgeMargin;
        private FlatCheckBox _evenDistribution;
        private BodyLabel _startOffsetLabel;
        private DarkNumericUpDown _startOffset;
        private BodyLabel _endOffsetLabel;
        private DarkNumericUpDown _endOffset;
        private BodyLabel _lineInsetLabel;
        private DarkNumericUpDown _lineInset;
        private BodyLabel _borderLoopLabel;
        private DarkNumericUpDown _borderLoopCount;
        private BodyLabel _loopSpacingLabel;
        private DarkNumericUpDown _loopSpacing;
        private FlatCheckBox _crossHatch;

        private MutedLabel _headerProcess;
        private BodyLabel _penNumberLabel;
        private DarkNumericUpDown _penNumber;
        private BodyLabel _markCountLabel;
        private DarkNumericUpDown _markCount;
        private FlatCheckBox _autoRotate;
        private BodyLabel _autoRotateAngleLabel;
        private DarkNumericUpDown _autoRotateAngle;
        private FlatCheckBox _pointMode;
        private DarkNumericUpDown _pointSpacing;

        private MutedLabel _headerBackground;
        private ItemListBox _sourceList;
        private FlowLayoutPanel _sourceButtons;
        private SecondaryButton _pickSources;
        private SecondaryButton _editSource;
        private SecondaryButton _moveUpSource;
        private SecondaryButton _moveDownSource;
        private SecondaryButton _removeSource;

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
            this._enabled = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._modeSelector = new FireflyLite.Application.UI.Controls.Hatch.HatchModeSelector();
            this._headerContour = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._contourEnabled = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._contourFirst = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._wholeObject = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._outlineOnce = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._headerGeometry = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._angleLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._angle = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._lineSpacingLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._lineSpacing = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._edgeMarginLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._edgeMargin = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._evenDistribution = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._startOffsetLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._startOffset = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._endOffsetLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._endOffset = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._lineInsetLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._lineInset = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._borderLoopLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._borderLoopCount = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._loopSpacingLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._loopSpacing = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._crossHatch = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._headerProcess = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._penNumberLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._penNumber = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._markCountLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._markCount = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._autoRotate = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._autoRotateAngleLabel = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._autoRotateAngle = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._pointMode = new FireflyLite.Application.UI.ControlStyle.FlatCheckBox();
            this._pointSpacing = new FireflyLite.Application.UI.ControlStyle.DarkNumericUpDown();
            this._headerBackground = new FireflyLite.Application.UI.ControlStyle.MutedLabel();
            this._sourceList = new FireflyLite.Application.UI.ControlStyle.ItemListBox();
            this._sourceButtons = new System.Windows.Forms.FlowLayoutPanel();
            this._pickSources = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._editSource = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._moveUpSource = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._moveDownSource = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._removeSource = new FireflyLite.Application.UI.ControlStyle.SecondaryButton();
            this._status = new FireflyLite.Application.UI.ControlStyle.BodyLabel();
            this._layout.SuspendLayout();
            this._sourceButtons.SuspendLayout();
            this.SuspendLayout();
            // 
            // _layout
            // 
            this._layout.AutoScroll = true;
            this._layout.ColumnCount = 2;
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle());
            this._layout.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 100F));
            this._layout.Controls.Add(this._enabled, 0, 0);
            this._layout.Controls.Add(this._modeSelector, 0, 1);
            this._layout.Controls.Add(this._headerContour, 0, 2);
            this._layout.Controls.Add(this._contourEnabled, 0, 3);
            this._layout.Controls.Add(this._contourFirst, 0, 4);
            this._layout.Controls.Add(this._wholeObject, 0, 5);
            this._layout.Controls.Add(this._outlineOnce, 0, 6);
            this._layout.Controls.Add(this._headerGeometry, 0, 7);
            this._layout.Controls.Add(this._angleLabel, 0, 8);
            this._layout.Controls.Add(this._angle, 1, 8);
            this._layout.Controls.Add(this._lineSpacingLabel, 0, 9);
            this._layout.Controls.Add(this._lineSpacing, 1, 9);
            this._layout.Controls.Add(this._edgeMarginLabel, 0, 10);
            this._layout.Controls.Add(this._edgeMargin, 1, 10);
            this._layout.Controls.Add(this._evenDistribution, 0, 11);
            this._layout.Controls.Add(this._startOffsetLabel, 0, 12);
            this._layout.Controls.Add(this._startOffset, 1, 12);
            this._layout.Controls.Add(this._endOffsetLabel, 0, 13);
            this._layout.Controls.Add(this._endOffset, 1, 13);
            this._layout.Controls.Add(this._lineInsetLabel, 0, 14);
            this._layout.Controls.Add(this._lineInset, 1, 14);
            this._layout.Controls.Add(this._borderLoopLabel, 0, 15);
            this._layout.Controls.Add(this._borderLoopCount, 1, 15);
            this._layout.Controls.Add(this._loopSpacingLabel, 0, 16);
            this._layout.Controls.Add(this._loopSpacing, 1, 16);
            this._layout.Controls.Add(this._crossHatch, 0, 17);
            this._layout.Controls.Add(this._headerProcess, 0, 18);
            this._layout.Controls.Add(this._penNumberLabel, 0, 19);
            this._layout.Controls.Add(this._penNumber, 1, 19);
            this._layout.Controls.Add(this._markCountLabel, 0, 20);
            this._layout.Controls.Add(this._markCount, 1, 20);
            this._layout.Controls.Add(this._autoRotate, 0, 21);
            this._layout.Controls.Add(this._autoRotateAngleLabel, 0, 22);
            this._layout.Controls.Add(this._autoRotateAngle, 1, 22);
            this._layout.Controls.Add(this._pointMode, 0, 23);
            this._layout.Controls.Add(this._pointSpacing, 1, 23);
            this._layout.Controls.Add(this._headerBackground, 0, 24);
            this._layout.Controls.Add(this._sourceList, 0, 25);
            this._layout.Controls.Add(this._sourceButtons, 0, 26);
            this._layout.Controls.Add(this._status, 0, 27);
            this._layout.Dock = System.Windows.Forms.DockStyle.Fill;
            this._layout.Location = new System.Drawing.Point(0, 0);
            this._layout.Name = "_layout";
            this._layout.Padding = new System.Windows.Forms.Padding(8);
            this._layout.RowCount = 28;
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
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.RowStyles.Add(new System.Windows.Forms.RowStyle());
            this._layout.Size = new System.Drawing.Size(302, 1201);
            this._layout.TabIndex = 0;
            // 
            // _enabled
            // 
            this._enabled.AutoSize = true;
            this._enabled.Padding = new System.Windows.Forms.Padding(0);
            this._enabled.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._enabled, 2);
            this._enabled.Cursor = System.Windows.Forms.Cursors.Hand;
            this._enabled.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this._enabled.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._enabled.Location = new System.Drawing.Point(11, 11);
            this._enabled.Margin = new System.Windows.Forms.Padding(3, 3, 3, 8);
            this._enabled.Name = "_enabled";
            this._enabled.Size = new System.Drawing.Size(87, 23);
            this._enabled.TabIndex = 0;
            this._enabled.Text = "启用填充";
            // 
            // _modeSelector
            // 
            this._layout.SetColumnSpan(this._modeSelector, 2);
            this._modeSelector.Dock = System.Windows.Forms.DockStyle.Fill;
            this._modeSelector.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._modeSelector.Location = new System.Drawing.Point(8, 42);
            this._modeSelector.Margin = new System.Windows.Forms.Padding(0, 0, 0, 6);
            this._modeSelector.Name = "_modeSelector";
            this._modeSelector.Size = new System.Drawing.Size(286, 140);
            this._modeSelector.TabIndex = 1;
            // 
            // _headerContour
            // 
            this._headerContour.AutoSize = true;
            this._headerContour.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._headerContour, 2);
            this._headerContour.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this._headerContour.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._headerContour.Location = new System.Drawing.Point(11, 198);
            this._headerContour.Margin = new System.Windows.Forms.Padding(3, 10, 3, 2);
            this._headerContour.Name = "_headerContour";
            this._headerContour.Size = new System.Drawing.Size(84, 19);
            this._headerContour.TabIndex = 2;
            this._headerContour.Text = "轮廓与顺序";
            // 
            // _contourEnabled
            // 
            this._contourEnabled.AutoSize = true;
            this._contourEnabled.Padding = new System.Windows.Forms.Padding(0);
            this._contourEnabled.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._contourEnabled, 2);
            this._contourEnabled.Cursor = System.Windows.Forms.Cursors.Hand;
            this._contourEnabled.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._contourEnabled.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._contourEnabled.Location = new System.Drawing.Point(11, 222);
            this._contourEnabled.Name = "_contourEnabled";
            this._contourEnabled.Size = new System.Drawing.Size(87, 24);
            this._contourEnabled.TabIndex = 3;
            this._contourEnabled.Text = "使能轮廓";
            // 
            // _contourFirst
            // 
            this._contourFirst.AutoSize = true;
            this._contourFirst.Padding = new System.Windows.Forms.Padding(0);
            this._contourFirst.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._contourFirst, 2);
            this._contourFirst.Cursor = System.Windows.Forms.Cursors.Hand;
            this._contourFirst.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._contourFirst.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._contourFirst.Location = new System.Drawing.Point(11, 252);
            this._contourFirst.Name = "_contourFirst";
            this._contourFirst.Size = new System.Drawing.Size(87, 24);
            this._contourFirst.TabIndex = 4;
            this._contourFirst.Text = "轮廓优先";
            // 
            // _wholeObject
            // 
            this._wholeObject.AutoSize = true;
            this._wholeObject.Padding = new System.Windows.Forms.Padding(0);
            this._wholeObject.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._wholeObject, 2);
            this._wholeObject.Cursor = System.Windows.Forms.Cursors.Hand;
            this._wholeObject.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._wholeObject.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._wholeObject.Location = new System.Drawing.Point(11, 282);
            this._wholeObject.Name = "_wholeObject";
            this._wholeObject.Size = new System.Drawing.Size(117, 24);
            this._wholeObject.TabIndex = 5;
            this._wholeObject.Text = "对象整体计算";
            // 
            // _outlineOnce
            // 
            this._outlineOnce.AutoSize = true;
            this._outlineOnce.Padding = new System.Windows.Forms.Padding(0);
            this._outlineOnce.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._outlineOnce, 2);
            this._outlineOnce.Cursor = System.Windows.Forms.Cursors.Hand;
            this._outlineOnce.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._outlineOnce.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._outlineOnce.Location = new System.Drawing.Point(11, 312);
            this._outlineOnce.Name = "_outlineOnce";
            this._outlineOnce.Size = new System.Drawing.Size(102, 24);
            this._outlineOnce.TabIndex = 6;
            this._outlineOnce.Text = "绕边走一次";
            // 
            // _headerGeometry
            // 
            this._headerGeometry.AutoSize = true;
            this._headerGeometry.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._headerGeometry, 2);
            this._headerGeometry.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this._headerGeometry.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._headerGeometry.Location = new System.Drawing.Point(11, 349);
            this._headerGeometry.Margin = new System.Windows.Forms.Padding(3, 10, 3, 2);
            this._headerGeometry.Name = "_headerGeometry";
            this._headerGeometry.Size = new System.Drawing.Size(69, 19);
            this._headerGeometry.TabIndex = 7;
            this._headerGeometry.Text = "几何参数";
            // 
            // _angleLabel
            // 
            this._angleLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._angleLabel.AutoSize = true;
            this._angleLabel.BackColor = System.Drawing.Color.Transparent;
            this._angleLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._angleLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._angleLabel.Location = new System.Drawing.Point(11, 381);
            this._angleLabel.Margin = new System.Windows.Forms.Padding(3, 8, 6, 3);
            this._angleLabel.Name = "_angleLabel";
            this._angleLabel.Size = new System.Drawing.Size(105, 20);
            this._angleLabel.TabIndex = 8;
            this._angleLabel.Text = "填充角度（°）";
            // 
            // _angle
            // 
            this._angle.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._angle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._angle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._angle.Location = new System.Drawing.Point(147, 373);
            this._angle.MinimumSize = new System.Drawing.Size(64, 24);
            this._angle.Name = "_angle";
            this._angle.Size = new System.Drawing.Size(144, 32);
            this._angle.TabIndex = 9;
            this._angle.Value = new decimal(new int[] {
            90,
            0,
            0,
            0});
            // 
            // _lineSpacingLabel
            // 
            this._lineSpacingLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._lineSpacingLabel.AutoSize = true;
            this._lineSpacingLabel.BackColor = System.Drawing.Color.Transparent;
            this._lineSpacingLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._lineSpacingLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._lineSpacingLabel.Location = new System.Drawing.Point(11, 419);
            this._lineSpacingLabel.Margin = new System.Windows.Forms.Padding(3, 8, 6, 3);
            this._lineSpacingLabel.Name = "_lineSpacingLabel";
            this._lineSpacingLabel.Size = new System.Drawing.Size(112, 20);
            this._lineSpacingLabel.TabIndex = 10;
            this._lineSpacingLabel.Text = "线间距（mm）";
            // 
            // _lineSpacing
            // 
            this._lineSpacing.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._lineSpacing.Dock = System.Windows.Forms.DockStyle.Fill;
            this._lineSpacing.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._lineSpacing.Location = new System.Drawing.Point(147, 411);
            this._lineSpacing.MinimumSize = new System.Drawing.Size(64, 24);
            this._lineSpacing.Name = "_lineSpacing";
            this._lineSpacing.Size = new System.Drawing.Size(144, 32);
            this._lineSpacing.TabIndex = 11;
            this._lineSpacing.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // _edgeMarginLabel
            // 
            this._edgeMarginLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._edgeMarginLabel.AutoSize = true;
            this._edgeMarginLabel.BackColor = System.Drawing.Color.Transparent;
            this._edgeMarginLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._edgeMarginLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._edgeMarginLabel.Location = new System.Drawing.Point(11, 457);
            this._edgeMarginLabel.Margin = new System.Windows.Forms.Padding(3, 8, 6, 3);
            this._edgeMarginLabel.Name = "_edgeMarginLabel";
            this._edgeMarginLabel.Size = new System.Drawing.Size(127, 20);
            this._edgeMarginLabel.TabIndex = 12;
            this._edgeMarginLabel.Text = "填充边距（mm）";
            // 
            // _edgeMargin
            // 
            this._edgeMargin.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._edgeMargin.Dock = System.Windows.Forms.DockStyle.Fill;
            this._edgeMargin.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._edgeMargin.Location = new System.Drawing.Point(147, 449);
            this._edgeMargin.MinimumSize = new System.Drawing.Size(64, 24);
            this._edgeMargin.Name = "_edgeMargin";
            this._edgeMargin.Size = new System.Drawing.Size(144, 32);
            this._edgeMargin.TabIndex = 13;
            this._edgeMargin.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // _evenDistribution
            // 
            this._evenDistribution.AutoSize = true;
            this._evenDistribution.Padding = new System.Windows.Forms.Padding(0);
            this._evenDistribution.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._evenDistribution, 2);
            this._evenDistribution.Cursor = System.Windows.Forms.Cursors.Hand;
            this._evenDistribution.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._evenDistribution.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._evenDistribution.Location = new System.Drawing.Point(11, 487);
            this._evenDistribution.Name = "_evenDistribution";
            this._evenDistribution.Size = new System.Drawing.Size(132, 24);
            this._evenDistribution.TabIndex = 14;
            this._evenDistribution.Text = "平均分布填充线";
            // 
            // _startOffsetLabel
            // 
            this._startOffsetLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._startOffsetLabel.AutoSize = true;
            this._startOffsetLabel.BackColor = System.Drawing.Color.Transparent;
            this._startOffsetLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._startOffsetLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._startOffsetLabel.Location = new System.Drawing.Point(11, 525);
            this._startOffsetLabel.Margin = new System.Windows.Forms.Padding(3, 8, 6, 3);
            this._startOffsetLabel.Name = "_startOffsetLabel";
            this._startOffsetLabel.Size = new System.Drawing.Size(127, 20);
            this._startOffsetLabel.TabIndex = 15;
            this._startOffsetLabel.Text = "开始偏移（mm）";
            // 
            // _startOffset
            // 
            this._startOffset.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._startOffset.Dock = System.Windows.Forms.DockStyle.Fill;
            this._startOffset.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._startOffset.Location = new System.Drawing.Point(147, 517);
            this._startOffset.MinimumSize = new System.Drawing.Size(64, 24);
            this._startOffset.Name = "_startOffset";
            this._startOffset.Size = new System.Drawing.Size(144, 32);
            this._startOffset.TabIndex = 16;
            this._startOffset.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // _endOffsetLabel
            // 
            this._endOffsetLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._endOffsetLabel.AutoSize = true;
            this._endOffsetLabel.BackColor = System.Drawing.Color.Transparent;
            this._endOffsetLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._endOffsetLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._endOffsetLabel.Location = new System.Drawing.Point(11, 563);
            this._endOffsetLabel.Margin = new System.Windows.Forms.Padding(3, 8, 6, 3);
            this._endOffsetLabel.Name = "_endOffsetLabel";
            this._endOffsetLabel.Size = new System.Drawing.Size(127, 20);
            this._endOffsetLabel.TabIndex = 17;
            this._endOffsetLabel.Text = "结束偏移（mm）";
            // 
            // _endOffset
            // 
            this._endOffset.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._endOffset.Dock = System.Windows.Forms.DockStyle.Fill;
            this._endOffset.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._endOffset.Location = new System.Drawing.Point(147, 555);
            this._endOffset.MinimumSize = new System.Drawing.Size(64, 24);
            this._endOffset.Name = "_endOffset";
            this._endOffset.Size = new System.Drawing.Size(144, 32);
            this._endOffset.TabIndex = 18;
            this._endOffset.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // _lineInsetLabel
            // 
            this._lineInsetLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._lineInsetLabel.AutoSize = true;
            this._lineInsetLabel.BackColor = System.Drawing.Color.Transparent;
            this._lineInsetLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._lineInsetLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._lineInsetLabel.Location = new System.Drawing.Point(11, 601);
            this._lineInsetLabel.Margin = new System.Windows.Forms.Padding(3, 8, 6, 3);
            this._lineInsetLabel.Name = "_lineInsetLabel";
            this._lineInsetLabel.Size = new System.Drawing.Size(127, 20);
            this._lineInsetLabel.TabIndex = 19;
            this._lineInsetLabel.Text = "直线缩进（mm）";
            // 
            // _lineInset
            // 
            this._lineInset.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._lineInset.Dock = System.Windows.Forms.DockStyle.Fill;
            this._lineInset.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._lineInset.Location = new System.Drawing.Point(147, 593);
            this._lineInset.MinimumSize = new System.Drawing.Size(64, 24);
            this._lineInset.Name = "_lineInset";
            this._lineInset.Size = new System.Drawing.Size(144, 32);
            this._lineInset.TabIndex = 20;
            this._lineInset.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // _borderLoopLabel
            // 
            this._borderLoopLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._borderLoopLabel.AutoSize = true;
            this._borderLoopLabel.BackColor = System.Drawing.Color.Transparent;
            this._borderLoopLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._borderLoopLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._borderLoopLabel.Location = new System.Drawing.Point(11, 639);
            this._borderLoopLabel.Margin = new System.Windows.Forms.Padding(3, 8, 6, 3);
            this._borderLoopLabel.Name = "_borderLoopLabel";
            this._borderLoopLabel.Size = new System.Drawing.Size(69, 20);
            this._borderLoopLabel.TabIndex = 21;
            this._borderLoopLabel.Text = "边界环数";
            // 
            // _borderLoopCount
            // 
            this._borderLoopCount.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._borderLoopCount.Dock = System.Windows.Forms.DockStyle.Fill;
            this._borderLoopCount.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._borderLoopCount.Location = new System.Drawing.Point(147, 631);
            this._borderLoopCount.MinimumSize = new System.Drawing.Size(64, 24);
            this._borderLoopCount.Name = "_borderLoopCount";
            this._borderLoopCount.Size = new System.Drawing.Size(144, 32);
            this._borderLoopCount.TabIndex = 22;
            this._borderLoopCount.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // _loopSpacingLabel
            // 
            this._loopSpacingLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._loopSpacingLabel.AutoSize = true;
            this._loopSpacingLabel.BackColor = System.Drawing.Color.Transparent;
            this._loopSpacingLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._loopSpacingLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._loopSpacingLabel.Location = new System.Drawing.Point(11, 677);
            this._loopSpacingLabel.Margin = new System.Windows.Forms.Padding(3, 8, 6, 3);
            this._loopSpacingLabel.Name = "_loopSpacingLabel";
            this._loopSpacingLabel.Size = new System.Drawing.Size(112, 20);
            this._loopSpacingLabel.TabIndex = 23;
            this._loopSpacingLabel.Text = "环间距（mm）";
            // 
            // _loopSpacing
            // 
            this._loopSpacing.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._loopSpacing.Dock = System.Windows.Forms.DockStyle.Fill;
            this._loopSpacing.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._loopSpacing.Location = new System.Drawing.Point(147, 669);
            this._loopSpacing.MinimumSize = new System.Drawing.Size(64, 24);
            this._loopSpacing.Name = "_loopSpacing";
            this._loopSpacing.Size = new System.Drawing.Size(144, 32);
            this._loopSpacing.TabIndex = 24;
            this._loopSpacing.Value = new decimal(new int[] {
            0,
            0,
            0,
            196608});
            // 
            // _crossHatch
            // 
            this._crossHatch.AutoSize = true;
            this._crossHatch.Padding = new System.Windows.Forms.Padding(0);
            this._crossHatch.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._crossHatch, 2);
            this._crossHatch.Cursor = System.Windows.Forms.Cursors.Hand;
            this._crossHatch.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._crossHatch.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._crossHatch.Location = new System.Drawing.Point(11, 707);
            this._crossHatch.Name = "_crossHatch";
            this._crossHatch.Size = new System.Drawing.Size(87, 24);
            this._crossHatch.TabIndex = 25;
            this._crossHatch.Text = "交叉填充";
            // 
            // _headerProcess
            // 
            this._headerProcess.AutoSize = true;
            this._headerProcess.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._headerProcess, 2);
            this._headerProcess.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this._headerProcess.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._headerProcess.Location = new System.Drawing.Point(11, 744);
            this._headerProcess.Margin = new System.Windows.Forms.Padding(3, 10, 3, 2);
            this._headerProcess.Name = "_headerProcess";
            this._headerProcess.Size = new System.Drawing.Size(69, 19);
            this._headerProcess.TabIndex = 26;
            this._headerProcess.Text = "加工属性";
            // 
            // _penNumberLabel
            // 
            this._penNumberLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._penNumberLabel.AutoSize = true;
            this._penNumberLabel.BackColor = System.Drawing.Color.Transparent;
            this._penNumberLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._penNumberLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._penNumberLabel.Location = new System.Drawing.Point(11, 776);
            this._penNumberLabel.Margin = new System.Windows.Forms.Padding(3, 8, 6, 3);
            this._penNumberLabel.Name = "_penNumberLabel";
            this._penNumberLabel.Size = new System.Drawing.Size(99, 20);
            this._penNumberLabel.TabIndex = 28;
            this._penNumberLabel.Text = "选择填充笔号";
            // 
            // _penNumber
            // 
            this._penNumber.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._penNumber.Dock = System.Windows.Forms.DockStyle.Fill;
            this._penNumber.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._penNumber.Location = new System.Drawing.Point(147, 768);
            this._penNumber.MinimumSize = new System.Drawing.Size(64, 24);
            this._penNumber.Name = "_penNumber";
            this._penNumber.Size = new System.Drawing.Size(144, 32);
            this._penNumber.TabIndex = 29;
            this._penNumber.Value = new decimal(new int[] {
            0,
            0,
            0,
            0});
            // 
            // _markCountLabel
            // 
            this._markCountLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._markCountLabel.AutoSize = true;
            this._markCountLabel.BackColor = System.Drawing.Color.Transparent;
            this._markCountLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._markCountLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._markCountLabel.Location = new System.Drawing.Point(11, 814);
            this._markCountLabel.Margin = new System.Windows.Forms.Padding(3, 8, 6, 3);
            this._markCountLabel.Name = "_markCountLabel";
            this._markCountLabel.Size = new System.Drawing.Size(69, 20);
            this._markCountLabel.TabIndex = 30;
            this._markCountLabel.Text = "加工次数";
            // 
            // _markCount
            // 
            this._markCount.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._markCount.Dock = System.Windows.Forms.DockStyle.Fill;
            this._markCount.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._markCount.Location = new System.Drawing.Point(147, 806);
            this._markCount.MinimumSize = new System.Drawing.Size(64, 24);
            this._markCount.Name = "_markCount";
            this._markCount.Size = new System.Drawing.Size(144, 32);
            this._markCount.TabIndex = 31;
            this._markCount.Value = new decimal(new int[] {
            1,
            0,
            0,
            0});
            // 
            // _autoRotate
            // 
            this._autoRotate.AutoSize = true;
            this._autoRotate.Padding = new System.Windows.Forms.Padding(0);
            this._autoRotate.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._autoRotate, 2);
            this._autoRotate.Cursor = System.Windows.Forms.Cursors.Hand;
            this._autoRotate.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._autoRotate.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._autoRotate.Location = new System.Drawing.Point(11, 844);
            this._autoRotate.Name = "_autoRotate";
            this._autoRotate.Size = new System.Drawing.Size(147, 24);
            this._autoRotate.TabIndex = 32;
            this._autoRotate.Text = "自动旋转填充角度";
            // 
            // _autoRotateAngleLabel
            // 
            this._autoRotateAngleLabel.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._autoRotateAngleLabel.AutoSize = true;
            this._autoRotateAngleLabel.BackColor = System.Drawing.Color.Transparent;
            this._autoRotateAngleLabel.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._autoRotateAngleLabel.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._autoRotateAngleLabel.Location = new System.Drawing.Point(11, 882);
            this._autoRotateAngleLabel.Margin = new System.Windows.Forms.Padding(3, 8, 6, 3);
            this._autoRotateAngleLabel.Name = "_autoRotateAngleLabel";
            this._autoRotateAngleLabel.Size = new System.Drawing.Size(105, 20);
            this._autoRotateAngleLabel.TabIndex = 33;
            this._autoRotateAngleLabel.Text = "旋转增量（°）";
            // 
            // _autoRotateAngle
            // 
            this._autoRotateAngle.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._autoRotateAngle.Dock = System.Windows.Forms.DockStyle.Fill;
            this._autoRotateAngle.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._autoRotateAngle.Location = new System.Drawing.Point(147, 874);
            this._autoRotateAngle.MinimumSize = new System.Drawing.Size(64, 24);
            this._autoRotateAngle.Name = "_autoRotateAngle";
            this._autoRotateAngle.Size = new System.Drawing.Size(144, 32);
            this._autoRotateAngle.TabIndex = 34;
            this._autoRotateAngle.Value = new decimal(new int[] {
            90,
            0,
            0,
            0});
            // 
            // _pointMode
            // 
            this._pointMode.Anchor = System.Windows.Forms.AnchorStyles.Left;
            this._pointMode.AutoSize = true;
            this._pointMode.Padding = new System.Windows.Forms.Padding(0);
            this._pointMode.BackColor = System.Drawing.Color.Transparent;
            this._pointMode.Cursor = System.Windows.Forms.Cursors.Hand;
            this._pointMode.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._pointMode.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(238)))), ((int)(((byte)(238)))), ((int)(((byte)(238)))));
            this._pointMode.Location = new System.Drawing.Point(11, 916);
            this._pointMode.Name = "_pointMode";
            this._pointMode.Size = new System.Drawing.Size(130, 24);
            this._pointMode.TabIndex = 35;
            this._pointMode.Text = "点模式（mm）";
            // 
            // _pointSpacing
            // 
            this._pointSpacing.AccessibleName = "点间距（毫米）";
            this._pointSpacing.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._pointSpacing.Dock = System.Windows.Forms.DockStyle.Fill;
            this._pointSpacing.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._pointSpacing.Location = new System.Drawing.Point(147, 912);
            this._pointSpacing.Minimum = new decimal(new int[] {
            0,
            0,
            0,
            0});
            this._pointSpacing.MinimumSize = new System.Drawing.Size(64, 32);
            this._pointSpacing.Name = "_pointSpacing";
            this._pointSpacing.Size = new System.Drawing.Size(144, 32);
            this._pointSpacing.TabIndex = 36;
            this._pointSpacing.Value = new decimal(new int[] {
            1,
            0,
            0,
            65536});
            // 
            // _headerBackground
            // 
            this._headerBackground.AutoSize = true;
            this._headerBackground.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._headerBackground, 2);
            this._headerBackground.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F, System.Drawing.FontStyle.Bold);
            this._headerBackground.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(160)))), ((int)(((byte)(165)))), ((int)(((byte)(180)))));
            this._headerBackground.Location = new System.Drawing.Point(11, 957);
            this._headerBackground.Margin = new System.Windows.Forms.Padding(3, 10, 3, 2);
            this._headerBackground.Name = "_headerBackground";
            this._headerBackground.Size = new System.Drawing.Size(69, 19);
            this._headerBackground.TabIndex = 37;
            this._headerBackground.Text = "背景来源";
            // 
            // _sourceList
            // 
            this._sourceList.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._sourceList.BorderStyle = System.Windows.Forms.BorderStyle.FixedSingle;
            this._layout.SetColumnSpan(this._sourceList, 2);
            this._sourceList.Dock = System.Windows.Forms.DockStyle.Fill;
            this._sourceList.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._sourceList.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(232)))), ((int)(((byte)(237)))), ((int)(((byte)(248)))));
            this._sourceList.IntegralHeight = false;
            this._sourceList.ItemHeight = 20;
            this._sourceList.Location = new System.Drawing.Point(11, 981);
            this._sourceList.Margin = new System.Windows.Forms.Padding(3, 3, 3, 6);
            this._sourceList.Name = "_sourceList";
            this._sourceList.Size = new System.Drawing.Size(280, 120);
            this._sourceList.TabIndex = 38;
            // 
            // _sourceButtons
            // 
            this._sourceButtons.AutoSize = true;
            this._layout.SetColumnSpan(this._sourceButtons, 2);
            this._sourceButtons.Controls.Add(this._pickSources);
            this._sourceButtons.Controls.Add(this._editSource);
            this._sourceButtons.Controls.Add(this._moveUpSource);
            this._sourceButtons.Controls.Add(this._moveDownSource);
            this._sourceButtons.Controls.Add(this._removeSource);
            this._sourceButtons.Dock = System.Windows.Forms.DockStyle.Fill;
            this._sourceButtons.Location = new System.Drawing.Point(8, 1107);
            this._sourceButtons.Margin = new System.Windows.Forms.Padding(0, 0, 0, 4);
            this._sourceButtons.Name = "_sourceButtons";
            this._sourceButtons.Size = new System.Drawing.Size(286, 68);
            this._sourceButtons.TabIndex = 39;
            // 
            // _pickSources
            // 
            this._pickSources.Cursor = System.Windows.Forms.Cursors.Hand;
            this._pickSources.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._pickSources.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._pickSources.Location = new System.Drawing.Point(0, 0);
            this._pickSources.Margin = new System.Windows.Forms.Padding(0, 0, 6, 6);
            this._pickSources.Name = "_pickSources";
            this._pickSources.Size = new System.Drawing.Size(120, 28);
            this._pickSources.TabIndex = 0;
            this._pickSources.Text = "选择背景曲线…";
            this._pickSources.UseVisualStyleBackColor = false;
            // 
            // _editSource
            // 
            this._editSource.Cursor = System.Windows.Forms.Cursors.Hand;
            this._editSource.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._editSource.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._editSource.Location = new System.Drawing.Point(126, 0);
            this._editSource.Margin = new System.Windows.Forms.Padding(0, 0, 6, 6);
            this._editSource.Name = "_editSource";
            this._editSource.Size = new System.Drawing.Size(80, 28);
            this._editSource.TabIndex = 1;
            this._editSource.Text = "位置尺寸…";
            this._editSource.UseVisualStyleBackColor = false;
            // 
            // _moveUpSource
            // 
            this._moveUpSource.Cursor = System.Windows.Forms.Cursors.Hand;
            this._moveUpSource.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._moveUpSource.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._moveUpSource.Location = new System.Drawing.Point(212, 0);
            this._moveUpSource.Margin = new System.Windows.Forms.Padding(0, 0, 6, 6);
            this._moveUpSource.Name = "_moveUpSource";
            this._moveUpSource.Size = new System.Drawing.Size(60, 28);
            this._moveUpSource.TabIndex = 1;
            this._moveUpSource.Text = "上移";
            this._moveUpSource.UseVisualStyleBackColor = false;
            // 
            // _moveDownSource
            // 
            this._moveDownSource.Cursor = System.Windows.Forms.Cursors.Hand;
            this._moveDownSource.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._moveDownSource.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._moveDownSource.Location = new System.Drawing.Point(0, 34);
            this._moveDownSource.Margin = new System.Windows.Forms.Padding(0, 0, 6, 6);
            this._moveDownSource.Name = "_moveDownSource";
            this._moveDownSource.Size = new System.Drawing.Size(60, 28);
            this._moveDownSource.TabIndex = 2;
            this._moveDownSource.Text = "下移";
            this._moveDownSource.UseVisualStyleBackColor = false;
            // 
            // _removeSource
            // 
            this._removeSource.Cursor = System.Windows.Forms.Cursors.Hand;
            this._removeSource.FlatStyle = System.Windows.Forms.FlatStyle.Flat;
            this._removeSource.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._removeSource.Location = new System.Drawing.Point(66, 34);
            this._removeSource.Margin = new System.Windows.Forms.Padding(0, 0, 6, 6);
            this._removeSource.Name = "_removeSource";
            this._removeSource.Size = new System.Drawing.Size(60, 28);
            this._removeSource.TabIndex = 3;
            this._removeSource.Text = "移除";
            this._removeSource.UseVisualStyleBackColor = false;
            // 
            // _status
            // 
            this._status.AutoSize = true;
            this._status.BackColor = System.Drawing.Color.Transparent;
            this._layout.SetColumnSpan(this._status, 2);
            this._status.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this._status.ForeColor = System.Drawing.Color.FromArgb(((int)(((byte)(239)))), ((int)(((byte)(166)))), ((int)(((byte)(181)))));
            this._status.Location = new System.Drawing.Point(11, 1183);
            this._status.Margin = new System.Windows.Forms.Padding(3, 4, 3, 3);
            this._status.MaximumSize = new System.Drawing.Size(300, 0);
            this._status.Name = "_status";
            this._status.Size = new System.Drawing.Size(0, 20);
            this._status.TabIndex = 40;
            this._status.Visible = false;
            // 
            // HatchControl
            // 
            this.AutoScaleDimensions = new System.Drawing.SizeF(9F, 20F);
            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.Font;
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.Controls.Add(this._layout);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.ForeColor = System.Drawing.Color.Gainsboro;
            this.Name = "HatchControl";
            this.Size = new System.Drawing.Size(302, 1201);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this._sourceButtons.ResumeLayout(false);
            this.ResumeLayout(false);

        }

        #endregion

        private FlatCheckBox _outlineOnce;
    }
}
