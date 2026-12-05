using System;
using System.Threading;
using System.Threading.Tasks;

namespace FireflyLite.Communication.Core
{
    /// <summary>
    /// 带超时的传输层接口
    /// <para>
    /// 扩展 ITransport，支持带超时参数的发送操作。
    /// </para>
    /// <para>
    /// 设计理念：
    /// - 提供细粒度的超时控制
    /// - 支持单次操作的独立超时设置
    /// - 与全局超时策略配合使用
    /// </para>
    /// </summary>
    public interface ITimedTransport
    {
        /// <summary>
        /// 发送数据（带超时）
        /// <para>
        /// 向远程设备发送数据，指定本次操作的超时时间。
        /// </para>
        /// <para>
        /// 错误处理：
        /// - 发送失败通过异常或失败的 Task 返回
        /// - 期限应包括排队等待；底层 I/O 能否及时中断取决于驱动
        /// - 超时或取消不证明数据未发送，不能据此自动重发
        /// - 错误通过 ErrorOccurred 事件通知
        /// </para>
        /// </summary>
        /// <param name="data">要发送的数据</param>
        /// <param name="timeout">本次操作的超时时间</param>
        /// <param name="cancellationToken">取消令牌</param>
        /// <returns>发送任务</returns>
        Task SendAsync(byte[] data, TimeSpan timeout, CancellationToken cancellationToken = default(CancellationToken));
    }
}
