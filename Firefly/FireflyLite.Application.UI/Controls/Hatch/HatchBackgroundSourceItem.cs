using System;
using FireflyLite.Model.Hatch;

namespace FireflyLite.Application.UI.Controls.Hatch
{
    /// <summary>
    /// 背景填充来源列表的一项：对象 ID、显示名称，以及本次填充专用的局部变换（位置与缩放）。
    /// 不携带曲线的几何内容。
    /// 两个不同 ID 即使显示名称相同，也是两个不同的来源。
    /// </summary>
    public sealed class HatchBackgroundSourceItem
    {
        /// <summary>
        /// 创建一项来源，变换为恒等。
        /// </summary>
        /// <param name="objectId">背景曲线对象的 ID。</param>
        /// <param name="displayName">列表里显示的名称。为 null 时按空字符串处理。</param>
        public HatchBackgroundSourceItem(Guid objectId, string displayName)
            : this(objectId, displayName, null)
        {
        }

        /// <summary>
        /// 创建一项来源，带上指定的局部变换。变换会被复制。
        /// </summary>
        /// <param name="objectId">背景曲线对象的 ID。</param>
        /// <param name="displayName">列表里显示的名称。为 null 时按空字符串处理。</param>
        /// <param name="placement">局部变换。为 null 时使用恒等变换；它的 ID 必须与 <paramref name="objectId"/> 一致。</param>
        public HatchBackgroundSourceItem(Guid objectId, string displayName, HatchBackgroundSource placement)
        {
            // 1、变换的 ID 必须与来源 ID 一致，避免把变换挂到别的曲线上。
            if (placement != null && placement.SourceId != objectId)
            {
                throw new ArgumentException("变换的来源 ID 与对象 ID 不一致。", "placement");
            }

            // 2、保存 ID；名称为空时只显示空白，不替换成其它文字。
            ObjectId = objectId;
            DisplayName = displayName ?? string.Empty;

            // 3、变换复制一份，外部之后修改原对象不影响这里。
            this.placement = placement != null ? placement.Clone() : new HatchBackgroundSource(objectId);
        }

        /// <summary>
        /// 背景曲线对象的 ID。重复判断只看它。
        /// </summary>
        public Guid ObjectId { get; private set; }

        /// <summary>
        /// 列表里显示的名称。
        /// </summary>
        public string DisplayName { get; private set; }

        /// <summary>
        /// 内部保存的局部变换。只通过 <see cref="HatchViewModel.SetSourcePlacement"/> 替换。
        /// </summary>
        private readonly HatchBackgroundSource placement;

        /// <summary>
        /// 本次填充对该曲线的局部变换（位置、缩放）的副本。修改副本不影响列表；要修改请通过 <see cref="HatchViewModel.SetSourcePlacement"/>。
        /// </summary>
        public HatchBackgroundSource Placement
        {
            get
            {
                // 1、每次返回副本，外部无法通过它改写列表里的变换。
                return placement.Clone();
            }
        }

        /// <summary>
        /// 列表直接显示 <see cref="DisplayName"/>。
        /// </summary>
        public override string ToString()
        {
            return DisplayName;
        }
    }
}
