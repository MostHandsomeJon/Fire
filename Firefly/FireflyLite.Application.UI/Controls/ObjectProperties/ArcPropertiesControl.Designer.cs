using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Controls
{
    partial class ArcPropertiesControl
    {
        private System.ComponentModel.IContainer components = null;
        /// <summary>属性显示布局容器，沿用公共主题。</summary>
        private TableLayoutPanel _layout;
        /// <summary>固定属性说明标签，完整原文由本面板提示组件提供。</summary>
        private Label _rotationLabel;
        /// <summary>固定属性说明标签，不参与输入值处理。</summary>
        private Label _startLabel;
        /// <summary>固定属性说明标签，保留设计器原有名称及单位。</summary>
        private Label _sweepLabel;
        /// <summary>固定说明提示，由本面板组件容器独占管理。</summary>
        private ToolTip _captionTip;
        private TextBox _rotation;
        private TextBox _start;
        private TextBox _sweep;
        /// <summary>公共主操作按钮，保持原有事件绑定。</summary>
        private Button _apply;
        /// <summary>原有只读状态反馈标签，仅呈现已有信息。</summary>
        private Label _status;

        /// <summary>释放固定说明提示及本面板的普通控件资源。</summary>
        /// <param name="disposing">是否显式释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            try
            {
                if (disposing)
                {
                    // 1、固定说明没有动态事件；先清除引用，再释放独占组件容器。
                    //    不单独释放容器拥有的提示组件，也不释放应用共享字体。
                    _captionTip = null;
                    var ownedComponents = components;
                    components = null;
                    ownedComponents?.Dispose();
                }
            }
            finally
            {
                // 2、即使组件清理出现异常，也继续由基类释放控件树。
                base.Dispose(disposing);
            }
        }

        #region 组件设计器生成的代码

        /// <summary>初始化圆弧属性面板的公共显示样式及原有布局。</summary>
        private void InitializeComponent()
        {
            this._layout = new TableLayoutPanel();
            this._rotationLabel = new Label();
            this._startLabel = new Label();
            this._sweepLabel = new Label();
            this._rotation = new TextBox();
            this._start = new TextBox();
            this._sweep = new TextBox();
            // 1、公共主按钮仅替换外观，保留原有控件字段和事件入口。
            this._apply = new PrimaryButton();
            this._status = new Label();
            this._layout.SuspendLayout();
            this.SuspendLayout();
            this._layout.ColumnCount = 2;
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
            this._layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
            this._layout.RowCount = 5;
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 36F));
            this._layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
            // 2、统一布局背景，保留原有行列及控件位置。
            this._layout.Dock = DockStyle.Fill;
            this._layout.BackColor = FireflyTheme.ContentBack;
            this._layout.Padding = new Padding(8);
            this._layout.Name = "_layout";
            this._layout.Controls.Add(this._rotationLabel, 0, 0);
            this._layout.Controls.Add(this._rotation, 1, 0);
            this._layout.Controls.Add(this._startLabel, 0, 1);
            this._layout.Controls.Add(this._start, 1, 1);
            this._layout.Controls.Add(this._sweepLabel, 0, 2);
            this._layout.Controls.Add(this._sweep, 1, 2);
            this._layout.Controls.Add(this._apply, 1, 3);
            this._layout.Controls.Add(this._status, 0, 4);
            this._layout.SetColumnSpan(this._status, 2);
            this._rotationLabel.Anchor = AnchorStyles.Left;
            this._rotationLabel.AutoSize = true;
            this._rotationLabel.Name = "_rotationLabel";
            this._rotationLabel.Text = "局部轴旋转角 (°)";
            this._startLabel.Anchor = AnchorStyles.Left;
            this._startLabel.AutoSize = true;
            this._startLabel.Name = "_startLabel";
            this._startLabel.Text = "参考起始角 (°)";
            this._sweepLabel.Anchor = AnchorStyles.Left;
            this._sweepLabel.AutoSize = true;
            this._sweepLabel.Name = "_sweepLabel";
            this._sweepLabel.Text = "参数扫掠角 (°)";
            // 3、原生文本输入统一公共背景、正文色及边框，不改变文本处理逻辑。
            this._rotation.Dock = DockStyle.Fill;
            this._rotation.BackColor = FireflyTheme.PrimaryButton;
            this._rotation.ForeColor = FireflyTheme.Text;
            this._rotation.BorderStyle = BorderStyle.FixedSingle;
            this._rotation.AccessibleName = this._rotationLabel.Text;
            this._rotation.Name = "_rotation";
            this._rotation.TabIndex = 0;
            this._start.Dock = DockStyle.Fill;
            this._start.BackColor = FireflyTheme.PrimaryButton;
            this._start.ForeColor = FireflyTheme.Text;
            this._start.BorderStyle = BorderStyle.FixedSingle;
            this._start.AccessibleName = this._startLabel.Text;
            this._start.Name = "_start";
            this._start.TabIndex = 1;
            this._sweep.Dock = DockStyle.Fill;
            this._sweep.BackColor = FireflyTheme.PrimaryButton;
            this._sweep.ForeColor = FireflyTheme.Text;
            this._sweep.BorderStyle = BorderStyle.FixedSingle;
            this._sweep.AccessibleName = this._sweepLabel.Text;
            this._sweep.Name = "_sweep";
            this._sweep.TabIndex = 2;
            this._apply.Dock = DockStyle.Fill;
            // 4、按钮外观交由公共控件负责，不重复覆盖其颜色及状态样式。
            this._apply.Name = "_apply";
            this._apply.TabIndex = 3;
            this._apply.Text = "应用";
            this._apply.AccessibleName = this._apply.Text;
            this._status.Dock = DockStyle.Fill;
            this._status.ForeColor = Color.FromArgb(225, 182, 118);
            this._status.Name = "_status";
            this._status.AccessibleName = "圆弧属性反馈";
            this.AutoScaleMode = AutoScaleMode.Font;
            // 5、共享字体及正文色由应用主题提供，本面板不拥有该字体。
            this.BackColor = FireflyTheme.ContentBack;
            this.ForeColor = FireflyTheme.Text;
            this.Font = FireflyTheme.UiFont;
            this.Controls.Add(this._layout);
            this.Name = "ArcPropertiesControl";
            this.Size = new Size(350, 210);
            // 在固定文字与主题设置完成后统一补充完整说明提示。
            InitializeCaptionPresentation();
            this._layout.ResumeLayout(false);
            this._layout.PerformLayout();
            this.ResumeLayout(false);
        }

        #endregion

        /// <summary>统一三个固定说明标签的显示范围、辅助访问与完整原文提示。</summary>
        private void InitializeCaptionPresentation()
        {
            // 1、为当前面板创建一个独占提示组件，由设计器容器负责释放。
            if (components == null) components = new System.ComponentModel.Container();
            _captionTip = new ToolTip(components);

            // 2、标签填满已有单元格，避免长说明侵占相邻输入区。
            //    不修改原有名称、单位、行列尺寸或输入内容。
            foreach (var caption in new[] { _rotationLabel, _startLabel, _sweepLabel })
            {
                caption.AutoSize = false;
                caption.Dock = DockStyle.Fill;
                caption.TextAlign = ContentAlignment.MiddleLeft;
                caption.AutoEllipsis = true;
                caption.ForeColor = FireflyTheme.MutedText;
                caption.AccessibleName = caption.Text;
                _captionTip.SetToolTip(caption, caption.Text);
            }

            // 3、固定说明不订阅动态事件；完整原文始终保留在标签及提示中。
        }
    }
}
