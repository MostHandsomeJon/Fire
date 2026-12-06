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
        /// <summary>当前正式内存快照。</summary>
        public OfflineImageResourceSet Current { get; private set; }
        /// <summary>最后一次成功打开或保存的绝对路径。</summary>
        public string FilePath { get; private set; }
        /// <summary>已保存内容基线。</summary>
        private OfflineImageResourceSet _saved;
        public bool IsDirty => Current==null ? _saved!=null : !Current.HasSameContent(_saved);

        /// <summary>新建图片会话。</summary>
        /// <param name="document">待处理的不可变文档快照。</param>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        public void New(OfflineImageResourceSet document,bool discardUnsaved=false)
        {
            if(document==null)throw new ArgumentNullException(nameof(document));
            // 替换前检查放弃授权，避免丢失未保存内容。
            RequireReplaceAllowed(discardUnsaved);
            Current=document;
            FilePath=null;
            _saved=null;
        }

        /// <summary>打开并校验图片资源包。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        public void Open(string path,bool discardUnsaved=false)
        {
            RequireReplaceAllowed(discardUnsaved);
            string full=Path.GetFullPath(path);
            var document=OfflineImagePackageFile.Open(full);
            Current=document;
            _saved=document;
            FilePath=full;
        }

        /// <summary>替换同身份正式快照。</summary>
        /// <param name="document">待处理的不可变文档快照。</param>
        public void ReplaceSnapshot(OfflineImageResourceSet document)
        {
            RequireDocument();
            if(document==null)throw new ArgumentNullException(nameof(document));
            if(document.Info.DocumentId!=Current.Info.DocumentId)
                throw new ArgumentException("替换快照必须属于当前文档。",nameof(document));
            Current=document;
        }

        /// <summary>保存到指定路径。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        public void SaveAs(string path,bool overwrite=false)
        {
            SaveSnapshotAs(path,Current,overwrite);
        }

        /// <summary>先保存候选快照，成功后再更新正式内容及路径。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="candidate">待验证的候选快照，必须属于当前文档。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        internal void SaveSnapshotAs(string path,OfflineImageResourceSet candidate,bool overwrite)
        {
            RequireDocument();
            if(candidate==null||candidate.Info.DocumentId!=Current.Info.DocumentId)
                throw new ArgumentException("保存候选必须属于当前文档。",nameof(candidate));
            string full=Path.GetFullPath(path);
            // 先持久化并回读候选，失败不更新快照、路径及保存基线。
            OfflineImagePackageFile.Save(full,candidate,overwrite);
            Current=candidate;
            FilePath=full;
            _saved=candidate;
        }

        /// <summary>保存当前路径。</summary>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        public void Save(bool overwrite=false)
        {
            RequireDocument();
            if(FilePath==null)throw new InvalidOperationException("新文档必须先指定保存路径。");
            SaveAs(FilePath,overwrite);
        }

        /// <summary>关闭并清除会话。</summary>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        public void Close(bool discardUnsaved=false)
        {
            RequireReplaceAllowed(discardUnsaved);
            Current=null;_saved=null;FilePath=null;
        }

        /// <summary>文件操作的非异常结果入口；保留原有严格 API。
        /// 不吞掉意外编程错误；预期的路径、内容及文件系统错误转换为状态。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryOpen(string path,bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return ExecuteFileOperation(()=>
            {
                Open(path,discardUnsaved);
                return OfflineImageDocumentResult.Success;
            });
        }

        /// <summary>另存为并返回状态。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TrySaveAs(string path,bool overwrite=false)
            => TrySaveSnapshotAs(path,Current,overwrite);

        /// <summary>保存候选快照。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="candidate">待验证的候选快照，必须属于当前文档。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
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

        /// <summary>保存并返回状态。</summary>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TrySave(bool overwrite=false)
        {
            if(Current==null)return OfflineImageDocumentResult.NoDocument;
            if(FilePath==null)return OfflineImageDocumentResult.SavePathRequired;
            return TrySaveAs(FilePath,overwrite);
        }

        /// <summary>分类预期文件异常。</summary>
        /// <param name="operation">需要转换预期异常的文件操作。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        internal static OfflineImageDocumentResult ExecuteFileOperation(Func<OfflineImageDocumentResult> operation)
        {
            // 预期文件错误映射为稳定状态，界面无需解析异常字符串。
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

        /// <summary>检查未保存内容授权。</summary>
        /// <param name="discard">是否允许放弃未保存修改。</param>
        private void RequireReplaceAllowed(bool discard)
        {
            if(IsDirty&&!discard)throw new InvalidOperationException("存在未保存的图片文档。");
        }

        /// <summary>检查文档存在。</summary>
        private void RequireDocument()
        {
            if(Current==null)throw new InvalidOperationException("当前没有图片文档。");
        }
    }
}
