using System;
using System.Diagnostics;
using System.IO;
using Kitware.VTK;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>独立离线浏览场景，管理一个本地 STL 的显示资源；不持有窗口、不执行 Render。</summary>
    internal sealed class OfflineMeshScene : IDisposable
    {
        private readonly vtkRenderer _renderer;
        private vtkSTLReader _reader;
        private vtkPolyDataMapper _mapper;
        private vtkActor _actor;
        private bool _disposed;

        /// <summary>当前是否拥有一套可显示的模型资源。</summary>
        public bool HasModel => !_disposed && CleanupError == null && _actor != null;
        /// <summary>当前模型是否采用线框表示。</summary>
        public bool Wireframe { get; private set; }
        /// <summary>保留首个或后续清理异常；存在异常时不再接受新模型。</summary>
        public AggregateException CleanupError { get; private set; }

        /// <summary>仅返回普通浏览摘要，不向界面泄漏 VTK 对象。</summary>
        internal sealed class ModelInfo
        {
            public string FileName { get; }
            public long CellCount { get; }
            public double LoadMilliseconds { get; }

            /// <summary>创建不可变的模型摘要。</summary>
            public ModelInfo(string fileName, long cellCount, double loadMilliseconds)
            {
                FileName = fileName;
                CellCount = cellCount;
                LoadMilliseconds = loadMilliseconds;
            }
        }

        /// <summary>接收宿主拥有的 Renderer；场景只管理自己创建的模型对象。</summary>
        public OfflineMeshScene(vtkRenderer renderer)
        {
            _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
        }

        /// <summary>验证并读取本地 STL，候选管线完整后才替换已有模型。</summary>
        public ModelInfo LoadStl(string path)
        {
            EnsureAvailable();
            var file = new FileInfo(path);
            if (!file.Exists || !string.Equals(file.Extension, ".stl", StringComparison.OrdinalIgnoreCase) ||
                file.Length == 0 || file.Length > 128L * 1024 * 1024)
                throw new InvalidDataException("请选择非空且不超过 128 MiB 的 STL 文件。");

            vtkSTLReader reader = null;
            vtkPolyDataMapper mapper = null;
            vtkActor actor = null;
            bool attachAttempted = false;
            var elapsed = Stopwatch.StartNew();
            try
            {
                // 1、仅检查普通浏览所需的基本非空条件，不宣称完整拓扑验证。
                reader = vtkSTLReader.New();
                reader.SetFileName(file.FullName);
                reader.Update();
                var data = reader.GetOutput();
                if (data == null || data.GetNumberOfPoints() == 0 || data.GetNumberOfCells() == 0)
                    throw new InvalidDataException("模型不包含可显示的网格。");
                long cells = data.GetNumberOfCells();

                // 2、建立候选显示管线。视图属性变化不重新读取文件。
                mapper = vtkPolyDataMapper.New();
                mapper.SetInputConnection(reader.GetOutputPort());
                mapper.SetScalarVisibility(0);
                actor = vtkActor.New();
                actor.SetMapper(mapper);
                actor.GetProperty().SetColor(0.72, 0.78, 0.85);
                actor.GetProperty().SetRepresentationToSurface();

                // 3、候选加入场景后清理旧模型；清理失败不能继续复用状态不明的场景。
                attachAttempted = true;
                _renderer.AddActor(actor);
                ReleaseModel();
                if (CleanupError != null)
                    throw new InvalidOperationException("旧模型清理失败。", CleanupError);
                _reader = reader; reader = null;
                _mapper = mapper; mapper = null;
                _actor = actor; actor = null;
                Wireframe = false;
                elapsed.Stop();
                return new ModelInfo(file.Name, cells, elapsed.Elapsed.TotalMilliseconds);
            }
            finally
            {
                // 未转交的候选资源仍属于本次调用。即使清理出错，也保留异常证据。
                RememberCleanupError(ReleasePipeline(actor, mapper, reader, attachAttempted));
            }
        }

        /// <summary>在持久 Actor 上切换普通实体/线框属性，不重建模型。</summary>
        public void SetWireframe(bool enabled)
        {
            EnsureAvailable();
            if (!HasModel || Wireframe == enabled) return;
            if (enabled) _actor.GetProperty().SetRepresentationToWireframe();
            else _actor.GetProperty().SetRepresentationToSurface();
            Wireframe = enabled;
        }

        /// <summary>清除当前显示模型，不销毁宿主 Renderer。</summary>
        public void Clear()
        {
            EnsureAvailable();
            ReleaseModel();
        }

        /// <summary>释放状态或清理异常后拒绝后续操作。</summary>
        private void EnsureAvailable()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(OfflineMeshScene));
            if (CleanupError != null) throw new InvalidOperationException("显示场景状态不可确认。", CleanupError);
        }

        /// <summary>先撤销字段所有权，再清理旧管线，避免重复释放旧引用。</summary>
        private void ReleaseModel()
        {
            var actor = _actor; _actor = null;
            var mapper = _mapper; _mapper = null;
            var reader = _reader; _reader = null;
            Wireframe = false;
            RememberCleanupError(ReleasePipeline(actor, mapper, reader, true));
        }

        /// <summary>按依赖逆序清理模型；仅移除尝试加入场景的 Actor。</summary>
        private AggregateException ReleasePipeline(vtkActor actor, vtkPolyDataMapper mapper,
            vtkSTLReader reader, bool attached)
        {
            return ResourceCleanup.Run(
                () => { if (attached && actor != null) _renderer.RemoveActor(actor); },
                () => actor?.Dispose(),
                () => mapper?.Dispose(),
                () => reader?.Dispose());
        }

        /// <summary>保留普通清理异常，不覆盖前一次失败证据。</summary>
        private void RememberCleanupError(AggregateException error)
        {
            if (error == null) return;
            CleanupError = CleanupError == null ? error : new AggregateException(CleanupError, error).Flatten();
        }

        /// <summary>永久释放场景持有的模型，Renderer 始终由上层宿主负责。</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            ReleaseModel();
        }
    }
}
