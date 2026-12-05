using System;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Communication.Models;

namespace FireflyLite.Communication.Core
{
    internal sealed class ShutdownTracker
    {
        private readonly object _gate = new object();
        private string _stage = "NotStarted";
        private int _pending;
        private DateTime? _started;
        private Task _task;
        internal void Start() { lock (_gate) { _started = DateTime.UtcNow; _stage = "StoppingAdmission"; _pending = 0; _task = null; } }
        internal void Attach(Task task)
        {
            lock (_gate) _task = task;
            // 有界等待的调用方可能已退出，仍须观察后台清理故障。
            task.ContinueWith(t => { var ignored = t.Exception; }, CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
        }
        internal void Report(string stage, int pending = 0) { lock (_gate) { _stage = stage; _pending = pending; } }
        internal ShutdownStatus GetStatus()
        {
            lock (_gate)
            {
                bool done = _task != null && _task.IsCompleted;
                string error = _task != null && _task.IsFaulted ? _task.Exception.GetBaseException().Message : null;
                return new ShutdownStatus(done ? (error == null && !_task.IsCanceled ? "Completed" : "Faulted") : _stage,
                    done ? 0 : _pending, _started, done && error == null && !_task.IsCanceled, error);
            }
        }
    }

    internal static class ShutdownWait
    {
        internal static async Task WaitAsync(Func<Task> start, TimeSpan timeout, CancellationToken token, Func<ShutdownStatus> status)
        {
            if (timeout.TotalMilliseconds < 1 || timeout.TotalMilliseconds > int.MaxValue)
                throw new ArgumentOutOfRangeException(nameof(timeout));
            token.ThrowIfCancellationRequested();
            // 扩展 Stop/Dispose 可能在返回 Task 前同步阻塞；等待预算也必须覆盖启动阶段。
            // 不给清理任务绑定调用方 token：取消的只是等待，不应撤销已请求的安全清理。
            var operation = Task.Run(start);
            _ = operation.ContinueWith(t => { var ignored = t.Exception; }, CancellationToken.None,
                TaskContinuationOptions.OnlyOnFaulted | TaskContinuationOptions.ExecuteSynchronously, TaskScheduler.Default);
            using (var wait = CancellationTokenSource.CreateLinkedTokenSource(token))
            {
                var delay = Task.Delay(timeout, wait.Token);
                var first = await Task.WhenAny(operation, delay).ConfigureAwait(false);
                if (operation.IsCompleted || first == operation)
                {
                    wait.Cancel();
                    await operation.ConfigureAwait(false);
                    return;
                }
                token.ThrowIfCancellationRequested();
                var snapshot = status();
                if (snapshot.Stage == "NotStarted") snapshot = new ShutdownStatus("WaitingToStartCleanup", 1, null, false, null);
                throw new CommunicationShutdownTimeoutException(snapshot);
            }
        }
    }
}
