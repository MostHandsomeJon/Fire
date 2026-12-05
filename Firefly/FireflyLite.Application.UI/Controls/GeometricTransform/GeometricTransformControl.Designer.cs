using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    partial class GeometricTransformControl
    {
        private PageTabControl tabs;
        private TabPage moveTab;
        private TabPage rotateTab;
        private TabPage scaleTab;
        private TabPage mirrorTab;
        private TabPage skewTab;
        private MoveControl moveControl;
        private RotateControl rotateControl;
        private ScaleControl scaleControl;
        private MirrorControl mirrorControl;
        private SkewControl skewControl;
        private FlowLayoutPanel actions;
        private FlatCheckBox preview;
        private SecondaryButton reset;
        private SecondaryButton applyToCopy;
        private PrimaryButton apply;

        private void InitializeComponent()
        {
            this.tabs = new PageTabControl();
            this.moveTab = new TabPage();
            this.rotateTab = new TabPage();
            this.scaleTab = new TabPage();
            this.mirrorTab = new TabPage();
            this.skewTab = new TabPage();
            this.moveControl = new MoveControl();
            this.rotateControl = new RotateControl();
            this.scaleControl = new ScaleControl();
            this.mirrorControl = new MirrorControl();
            this.skewControl = new SkewControl();
            this.actions = new FlowLayoutPanel();
            this.preview = new FlatCheckBox();
            this.reset = new SecondaryButton();
            this.applyToCopy = new SecondaryButton();
            this.apply = new PrimaryButton();
            this.tabs.SuspendLayout();
            this.moveTab.SuspendLayout();
            this.rotateTab.SuspendLayout();
            this.scaleTab.SuspendLayout();
            this.mirrorTab.SuspendLayout();
            this.skewTab.SuspendLayout();
            this.actions.SuspendLayout();
            this.SuspendLayout();
            // 
            // tabs
            // 
            this.tabs.Controls.Add(this.moveTab);
            this.tabs.Controls.Add(this.rotateTab);
            this.tabs.Controls.Add(this.scaleTab);
            this.tabs.Controls.Add(this.mirrorTab);
            this.tabs.Controls.Add(this.skewTab);
            this.tabs.Dock = DockStyle.Fill;
            this.tabs.ItemSize = new Size(80, 28);
            this.tabs.Name = "tabs";
            this.tabs.SelectedIndex = 0;
            this.tabs.TabIndex = 0;
            // 
            // moveTab
            // 
            this.moveTab.BackColor = Color.FromArgb(42, 44, 70);
            this.moveTab.Controls.Add(this.moveControl);
            this.moveTab.Name = "moveTab";
            this.moveTab.TabIndex = 0;
            this.moveTab.Text = "↔ 移动";
            // 
            // rotateTab
            // 
            this.rotateTab.BackColor = Color.FromArgb(42, 44, 70);
            this.rotateTab.Controls.Add(this.rotateControl);
            this.rotateTab.Name = "rotateTab";
            this.rotateTab.TabIndex = 1;
            this.rotateTab.Text = "↻ 旋转";
            // 
            // scaleTab
            // 
            this.scaleTab.BackColor = Color.FromArgb(42, 44, 70);
            this.scaleTab.Controls.Add(this.scaleControl);
            this.scaleTab.Name = "scaleTab";
            this.scaleTab.TabIndex = 2;
            this.scaleTab.Text = "⤢ 缩放";
            // 
            // mirrorTab
            // 
            this.mirrorTab.BackColor = Color.FromArgb(42, 44, 70);
            this.mirrorTab.Controls.Add(this.mirrorControl);
            this.mirrorTab.Name = "mirrorTab";
            this.mirrorTab.TabIndex = 3;
            this.mirrorTab.Text = "⇋ 镜像";
            // 
            // skewTab
            // 
            this.skewTab.BackColor = Color.FromArgb(42, 44, 70);
            this.skewTab.Controls.Add(this.skewControl);
            this.skewTab.Name = "skewTab";
            this.skewTab.TabIndex = 4;
            this.skewTab.Text = "▱ 倾斜";
            // 
            // moveControl
            // 
            this.moveControl.Dock = DockStyle.Fill;
            this.moveControl.Name = "moveControl";
            this.moveControl.TabIndex = 0;
            // 
            // rotateControl
            // 
            this.rotateControl.Dock = DockStyle.Fill;
            this.rotateControl.Name = "rotateControl";
            this.rotateControl.TabIndex = 0;
            // 
            // scaleControl
            // 
            this.scaleControl.Dock = DockStyle.Fill;
            this.scaleControl.Name = "scaleControl";
            this.scaleControl.TabIndex = 0;
            // 
            // mirrorControl
            // 
            this.mirrorControl.Dock = DockStyle.Fill;
            this.mirrorControl.Name = "mirrorControl";
            this.mirrorControl.TabIndex = 0;
            // 
            // skewControl
            // 
            this.skewControl.Dock = DockStyle.Fill;
            this.skewControl.Name = "skewControl";
            this.skewControl.TabIndex = 0;
            // 
            // actions
            // 
            this.actions.AutoSize = true;
            this.actions.Controls.Add(this.preview);
            this.actions.Controls.Add(this.reset);
            this.actions.Controls.Add(this.applyToCopy);
            this.actions.Controls.Add(this.apply);
            this.actions.Dock = DockStyle.Bottom;
            this.actions.Name = "actions";
            this.actions.Padding = new Padding(6, 4, 6, 4);
            this.actions.TabIndex = 1;
            // 
            // preview
            // 
            this.preview.AutoSize = true;
            this.preview.Padding = new Padding(0);
            this.preview.Margin = new Padding(3, 8, 3, 3);
            this.preview.Name = "preview";
            this.preview.TabIndex = 0;
            this.preview.Text = "实时预览";
            // 
            // reset
            // 
            this.reset.Name = "reset";
            this.reset.Size = new Size(72, 28);
            this.reset.TabIndex = 1;
            this.reset.Text = "重置";
            // 
            // applyToCopy
            // 
            this.applyToCopy.Name = "applyToCopy";
            this.applyToCopy.Size = new Size(96, 28);
            this.applyToCopy.TabIndex = 2;
            this.applyToCopy.Text = "应用至副本";
            // 
            // apply
            // 
            this.apply.Name = "apply";
            this.apply.Size = new Size(72, 28);
            this.apply.TabIndex = 3;
            this.apply.Text = "应用";
            // 
            // GeometricTransformControl
            // 
            this.BackColor = Color.FromArgb(42, 44, 70);
            this.Controls.Add(this.tabs);
            this.Controls.Add(this.actions);
            this.ForeColor = Color.Gainsboro;
            this.Name = "GeometricTransformControl";
            this.Size = new Size(420, 360);
            this.tabs.ResumeLayout(false);
            this.moveTab.ResumeLayout(false);
            this.rotateTab.ResumeLayout(false);
            this.scaleTab.ResumeLayout(false);
            this.mirrorTab.ResumeLayout(false);
            this.skewTab.ResumeLayout(false);
            this.actions.ResumeLayout(false);
            this.actions.PerformLayout();
            this.ResumeLayout(false);
            this.PerformLayout();
        }
    }
}
