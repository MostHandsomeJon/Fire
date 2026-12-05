using System;
using System.Collections.Generic;
using FireflyLite.Model.Hatch;

namespace FireflyLite.Application.UI.Controls.Hatch
{
    /// <summary>
    /// 填充面板的编辑状态。不依赖 WinForms，可以直接单元测试。
    /// 持有一份工作副本以及有序的背景来源列表。<see cref="Settings"/> 提供当前配置快照。
    /// 控件只读写这里的状态；显隐、可编辑和校验结果都由 Model 规则计算，这里不另外维护一份。
    /// 不做几何运算，不检查来源对象是否存在于工程中，也不修改工程里的原始曲线。
    /// </summary>
    public sealed class HatchViewModel
    {
        /// <summary>
        /// 找不到对象时列表里显示的占位名称。占位项仍保留对象 ID，用户可以移除它。
        /// </summary>
        public const string MissingSourceName = "（未找到的对象）";

        /// <summary>
        /// 背景来源列表，顺序即汇总顺序。允许重复 ID，重复由验证报告。
        /// 每项的 <see cref="HatchBackgroundSourceItem.Placement"/> 与工作副本中对应项的变换保持一致。
        /// </summary>
        private readonly List<HatchBackgroundSourceItem> sources = new List<HatchBackgroundSourceItem>();

        /// <summary>
        /// 工作副本。控件直接编辑它的标量和参数组；背景来源由列表操作自动同步，不要直接改。
        /// </summary>
        private HatchSettings settings = new HatchSettings();

        /// <summary>
        /// 当前配置的快照。背景来源通过列表操作更新。
        /// </summary>
        public HatchSettings Settings
        {
            get
            {
                return settings.Clone();
            }
        }

        public bool Enabled
        {
            get => settings.Enabled;
            set => settings.Enabled = value;
        }

        public HatchType Type
        {
            get => settings.Type;
            set => settings.Type = value;
        }

        public bool CrossHatch
        {
            get => settings.CrossHatch;
            set => settings.CrossHatch = value;
        }

        public HatchContourSettings Contour => settings.Contour;
        public HatchGeometrySettings Geometry => settings.Geometry;
        public HatchProcessSettings Process => settings.Process;

        /// <summary>
        /// 背景来源列表，只读视图。修改请通过 <see cref="SetBackgroundSources"/>、
        /// <see cref="MoveSourceUp"/>、<see cref="MoveSourceDown"/>、<see cref="RemoveSourceAt"/>、<see cref="SetSourcePlacement"/>。
        /// </summary>
        public IReadOnlyList<HatchBackgroundSourceItem> BackgroundSources
        {
            get
            {
                // 1、返回只读包装，外部不能增删或替换项。
                return sources.AsReadOnly();
            }
        }

        /// <summary>
        /// 载入一份配置。传入的对象不会被修改，内部使用它的副本。
        /// 背景来源按配置中的顺序建列表，名称从 <paramref name="catalog"/> 查找，变换一并带入；
        /// 查不到的 ID 保留为占位项。
        /// </summary>
        /// <param name="source">要载入的配置。</param>
        /// <param name="catalog">工程中可用的背景候选对象，用于查找显示名称。允许为 null。</param>
        public void Load(HatchSettings source, IEnumerable<HatchBackgroundSourceItem> catalog)
        {
            // 1、参数检查。
            if (source == null)
            {
                throw new ArgumentNullException("source");
            }

            // 2、取工作副本。
            settings = source.Clone();

            // 3、建立 ID 到对象的查找表；同一 ID 出现多次时取第一个。
            Dictionary<Guid, HatchBackgroundSourceItem> known = new Dictionary<Guid, HatchBackgroundSourceItem>();
            if (catalog != null)
            {
                foreach (HatchBackgroundSourceItem item in catalog)
                {
                    if (item != null && !known.ContainsKey(item.ObjectId))
                    {
                        known.Add(item.ObjectId, item);
                    }
                }
            }

            // 4、按配置里的顺序建列表。查不到的 ID 用占位项保留，不丢弃，便于用户看见并移除。
            //    每项的变换从配置中带入，构造时已复制。
            sources.Clear();
            foreach (HatchBackgroundSource entry in settings.BackgroundSources)
            {
                HatchBackgroundSourceItem found;
                if (known.TryGetValue(entry.SourceId, out found))
                {
                    sources.Add(new HatchBackgroundSourceItem(entry.SourceId, found.DisplayName, entry));
                }
                else
                {
                    sources.Add(new HatchBackgroundSourceItem(entry.SourceId, MissingSourceName, entry));
                }
            }
        }

