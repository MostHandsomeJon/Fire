using System.Drawing;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 单个对象的屏幕显示接口。当前输入仅包含参考位置、边界与只读元数据；
    /// 不能据此声称已经得到真实轮廓。实现不得修改正式对象或保留绘图上下文。
    /// </summary>
    public interface ICanvasItemRenderer
    {
        /// <summary>在调用方提供的显示上下文中绘制一个可见对象。</summary>
        /// <param name="graphics">仅在调用期间有效的绘图上下文，由调用方持有。</param>
        /// <param name="item">只读参考对象。</param>
        /// <param name="frame">冻结的显示帧。</param>
        /// <param name="font">共享显示字体，不由实现释放。</param>
        void Draw(Graphics graphics, CanvasReference item, CanvasRenderFrame frame, Font font);
    }
}
