using System;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Geometry.Preview;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>双缓冲固定立方体显示控件，不持有原生渲染或外部模型资源。</summary>
    internal sealed class CubePreviewControl : Control
    {
        #region 字段

        /// <summary>由窗口共享的内置只读模型。</summary>
        private readonly SyntheticUvPreview _preview;
        /// <summary>是否切换另一固定视图。</summary>
        private bool _opposite;
        /// <summary>是否显示三角面边线。</summary>
        private bool _mesh = true;
        /// <summary>是否显示区域编号。</summary>
        private bool _labels = true;
        /// <summary>是否显示固定棋盘。</summary>
        private bool _checker = true;

        /// <summary>当前显示的选中区域编号；-1 表示无选择。</summary>
        private int _selectedChart = -1;

        /// <summary>向窗口提交普通屏幕区域选择请求，不在控件之间直接传递状态。</summary>
        internal event Action<int> ChartRequested;

        #endregion

        #region 构造方法

        /// <summary>绑定同一只读示例，初始化主题及双缓冲。</summary>
        /// <param name="preview">窗口创建的内置合成示例。</param>
        internal CubePreviewControl(SyntheticUvPreview preview)
        {
            _preview = preview ?? throw new ArgumentNullException(nameof(preview));
            FireflyTheme.Apply(this);
            BackColor = FireflyTheme.ReferenceCanvasBack;
            AccessibleName = "固定立方体轴测示意";
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        #endregion

        #region 显示命令

        /// <summary>更新普通显示选项；相同选项不重复触发重绘。</summary>
        /// <param name="opposite">另一固定视图。</param>
        /// <param name="mesh">三角网格。</param>
        /// <param name="labels">区域编号。</param>
        /// <param name="checker">棋盘图案。</param>
        /// <param name="selectedChart">窗口共享的选中区域编号。</param>
        internal void SetDisplayOptions(bool opposite, bool mesh, bool labels, bool checker, int selectedChart)
        {
            if (_opposite == opposite && _mesh == mesh && _labels == labels && _checker == checker && _selectedChart == selectedChart) return;
            _opposite = opposite;
            _mesh = mesh;
            _labels = labels;
            _checker = checker;
            _selectedChart = selectedChart;
            Invalidate();
        }

        #endregion

        #region 鼠标交互

        /// <summary>左键检查固定屏幕区域；点击空白请求取消选择。</summary>
        /// <param name="e">鼠标事件参数。</param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            if (e.Button != MouseButtons.Left) return;
            ChartRequested?.Invoke(CubePreviewPainter.HitTest(ClientRectangle, _preview, _opposite, e.Location));
        }

        #endregion

        #region 绘制事件

        /// <summary>转交固定示例的普通 GDI+ 绘制。</summary>
        /// <param name="e">系统绘制事件参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            CubePreviewPainter.Draw(e.Graphics, ClientRectangle, _preview, _opposite, _mesh, _labels, _checker, _selectedChart);
            base.OnPaint(e);
        }

        #endregion
    }
}
