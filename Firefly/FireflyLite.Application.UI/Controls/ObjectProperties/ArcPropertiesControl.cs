using System;
using System.ComponentModel;
using System.Globalization;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 圆和椭圆的离线角度属性面板。只负责输入、校验及通知，不修改图元。
    /// 圆只显示参考起始角，椭圆显示局部轴旋转角、参数起始角及扫掠角。
    /// </summary>
    [ToolboxItem(true)]
    [DefaultEvent("ApplyRequested")]
    public partial class ArcPropertiesControl : UserControl
    {
        #region 字段与属性

        /// <summary>当前是否为椭圆属性模式。</summary>
        private bool _ellipse;

        /// <summary>完整合法角度输入的提交请求。</summary>
        public event EventHandler<ArcPropertiesEventArgs> ApplyRequested;

        #endregion

        #region 构造函数

        /// <summary>创建由设计器布局的属性控件。</summary>
        public ArcPropertiesControl()
        {
            InitializeComponent();
            _apply.Click += OnApply;
            LoadAngles(false, 0, 0, 360);
        }

        #endregion

        #region 公共方法

        /// <summary>连续侧栏启用紧凑模式后，按角度字段适用性分配显示空间。</summary>
        private bool _compactLayout;

        /// <summary>复用原角度输入框、状态及应用按钮，不改变角度校验与精度。</summary>
        public void UseCompactLayout()
        {
            if(_compactLayout||IsDisposed||Disposing)return;
            _compactLayout=true;
            _layout.Padding=new Padding(6,4,6,4);
            foreach(var input in new[]{_rotation,_start,_sweep})
                input.Margin=new Padding(3,2,3,2);
            _apply.Margin=new Padding(3,2,3,2);
            UpdateCompactRows();
        }

        /// <summary>圆只保留起始角行；椭圆恢复全部三行，预留完整状态反馈。</summary>
        private void UpdateCompactRows()
        {
            if(!_compactLayout)return;
            _layout.SuspendLayout();
            try
            {
                // 1、明确按模式设置字段本地可见性和行高，不读取父容器继承的 Visible。
                _rotation.Visible=_rotationLabel.Visible=_ellipse;
                _sweep.Visible=_sweepLabel.Visible=_ellipse;
                _layout.RowStyles[0].Height=_ellipse?30:0;
                _layout.RowStyles[1].Height=30;
                _layout.RowStyles[2].Height=_ellipse?30:0;
                _layout.RowStyles[3].Height=34;
                // 2、保留 38 像素反馈区域及上下边距，原有完整说明提示仍可访问。
                Height=(_ellipse?90:30)+34+38+_layout.Padding.Vertical;
            }
            finally{_layout.ResumeLayout(true);}
        }

        /// <summary>装入原稿角度；保留 double 往返精度，不触发应用事件。</summary>
        /// <param name="ellipse">是否为椭圆。</param>
        /// <param name="rotation">局部轴旋转角。</param>
        /// <param name="start">参考或参数起始角。</param>
        /// <param name="sweep">椭圆扫掠角。</param>
        public void LoadAngles(bool ellipse, double rotation, double start, double sweep)
        {
            // 1、按对象类型显示适用字段。
            _ellipse = ellipse;
            _rotation.Enabled = _sweep.Enabled = ellipse;
            _rotationLabel.Enabled = _sweepLabel.Enabled = ellipse;
            _startLabel.Text = ellipse ? "参数起始角 (°)" : "参考起始角 (°)";

            // 2、完整原稿数值作为输入初值，不通过固定小数位截断。
            _rotation.Text = rotation.ToString("R", CultureInfo.CurrentCulture);
            _start.Text = start.ToString("R", CultureInfo.CurrentCulture);
            _sweep.Text = sweep.ToString("R", CultureInfo.CurrentCulture);
            _status.Text = string.Empty;
            UpdateCompactRows();
        }

        /// <summary>读取当前输入，拒绝非法数字和不适用的扫掠角。</summary>
        /// <param name="value">成功时返回完整输入。</param>
        /// <returns>输入有效时为 true。</returns>
        public bool TryRead(out ArcPropertiesEventArgs value)
        {
            value = null;
            double rotation = 0, sweep = 360;
            if (!TryAngle(_start.Text, out double start) ||
                (_ellipse && (!TryAngle(_rotation.Text, out rotation) ||
                !TryAngle(_sweep.Text, out sweep) || sweep <= 0 || sweep > 360)))
            {
                _status.Text = "请输入有限角度；椭圆扫掠角须大于 0 且不超过 360°。";
                return false;
            }

            _status.Text = string.Empty;
            value = new ArcPropertiesEventArgs(rotation, start, sweep);
            return true;
        }

        #endregion

        #region 私有方法

        /// <summary>合法输入才向绑定器发出应用请求。</summary>
        private void OnApply(object sender, EventArgs e)
        {
            if (TryRead(out var value))
            {
                ApplyRequested?.Invoke(this, value);
            }
        }

        /// <summary>按当前界面文化解析有限数值。</summary>
        private static bool TryAngle(string text, out double angle)
        {
            return double.TryParse(text, NumberStyles.Float, CultureInfo.CurrentCulture, out angle) &&
                !double.IsNaN(angle) && !double.IsInfinity(angle);
        }

        #endregion
    }

    /// <summary>独立的角度输入快照，不代表已提交原稿。</summary>
    public sealed class ArcPropertiesEventArgs : EventArgs
    {
        /// <summary>局部轴旋转角。</summary>
        public double Rotation { get; }
        /// <summary>起始角。</summary>
        public double Start { get; }
        /// <summary>扫掠角。</summary>
        public double Sweep { get; }

        /// <summary>建立完整输入快照，由模型负责最终验证。</summary>
        public ArcPropertiesEventArgs(double rotation, double start, double sweep)
        {
            Rotation = rotation;
            Start = start;
            Sweep = sweep;
        }
    }
}