        /// <summary>
        /// 生成一份配置，用于提交。返回的是副本，修改它不影响工作副本。
        /// </summary>
        public HatchSettings BuildSettings()
        {
            // 1、工作副本的来源已经随列表同步，直接复制即可。
            return settings.Clone();
        }

        /// <summary>
        /// 对当前工作副本做全部校验。返回空列表表示没有问题。
        /// </summary>
        public IReadOnlyList<HatchIssue> Validate()
        {
            // 1、校验规则只在 Model 中，这里不重复。
            return HatchValidator.Validate(settings);
        }

        /// <summary>
        /// 整体替换背景来源。保留输入的全部项（包括重复 ID），不做去重；重复由 <see cref="Validate"/> 报告。
        /// 同一 ID 若在替换前的列表中已有变换，则沿用原变换（按出现顺序一一对应）；新增的 ID 使用输入项携带的变换。
        /// </summary>
        /// <param name="items">新的来源列表，顺序即汇总顺序。</param>
        public void SetBackgroundSources(IEnumerable<HatchBackgroundSourceItem> items)
        {
            // 1、参数检查。
            if (items == null)
            {
                throw new ArgumentNullException("items");
            }

            // 2、先复制输入，避免传入的就是本列表时边清边读。
            List<HatchBackgroundSourceItem> incoming = new List<HatchBackgroundSourceItem>();
            foreach (HatchBackgroundSourceItem item in items)
            {
                if (item == null)
                {
                    throw new ArgumentException("来源列表中不能包含空项。", "items");
                }

                incoming.Add(item);
            }

            // 3、收集替换前每个 ID 已有的变换，按出现顺序排队。
            Dictionary<Guid, Queue<HatchBackgroundSource>> carried = new Dictionary<Guid, Queue<HatchBackgroundSource>>();
            foreach (HatchBackgroundSourceItem old in sources)
            {
                Queue<HatchBackgroundSource> queue;
                if (!carried.TryGetValue(old.ObjectId, out queue))
                {
                    queue = new Queue<HatchBackgroundSource>();
                    carried.Add(old.ObjectId, queue);
                }

                queue.Enqueue(old.Placement);
            }

            // 4、重建列表：能沿用的变换沿用，否则用输入项自己的变换。
            List<HatchBackgroundSourceItem> rebuilt = new List<HatchBackgroundSourceItem>();
            foreach (HatchBackgroundSourceItem item in incoming)
            {
                Queue<HatchBackgroundSource> queue;
                if (carried.TryGetValue(item.ObjectId, out queue) && queue.Count > 0)
                {
                    rebuilt.Add(new HatchBackgroundSourceItem(item.ObjectId, item.DisplayName, queue.Dequeue()));
                }
                else
                {
                    rebuilt.Add(new HatchBackgroundSourceItem(item.ObjectId, item.DisplayName, item.Placement));
                }
            }

            // 5、整体替换并同步到工作副本。
            sources.Clear();
            sources.AddRange(rebuilt);
            SyncSources();
        }

