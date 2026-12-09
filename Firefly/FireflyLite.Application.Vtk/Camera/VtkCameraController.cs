using System;
using Kitware.VTK;

namespace FireflyLite.Application.Vtk
{
    /// <summary>
    /// 普通浏览相机控制；借用 Renderer，不拥有或释放相机。
    /// </summary>
    internal sealed class VtkCameraController
    {
        #region 字段

        /// <summary>
        /// 借用视口 Renderer，生命周期由视口或原生宿主控制。
        /// </summary>
        private readonly vtkRenderer _renderer;

        #endregion

        #region 构造方法

        /// <summary>
        /// 接收宿主的显示 Renderer。
        /// </summary>
        /// <param name="renderer">已初始化的普通视口 Renderer。</param>
        public VtkCameraController(vtkRenderer renderer)
        {
            _renderer = renderer ?? throw new ArgumentNullException(nameof(renderer));
            Parallel = _renderer.GetActiveCamera().GetParallelProjection() != 0;
        }

        #endregion

        #region 视图状态

        /// <summary>
        /// 最近一次成功读取的投影状态。
        /// </summary>
        public bool Parallel { get; private set; }

        #endregion

        #region 浏览操作

        /// <summary>
        /// 适应普通模型显示范围。
        /// </summary>
        public void Fit()
        {
            // 先适应当前显示边界，再更新裁剪范围。
            _renderer.ResetCamera();
            _renderer.ResetCameraClippingRange();
        }

        /// <summary>
        /// 从给定方向观察模型中心。
        /// </summary>
        /// <param name="x">观察方向的 X 分量。</param>
        /// <param name="y">观察方向的 Y 分量。</param>
        /// <param name="z">观察方向的 Z 分量。</param>
        public void Orient(double x, double y, double z)
        {
            var camera = _renderer.GetActiveCamera();
            var center = camera.GetFocalPoint();
            double distance = camera.GetDistance() / Math.Sqrt(x * x + y * y + z * z);
            camera.SetPosition(center[0] + x * distance, center[1] + y * distance, center[2] + z * distance);
            // 俯视方向与 Z 平行时，用 Y 作为屏幕向上方向。
            if (x == 0 && y == 0)
            {
                camera.SetViewUp(0, 1, 0);
            }
            else
            {
                camera.SetViewUp(0, 0, 1);
            }
            _renderer.ResetCameraClippingRange();
        }

        /// <summary>
        /// 以当前焦点缩放相机视野。
        /// </summary>
        /// <param name="factor">大于一时放大。</param>
        public void Zoom(double factor)
        {
            _renderer.GetActiveCamera().Zoom(factor);
            _renderer.ResetCameraClippingRange();
        }

        /// <summary>
        /// 切换视图投影；先读取原生状态，成功后更新界面缓存。
        /// </summary>
        public void ToggleProjection()
        {
            // 获取实际相机状态，不依赖可能过时的界面缓存。
            var camera = _renderer.GetActiveCamera();
            if (camera.GetParallelProjection() != 0)
            {
                camera.ParallelProjectionOff();
            }
            else
            {
                camera.ParallelProjectionOn();
            }
            // 读取调用后的实际状态，供宿主更新下一次操作名称。
            Parallel = camera.GetParallelProjection() != 0;
        }

        #endregion
    }
}
