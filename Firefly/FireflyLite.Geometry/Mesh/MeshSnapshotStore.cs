using System;

namespace FireflyLite.Geometry
{
    /// <summary>
    /// 单个离线显示资源槽位的快照管理器。由所属 UI 线程管理，
    /// 异步导入完成后须回到该线程提交；不持有原生资源。
    /// </summary>
    public sealed class MeshSnapshotStore
    {
        #region 字段与属性

        /// <summary>当前显示文档，无文档时为空。</summary>
        public MeshDocument Current { get; private set; }

        /// <summary>每次成功替换或清空后变化，防止旧导入结果覆盖较新的选择。</summary>
        public long Revision { get; private set; }

        #endregion

        #region 公共方法

        /// <summary>仅在版本仍一致且导入成功时替换当前文档。</summary>
        /// <param name="expectedRevision">发起导入前读取的版本。</param>
        /// <param name="result">独立导入结果。</param>
        /// <returns>成功替换时为 true；失败时保留原文档和版本。</returns>
        public bool TryReplace(long expectedRevision, MeshImportResult result)
        {
            // 1、旧请求及失败结果均不允许覆盖当前资源。
            if (expectedRevision != Revision || result == null || !result.Succeeded)
            {
                return false;
            }

            // 2、先计算下一版本，再整体更新引用；旧快照仍可由读者独立持有。
            long next = checked(Revision + 1);
            Current = result.Document;
            Revision = next;
            return true;
        }

        /// <summary>清除当前资源，同时使此前发起的导入请求失效。</summary>
        public void Clear()
        {
            long next = checked(Revision + 1);
            Current = null;
            Revision = next;
        }

        #endregion
    }
}
