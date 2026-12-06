using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 单个对象的一次性离线编辑会话。草稿与集合数据隔离；
    /// 取消只需丢弃会话，成功应用后需要重新创建会话。
    /// </summary>
    public sealed class ObjectEditSession
    {
        #region 字段与属性

        /// <summary>创建会话的集合，用于阻止跨集合提交。</summary>
        internal ObjectCollection Owner { get; }

        /// <summary>创建时的整体修订号，仅保留诊断语义，不再用于冲突判断。</summary>
        internal long Revision { get; }

        /// <summary>创建草稿时的独立对象版本凭据。</summary>
        public ObjectVersionStamp BaseVersion { get; }

        /// <summary>被编辑对象的稳定 ID。</summary>
        public Guid ObjectId { get; }

        /// <summary>可编辑的独立对象副本。</summary>
        public IGeometryObject Draft { get; private set; }

        /// <summary>成功提交后为 true；不允许重复提交。</summary>
        public bool IsApplied { get; private set; }

        #endregion

        #region 构造函数

        /// <summary>由集合创建独立会话。</summary>
        /// <param name="owner">所属集合。</param>
        /// <param name="revision">整体修订号。</param>
        /// <param name="baseVersion">对象版本凭据。</param>
        /// <param name="draft">已经复制的对象。</param>
        internal ObjectEditSession(ObjectCollection owner, long revision, ObjectVersionStamp baseVersion, IGeometryObject draft)
        {
            Owner = owner;
            Revision = revision;
            BaseVersion = baseVersion;
            Draft = draft;
            ObjectId = draft.Id;
        }

        #endregion

        #region 公共方法

        /// <summary>将公共属性适配器返回的同身份副本替换为当前草稿。</summary>
        /// <param name="candidate">同 ID、同类型的独立候选草稿。</param>
        public void ReplaceDraft(IGeometryObject candidate)
        {
            // 1、会话结束后禁止继续替换；不接受跨对象或未知模型。
            if (IsApplied)
            {
                throw new InvalidOperationException("编辑会话已经结束。");
            }

            if (candidate == null || !ObjectFactory.IsSupported(candidate) ||
                candidate.Id != ObjectId || candidate.ObjectType != Draft.ObjectType)
            {
                throw new ArgumentException("候选草稿与当前对象身份不一致。", nameof(candidate));
            }

            // 2、复制后替换，不让调用方后续修改候选引用污染会话。
            Draft = candidate.CloneForEdit();
        }

        #endregion

        #region 内部方法

        /// <summary>仅在集合成功提交后标记结束。</summary>
        internal void Accept()
        {
            IsApplied = true;
        }

        #endregion
    }
}
