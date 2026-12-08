using System;
using System.ComponentModel;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;
using System.Linq;
using System.Collections.Generic;
using System.Globalization;
using FireflyLite.Model.Objects;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>独立离线二维编辑视图基础；绘制基础屏幕图形及其他对象参考标记，不改变对象原稿。</summary>
    [ToolboxItem(true)]
    public partial class DrawingCanvasControl : UserControl
    {
        #region 字段与属性

        /// <summary>独立二维视图坐标状态，不属于正式对象属性。</summary>
        private readonly CanvasViewport _view = new CanvasViewport();
        /// <summary>运行时事件及临时引用已经释放，防止重复清理。</summary>
        private bool _runtimeReleased;
        /// <summary>独立屏幕对象渲染分发器。</summary>
        private CanvasSceneRenderer _renderer;
        /// <summary>协调器最近发布的只读场景。</summary>
        private CanvasScene _scene;
        /// <summary>最近完成的正式绘制帧，用于屏幕命中。</summary>
        private CanvasRenderFrame _lastDisplay;
        /// <summary>由协调器确认的选择身份。</summary>
        private Guid? _selected;
        /// <summary>本次鼠标捕获是否用于纯视图平移。</summary>
        private bool _panning;
        /// <summary>独立视图平移模式不占用绘制工具或正式选择。</summary>
        private bool _panMode;
        /// <summary>记录当前平移捕获的鼠标键，避免其他键释放结束本次拖动。</summary>
        private MouseButtons _panButton;
        private Point _lastMouse;
        private object _owner;
        private readonly CanvasEditGesture _gesture=new CanvasEditGesture();
        private bool _canUndo,_canRedo;
        private CanvasReference _editReference;
        private double _handleOffsetX,_handleOffsetY;
        private CanvasEditTool _acceptedTool;
        /// <summary>直线端点及八方向尺寸手柄共享绘制、悬停与点击命中。</summary>
        private static readonly CanvasEditTool[] EditHandles =
        {
            CanvasEditTool.LineStart, CanvasEditTool.LineEnd, CanvasEditTool.ResizeTopLeft,
            CanvasEditTool.ResizeTop, CanvasEditTool.Resize, CanvasEditTool.ResizeLeft,
            CanvasEditTool.ResizeRight, CanvasEditTool.ResizeBottomLeft,
            CanvasEditTool.ResizeBottom, CanvasEditTool.ResizeBottomRight, CanvasEditTool.Rotate
        };
        /// <summary>由真实宿主处理默认对象创建，避免画布自行建立第二份集合。</summary>
        public event Action<GeometryObjectType> CreateObjectRequested;

        /// <summary>当前用户选择的绘制工具；直接拖动属于内部手势，不占用工具按钮。</summary>
        [Browsable(false)]
        public CanvasEditTool ActiveDrawingTool => _acceptedTool;

        /// <summary>工程窗口提供全宽历史工具栏时隐藏画布内的重复入口。</summary>
        [DefaultValue(true)]
        public bool ShowHistoryTools
        {
            get => _showHistoryTools;
            set
            {
                _showHistoryTools = value;
                _undoButton.Visible = _redoButton.Visible = value;
                _tools.PerformLayout();
            }
        }
        private bool _showHistoryTools = true;

        /// <summary>当前是否启用左键视图平移模式；中键平移不改变此状态。</summary>
        [Browsable(false)]
        public bool IsPanMode => _panMode;
        /// <summary>批量恢复显示配置期间抑制复选框的中间状态通知。</summary>
        private bool _updatingDisplaySettings;
        /// <summary>请求宿主确认候选；画布不直接写入正式集合。</summary>
        public event EventHandler<CanvasEditRequest> EditRequested;
        /// <summary>草稿状态变化后通知宿主更新操作可用性。</summary>
        public event EventHandler EditDraftChanged;
        /// <summary>请求撤销已确认的普通编辑。</summary>
        public event EventHandler UndoRequested;
        /// <summary>请求重做已撤销的普通编辑。</summary>
        public event EventHandler RedoRequested;

        internal void SetHistoryAvailability(bool undo,bool redo)
        {
            _canUndo=undo;_canRedo=redo;UpdateHistoryButtons();
        }

        private void UpdateHistoryButtons()
        {
            if(_undoButton==null||_redoButton==null)return;
            _undoButton.Enabled=_canUndo&&!HasPendingCanvasEdit;
            _redoButton.Enabled=_canRedo&&!HasPendingCanvasEdit;
        }

        private void RequestHistory(bool redo)
        {
            if(HasPendingCanvasEdit){_hint.Text="请先应用或取消画布草稿。";return;}
            if(redo?_canRedo:_canUndo)
            {
                if(redo)RedoRequested?.Invoke(this,EventArgs.Empty);
                else UndoRequested?.Invoke(this,EventArgs.Empty);
            }
        }
        [Browsable(false)]
        public bool HasPendingCanvasEdit => _gesture.Phase!=CanvasEditPhase.Idle;
        public void DiscardCanvasEdit() => CancelGesture();

        /// <summary>请求统一选择，不直接修改正式选择。</summary>
        public event EventHandler<ObjectListSelectionEventArgs> SelectionRequested;
        /// <summary>当前正式选中身份。</summary>
        [Browsable(false)]
        public Guid? SelectedId => _selected;
        /// <summary>最近正式显示快照的集合修订号。</summary>
        [Browsable(false)]
        public long? SceneRevision => _scene?.Revision;

        /// <summary>是否显示网格及其数字刻度，仅影响二维参考显示。</summary>
        [DefaultValue(true)]
        public bool ShowGrid
        {
            get => _grid.Checked;
            set => SetDisplaySettings(value, ShowAxes);
        }

        /// <summary>是否显示 X、Y 坐标轴；与网格开关相互独立。</summary>
        [DefaultValue(true)]
        public bool ShowAxes
        {
            get => _axes.Checked;
            set => SetDisplaySettings(ShowGrid, value);
        }

        /// <summary>实际显示配置变化后通知宿主；不代表对象、集合或编辑草稿发生变化。</summary>
        public event EventHandler DisplaySettingsChanged;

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
            // 仅同步已有显示文字，保持原有坐标、比例及提示计算逻辑。
            _position.TextChanged += OnStatusTextChanged;
            _scale.TextChanged += OnStatusTextChanged;
            _hint.TextChanged += OnStatusTextChanged;
            _editStatus.TextChanged += OnStatusTextChanged;
            OnStatusTextChanged(_hint, EventArgs.Empty);
            BuildEditTools();
            // 短窗口通过公共扁平纵向滚动条访问完整绘制栏，不出现原生白色滚动条。
            if (LicenseManager.UsageMode != LicenseUsageMode.Designtime && !DesignMode)
                FireflyLite.Application.UI.ControlStyle.FlatScrollHost.AdoptFixed(_drawingRailViewport, _drawingRail, false);
            _surface.Paint += PaintScene;
            _surface.MouseDown += OnMouseDown;
            _surface.MouseMove += OnMouseMove;
            _surface.MouseLeave += OnSurfaceMouseLeave;
            _surface.MouseUp += OnMouseUp;
            _surface.MouseCaptureChanged += OnSurfaceCaptureChanged;
            _surface.MouseWheel += OnSurfaceMouseWheel;
            _surface.KeyDown += OnCanvasKeyDown;
            _surface.Resize += OnSurfaceResize;
            _panView.Click += (sender, args) => SetPanMode(!_panMode);
            _zoomIn.Click += (sender, args) => Zoom(1.25, CenterPixel());
            _zoomOut.Click += (sender, args) => Zoom(0.8, CenterPixel());
            _fit.Click += (sender, args) => FitAll();
            _reset.Click += (sender, args) => ResetView();
            _grid.CheckedChanged += OnDisplayOptionChanged;
            _axes.CheckedChanged += OnDisplayOptionChanged;
            RefreshView();
        }

        #endregion

        #region 公共方法

        /// <summary>一次性设置网格和坐标轴显示状态，便于宿主恢复普通离线文档显示配置。</summary>
        /// <param name="showGrid">是否显示网格与数字刻度。</param>
        /// <param name="showAxes">是否显示坐标轴。</param>
        /// <param name="notify">是否通知宿主实际配置变化；装载已有配置时可传 false。</param>
        public void SetDisplaySettings(bool showGrid, bool showAxes, bool notify = true)
        {
            // 1、相同状态直接返回，不产生重绘或重复通知。
            if (ShowGrid == showGrid && ShowAxes == showAxes) return;

            // 2、同时恢复两项设置；不向宿主暴露只完成一半的配置。
            _updatingDisplaySettings = true;
            try
            {
                _grid.Checked = showGrid;
                _axes.Checked = showAxes;
            }
            finally
            {
                _updatingDisplaySettings = false;
            }

            // 3、只更新显示，不改变对象选择、视图坐标、草稿或撤销历史。
            _surface.Invalidate();
            if (notify) DisplaySettingsChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>处理用户操作任一显示复选框后的统一通知。</summary>
        /// <param name="sender">产生变化的显示复选框。</param>
        /// <param name="e">原生选中状态变化事件参数。</param>
        private void OnDisplayOptionChanged(object sender, EventArgs e)
        {
            // 程序批量恢复时由 SetDisplaySettings 统一重绘及通知。
            if (_updatingDisplaySettings || IsDisposed || Disposing) return;
            _surface.Invalidate();
            DisplaySettingsChanged?.Invoke(this, EventArgs.Empty);
        }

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
            CancelGesture();
            _scene = scene ?? throw new ArgumentNullException(nameof(scene));
            ConfirmSelection(selected);
            // 同一对象更新名称或显示状态也需要重新同步底部状态。
            RefreshEditStatus();
        }

        /// <summary>由统一协调器确认正式选择，包括从列表选择的隐藏对象。</summary>
        public void ConfirmSelection(Guid? id)
        {
            bool changed=_selected!=id;
            if(changed)CancelGesture();
            _selected = id;
            _lastDisplay=null;
            if(changed&&!HasPendingCanvasEdit)_hint.Text=IdleHint();
            RefreshEditStatus();
            // 正式选择变化后，旧对象的悬停反馈不得残留。
            if (!_panning && _gesture.Phase != CanvasEditPhase.Dragging)
                _surface.Cursor = Cursors.Default;
            _surface.Invalidate();
        }

        /// <summary>适配可见参考范围；无对象时保留视图。</summary>
        public bool FitAll()
        {
            if(!AllowViewChange())return false;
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

        /// <summary>离开客户区时清除鼠标坐标，捕获中的手势保持原状态。</summary>
        private void OnSurfaceMouseLeave(object sender,EventArgs e)
        {
            if(_runtimeReleased||Disposing||IsDisposed)return;
            // 普通悬停恢复光标，捕获中的拖动不改变反馈。
            if(!_panning&&_gesture.Phase!=CanvasEditPhase.Dragging)_surface.Cursor=Cursors.Default;
            ClearPointerCoordinates();
        }

        /// <summary>捕获意外丢失时结束未完成的拖动，不提交候选。</summary>
        private void OnSurfaceCaptureChanged(object sender,EventArgs e)
        {
            if(_runtimeReleased||Disposing||IsDisposed||_surface.Capture)return;
            EndPan();
            if(_gesture.Phase==CanvasEditPhase.Dragging)CancelGesture();
        }

        /// <summary>复用已有缩放逻辑及草稿保护。</summary>
        private void OnSurfaceMouseWheel(object sender,MouseEventArgs e)
        {
            if(_runtimeReleased||Disposing||IsDisposed)return;
            Zoom(Math.Pow(1.2,e.Delta/120.0),e.Location);
        }

        /// <summary>客户区变化使旧命中帧失效；已结束拖动的草稿仍使用原世界坐标。</summary>
        private void OnSurfaceResize(object sender,EventArgs e)
        {
            if(_runtimeReleased||Disposing||IsDisposed)return;
            // 1、客户区基准已变，结束未完成的拖动；待确认草稿不受影响。
            if(_gesture.Phase==CanvasEditPhase.Dragging)CancelGesture();
            EndPan();
            // 2、下次绘制重新建立正式命中帧。
            _lastDisplay=null;
            _surface.Invalidate();
        }

        /// <summary>销毁前解除运行时事件及临时引用，不向宿主发送编辑通知。</summary>
        private void ReleaseRuntimeState()
        {
            if(_runtimeReleased)return;
            _runtimeReleased=true;
            // 1、先解除可能在销毁及捕获释放时触发的回调。
            if(_surface!=null)
            {
                _surface.Paint-=PaintScene;
                _surface.MouseDown-=OnMouseDown;
                _surface.MouseMove-=OnMouseMove;
                _surface.MouseLeave-=OnSurfaceMouseLeave;
                _surface.MouseUp-=OnMouseUp;
                _surface.MouseCaptureChanged-=OnSurfaceCaptureChanged;
                _surface.MouseWheel-=OnSurfaceMouseWheel;
                _surface.KeyDown-=OnCanvasKeyDown;
                _surface.Resize-=OnSurfaceResize;
            }
            if(_grid!=null)_grid.CheckedChanged-=OnDisplayOptionChanged;
            if(_axes!=null)_axes.CheckedChanged-=OnDisplayOptionChanged;
            // 2、只清理本地临时状态，不调用会通知宿主的 CancelGesture。
            //    正式集合、外部资源解析器及共享字体仍由各自宿主管理。
            _gesture.Cancel();
            _panning=false;
            _panMode=false;
            _panButton=MouseButtons.None;
            _editReference=null;
            _handleOffsetX=_handleOffsetY=0;
            _lastDisplay=null;
            _scene=null;
            _selected=null;
            _renderer=null;
            // 3、最后释放捕获；协调器由 Disposed 事件解除连接。
            if(_surface!=null&&!_surface.IsDisposed&&_surface.Capture)_surface.Capture=false;
        }

        /// <summary>左键请求当前屏幕显示区域选择；中键仅平移视图。</summary>
        private void OnMouseDown(object sender, MouseEventArgs e)
        {
            _surface.Focus();
            if(e.Button==MouseButtons.Right){CancelGesture();return;}
            if(_gesture.Phase!=CanvasEditPhase.Idle||_panning)return;
            if (e.Button == MouseButtons.Middle || (_panMode && e.Button == MouseButtons.Left))
            {
                // 左键平移优先于绘制及选择；中键仍可在任何普通绘制工具下临时平移。
                BeginPan(e.Button,e.Location);
            }
            else if (e.Button == MouseButtons.Left)
            {
                if(_scene==null)return;
                if(CurrentTool!=CanvasEditTool.Select){BeginGesture(e.Location, CurrentTool);return;}
                // 旋转手柄依赖当前显示边界，按下前先确认绘制帧有效。
                if(_lastDisplay==null||!_lastDisplay.Matches(_scene,_view,_surface.ClientSize,_selected))
                    _surface.Refresh();
                // 已选对象的控制点优先于普通命中。
                if (TryHitEditHandle(e.Location, out var handleTool))
                {
                    BeginGesture(e.Location, handleTool);
                    return;
                }
                if(_lastDisplay==null||!_lastDisplay.Matches(_scene,_view,_surface.ClientSize,_selected))
                    _surface.Refresh();
                if(_lastDisplay!=null&&_lastDisplay.Matches(_scene,_view,_surface.ClientSize,_selected))
                {
                    var hit = _lastDisplay.HitTestDisplay(e.Location);
                    // 第二次按下已选对象可直接拖动；零位移释放由现有手势取消。
                    if (hit.HasValue && hit == _selected) BeginGesture(e.Location, CanvasEditTool.Move);
                    else RequestSelection(hit);
                }
            }
        }

        /// <summary>更新光标世界坐标及视图平移，不写入任何对象属性。</summary>
        private void OnMouseMove(object sender, MouseEventArgs e)
        {
            if (_panning)
            {
                try
                {
                    _view.Pan(e.X - _lastMouse.X, e.Y - _lastMouse.Y);
                    _lastDisplay=null;
                    _surface.Invalidate();
                }
                catch (ArgumentOutOfRangeException) { EndPan(); }
                _lastMouse = e.Location;
            }
            if(_gesture.Phase==CanvasEditPhase.Dragging)
            {
                if(TryGestureWorld(e.Location,out var world)){_gesture.Update(world);_surface.Invalidate();}
            }
            // 只在非捕获、非拖动时更新悬停反馈，不覆盖中键平移或活动手势的光标。
            if (!_panning && _gesture.Phase != CanvasEditPhase.Dragging)
                _surface.Cursor = ResolveIdleCursor(e.Location);
            UpdatePointerCoordinates(e.Location);
        }

        /// <summary>根据当前有效屏幕记录确定悬停光标，不刷新场景、不创建草稿。</summary>
        /// <param name="screen">画布客户区像素坐标。</param>
        /// <returns>与当前真实可用交互一致的系统光标。</returns>
        private Cursor ResolveIdleCursor(PointF screen)
        {
            // 1、待确认草稿、无场景及客户区外不显示可编辑反馈。
            if (_panning || _gesture.Phase != CanvasEditPhase.Idle ||
                !new RectangleF(PointF.Empty, _surface.ClientSize).Contains(screen))
                return Cursors.Default;
            if(_panMode)return Cursors.SizeAll;
            if(_scene==null)return Cursors.Default;
            if (CurrentTool != CanvasEditTool.Select) return Cursors.Cross;

            // 2、与按下事件共享控制点优先级和命中容差，不展示尚未接入的控制点。
            if (TryHitEditHandle(screen, out var tool))
                return EditHandleCursor(tool);

            // 3、仅使用当前场景、视图、尺寸和选择一致的已完成显示帧。
            //    鼠标悬停不强制同步重绘，过期帧不能产生错误的移动提示。
            if (_lastDisplay == null || !_lastDisplay.Matches(_scene, _view, _surface.ClientSize, _selected))
                return Cursors.Default;
            var hit = _lastDisplay.HitTestDisplay(screen);
            if (!hit.HasValue) return Cursors.Default;
            return hit == _selected ? Cursors.SizeAll : Cursors.Hand;
        }

        /// <summary>按既有控制点优先级解析命中，供悬停和按下两处共用。</summary>
        /// <param name="screen">画布客户区像素坐标。</param>
        /// <param name="tool">命中的既有编辑手势。</param>
        /// <returns>存在可操作控制点时为 true。</returns>
        private bool TryHitEditHandle(PointF screen, out CanvasEditTool tool)
        {
            tool = CanvasEditTool.Select;
            var selected = _scene?.Items.FirstOrDefault(item => item.Id == _selected && item.Visible);
            if (selected == null) return false;
            // 小对象低缩放时手柄可能重叠，取容差内最近中心。
            double nearest=double.PositiveInfinity;
            foreach (var candidate in EditHandles)
            {
                if (!TryEditHandle(selected, candidate, out var handle) || !Near(screen, handle)) continue;
                double dx=screen.X-handle.X,dy=screen.Y-handle.Y;
                double distance=dx*dx+dy*dy;
                if(distance>=nearest)continue;
                nearest=distance;
                tool=candidate;
            }
            return tool!=CanvasEditTool.Select;
        }

        /// <summary>按手柄方向返回屏幕光标；直线端点保持十字光标。</summary>
        private static Cursor EditHandleCursor(CanvasEditTool tool)
        {
            if(tool==CanvasEditTool.Rotate)return Cursors.Hand;
            if(!CanvasEditCandidate.TryResizeAnchor(tool,out int index))return Cursors.Cross;
            switch(index)
            {
                case 0:case 8:return Cursors.SizeNWSE;
                case 2:case 6:return Cursors.SizeNESW;
                case 1:case 7:return Cursors.SizeNS;
                default:return Cursors.SizeWE;
            }
        }

        private CanvasEditTool CurrentTool => _acceptedTool;

        /// <summary>绑定 Designer 中的固定绘制按钮；保持历史和草稿提交原有入口。</summary>
        private void BuildEditTools()
        {
            _undoButton.Click += (s,e) => RequestHistory(false);
            _redoButton.Click += (s,e) => RequestHistory(true);
            _drawselect.Click += (s,e) => SelectDrawingTool(CanvasEditTool.Select);
            _drawpoint.Click += (s,e) => SelectDrawingTool(CanvasEditTool.Point);
            _drawline.Click += (s,e) => SelectDrawingTool(CanvasEditTool.Line);
            _drawrectangle.Click += (s,e) => SelectDrawingTool(CanvasEditTool.Rectangle);
            _drawcircle.Click += (s,e) => SelectDrawingTool(CanvasEditTool.Circle);
            _drawellipse.Click += (s,e) => SelectDrawingTool(CanvasEditTool.Ellipse);
            _drawcurve.Click += (s,e) => RequestDefaultObject(GeometryObjectType.Curve);
            _drawpolygon.Click += (s,e) => RequestDefaultObject(GeometryObjectType.Polygon);
            _drawtext.Click += (s,e) => RequestDefaultObject(GeometryObjectType.Text);
            _drawbarcode.Click += (s,e) => RequestDefaultObject(GeometryObjectType.Barcode);
            _drawimage.Click += (s,e) => RequestDefaultObject(GeometryObjectType.Image);
            _applyGesture.Click += (s,e) => ApplyGesture();
            _cancelGesture.Click += (s,e) => CancelGesture();
            SelectDrawingTool(CanvasEditTool.Select);
        }

        /// <summary>切换绘制工具时保留待确认草稿；仅已接受的工具显示高亮。</summary>
        private void SelectDrawingTool(CanvasEditTool tool)
        {
            if (HasPendingCanvasEdit)
            {
                _hint.Text = "请先应用或取消画布草稿，再切换工具。";
                return;
            }
            // 显式选择绘制工具退出独立平移，但保留原有草稿保护。
            EndPan();
            SetPanMode(false);
            _acceptedTool = tool;
            _drawselect.SelectedAppearance = tool == CanvasEditTool.Select;
            _drawpoint.SelectedAppearance = tool == CanvasEditTool.Point;
            _drawline.SelectedAppearance = tool == CanvasEditTool.Line;
            _drawrectangle.SelectedAppearance = tool == CanvasEditTool.Rectangle;
            _drawcircle.SelectedAppearance = tool == CanvasEditTool.Circle;
            _drawellipse.SelectedAppearance = tool == CanvasEditTool.Ellipse;
            _hint.Text=IdleHint();
            RefreshEditStatus();
            _surface.Invalidate();
        }

        /// <summary>尚未接入鼠标绘制的普通对象沿用现有默认对象创建事务。</summary>
        private void RequestDefaultObject(GeometryObjectType type)
        {
            if (HasPendingCanvasEdit)
            {
                _hint.Text = "请先应用或取消画布草稿。";
                return;
            }
            CreateObjectRequested?.Invoke(type);
        }

        private bool TryWorld(PointF screen,out PlanarPoint point)
        {
            point=default(PlanarPoint);
            try
            {
                _view.ToWorld(screen,_surface.ClientSize,out double x,out double y);
                point=new PlanarPoint(x,y);return true;
            }
            catch(ArgumentException){return false;}
        }

        private void BeginGesture(PointF screen, CanvasEditTool tool)
        {
            if(!TryWorld(screen,out var world))return;
            _editReference=null;
            _handleOffsetX=_handleOffsetY=0;
            bool resizing=CanvasEditCandidate.TryResizeAnchor(tool,out _);
            bool rotating=tool==CanvasEditTool.Rotate;
            if(tool==CanvasEditTool.Move||resizing||rotating||
                tool==CanvasEditTool.LineStart||tool==CanvasEditTool.LineEnd)
            {
                _editReference=_scene.Items.FirstOrDefault(i=>i.Id==_selected&&i.Visible);
                if(_editReference==null||(resizing&&!_editReference.Placement.CanResize)||
                    ((tool==CanvasEditTool.LineStart||tool==CanvasEditTool.LineEnd)&&_editReference.Type!=GeometryObjectType.Line))
                {_hint.Text="请先选择支持该操作的可见对象。";return;}
                if(tool==CanvasEditTool.Move)
                {
                    if(_lastDisplay==null||!_lastDisplay.Matches(_scene,_view,_surface.ClientSize,_selected))
                        _surface.Refresh();
                    if(_lastDisplay==null||!_lastDisplay.Matches(_scene,_view,_surface.ClientSize,_selected)||
                        _lastDisplay.HitTestDisplay(screen)!=_selected)
                    {_hint.Text="请从选中对象显示区域开始移动。";return;}
                }
                else
                {
                    if(!TryEditHandle(_editReference,tool,out var handle)||!Near(screen,handle)||
                        !TryWorld(handle,out var anchor))
                    {_hint.Text="请从黄色编辑控制点开始拖动。";return;}
                    // 点击容差内的任意位置均保持控制点与鼠标的初始偏移。
                    _handleOffsetX=anchor.X-world.X;_handleOffsetY=anchor.Y-world.Y;
                    world=anchor;
                }
            }
            _gesture.Begin(tool,_scene.Revision,_editReference?.Version,world);
            _surface.Capture=true;_surface.Cursor=resizing||rotating?EditHandleCursor(tool):Cursors.Cross;
            // 拖动阶段只允许取消，不允许尚未确认的请求进入正式集合。
            _applyGesture.Enabled=false;
            _cancelGesture.Enabled=true;
            _hint.Text="编辑中：释放鼠标后确认，Esc 取消。";
            RefreshEditStatus();
            _surface.Invalidate();
            UpdateHistoryButtons();
            EditDraftChanged?.Invoke(this,EventArgs.Empty);
        }

        private bool TryGestureWorld(PointF screen,out PlanarPoint point)
        {
            if(!TryWorld(screen,out point))return false;
            try{point=new PlanarPoint(point.X+_handleOffsetX,point.Y+_handleOffsetY);return true;}
            catch(ArgumentException){return false;}
        }

        private void OnMouseUp(object sender,MouseEventArgs e)
        {
            if(_panning)
            {
                if(e.Button==_panButton)EndPan();
                return;
            }
            if(e.Button!=MouseButtons.Left||_gesture.Phase!=CanvasEditPhase.Dragging)return;
            if(!TryGestureWorld(e.Location,out var point)||!_gesture.Finish(point)){CancelGesture();return;}
            if(_surface.Capture)_surface.Capture=false;
            _surface.Cursor=Cursors.Default;
            // 新建与修改均先校验独立候选，非法草稿保留取消入口。
            RefreshPendingConfirmation();
            _surface.Invalidate();
        }

        private void ApplyGesture()
        {
            if(_gesture.Phase!=CanvasEditPhase.AwaitingConfirmation)return;
            var request=_gesture.Pending;
            // Enter 与按钮复用同一候选校验；禁止通过快捷键绕过禁用状态。
            if(!RefreshPendingConfirmation())return;
            EditRequested?.Invoke(this,request);
            // 宿主成功提交会同步刷新场景；失败保留原草稿，允许排除冲突后重试。
            if(request.Accepted)
            {
                CancelGesture();
                _hint.Text="编辑已应用。";
            }
            else _hint.Text="编辑未应用，请检查对象版本、尺寸和未应用属性。";
            RefreshEditStatus();
        }

        private void CancelGesture()
        {
            // Finish 可能已经将零位移草稿恢复为 Idle，仍需释放鼠标捕获并通知宿主。
            bool active=_gesture.Phase!=CanvasEditPhase.Idle||(_cancelGesture!=null&&_cancelGesture.Enabled);
            _gesture.Cancel();_editReference=null;_handleOffsetX=_handleOffsetY=0;
            if(_applyGesture==null)return;
            _applyGesture.Enabled=false;_cancelGesture.Enabled=false;
            if(!_panning&&_surface.Capture)_surface.Capture=false;
            UpdateHistoryButtons();
            RefreshEditStatus();
            if(active)
            {
                if(!_panning)_surface.Cursor=_panMode?Cursors.SizeAll:Cursors.Default;
                _hint.Text="草稿已结束。"+IdleHint();
                _surface.Invalidate();
                EditDraftChanged?.Invoke(this,EventArgs.Empty);
            }
        }

        private void DrawGesture(Graphics g)
        {
            if(_gesture.Phase==CanvasEditPhase.Idle)
            {
                var selected=_scene.Items.FirstOrDefault(i=>i.Id==_selected&&i.Visible);
                if (selected != null && !_panMode && CurrentTool == CanvasEditTool.Select)
                    using (var brush = new SolidBrush(Color.Gold))
                        foreach (var tool in EditHandles)
                            if (TryEditHandle(selected, tool, out var handle))
                            {
                                if(tool==CanvasEditTool.Rotate)
                                    DrawRotationHandle(g,selected,handle);
                                else g.FillRectangle(brush,handle.X-4,handle.Y-4,8,8);
                            }
                return;
            }
            var start=_gesture.Start;var end=_gesture.End;
            var size=_surface.ClientSize;
            var a=_view.ToScreen(start.X,start.Y,size);
            var b=_view.ToScreen(end.X,end.Y,size);
            var rect=RectangleF.FromLTRB(Math.Min(a.X,b.X),Math.Min(a.Y,b.Y),
                Math.Max(a.X,b.X),Math.Max(a.Y,b.Y));
            using(var pen=new Pen(Color.Gold,1){DashStyle=DashStyle.Dash})
            {
                switch(_gesture.ActiveTool)
                {
                    case CanvasEditTool.Point:g.DrawEllipse(pen,b.X-3,b.Y-3,6,6);break;
                    case CanvasEditTool.Line:g.DrawLine(pen,a,b);break;
                    case CanvasEditTool.Rectangle:g.DrawRectangle(pen,rect.X,rect.Y,rect.Width,rect.Height);break;
                    case CanvasEditTool.Circle:
                        float d=Math.Max(rect.Width,rect.Height);
                        if(d>0)g.DrawEllipse(pen,b.X>=a.X?a.X:a.X-d,b.Y>=a.Y?a.Y:a.Y-d,d,d);
                        break;
                    case CanvasEditTool.Ellipse:
                        if(rect.Width>0&&rect.Height>0)g.DrawEllipse(pen,rect);break;
                    // 现有对象的变换由 PaintScene 中的候选场景绘制；此处只保留新建图元辅助线。
                }
            }
        }

        private bool TryEditHandle(CanvasReference item,CanvasEditTool tool,out PointF handle)
        {
            handle=PointF.Empty;
            var p=item.Placement;
            if(tool==CanvasEditTool.Rotate)
            {
                // 只依据有效屏幕边界布置手柄；旋转中心仍由原稿九宫格中心定义。
                if(!CanvasEditCandidate.CanRotate(item.Type)||_lastDisplay==null||
                    !_lastDisplay.Matches(_scene,_view,_surface.ClientSize,_selected)||
                    !_lastDisplay.TryGetDisplayBounds(item.Id,out var bounds))return false;
                var pivot=p.GetAnchor(4);
                var center=_view.ToScreen(pivot.X,pivot.Y,_surface.ClientSize);
                float y=Math.Min(bounds.Top,center.Y)-26;
                if(y<10)y=Math.Max(bounds.Bottom,center.Y)+26;
                handle=new PointF(center.X,y);
                return new RectangleF(PointF.Empty,_surface.ClientSize).Contains(handle);
            }
            if(CanvasEditCandidate.TryResizeAnchor(tool,out int index)&&p.CanResize)
            {
                // 八个手柄均由原稿已知尺寸或名义显示框提供，不使用未知轮廓。
                var point=p.GetAnchor(index);
                handle=_view.ToScreen(point.X,point.Y,_surface.ClientSize);
            }
            else if((tool==CanvasEditTool.LineStart||tool==CanvasEditTool.LineEnd)&&item.BasicPreview!=null&&
                item.BasicPreview.TryGetLineEndpoints(out var a,out var b))
            {
                var q=tool==CanvasEditTool.LineStart?a:b;
                handle=_view.ToScreen(q.X,q.Y,_surface.ClientSize);
            }
            else return false;
            return true;
        }

        /// <summary>绘制区别于尺寸方块的圆形旋转手柄及固定中心标记。</summary>
        private void DrawRotationHandle(Graphics g,CanvasReference item,PointF handle)
        {
            var pivot=item.Placement.GetAnchor(4);
            var center=_view.ToScreen(pivot.X,pivot.Y,_surface.ClientSize);
            using(var pen=new Pen(Color.Gold,1))
            {
                g.DrawLine(pen,center,handle);
                g.DrawEllipse(pen,center.X-3,center.Y-3,6,6);
                g.DrawEllipse(pen,handle.X-6,handle.Y-6,12,12);
            }
        }

        /// <summary>叠加旋转径向和角度；对象轮廓由公共候选渲染器绘制。</summary>
        private void DrawRotationGuide(Graphics g,Pen pen,PlanarPoint start,PlanarPoint end)
        {
            if(_editReference==null)return;
            try
            {
                // 1、每次由同一原稿中心和初始径向计算角度，与正式提交共用规则。
                var pivot=_editReference.Placement.GetAnchor(4);
                double angle=CanvasEditCandidate.RotationDegrees(pivot,start,end);
                var size=_surface.ClientSize;
                var center=_view.ToScreen(pivot.X,pivot.Y,size);
                var a=_view.ToScreen(start.X,start.Y,size);
                var b=_view.ToScreen(end.X,end.Y,size);
                g.DrawLine(pen,center,a);
                g.DrawLine(pen,center,b);
                g.DrawEllipse(pen,center.X-3,center.Y-3,6,6);
                using(var brush=new SolidBrush(Color.Gold))
                    g.DrawString(angle.ToString("F2")+"°",Font,brush,b.X+8,b.Y+8);
            }
            catch(ArgumentException){/* 中心附近或超界时不显示非法旋转候选。 */}
        }

        private static bool Near(PointF a,PointF b)=>Math.Abs(a.X-b.X)<=9&&Math.Abs(a.Y-b.Y)<=9;

        /// <summary>切换纯显示模式，拒绝未确认草稿；退出后恢复原绘制工具。</summary>
        private void SetPanMode(bool enabled)
        {
            if(_panMode==enabled)return;
            if(enabled&&!AllowViewChange())return;
            EndPan();
            _panMode=enabled;
            _panView.SelectedAppearance=enabled;
            _surface.Cursor=enabled?Cursors.SizeAll:Cursors.Default;
            _hint.Text=IdleHint();
            RefreshEditStatus();
            _surface.Invalidate();
        }

        /// <summary>开始独立视图拖动，所有入口共用鼠标捕获及原有草稿保护。</summary>
        private void BeginPan(MouseButtons button,Point location)
        {
            if(_panning||!AllowViewChange())return;
            _panButton=button;
            _panning=true;
            _lastMouse=location;
            _surface.Capture=true;
            _surface.Cursor=Cursors.SizeAll;
            RefreshEditStatus();
        }

        /// <summary>结束捕获而不修改绘制工具、选中对象及对象历史。</summary>
        private void EndPan()
        {
            if(!_panning)return;
            _panning = false;
            _panButton=MouseButtons.None;
            if (_surface.Capture) _surface.Capture = false;
            _surface.Cursor = _panMode?Cursors.SizeAll:Cursors.Default;
            RefreshEditStatus();
        }

        private void RequestSelection(Guid? id) =>
            SelectionRequested?.Invoke(this, new ObjectListSelectionEventArgs(id));

        private PointF CenterPixel() => new PointF(_surface.ClientSize.Width / 2f, _surface.ClientSize.Height / 2f);

        private bool AllowViewChange()
        {
            if(!HasPendingCanvasEdit&&!_panning)return true;
            _hint.Text=_panning?"请先结束当前视图拖动。":"请先应用或取消画布草稿，再调整视图。";
            return false;
        }

        private void ResetView()
        {
            if(!AllowViewChange())return;
            _view.Set(0,0,5);
            RefreshView();
        }

        private void Zoom(double factor, PointF pivot)
        {
            if(!AllowViewChange())return;
            try { _view.Zoom(factor, pivot, _surface.ClientSize); RefreshView(); }
            catch (ArgumentOutOfRangeException) { /* 保留上一合法视图。 */ }
        }

        /// <summary>空闲提示由当前视图模式及绘制工具决定，不携带旧对象的校验错误。</summary>
        private string IdleHint()
        {
            if(_panMode)return "平移视图｜左键拖动；再次点击或 Esc 退出。";
            return _acceptedTool==CanvasEditTool.Select?
                "选择｜拖动选中对象或控制点；中键平移":
                "绘制｜拖动或单击后应用 / Enter，Esc 取消";
        }

        /// <summary>统一快捷键路由，仅由画布表面接收，不拦截其他属性输入控件。</summary>
        private void OnCanvasKeyDown(object sender,KeyEventArgs args)
        {
            // 1、历史与按钮共用保护；Enter 只提交待确认的有效候选。
            if(args.Control&&args.KeyCode==Keys.Z)RequestHistory(args.Shift);
            else if(args.Control&&args.KeyCode==Keys.Y)RequestHistory(true);
            else if(args.KeyCode==Keys.Enter&&_gesture.Phase==CanvasEditPhase.AwaitingConfirmation)ApplyGesture();
            else if(args.KeyCode==Keys.Escape)
            {
                // 2、Esc 优先结束草稿，其次退出视图平移，最后才请求取消选择。
                if(HasPendingCanvasEdit)CancelGesture();
                else if(_panning||_panMode){EndPan();SetPanMode(false);}
                else RequestSelection(null);
            }
            else return;
            args.Handled=true;
            args.SuppressKeyPress=true;
        }

        /// <summary>从当前正式场景验证待确认的新建或修改请求，不发布任何编辑事件。</summary>
        private bool TryValidatePending(out string error)
        {
            error=null;
            var request=_gesture.Pending;
            if(_gesture.Phase!=CanvasEditPhase.AwaitingConfirmation||request==null||
                _scene==null||request.Revision!=_scene.Revision)
            {
                error="画布草稿已过期，请取消后重新编辑。";
                return false;
            }
            try
            {
                // 新建候选与正式提交采用相同创建和位置校验；修改复用当前原稿候选。
                if(request.Version==null)
                {
                    var candidate=CanvasEditCandidate.Create(request);
                    CanvasEditCandidate.ValidatePlacement(candidate);
                    return true;
                }
                return TryBuildGesturePreview(out _,out error);
            }
            catch(ArgumentException ex){error=ex.Message;}
            catch(NotSupportedException ex){error=ex.Message;}
            return false;
        }

        /// <summary>待确认状态统一控制按钮、完整错误文字和底部状态，不改变正式原稿。</summary>
        private bool RefreshPendingConfirmation()
        {
            bool valid=TryValidatePending(out var error);
            _applyGesture.Enabled=valid;
            _cancelGesture.Enabled=HasPendingCanvasEdit;
            _hint.Text=valid?"草稿待确认：应用 / Enter，取消 / Esc。":
                "编辑候选无效："+(error??"请取消后重新拖动。");
            RefreshEditStatus();
            return valid;
        }

        /// <summary>底部状态只读取当前手势与正式选择快照；不读取可变属性草稿。</summary>
        private void RefreshEditStatus()
        {
            if(_editStatus==null||IsDisposed||Disposing)return;
            // 1、状态来源为现有手势阶段及应用按钮，不增加第二套编辑状态机。
            string phase;
            switch(_gesture.Phase)
            {
                case CanvasEditPhase.Dragging:phase="编辑中";break;
                case CanvasEditPhase.AwaitingConfirmation:
                    phase=_applyGesture.Enabled?"待确认":"无效草稿";break;
                default:phase=_panning?"平移中":_panMode?"平移模式":"空闲";break;
            }
            // 2、使用当前场景快照中的名称与类别；隐藏选择明确标识，清空后不残留旧信息。
            var item=_scene?.Items.FirstOrDefault(x=>x.Id==_selected);
            string selection=item==null?"未选中对象":
                ObjectPropertyProfiles.CaptionFor(item.Type)+" · "+item.Name+(item.Visible?"":"（隐藏）");
            int total=_scene?.Items.Count??0;
            // 3、用公共主题区分有效提示与无效草稿；仍保留文字状态，不单靠颜色表达。
            _editStatus.ForeColor=_gesture.Phase==CanvasEditPhase.AwaitingConfirmation&&!_applyGesture.Enabled?
                FireflyTheme.InputInvalidText:HasPendingCanvasEdit?FireflyTheme.ReferenceHintText:FireflyTheme.Text;
            _editStatus.Text=phase+" | "+selection+" | 对象 "+total;
        }

        /// <summary>将已有状态原文同步到完整提示及辅助访问描述，不参与布局或编辑。</summary>
        private void OnStatusTextChanged(object sender, EventArgs e)
        {
            if (_statusTips == null || IsDisposed || Disposing || !(sender is Label label)) return;
            if (!ReferenceEquals(label, _position) && !ReferenceEquals(label, _scale) &&
                !ReferenceEquals(label, _hint) && !ReferenceEquals(label,_editStatus)) return;
            // 省略号只影响视觉展示，完整文字保持原样且不跨窗口共享。
            _statusTips.SetToolTip(label, label.Text);
            label.AccessibleDescription = label.Text;
        }

        private void RefreshView()
        {
            _lastDisplay=null;
            _scale.Text = string.Format("{0:G4} px/mm", _view.Scale);
            ClearPointerCoordinates();
            // 视口变化使原屏幕命中记录失效，等待下一次绘制及悬停。
            if (!_panning && _gesture.Phase != CanvasEditPhase.Dragging)
                _surface.Cursor = _panMode?Cursors.SizeAll:Cursors.Default;
            _surface.Invalidate();
        }

        /// <summary>仅显示客户区内鼠标对应的二维世界坐标，单位 mm，保留三位小数。</summary>
        private void UpdatePointerCoordinates(Point location)
        {
            if(!_surface.ClientRectangle.Contains(location))
            {
                ClearPointerCoordinates();
                return;
            }
            _view.ToWorld(location,_surface.ClientSize,out double x,out double y);
            // 三位小数下不足半个显示单位的数值统一显示 0，避免出现 -0.000。
            if(Math.Abs(x)<0.0005)x=0;
            if(Math.Abs(y)<0.0005)y=0;
            _position.Text=string.Format(CultureInfo.InvariantCulture,"X: {0:F3}   Y: {1:F3} mm",x,y);
        }

        /// <summary>没有有效鼠标坐标时清除显示值，不改变视图或选中对象。</summary>
        private void ClearPointerCoordinates()
        {
            _position.Text="X: —   Y: — mm";
        }

        /// <summary>从当前正式快照及手势构建临时候选，错误不产生上一次预览残留。</summary>
        /// <param name="preview">成功时返回独立候选场景。</param>
        /// <param name="error">失败时的可读原因。</param>
        private bool TryBuildGesturePreview(out CanvasScene preview,out string error)
        {
            preview=null;
            error=null;
            var request=_gesture.CapturePreviewRequest();
            if(_scene==null||request==null||request.Version==null)return false;
            try
            {
                preview=_scene.BuildEditPreview(request,_selected);
                return true;
            }
            catch(ArgumentException ex){error=ex.Message;}
            catch(NotSupportedException ex){error=ex.Message;}
            return false;
        }

        /// <summary>正式及临时候选均使用现有类型渲染器；候选帧绝不进入正式命中记录。</summary>
        private void PaintScene(object sender, PaintEventArgs e)
        {
            var g = e.Graphics;
            var size = _surface.ClientSize;
            if (size.Width <= 0 || size.Height <= 0) return;
            g.SmoothingMode = SmoothingMode.AntiAlias;
            DrawGrid(g, size);
            if (_scene == null) return;
            _lastDisplay=null;
            // 1、拖动和待确认阶段统一渲染实际对象候选，保持原有层级及工程资源解析器。
            if(_gesture.Phase!=CanvasEditPhase.Idle && _editReference!=null)
            {
                bool valid=TryBuildGesturePreview(out var preview,out var error);
                var draftFrame=new CanvasRenderFrame(valid?preview:_scene,_view,size,_selected);
                _renderer.Draw(g,draftFrame,Font);
                // 2、只显示当前有效候选；失败回退正式显示，并明确提示无效原因。
                if(valid&&_gesture.ActiveTool==CanvasEditTool.Rotate)
                    using(var pen=new Pen(Color.Gold,1){DashStyle=DashStyle.Dash})
                        DrawRotationGuide(g,pen,_gesture.Start,_gesture.End);
                if(!valid&&!string.IsNullOrEmpty(error)&&!_gesture.Start.Equals(_gesture.End))
                    using(var brush=new SolidBrush(Color.Gold))
                        g.DrawString("预览无效："+error,Font,brush,new RectangleF(8,8,Math.Max(1,size.Width-16),48));
                return;
            }
            // 3、仅正式场景完成渲染后才能发布正式命中记录。
            var frame=new CanvasRenderFrame(_scene,_view,size,_selected);
            _renderer.Draw(g,frame,Font);
            _lastDisplay=frame;
            DrawGesture(g);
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

        /// <summary>绘制离线视图的主次网格、坐标轴及避让后的刻度，显示层彼此独立。</summary>
        /// <param name="g">当前绘制上下文。</param>
        /// <param name="size">当前画布客户区尺寸。</param>
        private void DrawGrid(Graphics g, Size size)
        {
            if ((!ShowGrid && !ShowAxes)||size.Width<=0||size.Height<=0)return;
            _view.ToWorld(new PointF(0,size.Height),size,out double left,out double bottom);
            _view.ToWorld(new PointF(size.Width,0),size,out double right,out double top);
            double majorStep=_view.GridStep();
            var labels=new List<RectangleF>();
            using(var major=new Pen(FireflyTheme.ReferenceGridMajor))
            using(var minor=new Pen(FireflyTheme.ReferenceGridMinor))
            using(var xAxis=new Pen(FireflyTheme.ReferenceAxisX))
            using(var yAxis=new Pen(FireflyTheme.ReferenceAxisY))
            using(var label=new SolidBrush(FireflyTheme.ReferenceGridLabel))
            using(var xLabel=new SolidBrush(xAxis.Color))
            using(var yLabel=new SolidBrush(yAxis.Color))
            {
                // 1、先绘制辅助线，再绘制原有主网格；辅助线不重复绘制主刻度。
                //    两个方向均限制循环数量，避免极端尺寸或比例产生无界绘制。
                if(ShowGrid)
                {
                    double minorStep=_view.MinorGridStep();
                    if(minorStep>0)DrawGridLines(g,size,minor,left,bottom,right,top,minorStep,true);
                    DrawGridLines(g,size,major,left,bottom,right,top,majorStep,false);
                }

                // 2、坐标轴独立于网格显示，并优先登记 X/Y 与原点标签占用区域。
                var origin=_view.ToScreen(0,0,size);
                if(ShowAxes)
                {
                    DrawHorizontal(g,xAxis,0,size.Width,origin.Y,size);
                    DrawVertical(g,yAxis,0,size.Height,origin.X,size);
                    if(origin.Y>=0&&origin.Y<=size.Height)
                    {
                        float y=origin.Y+Font.Height+5<size.Height?origin.Y+3:origin.Y-Font.Height-4;
                        TryDrawGridLabel(g,size,"X",xLabel,new PointF(size.Width-22,y),labels);
                    }
                    if(origin.X>=0&&origin.X<=size.Width)
                    {
                        float x=origin.X+22<size.Width?origin.X+3:origin.X-20;
                        TryDrawGridLabel(g,size,"Y",yLabel,new PointF(x,2),labels);
                    }
                    if(origin.X>=0&&origin.X<=size.Width&&origin.Y>=0&&origin.Y<=size.Height)
                        TryDrawGridLabel(g,size,"O",label,new PointF(origin.X+3,origin.Y+3),labels);
                }
                if(!ShowGrid)return;

                // 3、仅主网格带数字；屏幕顺序绘制并按实际字体边界避让。
                //    标签不越界、不与已绘制标签重叠，坐标轴可见时零值由原点标识承担。
                long firstX=(long)Math.Ceiling(left/majorStep);
                long firstY=(long)Math.Floor(top/majorStep);
                for(int i=0;i<2048;i++)
                {
                    long index=firstX+i;
                    double world=index*majorStep;
                    if(world>right)break;
                    if(ShowAxes&&index==0)continue;
                    float px=_view.ToScreen(world,0,size).X;
                    TryDrawGridLabel(g,size,world.ToString("G12",CultureInfo.InvariantCulture),label,
                        new PointF(px+2,2),labels);
                }
                for(int i=0;i<2048;i++)
                {
                    long index=firstY-i;
                    double world=index*majorStep;
                    if(world<bottom)break;
                    if(ShowAxes&&index==0)continue;
                    float py=_view.ToScreen(0,world,size).Y;
                    TryDrawGridLabel(g,size,world.ToString("G12",CultureInfo.InvariantCulture),label,
                        new PointF(2,py+2),labels);
                }
            }
        }

        /// <summary>在当前世界范围内绘制单级网格；辅助级按主网格的五等分跳过重合线。</summary>
        private void DrawGridLines(Graphics g,Size size,Pen pen,double left,double bottom,
            double right,double top,double step,bool minor)
        {
            // 整数刻度编号避免反复累加小数造成的漂移，负坐标同样按余数判断主线。
            long firstX=(long)Math.Ceiling(left/step);
            long firstY=(long)Math.Ceiling(bottom/step);
            for(int i=0;i<2048;i++)
            {
                long index=firstX+i;
                double world=index*step;
                if(world>right)break;
                if(minor&&index%5==0)continue;
                DrawVertical(g,pen,0,size.Height,_view.ToScreen(world,0,size).X,size);
            }
            for(int i=0;i<2048;i++)
            {
                long index=firstY+i;
                double world=index*step;
                if(world>top)break;
                if(minor&&index%5==0)continue;
                DrawHorizontal(g,pen,0,size.Width,_view.ToScreen(0,world,size).Y,size);
            }
        }

        /// <summary>根据实际字体边界绘制一个可见标签；拒绝越界或与已有标签重叠的文字。</summary>
        private bool TryDrawGridLabel(Graphics g,Size size,string text,Brush brush,
            PointF location,List<RectangleF> occupied)
        {
            var measured=g.MeasureString(text,Font);
            var bounds=new RectangleF(location,measured);
            // 留出 2px 安全间距；只登记实际成功绘制的标签。
            bounds.Inflate(2,2);
            if(!new RectangleF(PointF.Empty,size).Contains(bounds)||
                occupied.Any(previous=>previous.IntersectsWith(bounds)))return false;
            g.DrawString(text,Font,brush,location);
            occupied.Add(bounds);
            return true;
        }

        #endregion
    }
}
