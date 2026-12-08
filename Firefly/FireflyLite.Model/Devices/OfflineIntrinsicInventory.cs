using System;
using System.Collections.Generic;

namespace FireflyLite.Model.Devices
{
    /// <summary>现有内参控件的展示位置；不表示实际物理成像单元身份。</summary>
    public enum IntrinsicDisplaySlot
    {
        /// <summary>未识别布局或额外条目。</summary>
        Unassigned,
        /// <summary>单目控件的主单元位置。</summary>
        Main,
        /// <summary>双目控件的左侧显示位置。</summary>
        Left,
        /// <summary>双目控件的右侧显示位置。</summary>
        Right
    }

    /// <summary>离线内参清单中的只读行，仅保存位置与名称，不包含标定数值。</summary>
    public sealed class OfflineIntrinsicInventoryItem
    {
        /// <summary>原列表索引；缺失位置也使用其预期索引。</summary>
        public int Index { get; }
        /// <summary>按现有控件约定计算的显示位置，不用于物理身份判断。</summary>
        public IntrinsicDisplaySlot DisplaySlot { get; }
        /// <summary>该索引是否存在于原列表中。</summary>
        public bool HasListEntry { get; }
        /// <summary>该索引是否包含非空成像单元对象。</summary>
        public bool HasUnit { get; }
        /// <summary>原始名称，允许为空，不根据名称推断角色。</summary>
        public string Name { get; }

        /// <summary>创建独立的只读展示行。</summary>
        internal OfflineIntrinsicInventoryItem(int index, IntrinsicDisplaySlot displaySlot,
            bool hasListEntry, CameraIntrinsicUnit unit)
        {
            Index = index;
            DisplaySlot = displaySlot;
            HasListEntry = hasListEntry;
            HasUnit = unit != null;
            Name = unit?.Name;
        }
    }

    /// <summary>
    /// 已读取内参配置的离线清单。区分缺失列表、空列表、空条目和额外条目，
    /// 不读取资源文件、不判断标定有效性、不进行坐标计算或设备操作。
    /// </summary>
    public sealed class OfflineIntrinsicInventory
    {
        /// <summary>内参资源自身 Key。</summary>
        public string Key { get; }
        /// <summary>原始品牌声明。</summary>
        public string Brand { get; }
        /// <summary>原始类型声明。</summary>
        public string CameraType { get; }
        /// <summary>配置格式约定的成像单元数量；未知类型为空。</summary>
        public int? ExpectedUnitCount { get; }
        /// <summary>原始列表是否存在。</summary>
        public bool HasUnitList { get; }
        /// <summary>原列表条目数量，包含空条目；列表缺失时为空。</summary>
        public int? DeclaredEntryCount { get; }
        /// <summary>只读展示行，保留原有索引与额外条目。</summary>
        public IReadOnlyList<OfflineIntrinsicInventoryItem> Items { get; }

        /// <summary>复制资源描述及展示行，不保留原始可变配置。</summary>
        private OfflineIntrinsicInventory(CameraIntrinsicConfig config, int? expected,
            int? count, List<OfflineIntrinsicInventoryItem> items)
        {
            Key = config.Key;
            Brand = config.Brand;
            CameraType = config.CameraType;
            ExpectedUnitCount = expected;
            HasUnitList = count.HasValue;
            DeclaredEntryCount = count;
            Items = Array.AsReadOnly(items.ToArray());
        }

        /// <summary>从现有配置生成只读展示清单；调用时源配置不得并发修改。</summary>
        /// <param name="config">已读取的内参配置。</param>
        /// <returns>独立展示快照，不是标定结果或校验结论。</returns>
        /// <exception cref="ArgumentNullException">配置为空。</exception>
        public static OfflineIntrinsicInventory FromConfig(CameraIntrinsicConfig config)
        {
            if (config == null) throw new ArgumentNullException(nameof(config));

            // 1、复用现有布局识别规则，不自动修正品牌或类型字符串。
            int? expected = CameraConfigurationProfile.FromDeclaration(
                config.Brand, config.CameraType).ExpectedIntrinsicUnitCount;
            int? count = config.Cameras?.Count;

            // 2、保留所有实际条目，并补充缺失的预期展示位置。
            // 补充的只是清单行，不创建内参对象，也不修改配置列表。
            int rowCount = Math.Max(expected ?? 0, count ?? 0);
            var items = new List<OfflineIntrinsicInventoryItem>();
            for (int i = 0; i < rowCount; i++)
            {
                bool hasEntry = count.HasValue && i < count.Value;
                CameraIntrinsicUnit unit = hasEntry ? config.Cameras[i] : null;
                items.Add(new OfflineIntrinsicInventoryItem(i, GetDisplaySlot(expected, i), hasEntry, unit));
            }

            // 3、只保存描述与名称，不复制矩阵或畸变数据。
            return new OfflineIntrinsicInventory(config, expected, count, items);
        }

        /// <summary>依据现有控件的列表位置约定确定展示位置。</summary>
        /// <param name="expected">配置格式约定的单元数量。</param>
        /// <param name="index">清单行索引。</param>
        /// <returns>展示位置，未知布局或额外条目为 Unassigned。</returns>
        private static IntrinsicDisplaySlot GetDisplaySlot(int? expected, int index)
        {
            if (expected == 1 && index == 0) return IntrinsicDisplaySlot.Main;
            if (expected == 2 && index == 0) return IntrinsicDisplaySlot.Left;
            if (expected == 2 && index == 1) return IntrinsicDisplaySlot.Right;
            return IntrinsicDisplaySlot.Unassigned;
        }
    }
}
