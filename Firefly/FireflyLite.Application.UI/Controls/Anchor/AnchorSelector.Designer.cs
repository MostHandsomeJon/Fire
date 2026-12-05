namespace FireflyLite.Application.UI.Controls
{
    partial class AnchorSelector
    {
        private System.ComponentModel.IContainer components = null;
        private System.Windows.Forms.TableLayoutPanel _grid;
        private System.Windows.Forms.Panel _topLeft;
        private System.Windows.Forms.Panel _topLeftDot;
        private System.Windows.Forms.Panel _topCenter;
        private System.Windows.Forms.Panel _topCenterDot;
        private System.Windows.Forms.Panel _topRight;
        private System.Windows.Forms.Panel _topRightDot;
        private System.Windows.Forms.Panel _middleLeft;
        private System.Windows.Forms.Panel _middleLeftDot;
        private System.Windows.Forms.Panel _middleCenter;
        private System.Windows.Forms.Panel _middleCenterDot;
        private System.Windows.Forms.Panel _middleRight;
        private System.Windows.Forms.Panel _middleRightDot;
        private System.Windows.Forms.Panel _bottomLeft;
        private System.Windows.Forms.Panel _bottomLeftDot;
        private System.Windows.Forms.Panel _bottomCenter;
        private System.Windows.Forms.Panel _bottomCenterDot;
        private System.Windows.Forms.Panel _bottomRight;
        private System.Windows.Forms.Panel _bottomRightDot;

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
            this._grid = new System.Windows.Forms.TableLayoutPanel();
            this._topLeft = new System.Windows.Forms.Panel();
            this._topLeftDot = new System.Windows.Forms.Panel();
            this._topCenter = new System.Windows.Forms.Panel();
            this._topCenterDot = new System.Windows.Forms.Panel();
            this._topRight = new System.Windows.Forms.Panel();
            this._topRightDot = new System.Windows.Forms.Panel();
            this._middleLeft = new System.Windows.Forms.Panel();
            this._middleLeftDot = new System.Windows.Forms.Panel();
            this._middleCenter = new System.Windows.Forms.Panel();
            this._middleCenterDot = new System.Windows.Forms.Panel();
            this._middleRight = new System.Windows.Forms.Panel();
            this._middleRightDot = new System.Windows.Forms.Panel();
            this._bottomLeft = new System.Windows.Forms.Panel();
            this._bottomLeftDot = new System.Windows.Forms.Panel();
            this._bottomCenter = new System.Windows.Forms.Panel();
            this._bottomCenterDot = new System.Windows.Forms.Panel();
            this._bottomRight = new System.Windows.Forms.Panel();
            this._bottomRightDot = new System.Windows.Forms.Panel();
            this._grid.SuspendLayout();
            this._topLeft.SuspendLayout();
            this._topCenter.SuspendLayout();
            this._topRight.SuspendLayout();
            this._middleLeft.SuspendLayout();
            this._middleCenter.SuspendLayout();
            this._middleRight.SuspendLayout();
            this._bottomLeft.SuspendLayout();
            this._bottomCenter.SuspendLayout();
            this._bottomRight.SuspendLayout();
            this.SuspendLayout();
            // 
            // _grid
            // 
            this._grid.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this._grid.ColumnCount = 3;
            this._grid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33F));
            this._grid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.33F));
            this._grid.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.34F));
            this._grid.Controls.Add(this._topLeft, 0, 0);
            this._grid.Controls.Add(this._topCenter, 1, 0);
            this._grid.Controls.Add(this._topRight, 2, 0);
            this._grid.Controls.Add(this._middleLeft, 0, 1);
            this._grid.Controls.Add(this._middleCenter, 1, 1);
            this._grid.Controls.Add(this._middleRight, 2, 1);
            this._grid.Controls.Add(this._bottomLeft, 0, 2);
            this._grid.Controls.Add(this._bottomCenter, 1, 2);
            this._grid.Controls.Add(this._bottomRight, 2, 2);
            this._grid.Dock = System.Windows.Forms.DockStyle.Fill;
            this._grid.Location = new System.Drawing.Point(0, 0);
            this._grid.Name = "_grid";
            this._grid.RowCount = 3;
            this._grid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 33.33F));
            this._grid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 33.33F));
            this._grid.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 33.34F));
            this._grid.Size = new System.Drawing.Size(84, 84);
            this._grid.TabIndex = 0;
            // 
            // _topLeftDot
            // 
            this._topLeftDot.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(178)))), ((int)(((byte)(198)))));
            this._topLeftDot.Location = new System.Drawing.Point(10, 10);
            this._topLeftDot.Name = "_topLeftDot";
            this._topLeftDot.Size = new System.Drawing.Size(3, 3);
            this._topLeftDot.TabIndex = 0;
            this._topLeftDot.Click += new System.EventHandler(this.OnCellClick);
            // 
            // _topLeft
            // 
            this._topLeft.AccessibleName = "左上";
            this._topLeft.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._topLeft.Controls.Add(this._topLeftDot);
            this._topLeft.Cursor = System.Windows.Forms.Cursors.Hand;
            this._topLeft.Dock = System.Windows.Forms.DockStyle.Fill;
            this._topLeft.Location = new System.Drawing.Point(2, 2);
            this._topLeft.Margin = new System.Windows.Forms.Padding(2);
            this._topLeft.Name = "_topLeft";
            this._topLeft.Size = new System.Drawing.Size(23, 23);
            this._topLeft.TabIndex = 0;
            this._topLeft.Click += new System.EventHandler(this.OnCellClick);
            this._topLeft.Resize += new System.EventHandler(this.OnCellResize);
            // 
            // _topCenterDot
            // 
            this._topCenterDot.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(178)))), ((int)(((byte)(198)))));
            this._topCenterDot.Location = new System.Drawing.Point(10, 10);
            this._topCenterDot.Name = "_topCenterDot";
            this._topCenterDot.Size = new System.Drawing.Size(3, 3);
            this._topCenterDot.TabIndex = 0;
            this._topCenterDot.Click += new System.EventHandler(this.OnCellClick);
            // 
            // _topCenter
            // 
            this._topCenter.AccessibleName = "中上";
            this._topCenter.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._topCenter.Controls.Add(this._topCenterDot);
            this._topCenter.Cursor = System.Windows.Forms.Cursors.Hand;
            this._topCenter.Dock = System.Windows.Forms.DockStyle.Fill;
            this._topCenter.Location = new System.Drawing.Point(29, 2);
            this._topCenter.Margin = new System.Windows.Forms.Padding(2);
            this._topCenter.Name = "_topCenter";
            this._topCenter.Size = new System.Drawing.Size(24, 23);
            this._topCenter.TabIndex = 1;
            this._topCenter.Click += new System.EventHandler(this.OnCellClick);
            this._topCenter.Resize += new System.EventHandler(this.OnCellResize);
            // 
            // _topRightDot
            // 
            this._topRightDot.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(178)))), ((int)(((byte)(198)))));
            this._topRightDot.Location = new System.Drawing.Point(10, 10);
            this._topRightDot.Name = "_topRightDot";
            this._topRightDot.Size = new System.Drawing.Size(3, 3);
            this._topRightDot.TabIndex = 0;
            this._topRightDot.Click += new System.EventHandler(this.OnCellClick);
            // 
            // _topRight
            // 
            this._topRight.AccessibleName = "右上";
            this._topRight.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._topRight.Controls.Add(this._topRightDot);
            this._topRight.Cursor = System.Windows.Forms.Cursors.Hand;
            this._topRight.Dock = System.Windows.Forms.DockStyle.Fill;
            this._topRight.Location = new System.Drawing.Point(57, 2);
            this._topRight.Margin = new System.Windows.Forms.Padding(2);
            this._topRight.Name = "_topRight";
            this._topRight.Size = new System.Drawing.Size(25, 23);
            this._topRight.TabIndex = 2;
            this._topRight.Click += new System.EventHandler(this.OnCellClick);
            this._topRight.Resize += new System.EventHandler(this.OnCellResize);
            // 
            // _middleLeftDot
            // 
            this._middleLeftDot.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(178)))), ((int)(((byte)(198)))));
            this._middleLeftDot.Location = new System.Drawing.Point(10, 10);
            this._middleLeftDot.Name = "_middleLeftDot";
            this._middleLeftDot.Size = new System.Drawing.Size(3, 3);
            this._middleLeftDot.TabIndex = 0;
            this._middleLeftDot.Click += new System.EventHandler(this.OnCellClick);
            // 
            // _middleLeft
            // 
            this._middleLeft.AccessibleName = "左中";
            this._middleLeft.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._middleLeft.Controls.Add(this._middleLeftDot);
            this._middleLeft.Cursor = System.Windows.Forms.Cursors.Hand;
            this._middleLeft.Dock = System.Windows.Forms.DockStyle.Fill;
            this._middleLeft.Location = new System.Drawing.Point(2, 29);
            this._middleLeft.Margin = new System.Windows.Forms.Padding(2);
            this._middleLeft.Name = "_middleLeft";
            this._middleLeft.Size = new System.Drawing.Size(23, 24);
            this._middleLeft.TabIndex = 3;
            this._middleLeft.Click += new System.EventHandler(this.OnCellClick);
            this._middleLeft.Resize += new System.EventHandler(this.OnCellResize);
            // 
            // _middleCenterDot
            // 
            this._middleCenterDot.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(178)))), ((int)(((byte)(198)))));
            this._middleCenterDot.Location = new System.Drawing.Point(10, 10);
            this._middleCenterDot.Name = "_middleCenterDot";
            this._middleCenterDot.Size = new System.Drawing.Size(3, 3);
            this._middleCenterDot.TabIndex = 0;
            this._middleCenterDot.Click += new System.EventHandler(this.OnCellClick);
            // 
            // _middleCenter
            // 
            this._middleCenter.AccessibleName = "中心";
            this._middleCenter.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._middleCenter.Controls.Add(this._middleCenterDot);
            this._middleCenter.Cursor = System.Windows.Forms.Cursors.Hand;
            this._middleCenter.Dock = System.Windows.Forms.DockStyle.Fill;
            this._middleCenter.Location = new System.Drawing.Point(29, 29);
            this._middleCenter.Margin = new System.Windows.Forms.Padding(2);
            this._middleCenter.Name = "_middleCenter";
            this._middleCenter.Size = new System.Drawing.Size(24, 24);
            this._middleCenter.TabIndex = 4;
            this._middleCenter.Click += new System.EventHandler(this.OnCellClick);
            this._middleCenter.Resize += new System.EventHandler(this.OnCellResize);
            // 
            // _middleRightDot
            // 
            this._middleRightDot.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(178)))), ((int)(((byte)(198)))));
            this._middleRightDot.Location = new System.Drawing.Point(10, 10);
            this._middleRightDot.Name = "_middleRightDot";
            this._middleRightDot.Size = new System.Drawing.Size(3, 3);
            this._middleRightDot.TabIndex = 0;
            this._middleRightDot.Click += new System.EventHandler(this.OnCellClick);
            // 
            // _middleRight
            // 
            this._middleRight.AccessibleName = "右中";
            this._middleRight.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._middleRight.Controls.Add(this._middleRightDot);
            this._middleRight.Cursor = System.Windows.Forms.Cursors.Hand;
            this._middleRight.Dock = System.Windows.Forms.DockStyle.Fill;
            this._middleRight.Location = new System.Drawing.Point(57, 29);
            this._middleRight.Margin = new System.Windows.Forms.Padding(2);
            this._middleRight.Name = "_middleRight";
            this._middleRight.Size = new System.Drawing.Size(25, 24);
            this._middleRight.TabIndex = 5;
            this._middleRight.Click += new System.EventHandler(this.OnCellClick);
            this._middleRight.Resize += new System.EventHandler(this.OnCellResize);
            // 
            // _bottomLeftDot
            // 
            this._bottomLeftDot.BackColor = System.Drawing.Color.White;
            this._bottomLeftDot.Location = new System.Drawing.Point(9, 9);
            this._bottomLeftDot.Name = "_bottomLeftDot";
            this._bottomLeftDot.Size = new System.Drawing.Size(5, 5);
            this._bottomLeftDot.TabIndex = 0;
            this._bottomLeftDot.Click += new System.EventHandler(this.OnCellClick);
            // 
            // _bottomLeft
            // 
            this._bottomLeft.AccessibleName = "左下";
            this._bottomLeft.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(36)))), ((int)(((byte)(110)))), ((int)(((byte)(150)))));
            this._bottomLeft.Controls.Add(this._bottomLeftDot);
            this._bottomLeft.Cursor = System.Windows.Forms.Cursors.Hand;
            this._bottomLeft.Dock = System.Windows.Forms.DockStyle.Fill;
            this._bottomLeft.Location = new System.Drawing.Point(2, 57);
            this._bottomLeft.Margin = new System.Windows.Forms.Padding(2);
            this._bottomLeft.Name = "_bottomLeft";
            this._bottomLeft.Size = new System.Drawing.Size(23, 25);
            this._bottomLeft.TabIndex = 6;
            this._bottomLeft.Click += new System.EventHandler(this.OnCellClick);
            this._bottomLeft.Resize += new System.EventHandler(this.OnCellResize);
            // 
            // _bottomCenterDot
            // 
            this._bottomCenterDot.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(178)))), ((int)(((byte)(198)))));
            this._bottomCenterDot.Location = new System.Drawing.Point(10, 10);
            this._bottomCenterDot.Name = "_bottomCenterDot";
            this._bottomCenterDot.Size = new System.Drawing.Size(3, 3);
            this._bottomCenterDot.TabIndex = 0;
            this._bottomCenterDot.Click += new System.EventHandler(this.OnCellClick);
            // 
            // _bottomCenter
            // 
            this._bottomCenter.AccessibleName = "中下";
            this._bottomCenter.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._bottomCenter.Controls.Add(this._bottomCenterDot);
            this._bottomCenter.Cursor = System.Windows.Forms.Cursors.Hand;
            this._bottomCenter.Dock = System.Windows.Forms.DockStyle.Fill;
            this._bottomCenter.Location = new System.Drawing.Point(29, 57);
            this._bottomCenter.Margin = new System.Windows.Forms.Padding(2);
            this._bottomCenter.Name = "_bottomCenter";
            this._bottomCenter.Size = new System.Drawing.Size(24, 25);
            this._bottomCenter.TabIndex = 7;
            this._bottomCenter.Click += new System.EventHandler(this.OnCellClick);
            this._bottomCenter.Resize += new System.EventHandler(this.OnCellResize);
            // 
            // _bottomRightDot
            // 
            this._bottomRightDot.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(170)))), ((int)(((byte)(178)))), ((int)(((byte)(198)))));
            this._bottomRightDot.Location = new System.Drawing.Point(10, 10);
            this._bottomRightDot.Name = "_bottomRightDot";
            this._bottomRightDot.Size = new System.Drawing.Size(3, 3);
            this._bottomRightDot.TabIndex = 0;
            this._bottomRightDot.Click += new System.EventHandler(this.OnCellClick);
            // 
            // _bottomRight
            // 
            this._bottomRight.AccessibleName = "右下";
            this._bottomRight.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(34)))), ((int)(((byte)(35)))), ((int)(((byte)(55)))));
            this._bottomRight.Controls.Add(this._bottomRightDot);
            this._bottomRight.Cursor = System.Windows.Forms.Cursors.Hand;
            this._bottomRight.Dock = System.Windows.Forms.DockStyle.Fill;
            this._bottomRight.Location = new System.Drawing.Point(57, 57);
            this._bottomRight.Margin = new System.Windows.Forms.Padding(2);
            this._bottomRight.Name = "_bottomRight";
            this._bottomRight.Size = new System.Drawing.Size(25, 25);
            this._bottomRight.TabIndex = 8;
            this._bottomRight.Click += new System.EventHandler(this.OnCellClick);
            this._bottomRight.Resize += new System.EventHandler(this.OnCellResize);
            // 
            // AnchorSelector
            // 
            this.AccessibleName = "对象定位点";
            this.BackColor = System.Drawing.Color.FromArgb(((int)(((byte)(42)))), ((int)(((byte)(44)))), ((int)(((byte)(70)))));
            this.Controls.Add(this._grid);
            this.Cursor = System.Windows.Forms.Cursors.Hand;
            this.MinimumSize = new System.Drawing.Size(60, 60);
            this.Name = "AnchorSelector";
            this.Size = new System.Drawing.Size(84, 84);
            this.TabStop = true;
            this._grid.ResumeLayout(false);
            this._topLeft.ResumeLayout(false);
            this._topCenter.ResumeLayout(false);
            this._topRight.ResumeLayout(false);
            this._middleLeft.ResumeLayout(false);
            this._middleCenter.ResumeLayout(false);
            this._middleRight.ResumeLayout(false);
            this._bottomLeft.ResumeLayout(false);
            this._bottomCenter.ResumeLayout(false);
            this._bottomRight.ResumeLayout(false);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
