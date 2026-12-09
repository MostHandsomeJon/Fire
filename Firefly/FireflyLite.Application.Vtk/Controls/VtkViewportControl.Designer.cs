namespace FireflyLite.Application.Vtk
{
    partial class VtkViewportControl
    {
        private System.Windows.Forms.Panel viewportHost;
        private System.Windows.Forms.Label viewportPlaceholder;
        private System.Windows.Forms.Label modelInfoOverlay;
        private System.Windows.Forms.TableLayoutPanel viewPad;
        private System.Windows.Forms.Label viewCaption;
        private FireflyLite.Application.UI.ControlStyle.IconButton leftView;
        private FireflyLite.Application.UI.ControlStyle.IconButton topView;
        private FireflyLite.Application.UI.ControlStyle.IconButton rightView;
        private FireflyLite.Application.UI.ControlStyle.IconButton frontView;
        private FireflyLite.Application.UI.ControlStyle.IconButton defaultView;
        private FireflyLite.Application.UI.ControlStyle.IconButton backView;

        private void InitializeComponent()
        {
            this.viewportHost = new System.Windows.Forms.Panel();
            this.viewportPlaceholder = new System.Windows.Forms.Label();
            this.modelInfoOverlay = new System.Windows.Forms.Label();
            this.viewPad = new System.Windows.Forms.TableLayoutPanel();
            this.viewCaption = new System.Windows.Forms.Label();
            this.leftView = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.topView = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.rightView = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.frontView = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.defaultView = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.backView = new FireflyLite.Application.UI.ControlStyle.IconButton();
            this.viewportHost.SuspendLayout();
            this.viewPad.SuspendLayout();
            this.SuspendLayout();

            this.viewportPlaceholder.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewportPlaceholder.Name = "viewportPlaceholder";
            this.viewportPlaceholder.Text = "VTK 三维视口";
            this.viewportPlaceholder.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;
            this.viewportPlaceholder.ForeColor = System.Drawing.Color.FromArgb(163, 178, 201);

            this.modelInfoOverlay.AutoSize = true;
            this.modelInfoOverlay.Location = new System.Drawing.Point(16, 16);
            this.modelInfoOverlay.Name = "modelInfoOverlay";
            this.modelInfoOverlay.Text = "模型信息\r\n当前模型：无";
            this.modelInfoOverlay.ForeColor = System.Drawing.Color.FromArgb(163, 178, 201);

            this.viewPad.Anchor = System.Windows.Forms.AnchorStyles.Top | System.Windows.Forms.AnchorStyles.Right;
            this.viewPad.ColumnCount = 3;
            this.viewPad.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.3333F));
            this.viewPad.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.3333F));
            this.viewPad.ColumnStyles.Add(new System.Windows.Forms.ColumnStyle(System.Windows.Forms.SizeType.Percent, 33.3334F));
            this.viewPad.RowCount = 3;
            this.viewPad.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Absolute, 24F));
            this.viewPad.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.viewPad.RowStyles.Add(new System.Windows.Forms.RowStyle(System.Windows.Forms.SizeType.Percent, 50F));
            this.viewPad.Location = new System.Drawing.Point(404, 14);
            this.viewPad.Name = "viewPad";
            this.viewPad.Size = new System.Drawing.Size(180, 108);
            this.viewPad.Controls.Add(this.viewCaption, 0, 0);
            this.viewPad.SetColumnSpan(this.viewCaption, 3);
            this.viewPad.Controls.Add(this.leftView, 0, 1);
            this.viewPad.Controls.Add(this.topView, 1, 1);
            this.viewPad.Controls.Add(this.rightView, 2, 1);
            this.viewPad.Controls.Add(this.frontView, 0, 2);
            this.viewPad.Controls.Add(this.defaultView, 1, 2);
            this.viewPad.Controls.Add(this.backView, 2, 2);

            this.viewCaption.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewCaption.Name = "viewCaption";
            this.viewCaption.Text = "视角";
            this.viewCaption.TextAlign = System.Drawing.ContentAlignment.MiddleCenter;

            this.leftView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.leftView.CornerRadius = 4;
            this.leftView.Name = "leftView";
            this.leftView.Text = "左";

            this.topView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.topView.CornerRadius = 4;
            this.topView.Name = "topView";
            this.topView.Text = "顶";

            this.rightView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.rightView.CornerRadius = 4;
            this.rightView.Name = "rightView";
            this.rightView.Text = "右";

            this.frontView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.frontView.CornerRadius = 4;
            this.frontView.Name = "frontView";
            this.frontView.Text = "前";

            this.defaultView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.defaultView.CornerRadius = 4;
            this.defaultView.Name = "defaultView";
            this.defaultView.Text = "⊙";

            this.backView.Dock = System.Windows.Forms.DockStyle.Fill;
            this.backView.CornerRadius = 4;
            this.backView.Name = "backView";
            this.backView.Text = "后";

            this.viewportHost.BackColor = System.Drawing.Color.FromArgb(31, 43, 61);
            this.viewportHost.Size = new System.Drawing.Size(600, 400);
            this.viewportHost.Controls.Add(this.modelInfoOverlay);
            this.viewportHost.Controls.Add(this.viewPad);
            this.viewportHost.Controls.Add(this.viewportPlaceholder);
            this.viewportHost.Dock = System.Windows.Forms.DockStyle.Fill;
            this.viewportHost.Name = "viewportHost";

            this.AutoScaleMode = System.Windows.Forms.AutoScaleMode.None;
            this.Name = "VtkViewportControl";
            this.Size = new System.Drawing.Size(600, 400);
            this.Controls.Add(this.viewportHost);
            this.viewPad.ResumeLayout(false);
            this.viewportHost.ResumeLayout(false);
            this.viewportHost.PerformLayout();
            this.ResumeLayout(false);
        }
    }
}
