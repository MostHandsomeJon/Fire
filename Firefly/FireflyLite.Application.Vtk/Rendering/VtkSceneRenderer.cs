using System;
using System.Diagnostics;
using System.IO;
using Kitware.VTK;

namespace FireflyLite.Application.Vtk
{
    /// <summary>
    /// 独立离线浏览场景，管理一个本地 STL 或 PLY 的显示资源；不持有窗口、不执行 Render。
    /// </summary>
    internal sealed class VtkSceneRenderer : IDisposable
    {
        #region 字段与资源所有权

        /// <summary>
        /// 借用宿主 Renderer，不由场景释放。
        /// </summary>
        private readonly vtkRenderer _renderer;
        // 仅保存成功接管的管线；候选对象由加载方法暂时拥有。
        /// <summary>
        /// 已提交模型的 Reader；拥有原始输出管线。
        /// </summary>
        private vtkAlgorithm _reader;
        /// <summary
        /// >纯点 PLY 的可选顶点过滤器；面模型时为空。
        /// </summary>
        private vtkVertexGlyphFilter _glyph;
        /// <summary>
        /// 将当前 Reader 或 Glyph 的输出连接到显示 Actor。
        /// </summary>
        private vtkPolyDataMapper _mapper;
        /// <summary>
        /// 已加入 Renderer 的当前模型显示对象。
        /// </summary>
        private vtkActor _actor;
        /// <summary>
        /// 永久释放标记，避免重复清理并阻止后续场景操作。
        /// </summary>
        private bool _disposed;

        #endregion

        #region 场景状态

        /// <summary>
        /// 当前是否拥有一套可显示的模型资源。
        /// </summary>
        public bool HasModel => !_disposed && CleanupError == null && _actor != null;
        /// <summary>
        /// 当前模型的普通显示表示方式。
        /// </summary>
        public DisplayMode Mode { get; private set; }
        /// <summary>
        /// 只有点、没有多边形面的普通模型不能切换为面表示。
        /// </summary>
        public bool PointsOnly { get; private set; }
        /// <summary>
        /// 保留首个或后续清理异常；存在异常时不再接受新模型。
        /// </summary>
        public AggregateException CleanupError { get; private set; }

        #endregion

        #region 构造方法

        /// <summary>
        /// 接收宿主拥有的 Renderer；场景只管理自己创建的模型对象。
        /// </summary>
        /// <param name="renderer">由视口拥有或借用的 Renderer；场景不负责释放。</param>
        public VtkSceneRenderer(vtkRenderer renderer)
        {
            _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
        }

        #endregion

        #region 模型加载与显示

        /// <summary>
        /// 验证并读取普通本地模型，候选管线完整后才替换已有模型。
        /// </summary>
        /// <param name="path">本地 STL 或 PLY 文件路径。</param>
        /// <param name="pointSize">显示用屏幕点大小，范围由窗口显示偏好定义。</param>
        /// <returns>成功接管后形成的不可变显示摘要，不返回原生对象。</returns>
        public ModelDisplayInfo LoadModel(string path, int pointSize)
        {
            // 先确认生命周期、显示参数和基本文件约束，再建立任何候选原生对象。
            EnsureAvailable();
            if (pointSize < VtkViewPreferences.MinPointSize || pointSize > VtkViewPreferences.MaxPointSize)
            {
                throw new ArgumentOutOfRangeException(nameof(pointSize));
            }
            var file = ModelFilePolicy.ValidateModel(path);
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
                {
                    throw new InvalidDataException("模型不包含可显示的点。");
                }
                long points = data.GetNumberOfPoints();
                long cells = data.GetNumberOfCells();
                // 读取原始几何范围与面数，后续相机旋转不改变模型坐标。
                long faces = data.GetNumberOfPolys();
                double[] bounds = data.GetBounds();
                bool pointsOnly = isPly && faces == 0;
                if (!isPly && cells == 0)
                {
                    throw new InvalidDataException("STL 不包含可显示的网格。");
                }

                // 2、缺少面的普通点集使用顶点显示管线，不修改原始 Reader。
                mapper = vtkPolyDataMapper.New();
                if (pointsOnly)
                {
                    glyph = vtkVertexGlyphFilter.New();
                    glyph.SetInputConnection(reader.GetOutputPort());
                    mapper.SetInputConnection(glyph.GetOutputPort());
                }
                else
                {
                    mapper.SetInputConnection(reader.GetOutputPort());
                }
                mapper.SetScalarVisibility(0);
                actor = vtkActor.New();
                actor.SetMapper(mapper);
                actor.GetProperty().SetColor(0.72, 0.78, 0.85);
                actor.GetProperty().SetPointSize((float)pointSize);
                if (pointsOnly)
                {
                    actor.GetProperty().SetRepresentationToPoints();
                }
                else
                {
                    actor.GetProperty().SetRepresentationToSurface();
                }

                // 3、候选加入场景后清理旧模型；清理失败不能继续复用状态不明的场景。
                attachAttempted = true;
                _renderer.AddActor(actor);
                ReleaseModel();
                if (CleanupError != null)
                {
                    throw new InvalidOperationException("旧模型清理失败。", CleanupError);
                }
                _reader = reader; reader = null;
                _glyph = glyph; glyph = null;
                _mapper = mapper; mapper = null;
                _actor = actor; actor = null;
                PointsOnly = pointsOnly;
                Mode = pointsOnly ? DisplayMode.Points : DisplayMode.Surface;
                elapsed.Stop();
                // STL 沿用 MartianTool 的统计口径，每个三角面对应三条顶点记录。
                long? stlVertexRecords = isPly ? (long?)null : checked(faces * 3);
                return new ModelDisplayInfo(file.Name, cells, points, elapsed.Elapsed.TotalMilliseconds,
                    faces, stlVertexRecords, bounds);
            }
            finally
            {
                // 未转交的候选资源仍属于本次调用。即使清理出错，也保留异常证据。
                RememberCleanupError(ReleasePipeline(actor, mapper, glyph, reader, attachAttempted));
            }
        }

