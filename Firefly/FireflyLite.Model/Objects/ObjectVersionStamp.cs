using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 集合中某一对象的不可变版本凭据。Generation 区分删除后重新加入的对象，
    /// Version 只记录该次加入后的成功编辑。凭据由集合创建，不作为持久化数据。
    /// </summary>
    public sealed class ObjectVersionStamp
    {
        #region 字段与属性

        /// <summary>对象编号。</summary>
        public Guid ObjectId { get; }

        /// <summary>本次加入集合的代次，取自加入时的集合修订号。</summary>
        public long Generation { get; }

        /// <summary>本次加入后的编辑版本，从 1 开始。</summary>
        public long Version { get; }

        #endregion

        #region 构造函数

        /// <summary>仅由所属集合创建新的版本凭据。</summary>
        /// <param name="objectId">对象编号。</param>
        /// <param name="generation">加入代次。</param>
        /// <param name="version">独立编辑版本。</param>
        internal ObjectVersionStamp(Guid objectId, long generation, long version)
        {
            ObjectId = objectId;
            Generation = generation;
            Version = version;
        }

        #endregion
    }

    /// <summary>集合最近一次成功操作的粗粒度分类。</summary>
    public enum ObjectChangeKind
    {
        /// <summary>添加。</summary>
        Added,
        /// <summary>删除。</summary>
        Removed,
        /// <summary>复制并添加新对象。</summary>
        Duplicated,
        /// <summary>列表排序变化。</summary>
        Reordered,
        /// <summary>对象编辑提交，尚未细分具体属性。</summary>
        Edited,
        /// <summary>撤销一次正式操作。</summary>
        Undone,
        /// <summary>重做一次正式操作。</summary>
        Redone
    }

    /// <summary>最近一次成功变更的只读记录，不是事件队列或撤销历史。</summary>
    public sealed class ObjectCollectionChange
    {
        #region 字段与属性

        /// <summary>变更类型。</summary>
        public ObjectChangeKind Kind { get; }

        /// <summary>撤销或重做对应的原始操作类别；普通操作为空。</summary>
        public ObjectChangeKind? OriginalKind { get; }

        /// <summary>受影响对象；复制时为新对象。</summary>
        public Guid ObjectId { get; }

        /// <summary>复制时的源对象编号，其他操作为空。</summary>
        public Guid? SourceObjectId { get; }

        /// <summary>本次操作后的整体修订号。</summary>
        public long Revision { get; }

        /// <summary>本次操作后的结构修订号。</summary>
        public long StructureRevision { get; }

        #endregion

        #region 构造函数

        /// <summary>建立已成功操作的变更记录。</summary>
        /// <param name="kind">变更类型。</param>
        /// <param name="id">受影响对象。</param>
        /// <param name="revision">整体修订号。</param>
        /// <param name="structureRevision">结构修订号。</param>
        /// <param name="sourceId">可选复制来源。</param>
        internal ObjectCollectionChange(ObjectChangeKind kind, Guid id, long revision,
            long structureRevision, Guid? sourceId = null, ObjectChangeKind? originalKind = null)
        {
            Kind = kind;
            OriginalKind = originalKind;
            ObjectId = id;
            Revision = revision;
            StructureRevision = structureRevision;
            SourceObjectId = sourceId;
        }

        #endregion
    }
}
