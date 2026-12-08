using System;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Windows.Forms;
using Kitware.VTK;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>
    /// 独立的通用离线 STL 浏览窗口。所有原生对象仅在 UI 线程访问；
    /// 不引用工程、业务、设备或加工模块。
    /// </summary>
    internal sealed class OfflineVtkViewerForm : Form
    {
        private readonly RenderWindowControl _view;
        private readonly Timer _refreshTimer;
        private readonly Label _status;
        private readonly Button _open, _fit, _surface, _wire, _clear;
        private vtkRenderer _renderer;
        private bool _ownsRenderer;
        private vtkSTLReader _reader;
        private vtkPolyDataMapper _mapper;
        private vtkActor _actor;
        private bool _released;
        private readonly RenderRefreshTracker _refresh = new RenderRefreshTracker();
        private bool _rendererReady;

        /// <summary>建立主题一致的普通浏览器窗口，延迟原生场景初始化。</summary>
        public OfflineVtkViewerForm()
        {
            Text = "离线 VTK 模型浏览";
            ClientSize = new Size(960, 680);
            MinimumSize = new Size(540, 360);
            BackColor = Color.FromArgb(42, 44, 70);
            ForeColor = Color.FromArgb(232, 237, 248);
            Font = new Font("Microsoft YaHei UI", 9f);

            _view = new RenderWindowControl { Dock = DockStyle.Fill };
            _status = new Label { Dock = DockStyle.Bottom, Height = 34, Text = "等待视口初始化",
                TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true };
            var commands = new FlowLayoutPanel { Dock = DockStyle.Top, Height = 48, Padding = new Padding(5),
                WrapContents = false, AutoScroll = true };
            _open = MakeButton("打开 STL", OpenFile);
            _fit = MakeButton("适应视图", FitView);
            _surface = MakeButton("实体", ShowSurface);
            _wire = MakeButton("线框", ShowWireframe);
            _clear = MakeButton("清空", ClearModel);
            commands.Controls.AddRange(new Control[] { _open, _fit, _surface, _wire, _clear });
            Controls.Add(_view);
            Controls.Add(_status);
            Controls.Add(commands);

            // 只合并本窗口主动提出的刷新请求，VTK 原生鼠标交互仍由其自身处理。
            _refreshTimer = new Timer { Interval = 16 };
            _refreshTimer.Tick += FlushRender;
            Shown += InitializeRenderer;
            UpdateCommands();
        }

        /// <summary>生成风格统一的普通浏览命令按钮。</summary>
        private static Button MakeButton(string text, EventHandler handler)
        {
            var button = new Button { Text = text, AutoSize = true, Height = 32,
                FlatStyle = FlatStyle.Flat, BackColor = Color.FromArgb(47, 52, 78),
                ForeColor = Color.FromArgb(232, 237, 248) };
            button.Click += handler;
            return button;
        }

        /// <summary>宿主可用后复用已有 Renderer，避免叠加多个原生渲染器。</summary>
        private void InitializeRenderer(object sender, EventArgs e)
        {
            if (_released || _renderer != null) return;
            try
            {
                var window = _view.RenderWindow;
                if (window == null) throw new InvalidOperationException("原生渲染窗口尚未创建。");
                // RenderWindowControl 可能已经拥有默认 Renderer，只有缺失时才创建。
                _renderer = window.GetRenderers().GetFirstRenderer();
                if (_renderer == null)
                {
                    _renderer = vtkRenderer.New();
                    _ownsRenderer = true;
                    window.AddRenderer(_renderer);
                }
                _renderer.SetBackground(31.0 / 255, 43.0 / 255, 61.0 / 255);
                _rendererReady = true;
                _status.Text = "请选择本地离线 STL 模型。";
                RequestRender();
            }
            catch (Exception ex)
            {
                _rendererReady = false;
                _status.Text = "初始化失败：" + ex.Message;
            }
            UpdateCommands();
        }

        /// <summary>选择本地模型文件；取消不改变当前场景。</summary>
        private void OpenFile(object sender, EventArgs e)
        {
            if (_released || !_rendererReady) return;
            using (var dialog = new OpenFileDialog { Filter = "STL 模型 (*.stl)|*.stl",
                CheckFileExists = true, Multiselect = false })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                try { LoadModel(dialog.FileName); }
                catch (Exception ex) { _status.Text = "模型浏览失败：" + ex.Message; }
            }
        }

        /// <summary>先构造候选显示资源，验证非空后替换旧模型。</summary>
        private void LoadModel(string path)
        {
            var file = new FileInfo(path);
            if (!file.Exists || !string.Equals(file.Extension, ".stl", StringComparison.OrdinalIgnoreCase) ||
                file.Length == 0 || file.Length > 128L * 1024 * 1024)
                throw new InvalidDataException("请选择非空且不超过 128 MiB 的 STL 文件。");

            vtkSTLReader reader = null;
            vtkPolyDataMapper mapper = null;
            vtkActor actor = null;
            var elapsed = Stopwatch.StartNew();
            try
            {
                // 1、读取本地文件；只校验可显示的基本非空条件，不宣称网格拓扑完整。
                reader = vtkSTLReader.New();
                reader.SetFileName(file.FullName);
                reader.Update();
                var data = reader.GetOutput();
                if (data == null || data.GetNumberOfPoints() == 0 || data.GetNumberOfCells() == 0)
                    throw new InvalidDataException("模型不包含可显示的网格。");
                long cells = data.GetNumberOfCells();

                // 2、建立持久的浏览管线。视图切换仅修改 Actor 属性，不重复读取 STL。
                mapper = vtkPolyDataMapper.New();
                mapper.SetInputConnection(reader.GetOutputPort());
                mapper.SetScalarVisibility(0);
                actor = vtkActor.New();
                actor.SetMapper(mapper);
                actor.GetProperty().SetColor(0.72, 0.78, 0.85);
                actor.GetProperty().SetRepresentationToSurface();

                // 3、候选构造完成后才替换旧模型；资源所有权转交窗口。
                _renderer.AddActor(actor);
                ReleaseModel();
                _reader = reader; reader = null;
                _mapper = mapper; mapper = null;
                _actor = actor; actor = null;
                _renderer.ResetCamera();
                elapsed.Stop();
                _status.Text = string.Format("{0} | {1:N0} 单元 | 读取及建立管线 {2:F1} ms",
                    file.Name, cells, elapsed.Elapsed.TotalMilliseconds);
                RequestRender();
            }
            finally
            {
                // 未转交的候选按依赖逆序释放；正式模型由 ReleaseModel 管理。
                if (actor != null) { _renderer.RemoveActor(actor); actor.Dispose(); }
                mapper?.Dispose();
                reader?.Dispose();
                UpdateCommands();
            }
        }

        /// <summary>只调整相机，不修改模型数据。</summary>
        private void FitView(object sender, EventArgs e)
        {
            if (_actor == null || _released) return;
            _renderer.ResetCamera();
            RequestRender();
        }

        /// <summary>只更新持久 Actor 的表示方式。</summary>
        private void ShowSurface(object sender, EventArgs e)
        {
            if (_actor == null || _released) return;
            _actor.GetProperty().SetRepresentationToSurface();
            RequestRender();
        }

        /// <summary>线框显示复用当前 Mapper 及 Reader。</summary>
        private void ShowWireframe(object sender, EventArgs e)
        {
            if (_actor == null || _released) return;
            _actor.GetProperty().SetRepresentationToWireframe();
            RequestRender();
        }

        /// <summary>清除本窗口的模型，不重建渲染窗口。</summary>
        private void ClearModel(object sender, EventArgs e)
        {
            if (_released) return;
            ReleaseModel();
            UpdateCommands();
            _status.Text = "已清除模型。";
            RequestRender();
        }

        /// <summary>多个主动刷新请求合并为下一次 UI Timer 回调。</summary>
        private void RequestRender()
        {
            // 只在首次待处理请求启动计时；渲染中收到的新请求留给下一次回调。
            if (_released || !_rendererReady) return;
            if (_refresh.Request() && !_refreshTimer.Enabled) _refreshTimer.Start();
        }

        /// <summary>记录主动渲染调用耗时，不将其冒充完整交互帧率。</summary>
        private void FlushRender(object sender, EventArgs e)
        {
            _refreshTimer.Stop();
            if (_released || !_rendererReady || !_refresh.TryBegin()) return;
            var elapsed = Stopwatch.StartNew();
            try
            {
                // 原生窗口可能已失效；失败计数与成功耗时分开记录。
                var window = _view.RenderWindow;
                if (window == null) throw new InvalidOperationException("原生窗口不可用。");
                window.Render();
                elapsed.Stop();
                _refresh.Complete(elapsed.Elapsed.TotalMilliseconds);
                _status.AccessibleDescription = _refresh.Describe();
            }
            catch (Exception ex)
            {
                _refresh.Fail();
                _status.Text = "渲染失败：" + ex.Message;
                _status.AccessibleDescription = _refresh.Describe();
            }
            finally
            {
                // 如果原生回调期间又收到刷新请求，不丢弃下一帧，也不递归 Render。
                if (!_released && _rendererReady && _refresh.HasPending && !_refreshTimer.Enabled)
                    _refreshTimer.Start();
            }
        }

        /// <summary>仅有可用模型时允许对应浏览命令。</summary>
        private void UpdateCommands()
        {
            bool available = !_released && _rendererReady;
            _open.Enabled = available;
            _fit.Enabled = _surface.Enabled = _wire.Enabled = _clear.Enabled = available && _actor != null;
        }

        /// <summary>先移除 Actor，再依次释放其持有的显示管线。</summary>
        private void ReleaseModel()
        {
            if (_actor != null)
            {
                _renderer?.RemoveActor(_actor);
                _actor.Dispose();
                _actor = null;
            }
            _mapper?.Dispose(); _mapper = null;
            _reader?.Dispose(); _reader = null;
        }

        /// <summary>仅在永久释放时停止刷新并解除原生资源引用。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && !_released)
            {
                _released = true;
                _rendererReady = false;
                _refresh.Stop();
                // 不主动 Finalize 或 Dispose RenderWindow；它由 WinForms 控件拥有。
                Shown -= InitializeRenderer;
                _refreshTimer.Stop();
                _refreshTimer.Tick -= FlushRender;
                _refreshTimer.Dispose();
                try { ReleaseModel(); }
                finally
                {
                    try
                    {
                        if (_ownsRenderer && _renderer != null)
                        {
                            _view.RenderWindow?.RemoveRenderer(_renderer);
                            _renderer.Dispose();
                        }
                    }
                    finally { _renderer = null; base.Dispose(disposing); }
                }
                return;
            }
            base.Dispose(disposing);
        }
    }
}
