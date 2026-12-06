using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>独立离线二维编辑视图基础；绘制基础屏幕图形及其他对象参考标记，不改变对象原稿。</summary>
    [ToolboxItem(true)]
    public partial class DrawingCanvasControl : UserControl
    {
        #region 字段与属性

        private readonly CanvasViewport _view = new CanvasViewport();
        /// <summary>独立屏幕对象渲染分发器。</summary>
        private CanvasSceneRenderer _renderer;
        private CanvasScene _scene;
        private CanvasRenderFrame _lastDisplay;
        private Guid? _selected;
        private bool _panning;
        private Point _lastMouse;
        private object _owner;

        /// <summary>请求统一选择，不直接修改正式选择。</summary>
        public event EventHandler<ObjectListSelectionEventArgs> SelectionRequested;
        /// <summary>当前正式选中身份。</summary>
        [Browsable(false)]
        public Guid? SelectedId => _selected;
        /// <summary>最近正式显示快照的集合修订号。</summary>
        [Browsable(false)]
        public long? SceneRevision => _scene?.Revision;

        #endregion

        #region 构造函数

        /// <summary>连接视图事件及视图工具栏。</summary>
        public DrawingCanvasControl() : this(CanvasSceneRenderer.CreateScreenPreview())
        {
        }

        /// <summary>允许离线宿主提供类型渲染分发器，保留设计器默认构造入口。</summary>
        /// <param name="renderer">屏幕显示分发器。</param>
        public DrawingCanvasControl(CanvasSceneRenderer renderer)
        {
            _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
            InitializeComponent();
            _surface.Paint += PaintScene;
            _surface.MouseDown += OnMouseDown;
            _surface.MouseMove += OnMouseMove;
            _surface.MouseUp += (sender, args) => EndPan();
            _surface.MouseCaptureChanged += (sender, args) => { if (!_surface.Capture) EndPan(); };
            _surface.MouseWheel += (sender, args) => Zoom(Math.Pow(1.2, args.Delta / 120.0), args.Location);
            _surface.KeyDown += (sender, args) =>
            {
                if (args.KeyCode == Keys.Escape) { EndPan(); RequestSelection(null); args.Handled = true; }
            };
            _surface.Resize += (sender, args) => _surface.Invalidate();
            _zoomIn.Click += (sender, args) => Zoom(1.25, CenterPixel());
            _zoomOut.Click += (sender, args) => Zoom(0.8, CenterPixel());
            _fit.Click += (sender, args) => FitAll();
            _reset.Click += (sender, args) => { _view.Set(0, 0, 5); RefreshView(); };
            _grid.CheckedChanged += (sender, args) => _surface.Invalidate();
            RefreshView();
        }

        #endregion

        #region 公共方法

        /// <summary>使用工程资源解析器创建内置渲染器；不拥有解析器。</summary>
        public void UseImageAssets(IImageAssetResolver resolver)
        {
            if (resolver == null) throw new ArgumentNullException(nameof(resolver));
            _renderer = CanvasSceneRenderer.CreateScreenPreview(resolver);
            _lastDisplay=null;
            _surface.Invalidate();
        }

        /// <summary>装入只读正式快照，不改变当前视图缩放或平移。</summary>
        public void LoadScene(CanvasScene scene, Guid? selected)
        {
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
            ConfirmSelection(selected);
        }

        /// <summary>由统一协调器确认正式选择，包括从列表选择的隐藏对象。</summary>
        public void ConfirmSelection(Guid? id)
        {
            _selected = id;
            _lastDisplay=null;
            _surface.Invalidate();
        }

        /// <summary>适配可见参考范围；无对象时保留视图。</summary>
        public bool FitAll()
        {
            if (_scene == null || !_scene.FitVisible(_view, _surface.ClientSize)) return false;
            RefreshView();
            return true;
        }

        internal void Acquire(object owner)
        {
            if (IsDisposed) throw new ObjectDisposedException(nameof(DrawingCanvasControl));
            if (_owner != null) throw new InvalidOperationException("画布已有协调器。");
            _owner = owner;
        }

        internal void Release(object owner)
        {
            if (ReferenceEquals(_owner, owner)) _owner = null;
        }

        #endregion

        #region 私有方法

        /// <summary>左键请求当前屏幕显示区域选择；中键仅平移视图。</summary>
        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            _surface.Focus();
            if (e.Button == MouseButtons.Middle)
            {
                _panning = true; _lastMouse = e.Location; _surface.Capture = true;
                _surface.Cursor = Cursors.SizeAll;
            }
            else if (e.Button == MouseButtons.Left)
            {
                if(_scene==null)return;
                if(_lastDisplay==null||!_lastDisplay.Matches(_scene,_view,_surface.ClientSize,_selected))
                    _surface.Refresh();
                if(_lastDisplay!=null&&_lastDisplay.Matches(_scene,_view,_surface.ClientSize,_selected))
                    RequestSelection(_lastDisplay.HitTestDisplay(e.Location));
            }
        }

        /// <summary>更新光标世界坐标及视图平移，不写入任何对象属性。</summary>
        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (_panning)
            {
                try { _view.Pan(e.X - _lastMouse.X, e.Y - _lastMouse.Y); }
                catch (ArgumentOutOfRangeException) { EndPan(); }
                _lastMouse = e.Location;
                _surface.Invalidate();
            }
            _view.ToWorld(e.Location, _surface.ClientSize, out double x, out double y);
            _position.Text = string.Format("X: {0:F3}   Y: {1:F3} mm", x, y);
        }

        private void EndPan()
        {
            _panning = false;
            if (_surface.Capture) _surface.Capture = false;
            _surface.Cursor = Cursors.Default;
        }

        private void RequestSelection(Guid? id) =>
            SelectionRequested?.Invoke(this, new ObjectListSelectionEventArgs(id));

        private PointF CenterPixel() => new PointF(_surface.ClientSize.Width / 2f, _surface.ClientSize.Height / 2f);

        private void Zoom(double factor, PointF pivot)
        {
            try { _view.Zoom(factor, pivot, _surface.ClientSize); RefreshView(); }
            catch (ArgumentOutOfRangeException) { /* 保留上一合法视图。 */ }
        }

        private void RefreshView()
        {
            _scale.Text = string.Format("{0:G4} px/mm", _view.Scale);
            _position.Text = "X: —   Y: — mm";
            _surface.Invalidate();
        }

        /// <summary>绘制参考框和定位点；虚线边界不等同于真实轮廓。</summary>
        private void PaintScene(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            var size = _surface.ClientSize;
            if (size.Width <= 0 || size.Height <= 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            DrawGrid(g, size);
            if (_scene == null) return;
            _lastDisplay=null;
            var frame=new CanvasRenderFrame(_scene,_view,size,_selected);
            _renderer.Draw(g,frame,Font);
            _lastDisplay=frame;
        }

        private static void DrawHorizontal(Graphics g, Pen pen, float left, float right, float y, Size size)
        {
            if (y < 0 || y > size.Height || right < 0 || left > size.Width) return;
            g.DrawLine(pen, Math.Max(0, left), y, Math.Min(size.Width, right), y);
        }

        private static void DrawVertical(Graphics g, Pen pen, float top, float bottom, float x, Size size)
        {
            if (x < 0 || x > size.Width || bottom < 0 || top > size.Height) return;
            g.DrawLine(pen, x, Math.Max(0, top), x, Math.Min(size.Height, bottom));
        }

        /// <summary>适应缩放的有界网格、坐标轴和数字刻度。</summary>
        private void DrawGrid(Graphics g, Size size)
        {
            _view.ToWorld(new PointF(0, size.Height), size, out double left, out double bottom);
            _view.ToWorld(new PointF(size.Width, 0), size, out double right, out double top);
            double step = _view.GridStep();
            using (var grid = new Pen(Color.FromArgb(53, 68, 87)))
            using (var xAxis = new Pen(Color.FromArgb(190, 115, 115)))
            using (var yAxis = new Pen(Color.FromArgb(109, 174, 142)))
            using (var label = new SolidBrush(Color.FromArgb(146, 167, 188)))
            {
                if (_grid.Checked)
                {
                    double firstX = Math.Ceiling(left / step) * step;
                    for (int i = 0; i < 2048 && firstX + i * step <= right; i++)
                    {
                        double x = firstX + i * step;
                        float px = _view.ToScreen(x, 0, size).X;
                        g.DrawLine(grid, px, 0, px, size.Height);
                        g.DrawString(x.ToString("G12"), Font, label, px + 2, 2);
                    }
                    double firstY = Math.Ceiling(bottom / step) * step;
                    for (int i = 0; i < 2048 && firstY + i * step <= top; i++)
                    {
                        double y = firstY + i * step;
                        float py = _view.ToScreen(0, y, size).Y;
                        g.DrawLine(grid, 0, py, size.Width, py);
                        g.DrawString(y.ToString("G12"), Font, label, 2, py + 2);
                    }
                }
                var origin = _view.ToScreen(0, 0, size);
                DrawHorizontal(g, xAxis, 0, size.Width, origin.Y, size);
                DrawVertical(g, yAxis, 0, size.Height, origin.X, size);
            }
        }

        #endregion
    }
}
