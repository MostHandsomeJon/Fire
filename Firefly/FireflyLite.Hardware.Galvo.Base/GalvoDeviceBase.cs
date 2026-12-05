using Prism.Mvvm;
using System;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Hardware.Abstractions;
using FireflyLite.Hardware.Models;

namespace FireflyLite.Hardware.Galvo.Base
{
    /// <summary>
    /// 振镜设备基类
    /// </summary>
    public abstract class GalvoDeviceBase : BindableBase, IGalvoDevice
    {
        /// <summary>
        /// 当前快照数据
        /// </summary>
        private GalvoSnapshot _snapshot;
        /// <summary>
        /// 设备状态
        /// </summary>
        private DeviceState _state = DeviceState.Disconnected;
        /// <summary>
        /// 图像宽度（像素）
        /// </summary>
        private int _width;
        /// <summary>
        /// 图像高度（像素）
        /// </summary>
        private int _height;
        /// <summary>
        /// 设备帧率
        /// </summary>
        private string _fps;
        /// <summary>
        /// 是否已释放资源
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// 图像数据可用事件
        /// </summary>
        public event Action<GalvoSnapshot> OnSnapshotUpdated;

        /// <summary>
        /// 设备状态变化事件
        /// </summary>
        public event EventHandler<DeviceStateChangedEventArgs> StateChanged;

        /// <summary>
        /// 当前快照
        /// </summary>
        public GalvoSnapshot Snapshot
        {
            get => _snapshot;
            protected set => SetProperty(ref _snapshot, value);
        }

        /// <summary>
        /// 设备状态
        /// </summary>
        public DeviceState State
        {
            get => _state;
            protected set
            {
                if (_state != value)
                {
                    var oldState = _state;
                    _state = value;
                    RaisePropertyChanged(nameof(State));
                    OnStateChanged(oldState, value);
                }
            }
        }

        /// <summary>
        /// 设备的连接状态
        /// </summary>
        public bool Connected => State == DeviceState.Connected || State == DeviceState.Idle;

        /// <summary>
        /// 相机的图像宽度（像素）
        /// </summary>
        public int Width
        {
            get => _width;
            protected set => SetProperty(ref _width, value);
        }

        /// <summary>
        /// 相机的图像高度（像素）
        /// </summary>
        public int Height
        {
            get => _height;
            protected set => SetProperty(ref _height, value);
        }

        /// <summary>
        /// 设备帧率
        /// </summary>
        public string Fps
        {
            get => _fps;
            protected set => SetProperty(ref _fps, value);
        }

        /// <summary>
        /// 设备ID（由子类实现）
        /// </summary>
        public abstract string DeviceId { get; }

        /// <summary>
        /// 设备名称（由子类实现）
        /// </summary>
        public abstract string DeviceName { get; }

        /// <summary>
        /// 设备类型
        /// </summary>
        public string DeviceType => "Galvo";

        /// <summary>
        /// 初始化（同步版本，兼容旧代码）
        /// </summary>
        public abstract bool Initialize(GalvoConfig config);

        /// <summary>
        /// 初始化（异步版本，实现 IDevice 接口）
        /// </summary>
        public virtual async Task<bool> InitializeAsync(object config = null, CancellationToken cancellationToken = default)
        {
            return await Task.Run(() => Initialize(config as GalvoConfig), cancellationToken);
        }

        /// <summary>
        /// 连接设备
        /// </summary>
        public virtual async Task<bool> ConnectAsync(CancellationToken cancellationToken = default)
        {
            return await Task.Run(() =>
            {
                ChangeState(DeviceState.Connecting);
                var result = Initialize(new GalvoConfig());
                ChangeState(result ? DeviceState.Connected : DeviceState.Error);
                return result;
            }, cancellationToken);
        }

        /// <summary>
        /// 断开设备连接
        /// </summary>
        public virtual async Task<bool> DisconnectAsync(CancellationToken cancellationToken = default)
        {
            return await Task.Run(() =>
            {
                ChangeState(DeviceState.Closing);
                Close();
                ChangeState(DeviceState.Disconnected);
                return true;
            }, cancellationToken);
        }

        /// <summary>
        /// 重置设备
        /// </summary>
        public virtual async Task<bool> ResetAsync(CancellationToken cancellationToken = default)
        {
            return await Task.Run(() =>
            {
                var wasConnected = State == DeviceState.Connected || State == DeviceState.Idle;
                Close();
                if (wasConnected)
                {
                    Initialize(new GalvoConfig());
                }
                return true;
            }, cancellationToken);
        }

        /// <summary>
        /// 获取设备信息
        /// </summary>
        public virtual async Task<DeviceInfo> GetDeviceInfoAsync(CancellationToken cancellationToken = default)
        {
            return await Task.Run(() => new DeviceInfo
            {
                DeviceId = DeviceId,
                DeviceName = DeviceName,
                DeviceType = DeviceType,
                IsConnected = State == DeviceState.Connected || State == DeviceState.Idle,
                LastConnectedTimeUtc = DateTime.UtcNow
            }, cancellationToken);
        }

        /// <summary>
        /// 执行标刻
        /// </summary>
        public abstract void Mark();

        /// <summary>
        /// 停止标刻
        /// </summary>
        public abstract void Stop();

        /// <summary>
        /// 关闭设备（同步版本，兼容旧代码）
        /// </summary>
        public abstract void Close();

        /// <summary>
        /// 加载模板
        /// </summary>
        public abstract bool LoadTemplate(string filename);

        /// <summary>
        /// 更新快照
        /// </summary>
        protected void UpdateSnapshot(GalvoSnapshot snapshot)
        {
            Snapshot = snapshot;
            OnSnapshotUpdated?.Invoke(snapshot);
        }

        /// <summary>
        /// 改变设备状态
        /// </summary>
        protected virtual void OnStateChanged(DeviceState oldState, DeviceState newState)
        {
            StateChanged?.Invoke(this, new DeviceStateChangedEventArgs
            {
                DeviceKey = DeviceId,
                DeviceType = DeviceType,
                OldState = oldState,
                NewState = newState,
                ChangedAtUtc = DateTime.UtcNow
            });
        }

        /// <summary>
        /// 改变设备状态（简化版本）
        /// </summary>
        protected void ChangeState(DeviceState newState)
        {
            State = newState;
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        public void Dispose()
        {
            Dispose(true);
            GC.SuppressFinalize(this);
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        protected virtual void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    Close();
                }
                _disposed = true;
            }
        }

        /// <summary>
        /// 析构函数
        /// </summary>
        ~GalvoDeviceBase()
        {
            Dispose(false);
        }
    }
}
