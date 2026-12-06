using System;
using System.IO;
using System.Security;
using System.Text;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>供离线文档界面显示的稳定结果，不暴露异常堆栈或本地路径。</summary>
    public enum OfflineImageDocumentResult
    {
        Success, NoDocument, SavePathRequired, UnsavedChanges, DestinationExists,
        InvalidPath, FileNotFound, DirectoryNotFound, InvalidContent, AccessDenied,
        UnsupportedOperation, IoFailure, ExternalChange
    }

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
            SaveSnapshotAs(path,Current,overwrite);
        }

        /// <summary>先保存候选快照，成功后再更新正式内容及路径。</summary>
        internal void SaveSnapshotAs(string path,OfflineImageResourceSet candidate,bool overwrite)
        {
            RequireDocument();
            if(candidate==null||candidate.Info.DocumentId!=Current.Info.DocumentId)
                throw new ArgumentException("保存候选必须属于当前文档。",nameof(candidate));
            string full=Path.GetFullPath(path);
            OfflineImagePackageFile.Save(full,candidate,overwrite);
            Current=candidate;
            FilePath=full;
            _saved=candidate;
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

        /// <summary>文件操作的非异常结果入口；保留原有严格 API。
        /// 不吞掉意外编程错误；预期的路径、内容及文件系统错误转换为状态。</summary>
        public OfflineImageDocumentResult TryOpen(string path,bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return ExecuteFileOperation(()=>
            {
                Open(path,discardUnsaved);
                return OfflineImageDocumentResult.Success;
            });
        }

        public OfflineImageDocumentResult TrySaveAs(string path,bool overwrite=false)
            => TrySaveSnapshotAs(path,Current,overwrite);

        internal OfflineImageDocumentResult TrySaveSnapshotAs(string path,OfflineImageResourceSet candidate,bool overwrite)
        {
            if(Current==null)return OfflineImageDocumentResult.NoDocument;
            return ExecuteFileOperation(()=>
            {
                if(string.IsNullOrWhiteSpace(path))return OfflineImageDocumentResult.InvalidPath;
                string full=Path.GetFullPath(path);
                if(!overwrite&&File.Exists(full))return OfflineImageDocumentResult.DestinationExists;
                SaveSnapshotAs(full,candidate,overwrite);
                return OfflineImageDocumentResult.Success;
            });
        }

        public OfflineImageDocumentResult TrySave(bool overwrite=false)
        {
            if(Current==null)return OfflineImageDocumentResult.NoDocument;
            if(FilePath==null)return OfflineImageDocumentResult.SavePathRequired;
            return TrySaveAs(FilePath,overwrite);
        }

        internal static OfflineImageDocumentResult ExecuteFileOperation(Func<OfflineImageDocumentResult> operation)
        {
            try{return operation();}
            catch(EndOfStreamException){return OfflineImageDocumentResult.InvalidContent;}
            catch(InvalidDataException){return OfflineImageDocumentResult.InvalidContent;}
            catch(EncoderFallbackException){return OfflineImageDocumentResult.InvalidContent;}
            catch(DecoderFallbackException){return OfflineImageDocumentResult.InvalidContent;}
            catch(PathTooLongException){return OfflineImageDocumentResult.InvalidPath;}
            catch(ArgumentException){return OfflineImageDocumentResult.InvalidPath;}
            catch(FileNotFoundException){return OfflineImageDocumentResult.FileNotFound;}
            catch(DirectoryNotFoundException){return OfflineImageDocumentResult.DirectoryNotFound;}
            catch(UnauthorizedAccessException){return OfflineImageDocumentResult.AccessDenied;}
            catch(SecurityException){return OfflineImageDocumentResult.AccessDenied;}
            catch(NotSupportedException){return OfflineImageDocumentResult.UnsupportedOperation;}
            catch(OfflineDocumentConflictException){return OfflineImageDocumentResult.ExternalChange;}
            catch(IOException){return OfflineImageDocumentResult.IoFailure;}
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
