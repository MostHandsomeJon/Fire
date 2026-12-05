using System;
using System.Threading.Tasks;

namespace FireflyLite.Business.Services
{
    /// <summary>
    /// 振镜标刻服务接口
    /// </summary>
    public interface IGalvoMarkingService
    {
        /// <summary>
        /// 执行静态标刻
        /// </summary>
        /// <param name="deviceKey">振镜设备键名</param>
        /// <returns>标刻操作结果</returns>
        Task<MarkingResult> MarkAsync(string deviceKey);

        /// <summary>
        /// 执行红光预览
        /// </summary>
        /// <param name="deviceKey">振镜设备键名</param>
        /// <returns>预览操作结果</returns>
        Task<MarkingResult> PreviewAsync(string deviceKey);

        /// <summary>
        /// 停止标刻
        /// </summary>
        /// <param name="deviceKey">振镜设备键名</param>
        /// <returns>停止操作结果</returns>
        Task<bool> StopMarkAsync(string deviceKey);

        /// <summary>
        /// 估算标刻时间
        /// </summary>
        /// <param name="deviceKey">振镜设备键名</param>
        /// <returns>预估时间（毫秒）</returns>
        Task<int> EstimateMarkingTimeAsync(string deviceKey);

        /// <summary>
        /// 获取标刻状态
        /// </summary>
        /// <param name="deviceKey">振镜设备键名</param>
        /// <returns>标刻状态</returns>
        Task<MarkingState> GetMarkingStateAsync(string deviceKey);
    }

    /// <summary>
    /// 标刻结果
    /// </summary>
    public class MarkingResult
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool IsSuccess { get; set; }

        /// <summary>
        /// 开始时间
        /// </summary>
        public DateTime StartTimeUtc { get; set; }

        /// <summary>
        /// 结束时间
        /// </summary>
        public DateTime EndTimeUtc { get; set; }

        /// <summary>
        /// 实际耗时（毫秒）
        /// </summary>
        public int DurationMs { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        public string ErrorMessage { get; set; }
    }

    /// <summary>
    /// 标刻状态枚举
    /// </summary>
    public enum MarkingState
    {
        /// <summary>
        /// 空闲
        /// </summary>
        Idle,

        /// <summary>
        /// 标刻中
        /// </summary>
        Marking,

        /// /// <summary>
        /// 预览中
        /// </summary>
        Previewing,

        /// <summary>
        /// 停止中
        /// </summary>
        Stopping,

        /// <summary>
        /// 错误
        /// </summary>
        Error
    }
}
