using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>仅用于二维参考显示的双缓冲绘制面。</summary>
    public sealed class DrawingCanvasSurface : Panel
    {
        public DrawingCanvasSurface()
        {
            SetStyle(ControlStyles.AllPaintingInWmPaint | ControlStyles.UserPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            TabStop = true;
        }
    }
}
