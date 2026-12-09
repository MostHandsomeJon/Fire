using System;
using System.Diagnostics;
using System.IO;
using Kitware.VTK;

namespace FireflyLite.OfflineVtkViewer
{
    /// <summary>独立离线浏览场景，管理一个本地 STL 或 PLY 的显示资源；不持有窗口、不执行 Render。</summary>
    internal sealed class OfflineMeshScene : IDisposable
    {
        private readonly vtkRenderer _renderer;
        private vtkAlgorithm _reader;
        private vtkVertexGlyphFilter _glyph;
        private vtkPolyDataMapper _mapper;
        private vtkActor _actor;
        private bool _disposed;

        /// <summary>当前是否拥有一套可显示的模型资源。</summary>
        public bool HasModel => !_disposed && CleanupError == null && _actor != null;
        /// <summary>当前模型的普通显示表示方式。</summary>
        public OfflineDisplayMode Mode { get; private set; }
        /// <summary>只有点、没有多边形面的普通模型不能切换为面表示。</summary>
        public bool PointsOnly { get; private set; }
        /// <summary>保留首个或后续清理异常；存在异常时不再接受新模型。</summary>
        public AggregateException CleanupError { get; private set; }

        /// <summary>仅返回普通浏览摘要，不向界面泄漏 VTK 对象。</summary>
        internal sealed class ModelInfo
        {
            public string FileName { get; }
            public long CellCount { get; }
            public long PointCount { get; }
            public double LoadMilliseconds { get; }

            /// <summary>创建不可变的模型摘要。</summary>
            public ModelInfo(string fileName, long cellCount, long pointCount, double loadMilliseconds)
            {
                FileName = fileName;
                CellCount = cellCount;
                PointCount = pointCount;
                LoadMilliseconds = loadMilliseconds;
            }
        }

        /// <summary>接收宿主拥有的 Renderer；场景只管理自己创建的模型对象。</summary>
        public OfflineMeshScene(vtkRenderer renderer)
        {
            _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
        }

        /// <summary>验证并读取普通本地模型，候选管线完整后才替换已有模型。</summary>
        public ModelInfo LoadModel(string path, int pointSize)
        {
            EnsureAvailable();
            if (pointSize < OfflineViewPreferences.MinPointSize || pointSize > OfflineViewPreferences.MaxPointSize)
                throw new ArgumentOutOfRangeException(nameof(pointSize));
            var file = OfflineFilePolicy.ValidateModel(path);
            vtkAlgorithm reader = null;
            vtkVertexGlyphFilter glyph = null;
            vtkPolyDataMapper mapper = null;
            vtkActor actor = null;
            bool attachAttempted = false;
            var elapsed = Stopwatch.StartNew();
            try
            {
                // 1、按格式读取普通模型；创建后立即登记所有权，异常时统一清理。
                vtkPolyData data;
                bool isPly = string.Equals(file.Extension, ".ply", StringComparison.OrdinalIgnoreCase);
                if (isPly)
                {
                    var ply = vtkPLYReader.New();
                    reader = ply;
                    ply.SetFileName(file.FullName);
                    ply.Update();
                    data = ply.GetOutput();
                }
                else
                {
                    var stl = vtkSTLReader.New();
                    reader = stl;
                    stl.SetFileName(file.FullName);
                    stl.Update();
                    data = stl.GetOutput();
                }
                if (data == null || data.GetNumberOfPoints() == 0)
                    throw new InvalidDataException("模型不包含可显示的点。");
                long points = data.GetNumberOfPoints();
                long cells = data.GetNumberOfCells();
                bool pointsOnly = isPly && data.GetNumberOfPolys() == 0;
                if (!isPly && cells == 0)
                    throw new InvalidDataException("STL 不包含可显示的网格。");

                // 2、缺少面的普通点集使用顶点显示管线，不修改原始 Reader。
                mapper = vtkPolyDataMapper.New();
                if (pointsOnly)
                {
                    glyph = vtkVertexGlyphFilter.New();
                    glyph.SetInputConnection(reader.GetOutputPort());
                    mapper.SetInputConnection(glyph.GetOutputPort());
                }
                else mapper.SetInputConnection(reader.GetOutputPort());
                mapper.SetScalarVisibility(0);
                actor = vtkActor.New();
                actor.SetMapper(mapper);
                actor.GetProperty().SetColor(0.72, 0.78, 0.85);
                actor.GetProperty().SetPointSize((float)pointSize);
                if (pointsOnly) actor.GetProperty().SetRepresentationToPoints();
                else actor.GetProperty().SetRepresentationToSurface();

                // 3、候选加入场景后清理旧模型；清理失败不能继续复用状态不明的场景。
                attachAttempted = true;
                _renderer.AddActor(actor);
                ReleaseModel();
                if (CleanupError != null)
                    throw new InvalidOperationException("旧模型清理失败。", CleanupError);
                _reader = reader; reader = null;
                _glyph = glyph; glyph = null;
                _mapper = mapper; mapper = null;
                _actor = actor; actor = null;
                PointsOnly = pointsOnly;
                Mode = pointsOnly ? OfflineDisplayMode.Points : OfflineDisplayMode.Surface;
                elapsed.Stop();
                return new ModelInfo(file.Name, cells, points, elapsed.Elapsed.TotalMilliseconds);
            }
            finally
            {
                // 未转交的候选资源仍属于本次调用。即使清理出错，也保留异常证据。
                RememberCleanupError(ReleasePipeline(actor, mapper, glyph, reader, attachAttempted));
            }
        }

        /// <summary>切换普通显示属性，不重建源模型。</summary>
        public void SetDisplayMode(OfflineDisplayMode mode)
        {
            EnsureAvailable();
            if (!HasModel || Mode == mode) return;
            if (PointsOnly && mode != OfflineDisplayMode.Points)
                throw new InvalidOperationException("此普通模型仅包含点，不能显示为面或线框。");
            // 原生调用成功后才记录新状态。
            switch (mode)
            {
                case OfflineDisplayMode.Surface: _actor.GetProperty().SetRepresentationToSurface(); break;
                case OfflineDisplayMode.Wireframe: _actor.GetProperty().SetRepresentationToWireframe(); break;
                case OfflineDisplayMode.Points: _actor.GetProperty().SetRepresentationToPoints(); break;
                default: throw new ArgumentOutOfRangeException(nameof(mode));
            }
            Mode = mode;
        }

        /// <summary>只更新现有 Actor 的屏幕点大小，不重新读取或改变模型。</summary>
        public void SetPointSize(int size)
        {
            EnsureAvailable();
            if (size < OfflineViewPreferences.MinPointSize || size > OfflineViewPreferences.MaxPointSize)
                throw new ArgumentOutOfRangeException(nameof(size));
            if (HasModel) _actor.GetProperty().SetPointSize((float)size);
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
            var glyph = _glyph; _glyph = null;
            var reader = _reader; _reader = null;
            Mode = OfflineDisplayMode.Surface;
            PointsOnly = false;
            RememberCleanupError(ReleasePipeline(actor, mapper, glyph, reader, true));
        }

        /// <summary>按依赖逆序清理模型；仅移除尝试加入场景的 Actor。</summary>
        private AggregateException ReleasePipeline(vtkActor actor, vtkPolyDataMapper mapper,
            vtkVertexGlyphFilter glyph, vtkAlgorithm reader, bool attached)
        {
            return ResourceCleanup.Run(
                () => { if (attached && actor != null) _renderer.RemoveActor(actor); },
                () => actor?.Dispose(),
                () => mapper?.Dispose(),
                () => glyph?.Dispose(),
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
