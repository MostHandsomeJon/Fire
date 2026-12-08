using System;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 离线工程图形的有序集合。内部持有独立对象，外部只能取得副本。
    /// 所有编辑由同一 UI 线程进行，使用对象独立版本凭据拒绝过期草稿。
    /// </summary>
    public sealed class ObjectCollection
    {
        #region 字段与属性

        /// <summary>内部有序列表，不能通过公共接口直接修改。</summary>
        private readonly List<IGeometryObject> _items = new List<IGeometryObject>();

        /// <summary>每个现存对象的独立版本凭据；删除时移除，不保留墓碑。</summary>
        private readonly Dictionary<Guid, ObjectVersionStamp> _versions =
            new Dictionary<Guid, ObjectVersionStamp>();

        /// <summary>对象数量。</summary>
        public int Count => _items.Count;

        /// <summary>每次有效集合变更增加一次；不作为对象自身版本。</summary>
        public long Revision { get; private set; }

        /// <summary>仅添加、删除、复制及实际排序变更时增加。</summary>
        public long StructureRevision { get; private set; }

        /// <summary>最近一次成功操作；初始为空，失败或无操作不覆盖。</summary>
        public ObjectCollectionChange LastChange { get; private set; }

        // 历史仅引用集合内部从不原地修改的对象副本；不持有编辑会话或显示数据。
        private sealed class HistoryEntry
        {
            public ObjectChangeKind Kind;
            public Guid Id;
            public IGeometryObject Before,After;
            public int OldIndex,NewIndex;
        }

        public const int HistoryCapacity = 100;
        private readonly List<HistoryEntry> _undo = new List<HistoryEntry>();
        private readonly List<HistoryEntry> _redo = new List<HistoryEntry>();
        public bool CanUndo => _undo.Count != 0;
        public bool CanRedo => _redo.Count != 0;
        public int UndoCount => _undo.Count;
        public int RedoCount => _redo.Count;

        #endregion

        #region 公共方法

        /// <summary>创建没有对象和编辑历史的独立集合。</summary>
        public ObjectCollection()
        {
        }

        /// <summary>从已有正式对象初始化编辑集合，加载本身不构成可撤销操作。</summary>
        /// <param name="source">按正式顺序排列的对象快照。</param>
        public ObjectCollection(IEnumerable<IGeometryObject> source)
        {
            if (source == null) throw new ArgumentNullException(nameof(source));
            // 1、沿用已有复制、类型及身份校验，为每个对象建立独立版本凭据。
            foreach (var item in source) Add(item);
            // 2、保留实际版本计数，不让撤销删除本次加载的正式对象。
            _undo.Clear();
            _redo.Clear();
            LastChange = null;
        }

        /// <summary>返回按当前顺序排列的独立对象副本。</summary>
        /// <returns>只读列表，列表中的对象也是独立副本。</returns>
        public IReadOnlyList<IGeometryObject> GetSnapshot()
        {
            return _items.Select(item => item.CloneForEdit()).ToList().AsReadOnly();
        }

        /// <summary>读取现存对象的不可变版本凭据。</summary>
        /// <param name="id">对象编号。</param>
        /// <param name="stamp">存在时返回当前凭据，否则为空。</param>
        /// <returns>对象存在时为 true。</returns>
        public bool TryGetVersion(Guid id, out ObjectVersionStamp stamp)
        {
            return _versions.TryGetValue(id, out stamp);
        }

        /// <summary>检查凭据仍属于本集合的当前对象版本。</summary>
        /// <param name="stamp">之前从本集合读取的凭据。</param>
        /// <returns>对象仍存在且版本未改变时为 true。</returns>
        public bool IsCurrent(ObjectVersionStamp stamp)
        {
            // 使用凭据引用身份，拒绝跨集合及删除后重新加入的旧凭据。
            return stamp != null && _versions.TryGetValue(stamp.ObjectId, out var current) &&
                ReferenceEquals(stamp, current);
        }

        /// <summary>将独立副本追加到列表，拒绝重复 ID。</summary>
        /// <param name="item">待添加对象。</param>
        public void Add(IGeometryObject item)
        {
            // 1、限制为当前已登记的模型，不接收未知实现的共享引用。
            EnsureSupported(item);
            if (FindIndex(item.Id) >= 0)
            {
                throw new InvalidOperationException("对象编号已经存在。");
            }

            // 2、先完成复制和版本计算，再修改正式列表。
            IGeometryObject copy = item.CloneForEdit();
            long next = checked(Revision + 1);
            long structure = checked(StructureRevision + 1);
            var stamp = new ObjectVersionStamp(copy.Id, next, 1);
            var change = new ObjectCollectionChange(ObjectChangeKind.Added, copy.Id, next, structure);
            _items.Add(copy);
            _versions.Add(copy.Id, stamp);
            Record(new HistoryEntry {Kind=ObjectChangeKind.Added,Id=copy.Id,After=copy,NewIndex=_items.Count-1});
            Publish(change);
        }

        /// <summary>按 ID 删除对象；不存在时不修改版本。</summary>
        /// <param name="id">对象编号。</param>
        /// <returns>实际删除时为 true。</returns>
        public bool Remove(Guid id)
        {
            int index = FindIndex(id);
            if (index < 0)
            {
                return false;
            }

            long next = checked(Revision + 1);
            long structure = checked(StructureRevision + 1);
            var change = new ObjectCollectionChange(ObjectChangeKind.Removed, id, next, structure);
            var removed=_items[index];
            _items.RemoveAt(index);
            _versions.Remove(id);
            Record(new HistoryEntry {Kind=ObjectChangeKind.Removed,Id=id,Before=removed,OldIndex=index});
            Publish(change);
            return true;
        }

        /// <summary>复制指定对象并插入原对象之后，生成独立 ID。</summary>
        /// <param name="id">源对象编号。</param>
        /// <returns>新对象编号。</returns>
        public Guid Duplicate(Guid id)
        {
            int index = RequireIndex(id);
            return InsertDuplicate(index,id,_items[index].Duplicate(),null);
        }

        /// <summary>将已经完成编辑的独立草稿作为新对象插入；一次提交、一次历史记录。</summary>
        /// <param name="session">源对象的独立编辑会话。</param>
        /// <param name="newId">成功时为新对象身份；拒绝时为空编号。</param>
        /// <returns>成功创建变换副本时为 true，源对象和其版本始终不变。</returns>
        public bool TryApplyToCopy(ObjectEditSession session,out Guid newId)
        {
            newId=Guid.Empty;
            // 1、沿用会话所属集合、版本和单次提交约束，拒绝过期、跨集合及重复会话。
            if(session==null||!ReferenceEquals(session.Owner,this)||session.IsApplied||
                !IsCurrent(session.BaseVersion))return false;
            int index=FindIndex(session.ObjectId);
            if(index<0||session.Draft.Id!=session.ObjectId||
                session.Draft.ObjectType!=_items[index].ObjectType)return false;
            // 2、只在独立草稿上生成新身份；完成复制及校验后才进入正式插入。
            var copy=session.Draft.Duplicate();
            newId=InsertDuplicate(index,session.ObjectId,copy,session);
            return true;
        }

        /// <summary>普通复制和变换副本共用唯一插入及历史发布流程。</summary>
        /// <param name="index">源对象位置。</param>
        /// <param name="id">源对象身份。</param>
        /// <param name="copy">已经生成独立身份的新对象。</param>
        /// <param name="session">变换副本的会话，普通复制时为空。</param>
        /// <returns>正式插入的对象身份。</returns>
        private Guid InsertDuplicate(int index,Guid id,IGeometryObject copy,ObjectEditSession session)
        {
            // 1、验证所有新对象身份和类型，正式列表尚未发生变化。
            EnsureSupported(copy);
            if(copy.ObjectType!=_items[index].ObjectType)
                throw new ArgumentException("副本类型与源对象不一致。");
            if (copy.Id == Guid.Empty || FindIndex(copy.Id) >= 0)
            {
                throw new InvalidOperationException("复制对象未生成独立编号。");
            }

            // 2、保留相对顺序，新对象插在源对象之后。
            long next = checked(Revision + 1);
            long structure = checked(StructureRevision + 1);
            var stamp = new ObjectVersionStamp(copy.Id, next, 1);
            var change = new ObjectCollectionChange(ObjectChangeKind.Duplicated, copy.Id, next, structure, id);
            _items.Insert(index + 1, copy);
            _versions.Add(copy.Id, stamp);
            Record(new HistoryEntry {Kind=ObjectChangeKind.Duplicated,Id=copy.Id,After=copy,NewIndex=index+1});
            // 3、发布前结束会话，避免观察者重入时再次提交；源版本无需递增。
            session?.Accept();
            Publish(change);
            return copy.Id;
        }

        /// <summary>调整对象在编辑列表中的最终位置。</summary>
        /// <param name="id">对象编号。</param>
        /// <param name="newIndex">移动后的零基索引。</param>
        /// <returns>实际发生顺序变化时为 true。</returns>
        public bool Move(Guid id, int newIndex)
        {
            int oldIndex = RequireIndex(id);
            if (newIndex < 0 || newIndex >= _items.Count)
            {
                throw new ArgumentOutOfRangeException(nameof(newIndex));
            }

            if (oldIndex == newIndex)
            {
                return false;
            }

            long next = checked(Revision + 1);
            long structure = checked(StructureRevision + 1);
            var change = new ObjectCollectionChange(ObjectChangeKind.Reordered, id, next, structure);
            IGeometryObject item = _items[oldIndex];
            _items.RemoveAt(oldIndex);
            _items.Insert(newIndex, item);
            Record(new HistoryEntry {Kind=ObjectChangeKind.Reordered,Id=id,OldIndex=oldIndex,NewIndex=newIndex});
            Publish(change);
            return true;
        }

        /// <summary>创建指定对象的独立编辑会话。</summary>
        /// <param name="id">对象编号。</param>
        /// <returns>可编辑草稿会话。</returns>
        public ObjectEditSession BeginEdit(Guid id)
        {
            int index = RequireIndex(id);
            return new ObjectEditSession(this, Revision, _versions[id], _items[index].CloneForEdit());
        }

        /// <summary>提交会话的独立副本；过期、跨集合或已应用会话被拒绝。</summary>
        /// <param name="session">待应用会话。</param>
        /// <returns>成功提交时为 true；拒绝时原集合不变。</returns>
        public bool TryApply(ObjectEditSession session)
        {
            // 1、先核对所属集合和版本，避免修改已删除或被替换对象。
            if (session == null || !ReferenceEquals(session.Owner, this) ||
                session.IsApplied || !IsCurrent(session.BaseVersion))
            {
                return false;
            }

            int index = FindIndex(session.ObjectId);
            if (index < 0 || session.Draft.Id != session.ObjectId ||
                session.Draft.ObjectType != _items[index].ObjectType)
            {
                return false;
            }

            // 2、重新复制草稿，后续继续修改该草稿也不会影响正式对象。
            IGeometryObject copy = session.Draft.CloneForEdit();
            long next = checked(Revision + 1);
            var previous = _versions[session.ObjectId];
            var stamp = new ObjectVersionStamp(copy.Id, previous.Generation, checked(previous.Version + 1));
            var change = new ObjectCollectionChange(ObjectChangeKind.Edited, copy.Id, next, StructureRevision);
            var before=_items[index];
            _items[index] = copy;
            _versions[copy.Id] = stamp;
            Record(new HistoryEntry {Kind=ObjectChangeKind.Edited,Id=copy.Id,Before=before,After=copy,OldIndex=index,NewIndex=index});
            session.Accept();
            Publish(change);
            return true;
        }

        /// <summary>撤销最后一次正式操作；恢复内容而不恢复旧版本凭据。</summary>
        public bool TryUndo() => Replay(false);

        /// <summary>重做最后撤销的正式操作；新操作会清空重做分支。</summary>
        public bool TryRedo() => Replay(true);

        /// <summary>资源宿主可读取正式对象及全部可达历史所引用的图片资产。
        /// 不包含尚未提交的属性草稿。</summary>
        public IReadOnlyList<ImageAssetReference> GetReferencedImageAssets()
        {
            var result=new List<ImageAssetReference>();
            foreach(var item in _items) AddAsset(result,item);
            foreach(var entry in _undo.Concat(_redo))
            {
                AddAsset(result,entry.Before);
                AddAsset(result,entry.After);
            }
            return result.AsReadOnly();
        }

        private static void AddAsset(List<ImageAssetReference> result,IGeometryObject item)
        {
            if(item is ImageObject image&&image.Asset!=null)result.Add(image.Asset);
        }

        #endregion

        #region 私有方法

        private void Record(HistoryEntry entry)
        {
            _redo.Clear();
            _undo.Add(entry);
            if(_undo.Count>HistoryCapacity)_undo.RemoveAt(0);
        }

        private bool Replay(bool redo)
        {
            var from=redo?_redo:_undo;
            var to=redo?_undo:_redo;
            if(from.Count==0)return false;
            var e=from[from.Count-1];
            long next=checked(Revision+1);
            long structure=e.Kind==ObjectChangeKind.Edited?StructureRevision:checked(StructureRevision+1);
            var change=new ObjectCollectionChange(redo?ObjectChangeKind.Redone:ObjectChangeKind.Undone,
                e.Id,next,structure,null,e.Kind);
            switch(e.Kind)
            {
                case ObjectChangeKind.Added:
                case ObjectChangeKind.Duplicated:
                    if(redo)RestoreAt(e.After,e.NewIndex,next);
                    else RemoveForHistory(e.Id);
                    break;
                case ObjectChangeKind.Removed:
                    if(redo)RemoveForHistory(e.Id);
                    else RestoreAt(e.Before,e.OldIndex,next);
                    break;
                case ObjectChangeKind.Reordered:
                    int index=RequireIndex(e.Id);
                    var item=_items[index];
                    _items.RemoveAt(index);
                    _items.Insert(redo?e.NewIndex:e.OldIndex,item);
                    break;
                case ObjectChangeKind.Edited:
                    var prior=_versions[e.Id];
                    var stamp=new ObjectVersionStamp(e.Id,prior.Generation,checked(prior.Version+1));
                    _items[RequireIndex(e.Id)]=redo?e.After:e.Before;
                    _versions[e.Id]=stamp;
                    break;
                default:throw new InvalidOperationException("未知历史操作。");
            }
            from.RemoveAt(from.Count-1);
            to.Add(e);
            Publish(change);
            return true;
        }

        private void RestoreAt(IGeometryObject item,int index,long generation)
        {
            if(FindIndex(item.Id)>=0)throw new InvalidOperationException("历史对象身份冲突。");
            var stamp=new ObjectVersionStamp(item.Id,generation,1);
            _items.Insert(index,item);
            _versions.Add(item.Id,stamp);
        }

        private void RemoveForHistory(Guid id)
        {
            _items.RemoveAt(RequireIndex(id));
            _versions.Remove(id);
        }

        /// <summary>在正式数据和版本凭据更新后记录成功操作。</summary>
        /// <param name="change">已构造的变更记录。</param>
        private void Publish(ObjectCollectionChange change)
        {
            Revision = change.Revision;
            StructureRevision = change.StructureRevision;
            LastChange = change;
        }

        /// <summary>根据稳定编号定位对象。</summary>
        /// <param name="id">对象编号。</param>
        /// <returns>索引，不存在时为 -1。</returns>
        private int FindIndex(Guid id)
        {
            return _items.FindIndex(item => item.Id == id);
        }

        /// <summary>查找必须存在的对象。</summary>
        /// <param name="id">对象编号。</param>
        /// <returns>有效索引。</returns>
        private int RequireIndex(Guid id)
        {
            int index = FindIndex(id);
            if (index < 0)
            {
                throw new InvalidOperationException("对象不存在。");
            }

            return index;
        }

        /// <summary>检查当前支持的独立对象模型。</summary>
        /// <param name="item">待添加对象。</param>
        private static void EnsureSupported(IGeometryObject item)
        {
            if (item == null)
            {
                throw new ArgumentNullException(nameof(item));
            }

            if (!ObjectFactory.IsSupported(item))
            {
                throw new ArgumentException("当前尚未支持该对象模型。", nameof(item));
            }

            if (item.Id == Guid.Empty)
            {
                throw new ArgumentException("对象编号不能为空。", nameof(item));
            }
        }

        #endregion
    }
}
