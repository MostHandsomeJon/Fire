using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 新增平面图元的轻量公共实现，仅管理身份、名称、显示状态与平面高度。
    /// 既有点和矩形保留原 API，具体图元不继承无关的尺寸或控制点属性。
    /// </summary>
    public abstract class PlanarObject : IGeometryObject
    {
        #region 字段与属性

        /// <summary>稳定对象编号。</summary>
        public Guid Id { get; private set; }

        /// <summary>显示名称。</summary>
        public string Name { get; private set; }

        /// <summary>编辑区域可见性。</summary>
        public bool Visible { get; private set; }

        /// <summary>图元所属编辑平面高度，毫米。</summary>
        public double Z { get; protected set; }

        /// <summary>具体图元类型。</summary>
        public abstract GeometryObjectType ObjectType { get; }

        /// <summary>具体图元支持的离线编辑属性。</summary>
        public abstract ObjectCapabilities Capabilities { get; }

        #endregion

        #region 构造函数

        /// <summary>建立独立身份及默认显示状态。</summary>
        /// <param name="name">默认显示名称。</param>
        protected PlanarObject(string name)
        {
            Id = Guid.NewGuid();
            Name = ObjectMetadata.ValidateName(name);
            Visible = true;
        }

        #endregion

        #region 公共方法

        /// <summary>修改显示名称，不改变身份。</summary>
        /// <param name="name">新名称。</param>
        public void Rename(string name)
        {
            Name = ObjectMetadata.ValidateName(name);
        }

        /// <summary>设置显示状态。</summary>
        /// <param name="visible">是否显示。</param>
        public void SetVisible(bool visible)
        {
            Visible = visible;
        }

        /// <summary>
        /// 为尚未加入集合的全新离线文档候选恢复已校验的对象身份。
        /// 仅供模型层文档适配使用，不得用于修改集合中的现有对象。
        /// </summary>
        /// <param name="id">文档中原有的非空对象标识。</param>
        internal void RestoreDocumentIdentity(Guid id)
        {
            // 1、拒绝缺失身份，不生成替代 ID。
            if (id == Guid.Empty)
                throw new ArgumentException("对象标识不能为空。", nameof(id));

            // 2、候选尚未发布，恢复身份不会改变任何已登记对象的版本。
            Id = id;
        }

        /// <summary>构造相同 ID 的独立编辑副本。</summary>
        /// <returns>独立对象。</returns>
        public IGeometryObject CloneForEdit()
        {
            // 1、先由具体类型复制其专属几何数据。
            PlanarObject copy = CopyGeometry();

            // 2、再复制公共元数据，编辑会话保留原对象身份。
            copy.Id = Id;
            copy.Name = Name;
            copy.Visible = Visible;
            return copy;
        }

        /// <summary>构造具有新身份的独立副本。</summary>
        /// <returns>新对象。</returns>
        public IGeometryObject Duplicate()
        {
            var copy = (PlanarObject)CloneForEdit();
            copy.Id = Guid.NewGuid();
            return copy;
        }

        #endregion

        #region 保护方法

        /// <summary>复制具体图元的全部专属数据，返回新实例。</summary>
        /// <returns>具有独立数据的具体对象。</returns>
        protected abstract PlanarObject CopyGeometry();

        #endregion
    }
}
