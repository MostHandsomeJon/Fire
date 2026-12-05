using FireflyLite.Hardware.Services;
using FireflyLite.Hardware.Galvo.Base;
using System;
using System.Threading.Tasks;

namespace FireflyLite.Business.Services
{
    /// <summary>
    /// 振镜标刻服务实现
    /// </summary>
    public class GalvoMarkingService : IGalvoMarkingService
    {
        private readonly IDeviceManagerService _deviceManagerService;
        private readonly IHardwareEventService _hardwareEventService;

        /// <summary>
        /// 构造函数
        /// </summary>
        public GalvoMarkingService(
            IDeviceManagerService deviceManagerService,
            IHardwareEventService hardwareEventService)
        {
            _deviceManagerService = deviceManagerService ?? throw new ArgumentNullException(nameof(deviceManagerService));
            _hardwareEventService = hardwareEventService ?? throw new ArgumentNullException(nameof(hardwareEventService));
        }

        /// <summary>
        /// 执行静态标刻
        /// </summary>
        public async Task<MarkingResult> MarkAsync(string deviceKey)
        {
            var device = _deviceManagerService.GetDevice<IGalvoDevice>(deviceKey);
            if (device == null)
            {
                return new MarkingResult { IsSuccess = false, ErrorMessage = "设备未找到" };
            }

            var startTime = DateTime.UtcNow;
            try
            {
                await Task.Run(() => device.Mark());

                return new MarkingResult
                {
                    IsSuccess = true,
                    StartTimeUtc = startTime,
                    EndTimeUtc = DateTime.UtcNow,
                    DurationMs = (int)(DateTime.UtcNow - startTime).TotalMilliseconds
                };
            }
            catch (Exception ex)
            {
                return new MarkingResult
                {
                    IsSuccess = false,
                    StartTimeUtc = startTime,
                    EndTimeUtc = DateTime.UtcNow,
                    ErrorMessage = ex.Message
                };
            }
        }

        /// <summary>
        /// 执行红光预览
        /// </summary>
        public async Task<MarkingResult> PreviewAsync(string deviceKey)
        {
            var device = _deviceManagerService.GetDevice<IGalvoDevice>(deviceKey);
            if (device == null)
            {
                return new MarkingResult { IsSuccess = false, ErrorMessage = "设备未找到" };
            }

            var startTime = DateTime.UtcNow;
            try
            {
                // TODO: 实现红光预览
                await Task.Run(() => { /* device.SwitchRedLight(true); */ });

                return new MarkingResult
                {
                    IsSuccess = true,
                    StartTimeUtc = startTime,
                    EndTimeUtc = DateTime.UtcNow,
                    DurationMs = (int)(DateTime.UtcNow - startTime).TotalMilliseconds
                };
            }
            catch (Exception ex)
            {
                return new MarkingResult
                {
                    IsSuccess = false,
                    StartTimeUtc = startTime,
                    EndTimeUtc = DateTime.UtcNow,
                    ErrorMessage = ex.Message
                };
            }
        }

        /// <summary>
        /// 停止标刻
        /// </summary>
        public async Task<bool> StopMarkAsync(string deviceKey)
        {
            var device = _deviceManagerService.GetDevice<IGalvoDevice>(deviceKey);
            if (device == null)
            {
                return false;
            }

            try
            {
                await Task.Run(() => device.Stop());
                return true;
            }
            catch
            {
                return false;
            }
        }

        /// <summary>
        /// 估算标刻时间
        /// </summary>
        public async Task<int> EstimateMarkingTimeAsync(string deviceKey)
        {
            // TODO: 实现标刻时间估算
            await Task.CompletedTask;
            return 1000;
        }

        /// <summary>
        /// 获取标刻状态
        /// </summary>
        public async Task<MarkingState> GetMarkingStateAsync(string deviceKey)
        {
            var device = _deviceManagerService.GetDevice<IGalvoDevice>(deviceKey);
            if (device == null)
            {
                return MarkingState.Error;
            }

            await Task.CompletedTask;
            return device.Snapshot.IsMarking ? MarkingState.Marking : MarkingState.Idle;
        }
    }
}