        /// <summary>
        /// 切换普通显示属性，不重建源模型。
        /// </summary>
        /// <param name="mode">当前模型允许的普通显示模式。</param>
        public void SetDisplayMode(DisplayMode mode)
        {
            EnsureAvailable();
            if (!HasModel || Mode == mode)
            {
                return;
            }
            if (PointsOnly && mode != DisplayMode.Points)
            {
                throw new InvalidOperationException("此普通模型仅包含点，不能显示为面或线框。");
            }
            // 原生调用成功后才记录新状态。
            switch (mode)
            {
                case DisplayMode.Surface: _actor.GetProperty().SetRepresentationToSurface(); 
                    break;
                case DisplayMode.Wireframe: _actor.GetProperty().SetRepresentationToWireframe();
                    break;
                case DisplayMode.Points: _actor.GetProperty().SetRepresentationToPoints(); 
                    break;
                default: 
                    throw new ArgumentOutOfRangeException(nameof(mode));
            }
            Mode = mode;
        }

        /// <summary>
        /// 只更新现有 Actor 的屏幕点大小，不重新读取或改变模型。
        /// </summary>
        /// <param name="size">屏幕点大小，须处于规定范围内。</param>
        public void SetPointSize(int size)
        {
            EnsureAvailable();
            if (size < VtkViewPreferences.MinPointSize || size > VtkViewPreferences.MaxPointSize)
            {
                throw new ArgumentOutOfRangeException(nameof(size));
            }
            if (HasModel)
            {
                _actor.GetProperty().SetPointSize((float)size);
            }
        }

        /// <summary>
        /// 清除当前显示模型，不销毁宿主 Renderer。
        /// </summary>
        public void Clear()
        {
            EnsureAvailable();
            ReleaseModel();
        }

        #endregion

        #region 异常处理与资源释放

        /// <summary>
        /// 释放状态或清理异常后拒绝后续操作。
        /// </summary>
        private void EnsureAvailable()
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(VtkSceneRenderer));
            }
            if (CleanupError != null)
            {
                throw new InvalidOperationException("显示场景状态不可确认。", CleanupError);
            }
        }

        /// <summary>
        /// 先撤销字段所有权，再清理旧管线，避免重复释放旧引用。
        /// </summary>
        private void ReleaseModel()
        {
            // 先将旧资源转移到局部变量，字段不再表示任何可用模型。
            var actor = _actor; _actor = null;
            var mapper = _mapper; _mapper = null;
            var glyph = _glyph; _glyph = null;
            var reader = _reader; _reader = null;
            Mode = DisplayMode.Surface;
            PointsOnly = false;
            RememberCleanupError(ReleasePipeline(actor, mapper, glyph, reader, true));
        }

        /// <summary>
        /// 按依赖逆序清理模型；仅移除尝试加入场景的 Actor。
        /// </summary>
        /// <param name="actor">待移除并释放的显示 Actor，可为空。</param>
        /// <param name="mapper">依赖上游管线的 Mapper，可为空。</param>
        /// <param name="glyph">可选顶点过滤器，可为空。</param>
        /// <param name="reader">模型 Reader，可为空。</param>
        /// <param name="attached">是否已尝试把 Actor 加入 Renderer；为 true 才尝试移除。</param>
        /// <returns>全部普通清理异常的汇总；无异常返回 null。</returns>
        private AggregateException ReleasePipeline(vtkActor actor, vtkPolyDataMapper mapper,
            vtkVertexGlyphFilter glyph, vtkAlgorithm reader, bool attached)
        {
            // 移除显示对象后逆序释放依赖；普通异常不阻止剩余清理。
            return ResourceCleanup.Run(
                () => 
                { 
                    if (attached && actor != null) _renderer.RemoveActor(actor); 
                },
                () => actor?.Dispose(),
                () => mapper?.Dispose(),
                () => glyph?.Dispose(),
                () => reader?.Dispose());
        }

        /// <summary>
        /// 保留普通清理异常，不覆盖前一次失败证据。
        /// </summary>
        /// <param name="error">本次清理产生的异常汇总；无异常时为空。</param>
        private void RememberCleanupError(AggregateException error)
        {
            if (error == null)
            {
                return;
            }
            CleanupError = CleanupError == null ? error : new AggregateException(CleanupError, error).Flatten();
        }

        /// <summary>
        /// 永久释放场景持有的模型，Renderer 始终由上层宿主负责。
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            ReleaseModel();
        }

        #endregion
    }
}
