using System;
using System.IO;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>独立普通图片文档的会话状态，不绑定工程窗口或设备。
    /// 单线程使用；文件操作成功后才发布路径和已保存状态。</summary>
    public sealed class OfflineImageDocumentSession
    {
        public OfflineImageResourceSet Current { get; private set; }
        public string FilePath { get; private set; }
        private OfflineImageResourceSet _saved;
        public bool IsDirty => Current==null ? _saved!=null : !Current.HasSameContent(_saved);

        public void New(OfflineImageResourceSet document,bool discardUnsaved=false)
        {
            if(document==null)throw new ArgumentNullException(nameof(document));
            RequireReplaceAllowed(discardUnsaved);
            Current=document;
            FilePath=null;
            _saved=null;
        }

        public void Open(string path,bool discardUnsaved=false)
        {
            RequireReplaceAllowed(discardUnsaved);
            string full=Path.GetFullPath(path);
            var document=OfflineImagePackageFile.Open(full);
            Current=document;
            _saved=document;
            FilePath=full;
        }

        public void ReplaceSnapshot(OfflineImageResourceSet document)
        {
            RequireDocument();
            if(document==null)throw new ArgumentNullException(nameof(document));
            if(document.Info.DocumentId!=Current.Info.DocumentId)
                throw new ArgumentException("替换快照必须属于当前文档。",nameof(document));
            Current=document;
        }

        public void SaveAs(string path,bool overwrite=false)
        {
            RequireDocument();
            string full=Path.GetFullPath(path);
            OfflineImagePackageFile.Save(full,Current,overwrite);
            FilePath=full;
            _saved=Current;
        }

        public void Save(bool overwrite=false)
        {
            RequireDocument();
            if(FilePath==null)throw new InvalidOperationException("新文档必须先指定保存路径。");
            SaveAs(FilePath,overwrite);
        }

        public void Close(bool discardUnsaved=false)
        {
            RequireReplaceAllowed(discardUnsaved);
            Current=null;_saved=null;FilePath=null;
        }

        private void RequireReplaceAllowed(bool discard)
        {
            if(IsDirty&&!discard)throw new InvalidOperationException("存在未保存的图片文档。");
        }

        private void RequireDocument()
        {
            if(Current==null)throw new InvalidOperationException("当前没有图片文档。");
        }
    }
}
