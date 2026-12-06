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

        /// <summary>创建时的集合修订号。</summary>
        internal long Revision { get; }

        /// <summary>被编辑对象的稳定 ID。</summary>
        public Guid ObjectId { get; }

        /// <summary>可编辑的独立对象副本。</summary>
        public IGeometryObject Draft { get; }

        /// <summary>成功提交后为 true；不允许重复提交。</summary>
        public bool IsApplied { get; private set; }

        #endregion

        #region 构造函数

        /// <summary>由集合创建独立会话。</summary>
        /// <param name="owner">所属集合。</param>
        /// <param name="revision">集合版本。</param>
        /// <param name="draft">已经复制的对象。</param>
        internal ObjectEditSession(ObjectCollection owner, long revision, IGeometryObject draft)
        {
            Owner = owner;
            Revision = revision;
            Draft = draft;
            ObjectId = draft.Id;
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
