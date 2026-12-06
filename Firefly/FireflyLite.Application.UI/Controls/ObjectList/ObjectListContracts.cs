using System;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>列表工具栏请求，只描述离线编辑行为。</summary>
    public enum ObjectListAction
    {
        /// <summary>添加默认对象。</summary>
        Add,
        /// <summary>复制选中对象。</summary>
        Duplicate,
        /// <summary>删除选中对象。</summary>
        Remove,
        /// <summary>上移一位。</summary>
        Up,
        /// <summary>下移一位。</summary>
        Down,
        /// <summary>移至列表首位。</summary>
        Top,
        /// <summary>移至列表末位。</summary>
        Bottom,
        /// <summary>切换正式可见性。</summary>
        ToggleVisibility,
        /// <summary>取消选中。</summary>
        ClearSelection
    }

    /// <summary>列表行只读显示数据，不向控件提供可修改的业务对象。</summary>
    public sealed class ObjectListRow
    {
        /// <summary>对象版本凭据及稳定身份。</summary>
        public ObjectVersionStamp Version { get; }
        /// <summary>对象身份。</summary>
        public Guid Id => Version.ObjectId;
        /// <summary>对象类型。</summary>
        public GeometryObjectType Type { get; }
        /// <summary>正式名称。</summary>
        public string Name { get; }
        /// <summary>正式可见性。</summary>
        public bool Visible { get; }

        /// <summary>由协调器构造只读行。</summary>
        internal ObjectListRow(IGeometryObject item, ObjectVersionStamp version)
        {
            Version = version;
            Type = item.ObjectType;
            Name = item.Name;
            Visible = item.Visible;
        }
    }

    /// <summary>列表选择意图，最终选择由协调器确认。</summary>
    public sealed class ObjectListSelectionEventArgs : EventArgs
    {
        /// <summary>请求选择的对象，空值表示取消选择。</summary>
        public Guid? ObjectId { get; }
        /// <summary>构造选择请求。</summary>
        public ObjectListSelectionEventArgs(Guid? id) { ObjectId = id; }
    }

    /// <summary>列表操作请求；添加时携带类型，其余操作携带对象 ID。</summary>
    public sealed class ObjectListActionEventArgs : EventArgs
    {
        /// <summary>操作类别。</summary>
        public ObjectListAction Action { get; }
        /// <summary>发起操作时的选中对象。</summary>
        public Guid? ObjectId { get; }
        /// <summary>添加时选择的类型。</summary>
        public GeometryObjectType? Type { get; }

        /// <summary>构造操作请求。</summary>
        public ObjectListActionEventArgs(ObjectListAction action, Guid? id, GeometryObjectType? type = null)
        {
            Action = action;
            ObjectId = id;
            Type = type;
        }
    }

    /// <summary>删除确认请求，保留确认时的对象版本，拒绝确认期间被编辑或替换的对象。</summary>
    public sealed class ObjectListRemoveEventArgs : EventArgs
    {
        /// <summary>待确认对象的独立版本。</summary>
        public ObjectVersionStamp Version { get; }
        /// <summary>构造待确认请求。</summary>
        internal ObjectListRemoveEventArgs(ObjectVersionStamp version) { Version = version; }
    }

    /// <summary>协调器成功修改集合后发出的不可变通知。</summary>
    public sealed class ObjectListChangedEventArgs : EventArgs
    {
        /// <summary>正式集合变更记录。</summary>
        public ObjectCollectionChange Change { get; }
        /// <summary>当前选中对象。</summary>
        public Guid? SelectedId { get; }
        /// <summary>属性提交的分类通知，列表操作时为空。</summary>
        public ObjectPropertyCommittedEventArgs PropertyCommit { get; }

        /// <summary>构造宿主刷新通知。</summary>
        internal ObjectListChangedEventArgs(ObjectCollectionChange change, Guid? selectedId,
            ObjectPropertyCommittedEventArgs propertyCommit = null)
        {
            Change = change;
            SelectedId = selectedId;
            PropertyCommit = propertyCommit;
        }
    }
}
