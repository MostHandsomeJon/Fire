namespace FireflyLite.Application.UI.Controls
{
    partial class ArrayPrioritySelector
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
            this._choice.LeftCaption = "横排优先";
            this._choice.Name = "_choice";
            this._choice.RightCaption = "竖排优先";
            this._choice.Size = new System.Drawing.Size(240, 28);
            this._choice.TabIndex = 0;
            this._choice.SelectedIndexChanged += new System.EventHandler(this.OnChoiceChanged);
            // 
            // ArrayPrioritySelector
            // 
            this.BackColor = System.Drawing.Color.Transparent;
            this.Controls.Add(this._choice);
            this.MinimumSize = new System.Drawing.Size(160, 28);
            this.Name = "ArrayPrioritySelector";
            this.Size = new System.Drawing.Size(240, 28);
            this.ResumeLayout(false);
        }

        #endregion
    }
}