        /// <summary>
        /// 将指定位置的来源上移一位，变换随之移动。第一项上移无效果。
        /// </summary>
        public void MoveSourceUp(int index)
        {
            // 1、越界直接抛出，调用方应先检查选中项。
            CheckIndex(index);
            if (index == 0)
            {
                return;
            }

            // 2、与前一项交换，然后同步。
            HatchBackgroundSourceItem current = sources[index];
            sources[index] = sources[index - 1];
            sources[index - 1] = current;
            SyncSources();
        }

        /// <summary>
        /// 将指定位置的来源下移一位，变换随之移动。最后一项下移无效果。
        /// </summary>
        public void MoveSourceDown(int index)
        {
            // 1、越界直接抛出。
            CheckIndex(index);
            if (index == sources.Count - 1)
            {
                return;
            }

            // 2、与后一项交换，然后同步。
            HatchBackgroundSourceItem current = sources[index];
            sources[index] = sources[index + 1];
            sources[index + 1] = current;
            SyncSources();
        }

        /// <summary>
        /// 移除指定位置的来源。
        /// </summary>
        public void RemoveSourceAt(int index)
        {
            // 1、越界直接抛出。
            CheckIndex(index);

            // 2、移除后同步。
            sources.RemoveAt(index);
            SyncSources();
        }

        /// <summary>
        /// 设置指定来源的局部变换（位置、缩放）。变换必须属于该来源的 ID。
        /// 工程中的原始曲线不受影响。
        /// </summary>
        /// <param name="index">来源在列表中的位置。</param>
        /// <param name="placement">新的变换。会被复制。</param>
        public void SetSourcePlacement(int index, HatchBackgroundSource placement)
        {
            // 1、参数检查：越界、空值、ID 不一致都直接抛出。
            CheckIndex(index);
            if (placement == null)
            {
                throw new ArgumentNullException("placement");
            }

            HatchBackgroundSourceItem old = sources[index];
            if (placement.SourceId != old.ObjectId)
            {
                throw new ArgumentException("变换的来源 ID 与该位置的来源不一致。", "placement");
            }

            // 2、用新变换替换该项，名称与 ID 不变，然后同步。
            sources[index] = new HatchBackgroundSourceItem(old.ObjectId, old.DisplayName, placement);
            SyncSources();
        }

        /// <summary>
        /// 列出某个对象 ID 在列表中出现的所有位置，用于重复问题定位。
        /// </summary>
        public IReadOnlyList<int> IndexesOfSource(Guid objectId)
        {
            // 1、逐项比较 ID，显示名称不参与判断。
            List<int> indexes = new List<int>();
            for (int i = 0; i < sources.Count; i++)
            {
                if (sources[i].ObjectId == objectId)
                {
                    indexes.Add(i);
                }
            }

            return indexes;
        }

        /// <summary>
        /// 某参数在当前类型下是否显示。
        /// </summary>
        public bool IsVisible(HatchParameter parameter)
        {
            return HatchUiCapabilities.IsVisible(settings.Type, parameter);
        }

        /// <summary>
        /// 某参数在当前配置下是否可编辑。
        /// </summary>
        public bool IsEditable(HatchParameter parameter)
        {
            return HatchUiCapabilities.IsEditable(settings, parameter);
        }

        /// <summary>
        /// 把列表中每项的变换同步到工作副本。ID 与变换都来自列表，不去重。
        /// </summary>
        private void SyncSources()
        {
            // 1、按列表顺序收集变换；ReplaceBackgroundSourceEntries 会复制它们。
            List<HatchBackgroundSource> entries = new List<HatchBackgroundSource>(sources.Count);
            foreach (HatchBackgroundSourceItem item in sources)
            {
                entries.Add(item.Placement);
            }

            // 2、整体替换。
            settings.ReplaceBackgroundSourceEntries(entries);
        }

        /// <summary>
        /// 检查来源列表下标。
        /// </summary>
        private void CheckIndex(int index)
        {
            if (index < 0 || index >= sources.Count)
            {
                throw new ArgumentOutOfRangeException("index");
            }
        }
    }
}
