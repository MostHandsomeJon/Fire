using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FireflyLite.Business.Services
{
    /// <summary>
    /// 参数服务接口
    /// </summary>
    public interface IParameterService
    {
        /// <summary>
        /// 获取笔参数
        /// </summary>
        /// <param name="deviceKey">振镜设备键名</param>
        /// <param name="penNo">笔号</param>
        /// <returns>笔参数</returns>
        Task<PenParameter> GetPenParameterAsync(string deviceKey, int penNo);

        /// <summary>
        /// 设置笔参数
        /// </summary>
        /// <param name="deviceKey">振镜设备键名</param>
        /// <param name="penNo">笔号</param>
        /// <param name="parameter">笔参数</param>
        /// <returns>设置操作结果</returns>
        Task<bool> SetPenParameterAsync(string deviceKey, int penNo, PenParameter parameter);

        /// <summary>
        /// 获取填充参数
        /// </summary>
        /// <param name="deviceKey">振镜设备键名</param>
        /// <param name="entityId">对象ID</param>
        /// <returns>填充参数</returns>
        Task<HatchParameter> GetHatchParameterAsync(string deviceKey, long entityId);

        /// <summary>
        /// 设置填充参数
        /// </summary>
        /// <param name="deviceKey">振镜设备键名</param>
        /// <param name="entityId">对象ID</param>
        /// <param name="parameter">填充参数</param>
        /// <returns>设置操作结果</returns>
        Task<bool> SetHatchParameterAsync(string deviceKey, long entityId, HatchParameter parameter);

        /// <summary>
        /// 获取F3参数
        /// </summary>
        /// <param name="deviceKey">振镜设备键名</param>
        /// <param name="paramId">参数ID</param>
        /// <returns>F3参数值</returns>
        Task<object> GetF3ParameterAsync(string deviceKey, int paramId);

        /// <summary>
        /// 设置F3参数
        /// </summary>
        /// <param name="deviceKey">振镜设备键名</param>
        /// <param name="paramId">参数ID</param>
        /// <param name="value">参数值</param>
        /// <returns>设置操作结果</returns>
        Task<bool> SetF3ParameterAsync(string deviceKey, int paramId, object value);
    }

    /// <summary>
    /// 笔参数
    /// </summary>
    public class PenParameter
    {
        /// <summary>
        /// 笔号
        /// </summary>
        public int PenNo { get; set; }

        /// <summary>
        /// 电流（A）
        /// </summary>
        public double Current { get; set; }

        /// <summary>
        /// 频率（kHz）
        /// </summary>
        public double Frequency { get; set; }

        /// <summary>
        /// 速度（mm/s）
        /// </summary>
        public double Speed { get; set; }

        /// <summary>
        /// 脉宽（us）
        /// </summary>
        public double PulseWidth { get; set; }

        /// <summary>
        /// 跳转速度（mm/s）
        /// </summary>
        public double JumpSpeed { get; set; }

        /// <summary>
        /// 跳转延时（us）
        /// </summary>
        public double JumpDelay { get; set; }

        /// <summary>
        /// 标刻延时（us）
        /// </summary>
        public double MarkDelay { get; set; }

        /// <summary>
        /// 多边形延时（us）
        /// </summary>
        public double PolygonDelay { get; set; }

        /// <summary>
        /// 结束延时（us）
        /// </summary>
        public double EndDelay { get; set; }
    }

    /// <summary>
    /// 填充参数
    /// </summary>
    public class HatchParameter
    {
        /// <summary>
        /// 是否启用填充
        /// </summary>
        public bool EnableHatch { get; set; }

        /// <summary>
        /// 是否沿边
        /// </summary>
        public bool FollowEdge { get; set; }

        /// <summary>
        /// 是否交叉
        /// </summary>
        public bool Cross { get; set; }

        /// <summary>
        /// 填充类型
        /// </summary>
        public int HatchType { get; set; }

        /// <summary>
        /// 笔号
        /// </summary>
        public int PenNo { get; set; }

        /// <summary>
        /// 填充线距
        /// </summary>
        public double HatchLineDist { get; set; }

        /// <summary>
        /// 填充角度
        /// </summary>
        public double HatchAngle { get; set; }

        /// <summary>
        /// 边距
        /// </summary>
        public double HatchEdgeDist { get; set; }

        /// <summary>
        /// 起始偏移
        /// </summary>
        public double StartOffset { get; set; }

        /// <summary>
        /// 结束偏移
        /// </summary>
        public double EndOffset { get; set; }

        /// <summary>
        /// 自动旋转
        /// </summary>
        public bool AutoRotate { get; set; }

        /// <summary>
        /// 环距
        /// </summary>
        public double LoopDist { get; set; }

        /// <summary>
        /// 边界环数
        /// </summary>
        public int EdgeLoop { get; set; }

        /// <summary>
        /// 循环次数
        /// </summary>
        public int CycCount { get; set; }
    }
}
