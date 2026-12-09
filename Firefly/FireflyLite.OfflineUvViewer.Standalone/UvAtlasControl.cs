using System;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Geometry.Preview;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>固定二维图集的双缓冲显示控件，管理普通显示偏好与重绘。</summary>
    internal sealed class UvAtlasControl : Control
    {
        #region 字段与属性

        /// <summary>窗口共享的固定合成预览快照。</summary>
        private readonly SyntheticUvPreview _preview;

        /// <summary>当前三角面边线显示状态。</summary>
        private bool _showMesh = true;

        /// <summary>当前区域编号显示状态。</summary>
        private bool _showLabels = true;

        /// <summary>当前固定棋盘显示状态。</summary>
        private bool _showChecker = true;

        /// <summary>当前显示的选中区域编号；-1 表示无选择。</summary>
        private int _selectedChart = -1;

        /// <summary>向窗口提交普通屏幕区域选择请求，不在控件之间直接传递状态。</summary>
        internal event Action<int> ChartRequested;

        #endregion

        #region 构造方法

        /// <summary>初始化双缓冲绘制及公共深色主题。</summary>
        /// <param name="preview">窗口创建的固定合成快照。</param>
        internal UvAtlasControl(SyntheticUvPreview preview)
        {
            _preview = preview ?? throw new ArgumentNullException(nameof(preview));
            FireflyTheme.Apply(this);
            BackColor = FireflyTheme.ReferenceCanvasBack;
            AccessibleName = "固定合成 UV 图集";
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
        }

        #endregion

        #region 显示命令

        /// <summary>更新普通显示选项；选项未改变时避免重复请求绘制。</summary>
        /// <param name="mesh">是否显示三角面边线。</param>
        /// <param name="labels">是否显示区域编号。</param>
        /// <param name="checker">是否显示固定棋盘。</param>
        /// <param name="selectedChart">窗口共享的选中区域编号。</param>
        internal void SetDisplayOptions(bool mesh, bool labels, bool checker, int selectedChart)
        {
            if (_showMesh == mesh && _showLabels == labels && _showChecker == checker && _selectedChart == selectedChart) return;
            _showMesh = mesh;
            _showLabels = labels;
            _showChecker = checker;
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
            ChartRequested?.Invoke(UvAtlasPainter.HitTest(ClientRectangle, _preview, e.Location));
        }

        #endregion

        #region 绘制事件

        /// <summary>由 WinForms 正常绘制事件调用统一绘图器。</summary>
        /// <param name="e">系统提供的绘制事件参数。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            UvAtlasPainter.Draw(e.Graphics, ClientRectangle, _preview, _showMesh, _showLabels, _showChecker, _selectedChart);
            base.OnPaint(e);
        }

        #endregion
    }
}
