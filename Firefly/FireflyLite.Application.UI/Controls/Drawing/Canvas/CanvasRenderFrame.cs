using System;
using System.Drawing;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 一次屏幕绘制的只读显示输入。复用正式参考快照，并冻结视图和选择；
    /// 不持有 Graphics、设备句柄、加工数据或可修改对象。
    /// </summary>
    public sealed class CanvasRenderFrame
    {
        #region 字段与属性

        /// <summary>私有视图副本，避免原视图平移或缩放影响已创建的帧。</summary>
        private readonly CanvasViewport _viewport = new CanvasViewport();

        /// <summary>当前正式参考场景。</summary>
        public CanvasScene Scene { get; }

        /// <summary>本次绘制的客户区尺寸（像素）。</summary>
        public Size Size { get; }

        /// <summary>当前正式选中对象。</summary>
        public Guid? SelectedId { get; }

        /// <summary>当前显示缩放（像素/mm）。</summary>
        public double Scale => _viewport.Scale;

        #endregion

        #region 构造函数

        /// <summary>冻结一次显示所需的场景、视图及选择。</summary>
        /// <param name="scene">不可变正式参考快照。</param>
        /// <param name="viewport">当前可变视图。</param>
        /// <param name="size">有效客户区尺寸。</param>
        /// <param name="selectedId">正式选中对象，允许为空或隐藏。</param>
        public CanvasRenderFrame(CanvasScene scene, CanvasViewport viewport, Size size, Guid? selectedId)
        {
            Scene = scene ?? throw new ArgumentNullException(nameof(scene));
            if (viewport == null) throw new ArgumentNullException(nameof(viewport));
            if (size.Width <= 0 || size.Height <= 0) throw new ArgumentOutOfRangeException(nameof(size));
            Size = size;
            SelectedId = selectedId;
            _viewport.Set(viewport.CenterX, viewport.CenterY, viewport.Scale);
        }

        #endregion

        #region 公共方法

        /// <summary>读取对象在本帧中的参考框，不代表真实形状边界。</summary>
        /// <param name="item">正式参考对象。</param>
        /// <returns>屏幕参考框。</returns>
        public RectangleF GetReferenceFrame(CanvasReference item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            return item.ScreenFrame(_viewport, Size);
        }

        /// <summary>内部屏幕坐标映射，仅供屏幕渲染实现。</summary>
        internal PointF ToScreen(double x, double y) => _viewport.ToScreen(x, y, Size);

        /// <summary>判断对象是否为本帧选中身份。</summary>
        /// <param name="item">正式参考对象。</param>
        /// <returns>选中时为 true。</returns>
        public bool IsSelected(CanvasReference item) => item != null && item.Id == SelectedId;

        #endregion
    }
}
