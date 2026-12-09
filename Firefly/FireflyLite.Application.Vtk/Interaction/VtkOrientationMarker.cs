using System;
using Kitware.VTK;

namespace FireflyLite.Application.Vtk
{
    /// <summary>
    /// 普通视图的方向标识；仅表示显示相机方向，不定义设备或加工坐标系。
    /// </summary>
    internal sealed class VtkOrientationMarker : IDisposable
    {
        #region 原生标识资源

        /// <summary>
        /// 独立方向标识图元，由本类拥有。
        /// </summary>
        private vtkAxesActor _axes;
        /// <summary>
        /// 借用视口交互器的方向标识 Widget，由本类拥有。
        /// </summary>
        private vtkOrientationMarkerWidget _widget;
        /// <summary>
        /// 永久释放标记；禁止重复初始化和重复释放。
        /// </summary>
        private bool _disposed;

        #endregion

        #region 显示状态

        /// <summary>
        /// 最近一次成功提交的显示状态。
        /// </summary>
        public bool Visible { get; private set; }
        /// <summary>
        /// 保留清理错误，宿主据此停止复用状态不明的显示资源。
        /// </summary>
        public AggregateException CleanupError { get; private set; }

        #endregion

        #region 显隐控制

        /// <summary>
        /// 首次显示时建立标识，之后只切换可见性。
        /// </summary>
        /// <param name="window">已初始化的原生窗口，用于借用其现有交互器。</param>
        public void Toggle(vtkRenderWindow window)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(VtkOrientationMarker));
            }
            if (CleanupError != null)
            {
                throw new InvalidOperationException("方向标识资源状态不可确认。", CleanupError);
            }
            if (_widget == null)
            {
                // 1、原生交互器必须已经可用；不创建第二个交互器。
                var interactor = window?.GetInteractor();
                if (interactor == null)
                {
                    throw new InvalidOperationException("视图交互器尚未初始化。");
                }
                try
                {
                    // 2、登记独立资源后再配置，初始化失败时统一释放。
                    _axes = vtkAxesActor.New();
                    _widget = vtkOrientationMarkerWidget.New();
                    _widget.SetOrientationMarker(_axes);
                    _widget.SetInteractor(interactor);
                    _widget.SetViewport(0.0, 0.0, 0.18, 0.18);
                    _widget.SetEnabled(1);
                    _widget.InteractiveOff();
                    Visible = true;
                }
                catch
                {
                    ReleaseMarker();
                    throw;
                }
                return;
            }

            // 3、只操作标识自身；不修改模型、不重置主场景相机。
            bool next = !Visible;
            _widget.SetEnabled(next ? 1 : 0);
            if (next)
            {
                _widget.InteractiveOff();
            }
            Visible = next;
        }

        #endregion

        #region 资源释放

        /// <summary>
        /// 先关闭 Widget 的事件处理，再释放 Widget 及其标识。
        /// </summary>
        private void ReleaseMarker()
        {
            // 先撤销持有字段，再关闭事件并按 Widget、Axes 的依赖顺序释放。
            var widget = _widget; _widget = null;
            var axes = _axes; _axes = null;
            Visible = false;
            var error = ResourceCleanup.Run(
                () => 
                { 
                    if (widget != null)
                    {
                        widget.SetEnabled(0);
                    }
                },
                () => widget?.Dispose(),
                () => axes?.Dispose());
            if (error != null)
            {
                CleanupError = CleanupError == null ? error : new AggregateException(CleanupError, error).Flatten();
            }
        }

        /// <summary>
        /// 在原生宿主释放前清理独立方向标识。
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }
            _disposed = true;
            ReleaseMarker();
        }

        #endregion
    }
}
