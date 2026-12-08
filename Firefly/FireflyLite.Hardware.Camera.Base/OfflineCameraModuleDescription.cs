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

    /// <summary>
    /// 多模块离线资料的浏览条目，保留模块和示例在本次清单中的位置。
    /// 不表示设备身份、厂家支持状态或可执行设备注册项。
    /// </summary>
    public sealed class OfflineCameraExampleRow
    {
        /// <summary>模块在原始资料列表中的零基索引。</summary>
        public int ModuleIndex { get; }

        /// <summary>配置示例在原始模块中的零基索引。</summary>
        public int ExampleIndex { get; }

        /// <summary>原始只读模块资料。</summary>
        public OfflineCameraModuleDescription Module { get; }

        /// <summary>复用原始 Model 的配置格式描述，不持有设备实例。</summary>
        public CameraConfigurationProfile Example { get; }

        /// <summary>建立本次浏览快照中的位置记录。</summary>
        internal OfflineCameraExampleRow(int moduleIndex, int exampleIndex,
            OfflineCameraModuleDescription module)
        {
            ModuleIndex = moduleIndex;
            ExampleIndex = exampleIndex;
            Module = module;
            Example = module.ConfigurationExamples[exampleIndex];
        }
    }

    /// <summary>
    /// 统一离线相机资料浏览快照。仅汇总调用方显式提供的模块描述，
    /// 不自动扫描程序集、注册厂家、解析设备配置或推断实际硬件能力。
    /// </summary>
    public sealed class OfflineCameraModuleCatalog
    {
        /// <summary>保留原始模块顺序及重复显示名称的只读清单。</summary>
        public IReadOnlyList<OfflineCameraModuleDescription> Modules { get; }

        /// <summary>按模块及示例原始顺序排列的只读浏览行。</summary>
        public IReadOnlyList<OfflineCameraExampleRow> Rows { get; }

        /// <summary>创建独立资料快照。</summary>
        /// <param name="modules">显式提供的资料集合，允许为空集合。</param>
        /// <exception cref="ArgumentNullException">集合为空引用。</exception>
        /// <exception cref="ArgumentException">集合中存在空条目。</exception>
        public OfflineCameraModuleCatalog(IEnumerable<OfflineCameraModuleDescription> modules)
        {
            if (modules == null) throw new ArgumentNullException(nameof(modules));

            // 1、一次性复制输入并校验，不丢弃重复名称或没有示例的模块。
            var snapshot = modules.ToArray();
            if (snapshot.Any(module => module == null))
                throw new ArgumentException("模块资料包含空条目。", nameof(modules));

            // 2、生成展示行；位置仅属于本次快照，不作为设备 Key 或持久化身份。
            var rows = new List<OfflineCameraExampleRow>();
            for (int i = 0; i < snapshot.Length; i++)
                for (int j = 0; j < snapshot[i].ConfigurationExamples.Count; j++)
                    rows.Add(new OfflineCameraExampleRow(i, j, snapshot[i]));

            Modules = Array.AsReadOnly(snapshot);
            Rows = Array.AsReadOnly(rows.ToArray());
        }

        /// <summary>按已声明的成像类别筛选资料展示行，不改变原始清单。</summary>
        /// <param name="layout">为空时展示全部；Unknown 仅展示未知类别。</param>
        /// <returns>保持原始顺序的独立只读结果。</returns>
        /// <exception cref="ArgumentOutOfRangeException">传入未定义的枚举值。</exception>
        public IReadOnlyList<OfflineCameraExampleRow> FilterForDisplay(CameraImagingLayout? layout)
        {
            if (layout.HasValue && !Enum.IsDefined(typeof(CameraImagingLayout), layout.Value))
                throw new ArgumentOutOfRangeException(nameof(layout));

            // 只过滤现有文档描述，不判断配置兼容性或选择设备实现。
            return Array.AsReadOnly(Rows.Where(row =>
                !layout.HasValue || row.Example.ImagingLayout == layout.Value).ToArray());
        }
    }
}
