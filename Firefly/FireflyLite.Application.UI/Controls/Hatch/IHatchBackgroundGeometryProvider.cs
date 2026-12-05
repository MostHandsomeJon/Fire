using System;
using FireflyLite.Model.Hatch;

namespace FireflyLite.Application.UI.Controls.Hatch
{
    /// <summary>
    /// 背景配置面板读取包围盒的接口，由 Presenter 实现。
    /// 填充面板本身不计算几何，也不访问工程对象；这里返回的包围盒数值是它唯一的几何输入。
    /// 工程对象模型接入之前，Presenter 可以返回 false，面板会显示为不可调整状态。
    /// </summary>
    public interface IHatchBackgroundGeometryProvider
    {
        /// <summary>
        /// 读取工程中背景曲线的包围盒（mm，Y 向上）。读取不到时返回 false。
        /// </summary>
        /// <param name="objectId">背景曲线对象的 ID。</param>
        /// <param name="bounds">包围盒。</param>
        bool TryGetSourceBounds(Guid objectId, out HatchBounds bounds);

        /// <summary>
        /// 读取被填充对象（当前编辑的目标）的包围盒。读取不到时返回 false。
        /// </summary>
        /// <param name="bounds">包围盒。</param>
        bool TryGetTargetBounds(out HatchBounds bounds);
    }
}
