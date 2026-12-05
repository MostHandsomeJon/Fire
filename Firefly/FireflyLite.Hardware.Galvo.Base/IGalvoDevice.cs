using System;
using System.Threading.Tasks;
using FireflyLite.Hardware.Abstractions;
using FireflyLite.Hardware.Models;

namespace FireflyLite.Hardware.Galvo.Base
{
    /// <summary>
    /// 振镜设备接口
    /// <para>
    /// 继承自统一的 IDevice 接口，提供振镜特有的功能。
    /// </para>
    /// </summary>
    public interface IGalvoDevice : IDevice
    {
        /// <summary>
        /// 图像数据可用事件
        /// </summary>
        event Action<GalvoSnapshot> OnSnapshotUpdated;

        /// <summary>
        /// 当前快照
        /// </summary>
        GalvoSnapshot Snapshot { get; }

        /// <summary>
        /// 相机的图像宽度（像素）
        /// </summary>
        int Width { get; }

        /// <summary>
        /// 相机的图像高度（像素）
        /// </summary>
        int Height { get; }

        /// <summary>
        /// 设备帧率
        /// </summary>
        string Fps { get; }

        /// <summary>
        /// 连接设备初始化（同步版本，兼容旧代码）
        /// </summary>
        /// <param name="config">配置</param>
        /// <returns>是否成功</returns>
        bool Initialize(GalvoConfig config);

        /// <summary>
        /// 执行标刻
        /// </summary>
        void Mark();

        /// <summary>
        /// 停止标刻
        /// </summary>
        void Stop();

        /// <summary>
        /// 关闭设备（同步版本，兼容旧代码）
        /// </summary>
        void Close();

        /// <summary>
        /// 加载模板
        /// </summary>
        /// <param name="filename">模板文件路径</param>
        /// <returns>是否成功</returns>
        bool LoadTemplate(string filename);
    }
}
