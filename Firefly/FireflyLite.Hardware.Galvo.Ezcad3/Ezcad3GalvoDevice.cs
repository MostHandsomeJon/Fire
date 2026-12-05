using FireflyLite.Hardware.Galvo.Base;
using FireflyLite.Hardware.Models;
using System;

namespace FireflyLite.Hardware.Galvo.Ezcad3
{
    /// <summary>
    /// Ezcad3振镜设备实现
    /// </summary>
    public class Ezcad3GalvoDevice : GalvoDeviceBase
    {
        /// <summary>
        /// 当前设备配置。Initialize 成功后有效。
        /// </summary>
        private GalvoConfig _config;

        /// <summary>
        /// 是否已释放。防止重复关闭 SDK 会话。
        /// </summary>
        private bool _disposed;

        /// <summary>
        /// 振镜板卡句柄。来自 E3_MarkerGetFirstValidId。
        /// </summary>
        private E3_ID _markerId;

        /// <summary>
        /// 对象管理器句柄。承载图层与打标对象。
        /// </summary>
        private E3_ID _entMgrId;

        /// <summary>
        /// 当前图层句柄。打标与预览都在这一层上操作。
        /// </summary>
        private E3_ID _currentLayerId;

        /// <summary>
        /// 设备ID
        /// </summary>
        public override string DeviceId => "ezcad3-galvo";

        /// <summary>
        /// 设备名称
        /// </summary>
        public override string DeviceName => "Ezcad3振镜设备";

        /// <summary>
        /// 进程内 SDK 初始化引用计数。第一次为 0 时调用 E3_Initial，减到 0 时再关闭。
        /// </summary>
        private static int s_globalInitCount = 0;

        /// <summary>
        /// 保护 <see cref="s_globalInitCount"/> 与全局 SDK 开关的锁。多设备实例共享。
        /// </summary>
        private static readonly object s_globalLock = new object();

        /// <summary>
        /// 保护本实例板卡、对象管理器和图层操作的会话锁。
        /// </summary>
        private readonly object _sessionLock = new object();

        /// <summary>
        /// 初始化
        /// </summary>
        public override bool Initialize(GalvoConfig config)
        {
            if (config == null)
                throw new ArgumentNullException(nameof(config));

            _config = config;

            lock (s_globalLock)
            {
                // 全局SDK初始化（仅第一次）
                if (s_globalInitCount == 0)
                {
                    var result = EzdKernel.E3_Initial(config.WorkPath, 0);
                    if (result != E3_ERR.SUCCESS)
                    {
                        return false;
                    }
                    EzdKernel.E3_DisableInitialPrompt();
                }
                s_globalInitCount++;
            }

            // 会话初始化
            lock (_sessionLock)
            {
                // 获取板卡ID
                _markerId = EzdKernel.E3_MarkerGetFirstValidId();
                if (!_markerId.IsValid)
                {
                    return false;
                }

                // 创建对象管理器
                _entMgrId = EzdKernel.E3_CreateEntMgr(0);
                if (!_entMgrId.IsValid)
                {
                    return false;
                }

                // 绑定板卡和对象管理器
                var bindResult = EzdKernel.E3_MarkerSetEntMgr(_markerId, _entMgrId);
                if (bindResult != E3_ERR.SUCCESS)
                {
                    return false;
                }

                // 获取或创建图层
                _currentLayerId = EzdKernel.E3_AddLayer(_entMgrId, "DefaultLayer");
                if (!_currentLayerId.IsValid)
                {
                    return false;
                }

                EzdKernel.E3_SetCurLayer(_entMgrId, _currentLayerId);
            }

            ChangeState(DeviceState.Connected);
            UpdateSnapshot(new GalvoSnapshot
            {
                Connected = true,
                SerialNumber = config.SerialNumber,
                ReadAtUtc = DateTime.UtcNow
            });

            return true;
        }

        /// <summary>
        /// 执行标刻
        /// </summary>
        public override void Mark()
        {
            if (!Connected)
                return;

            lock (_sessionLock)
            {
                UpdateSnapshot(new GalvoSnapshot
                {
                    Connected = true,
                    IsMarking = true,
                    SerialNumber = _config?.SerialNumber ?? 0,
                    ReadAtUtc = DateTime.UtcNow
                });

                // 标刻当前图层
                var result = EzdKernel.E3_MarkerMarkEnt2(_markerId, _entMgrId, E3_ID.INVALID, 0, 0, 0);

                UpdateSnapshot(new GalvoSnapshot
                {
                    Connected = true,
                    IsMarking = false,
                    SerialNumber = _config?.SerialNumber ?? 0,
                    LastErrorCode = (int)result,
                    ReadAtUtc = DateTime.UtcNow
                });
            }
        }

        /// <summary>
        /// 停止标刻
        /// </summary>
        public override void Stop()
        {
            if (!Connected)
                return;

            lock (_sessionLock)
            {
                EzdKernel.E3_MarkerStop(_markerId);

                UpdateSnapshot(new GalvoSnapshot
                {
                    Connected = true,
                    IsMarking = false,
                    SerialNumber = _config?.SerialNumber ?? 0,
                    ReadAtUtc = DateTime.UtcNow
                });
            }
        }

        /// <summary>
        /// 关闭设备
        /// </summary>
        public override void Close()
        {
            if (!Connected)
                return;

            lock (_sessionLock)
            {
                // 释放对象管理器
                if (_entMgrId.IsValid)
                {
                    EzdKernel.E3_FreeEntMgr(_entMgrId);
                    _entMgrId = E3_ID.INVALID;
                }

                // 关闭板卡
                if (_markerId.IsValid)
                {
                    EzdKernel.E3_CloseMarker(_markerId);
                    _markerId = E3_ID.INVALID;
                }
            }

            lock (s_globalLock)
            {
                s_globalInitCount--;
                if (s_globalInitCount == 0)
                {
                    EzdKernel.E3_Close();
                }
            }

            ChangeState(DeviceState.Disconnected);
            UpdateSnapshot(new GalvoSnapshot
            {
                Connected = false,
                IsMarking = false,
                ReadAtUtc = DateTime.UtcNow
            });
        }

        /// <summary>
        /// 加载模板
        /// </summary>
        public override bool LoadTemplate(string filename)
        {
            if (!Connected)
                return false;

            lock (_sessionLock)
            {
                var result = EzdKernel.E3_OpenFileToEntMgr(filename, _entMgrId, false, false);

                UpdateSnapshot(new GalvoSnapshot
                {
                    Connected = true,
                    IsMarking = false,
                    SerialNumber = _config?.SerialNumber ?? 0,
                    LoadedTemplatePath = filename,
                    LastErrorCode = (int)result,
                    ReadAtUtc = DateTime.UtcNow
                });

                return result == E3_ERR.SUCCESS;
            }
        }

        /// <summary>
        /// 释放资源
        /// </summary>
        protected override void Dispose(bool disposing)
        {
            if (!_disposed)
            {
                if (disposing)
                {
                    Close();
                }
                _disposed = true;
            }
            base.Dispose(disposing);
        }
    }
}
