namespace FireflyLite.Application.UI.Controls
{
    partial class ArrayDirectionSelector
    {
        private System.ComponentModel.IContainer components = null;
        private SegmentChoice _choice;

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
            this._choice = new FireflyLite.Application.UI.Controls.SegmentChoice();
            this.SuspendLayout();
            // 
            // _choice
            // 
            this._choice.Dock = System.Windows.Forms.DockStyle.Fill;
            this._choice.Location = new System.Drawing.Point(0, 0);
            this._choice.LeftCaption = "单方向阵列";
            this._choice.Name = "_choice";
            this._choice.RightCaption = "双方向阵列";
            this._choice.Size = new System.Drawing.Size(240, 28);
            this._choice.TabIndex = 0;
            this._choice.SelectedIndexChanged += new System.EventHandler(this.OnChoiceChanged);
            // 
            // ArrayDirectionSelector
            // 
            this.BackColor = System.Drawing.Color.Transparent;
            this.Controls.Add(this._choice);
            this.MinimumSize = new System.Drawing.Size(160, 28);
            this.Name = "ArrayDirectionSelector";
            this.Size = new System.Drawing.Size(240, 28);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
