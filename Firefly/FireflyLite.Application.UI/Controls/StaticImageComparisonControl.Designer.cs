using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Controls
{
    partial class StaticImageComparisonControl
    {
        #region 设计器字段

        /// <summary>顶部显示开关及普通浏览容器。</summary>
        private TableLayoutPanel _layout;
        private CheckBox _compare;
        /// <summary>用于独立排列两个浏览控件的百分比布局。</summary>
        private TableLayoutPanel _views;
        /// <summary>两份分别拥有自身图片资源的普通浏览控件。</summary>
        private StaticImagePreviewControl _primary;
        private StaticImagePreviewControl _secondary;

        #endregion

        #region 组件设计器生成的代码

        /// <summary>建立可独立设计的双图片浏览界面，默认只显示第一份。</summary>
        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._compare = new CheckBox();
            this._views = new TableLayoutPanel();
            this._primary = new StaticImagePreviewControl();
            this._secondary = new StaticImagePreviewControl();
            this.SuspendLayout();
            this._layout.SuspendLayout();
            this._views.SuspendLayout();

            this._layout.Name = "imageComparisonLayout";
            this._layout.Dock = DockStyle.Fill;
            this._layout.ColumnCount = 1;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._layout.RowCount = 2;
            this._layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

            this._compare.Name = "showComparison";
            this._compare.Text = "双图浏览";
            this._compare.AccessibleName = "同时显示两个独立的本地图片";
            this._compare.AutoSize = true;
            this._compare.Margin = new Padding(10, 4, 4, 4);
            this._compare.ForeColor = FireflyTheme.Text;

            this._views.Name = "comparisonViews";
            this._views.Dock = DockStyle.Fill;
            this._views.GrowStyle = TableLayoutPanelGrowStyle.FixedSize;
            this._views.ColumnCount = 2;
            this._views.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
            this._views.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 0F));
            this._views.RowCount = 2;
            this._views.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            this._views.RowStyles.Add(new RowStyle(SizeType.Percent, 0F));

            this._primary.Name = "picture2d";
            this._primary.AccessibleName = "第一份普通图片预览";
            this._primary.Dock = DockStyle.Fill;
            this._primary.Margin = new Padding(0);
            this._secondary.Name = "comparisonPicture";
            this._secondary.AccessibleName = "第二份普通图片预览";
            this._secondary.Dock = DockStyle.Fill;
            this._secondary.Margin = new Padding(0);
            this._secondary.Visible = false;
            this._views.Controls.Add(this._primary, 0, 0);
            this._views.Controls.Add(this._secondary, 0, 1);

            this._layout.Controls.Add(this._compare, 0, 0);
            this._layout.Controls.Add(this._views, 0, 1);
            this.Controls.Add(this._layout);
            this.Name = "StaticImageComparisonControl";
            this.Dock = DockStyle.Fill;
            this.Size = new Size(800, 520);
            this.BackColor = FireflyTheme.ContentBack;
            this.Font = FireflyTheme.UiFont;
            this._views.ResumeLayout(false);
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion
    }
}
