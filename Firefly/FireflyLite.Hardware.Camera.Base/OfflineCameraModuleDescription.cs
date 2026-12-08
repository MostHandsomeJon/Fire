using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Devices;

namespace FireflyLite.Hardware.Camera.Base
{
    /// <summary>
    /// 相机模块的离线资料说明。复用已有配置格式描述，不代表真实设备支持、
    /// 连接状态或可执行采集能力；不持有设备实例或原生资源。
    /// </summary>
    public sealed class OfflineCameraModuleDescription
    {
        /// <summary>模块显示名称，仅用于离线资料展示。</summary>
        public string DisplayName { get; }

        /// <summary>已声明的配置格式示例，只读且保持原始顺序。</summary>
        public IReadOnlyList<CameraConfigurationProfile> ConfigurationExamples { get; }

        /// <summary>创建模块资料的独立只读快照。</summary>
        /// <param name="displayName">非空显示名称。</param>
        /// <param name="examples">现有 Model 配置格式描述，不含设备对象。</param>
        /// <exception cref="ArgumentException">名称为空白或示例包含空条目。</exception>
        /// <exception cref="ArgumentNullException">示例集合为空引用。</exception>
        public OfflineCameraModuleDescription(string displayName, IEnumerable<CameraConfigurationProfile> examples)
        {
            if (string.IsNullOrWhiteSpace(displayName)) throw new ArgumentException("模块名称不能为空。", nameof(displayName));
            if (examples == null) throw new ArgumentNullException(nameof(examples));

            // 1、复制原集合并检查空条目；保留全部原始声明，不做厂家能力推断。
            var snapshot = examples.ToArray();
            if (snapshot.Any(x => x == null)) throw new ArgumentException("配置示例包含空条目。", nameof(examples));

            // 2、只保存不可变的资料描述，不登记设备、不打开文件或 SDK。
            DisplayName = displayName;
            ConfigurationExamples = Array.AsReadOnly(snapshot);
        }
    }
}
