using System;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using Kitware.VTK;
using FireflyLite.Application.Vtk;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>独立的 VTK 棋盘纹理演示，仅生成固定平面与合成图像，不读取模型或外部纹理。</summary>
    internal sealed class OfflineTextureDemoForm : Form
    {
        private readonly RenderWindowControl _view;
        private readonly Label _status;
        private vtkRenderer _renderer;
        private bool _ownsRenderer;
        private vtkBMPReader _reader;
        private vtkTexture _texture;
        private vtkPlaneSource _plane;
        private vtkPolyDataMapper _mapper;
        private vtkActor _actor;
        private bool _attached;
        private bool _released;
        private string _imagePath;

        /// <summary>创建与独立浏览器一致的深色演示窗口。</summary>
        public OfflineTextureDemoForm()
        {
            Text = "VTK 固定棋盘纹理演示";
            ClientSize = new Size(640, 480);
            MinimumSize = new Size(360, 280);
            FireflyTheme.Apply(this);
            BackColor = FireflyTheme.WindowBack;
            _view = new RenderWindowControl { Dock = DockStyle.Fill };
            _status = new Label { Dock = DockStyle.Bottom, Height = 32, ForeColor = FireflyTheme.Text,
                TextAlign = ContentAlignment.MiddleLeft, AutoEllipsis = true, Text = "等待演示初始化" };
            Controls.Add(_view);
            Controls.Add(_status);
        }

        /// <summary>在窗口显示之后建立演示资源；失败时报告实际异常。</summary>
        protected override void OnShown(EventArgs e)
        {
            base.OnShown(e);
            if (_released || _renderer != null) return;
            try
            {
                var window = _view.RenderWindow;
                if (window == null) throw new InvalidOperationException("原生渲染窗口不可用。");
                _renderer = window.GetRenderers().GetFirstRenderer();
                if (_renderer == null)
                {
                    _renderer = vtkRenderer.New();
                    _ownsRenderer = true;
                    window.AddRenderer(_renderer);
                }
                _renderer.SetBackground(31.0 / 255, 43.0 / 255, 61.0 / 255);

                // 1、生成固定的合成棋盘图。独占创建文件，记录所有权并保留至 Reader 释放。
                string path = Path.Combine(Path.GetTempPath(), "offline-vtk-checker-" + Guid.NewGuid().ToString("N") + ".bmp");
                using (var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None))
                {
                    _imagePath = path;
                    using (var bitmap = new Bitmap(128, 128, PixelFormat.Format24bppRgb))
                    using (var graphics = Graphics.FromImage(bitmap))
                    using (var light = new SolidBrush(Color.FromArgb(222, 229, 239)))
                    using (var dark = new SolidBrush(Color.FromArgb(65, 112, 163)))
                    {
                        for (int y = 0; y < 8; y++)
                            for (int x = 0; x < 8; x++)
                                graphics.FillRectangle((x + y) % 2 == 0 ? light : dark, x * 16, y * 16, 16, 16);
                        bitmap.Save(stream, ImageFormat.Bmp);
                    }
                }

                // 2、独立演示管线只使用固定平面，完全不访问主浏览器中的模型。
                _reader = vtkBMPReader.New();
                _reader.SetFileName(_imagePath);
                _reader.Update();
                _texture = vtkTexture.New();
                _texture.SetInputConnection(_reader.GetOutputPort());
                _texture.InterpolateOn();
                _plane = vtkPlaneSource.New();
                _plane.SetXResolution(1);
                _plane.SetYResolution(1);
                _mapper = vtkPolyDataMapper.New();
                _mapper.SetInputConnection(_plane.GetOutputPort());
                _actor = vtkActor.New();
                _actor.SetMapper(_mapper);
                _actor.SetTexture(_texture);
                _actor.GetProperty().LightingOff();
                _attached = true;
                _renderer.AddActor(_actor);
                _renderer.ResetCamera();
                window.Render();
                _status.Text = "固定棋盘演示已提交渲染；不涉及实际模型。";
            }
            catch (Exception ex)
            {
                Trace.TraceError(ex.ToString());
                _status.Text = "纹理演示初始化失败：" + ex.Message;
                var cleanup = ReleaseDemo();
                if (cleanup != null) Trace.TraceError(cleanup.ToString());
            }
        }

        /// <summary>清除全部本演示资源；保留由原生控件拥有的窗口及默认 Renderer。</summary>
        private AggregateException ReleaseDemo()
        {
            var actor = _actor; _actor = null;
            var mapper = _mapper; _mapper = null;
            var plane = _plane; _plane = null;
            var texture = _texture; _texture = null;
            var reader = _reader; _reader = null;
            var renderer = _renderer; _renderer = null;
            var path = _imagePath; _imagePath = null;
            bool attached = _attached; _attached = false;
            bool owned = _ownsRenderer; _ownsRenderer = false;

            // 3、先解除场景关联，再逆序释放显示管线；文件最后删除。
            return ResourceCleanup.Run(
                () => { if (attached && actor != null && renderer != null) renderer.RemoveActor(actor); },
                () => actor?.Dispose(),
                () => mapper?.Dispose(),
                () => plane?.Dispose(),
                () => texture?.Dispose(),
                () => reader?.Dispose(),
                () => { if (owned && renderer != null) _view.RenderWindow?.RemoveRenderer(renderer); },
                () => { if (owned) renderer?.Dispose(); },
                () => { if (path != null) File.Delete(path); });
        }

        /// <summary>只在永久销毁时释放资源，原生窗口交由控件处理。</summary>
        protected override void Dispose(bool disposing)
        {
            if (disposing && !_released)
            {
                _released = true;
                try
                {
                    var error = ReleaseDemo();
                    if (error != null) Trace.TraceError(error.ToString());
                }
                finally { base.Dispose(disposing); }
                return;
            }
            base.Dispose(disposing);
        }
    }
}
