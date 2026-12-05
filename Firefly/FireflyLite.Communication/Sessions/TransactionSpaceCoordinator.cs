using System;
using System.Threading;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;

namespace FireflyLite.Communication.Sessions
{
    /// <summary>同一把锁内采样的事务空间快照；余量不是提交预留，也不代表设备就绪。</summary>
    public sealed class TransactionSpaceSnapshot
    {
        public int Capacity { get; }
        public int Used { get; }
        public int Remaining => Capacity - Used;
        public int ConnectionEpoch { get; }
        public bool AdmissionPaused { get; }
        public bool IsDrained { get; }
        public bool ShouldRotate { get; }
        public TransactionSpaceSnapshot(int capacity, int used, int epoch, bool paused, bool drained, int reserve)
        { Capacity = capacity; Used = used; ConnectionEpoch = epoch; AdmissionPaused = paused; IsDrained = drained; ShouldRotate = Remaining <= reserve; }
        internal TransactionSpaceSnapshot(TransactionSpaceSnapshot source, bool drained)
        {
            Capacity = source.Capacity; Used = source.Used; ConnectionEpoch = source.ConnectionEpoch;
            AdmissionPaused = source.AdmissionPaused; IsDrained = drained; ShouldRotate = source.ShouldRotate;
        }
    }

    public interface ITransactionSpaceSession
    {
        TransactionSpaceSnapshot GetTransactionSpace();
        void PauseAdmissionForRotation();
        Task ConnectAsync(CancellationToken token);
        Task DisconnectAsync(CancellationToken token);
    }

    /// <summary>由唯一连接所有者显式调用；只排空和重建连接，绝不重放旧请求或恢复设备动作。</summary>
    public static class TransactionSpaceCoordinator
    {
        private static readonly ConditionalWeakTable<ITransactionSpaceSession, SemaphoreSlim> RotationGates =
            new ConditionalWeakTable<ITransactionSpaceSession, SemaphoreSlim>();
        public static async Task RotateAsync(ITransactionSpaceSession session, TimeSpan timeout, CancellationToken token = default(CancellationToken))
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            if (timeout.TotalMilliseconds < 1 || timeout.TotalMilliseconds > int.MaxValue) throw new ArgumentOutOfRangeException(nameof(timeout));
            token.ThrowIfCancellationRequested();
            var rotation = RotationGates.GetValue(session, _ => new SemaphoreSlim(1, 1));
            // 整个轮换操作互斥；重入立即拒绝，不排出一列稍后可能断开新请求的轮换任务。
            if (!await rotation.WaitAsync(0, token).ConfigureAwait(false))
                throw new InvalidOperationException("该会话已有事务空间轮换正在进行，请等待其完成");
            try
            {
                using (var deadline = CancellationTokenSource.CreateLinkedTokenSource(token))
                {
                    deadline.CancelAfter(timeout);
                    deadline.Token.ThrowIfCancellationRequested();
                    session.PauseAdmissionForRotation();
                    // 排空失败保留暂停门，防止调用方误以为已安全轮换；可在条件恢复后重新显式轮换。
                    try
                    {
                        while (!session.GetTransactionSpace().IsDrained)
                            await Task.Delay(10, deadline.Token).ConfigureAwait(false);
                        await session.DisconnectAsync(deadline.Token).ConfigureAwait(false);
                        await session.ConnectAsync(deadline.Token).ConfigureAwait(false);
                    }
                    catch (OperationCanceledException) when (!token.IsCancellationRequested)
                    { throw new TimeoutException("事务空间排空/重连超期；提交仍暂停，未重放请求"); }
                }
            }
            finally { rotation.Release(); }
        }
    }
}
