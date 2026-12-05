using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls.Hatch
{
    partial class HatchBoundsPreview
    {
        /// <summary>
        /// 必需的设计器变量。
        /// </summary>
        private System.ComponentModel.IContainer components = null;

        /// <summary>
        /// 清理所有正在使用的资源。
        /// </summary>
        /// <param name="disposing">为 true 时释放托管资源。</param>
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
        /// 设计器生成的外观设置。只包含属性赋值，请在设计器的属性窗口中调整。
        /// </summary>
        private void InitializeComponent()
        {
            this.BackColor = System.Drawing.Color.FromArgb(24, 25, 38);
            this.Font = new System.Drawing.Font("Microsoft YaHei UI", 9F);
            this.ForeColor = System.Drawing.Color.FromArgb(170, 178, 198);
            this.Name = "HatchBoundsPreview";
            this.Size = new System.Drawing.Size(420, 200);
        }

        #endregion
    }
}
