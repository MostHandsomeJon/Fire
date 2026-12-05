using System;
using System.Collections.Generic;

namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 一个对象的填充配置。每个支持填充的对象只有一份。
    /// 只保存配置，不保存派生结果；派生结果由填充模块按配置重新计算。
    /// 实时预览属于工作区状态，不在这里保存。
    /// </summary>
    public sealed class HatchSettings
    {
        /// <summary>
        /// 背景来源列表，按顺序汇总，允许为空。每一项是「曲线 ID + 本次填充的局部变换」。
        /// 只在 <see cref="Type"/> 为 <see cref="HatchType.Background"/> 时使用。
        /// </summary>
        private readonly List<HatchBackgroundSource> backgroundSources = new List<HatchBackgroundSource>();

        /// <summary>
        /// 创建默认配置：未启用，单向直线，填充笔号 0，加工 1 次。
        /// </summary>
        public HatchSettings()
        {
            // 1、这里的默认值只是起点，界面和验证会以它为基础。
            Enabled = false;
            Type = HatchType.Unidirectional;
            CrossHatch = false;
            Contour = new HatchContourSettings();
            Geometry = new HatchGeometrySettings { LineSpacing = 0.1, LoopSpacing = 0.1 };
            Process = new HatchProcessSettings { PenNumber = HatchProcessSettings.MinPenNumber, MarkCount = 1 };
        }

        /// <summary>
        /// 是否启用填充。关闭时保留配置，删除填充才会清空配置。
        /// </summary>
        public bool Enabled { get; set; }

        /// <summary>
        /// 填充类型。
        /// </summary>
        public HatchType Type { get; set; }

        /// <summary>
        /// 交叉填充：附加选项，叠加在直线类或弓形类之上，不是独立类型。
        /// </summary>
        public bool CrossHatch { get; set; }

        /// <summary>
        /// 轮廓设置。永不为 null。
        /// </summary>
        public HatchContourSettings Contour { get; private set; }

        /// <summary>
        /// 几何参数。永不为 null。
        /// </summary>
        public HatchGeometrySettings Geometry { get; private set; }

        /// <summary>
        /// 加工属性。永不为 null。
        /// </summary>
        public HatchProcessSettings Process { get; private set; }

        /// <summary>
        /// 背景来源列表的只读快照，顺序即汇总顺序。每项携带该填充专用的局部变换。
        /// 每次读取返回新的副本，修改副本不影响本配置。
        /// 修改列表请使用 <see cref="ReplaceBackgroundSources"/> 或 <see cref="ReplaceBackgroundSourceEntries"/>。
        /// </summary>
        public IReadOnlyList<HatchBackgroundSource> BackgroundSources
        {
            get
            {
                // 1、逐项复制，外部既不能增删，也不能通过返回的对象改写变换。
                List<HatchBackgroundSource> snapshot = new List<HatchBackgroundSource>(backgroundSources.Count);
                foreach (HatchBackgroundSource source in backgroundSources)
                {
                    snapshot.Add(source.Clone());
                }

                return snapshot.AsReadOnly();
            }
        }

        /// <summary>
        /// 背景来源对象 ID 的只读快照。修改请使用 <see cref="ReplaceBackgroundSources"/>。
        /// </summary>
        public IReadOnlyList<Guid> BackgroundSourceIds
        {
            get
            {
                // 1、每次返回新的快照，外部无法通过它修改内部列表。
                List<Guid> ids = new List<Guid>(backgroundSources.Count);
                foreach (HatchBackgroundSource source in backgroundSources)
                {
                    ids.Add(source.SourceId);
                }

                return ids;
            }
        }

        /// <summary>
        /// 按 ID 整体替换背景来源。每项的变换重置为恒等。顺序即汇总顺序。
        /// 这里不做去重；列表里有重复 ID 时由 <see cref="HatchValidator"/> 报为错误。
        /// </summary>
        /// <param name="ids">新的来源 ID 列表，顺序即汇总顺序。</param>
        public void ReplaceBackgroundSources(IEnumerable<Guid> ids)
        {
            // 1、参数检查。
            if (ids == null)
            {
                throw new ArgumentNullException("ids");
            }

            // 2、先取出 ID，避免传入的就是自己的快照时边清边读。
            List<HatchBackgroundSource> entries = new List<HatchBackgroundSource>();
            foreach (Guid id in ids)
            {
                entries.Add(new HatchBackgroundSource(id));
            }

            // 3、整体替换。
            backgroundSources.Clear();
            backgroundSources.AddRange(entries);
        }

        /// <summary>
        /// 整体替换背景来源（连同各自的变换）。传入的对象会被复制，之后修改它们不影响本配置。
        /// 顺序即汇总顺序。不做去重。
        /// </summary>
        /// <param name="entries">新的来源列表。</param>
        public void ReplaceBackgroundSourceEntries(IEnumerable<HatchBackgroundSource> entries)
        {
            // 1、参数检查。
            if (entries == null)
            {
                throw new ArgumentNullException("entries");
            }

            // 2、先复制，避免传入的就是自己的列表时边清边读；空项不允许。
            List<HatchBackgroundSource> copy = new List<HatchBackgroundSource>();
            foreach (HatchBackgroundSource entry in entries)
            {
                if (entry == null)
                {
                    throw new ArgumentException("背景来源列表中不能包含空项。", "entries");
                }

                copy.Add(entry.Clone());
            }

            // 3、整体替换。
            backgroundSources.Clear();
            backgroundSources.AddRange(copy);
        }

        /// <summary>
        /// 深复制整份配置。修改副本不影响原对象，用于「取消恢复上次提交」。
        /// </summary>
        public HatchSettings Clone()
        {
            // 1、先复制标量字段。
            HatchSettings copy = new HatchSettings
            {
                Enabled = Enabled,
                Type = Type,
                CrossHatch = CrossHatch
            };

            // 2、复制三组参数，每组都是新对象。
            copy.Contour = Contour.Clone();
            copy.Geometry = Geometry.Clone();
            copy.Process = Process.Clone();

            // 3、复制背景来源列表，包括每项的变换。
            copy.ReplaceBackgroundSourceEntries(backgroundSources);
            return copy;
        }
    }
}
