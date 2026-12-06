using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>独立普通文档编辑会话。标题、说明和普通图片先进入草稿；
    /// 不包含设备、加工、运行配置或主应用入口。单线程使用。</summary>
    public sealed class OfflineDocumentEditor
    {
        private readonly OfflineDocumentSession _session=new OfflineDocumentSession();
        private readonly OfflineImageLibrary _draftImages=new OfflineImageLibrary();
        // 正式内存快照及路径只由会话维护；草稿与磁盘状态分离。
        public OfflineDocument Current=>_session.Current;
        public string FilePath=>_session.FilePath;
        public bool HasDocument=>_session.HasDocument;
        /// <summary>尚未提交的名称。</summary>
        public string DraftTitle { get; private set; }=string.Empty;
        /// <summary>尚未提交的说明。</summary>
        public string DraftNotes { get; private set; }=string.Empty;
        public IReadOnlyList<OfflineImageResource> DraftImages=>
            _draftImages.Session.Current?.Resources??Array.Empty<OfflineImageResource>();

        // 内容级比较：相同内容的重复编辑不应制造额外脏状态。
        public bool HasDraft=>HasDocument&&(
            !StringComparer.Ordinal.Equals(DraftTitle,Current.Title)||
            !StringComparer.Ordinal.Equals(DraftNotes,Current.Notes)||
            !Current.Images.HasSameContent(_draftImages.Session.Current));
        public bool IsDirty=>_session.IsDirty||HasDraft;

        /// <summary>创建空白普通文档；未保存内容必须明确允许放弃。</summary>
        /// <param name="title">文档显示名称。</param>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryNew(string title,bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            // 1、先验证新文档元数据，再创建独立资源快照，失败不替换现有会话。
            OfflineDocument candidate;
            try
            {
                var info=new OfflineImageDocumentInfo(Guid.NewGuid(),title);
                OfflineDocument.Utf8.GetByteCount(title);
                candidate=new OfflineDocument(new OfflineImageResourceSet(info,new List<OfflineImageResource>(),0),string.Empty);
            }
            catch(ArgumentException){return OfflineImageDocumentResult.InvalidContent;}
            return ResetOnSuccess(_session.TryNew(candidate,discardUnsaved));
        }

        /// <summary>读取并校验指定文件，成功后才重置草稿。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryOpen(string path,bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return ResetOnSuccess(_session.TryOpen(path,discardUnsaved));
        }

        /// <summary>导入旧资源包，原文件不被覆盖。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryImportImagePackage(string path,bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return ResetOnSuccess(_session.TryImportImagePackage(path,discardUnsaved));
        }

        /// <summary>记录名称和说明草稿；正式校验延迟到应用或保存。</summary>
        /// <param name="title">文档显示名称。</param>
        /// <param name="notes">文档文字说明。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryEditText(string title,string notes)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(title==null||notes==null)return OfflineImageDocumentResult.InvalidContent;
            // 保留操作人尚未完成的输入（例如空名称），提交时统一验证。
            DraftTitle=title;DraftNotes=notes;
            return OfflineImageDocumentResult.Success;
        }

        /// <summary>将已验证的普通静态图片加入草稿，不改变正式文档。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="asset">资源引用；输出参数在成功时返回有效引用。</param>
        /// <returns>图片处理状态。</returns>
        public ImagePreviewStatus ImportImage(string path,out ImageAssetReference asset)
        {
            asset=null;
            if(!HasDocument)return ImagePreviewStatus.NoAsset;
            return _draftImages.Import(path,out asset);
        }

        /// <summary>按资源身份和版本从草稿移除图片，不删除外部文件。</summary>
        /// <param name="resourceId">资源的稳定身份。</param>
        /// <param name="contentVersion">资源的内容版本。</param>
        /// <returns>实际移除图片时返回 true。</returns>
        public bool RemoveImage(Guid resourceId,Guid contentVersion)=>
            HasDocument&&_draftImages.Remove(resourceId,contentVersion);

        /// <summary>验证并应用草稿到正式内存快照，不保存到磁盘。</summary>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryApplyDraft()
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            // 候选构造失败直接返回，正式快照和草稿均保持原样。
            if(!TryBuildCandidate(out var candidate))return OfflineImageDocumentResult.InvalidContent;
            return ResetOnSuccess(_session.TryReplace(candidate));
        }

        /// <summary>以正式内存快照恢复草稿，不改变已保存状态。</summary>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryDiscardDraft()
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            ResetDraft();
            return OfflineImageDocumentResult.Success;
        }

        /// <summary>验证候选快照，保存成功才发布并重置草稿。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        /// <param name="allowExternalChange">是否明确允许忽略外部文件变化检查。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TrySaveAs(string path,bool overwrite=false,bool allowExternalChange=false)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(!TryBuildCandidate(out var candidate))return OfflineImageDocumentResult.InvalidContent;
            // 写入、回读校验及发布全部成功后，才允许清除草稿状态。
            return ResetOnSuccess(_session.TrySaveCandidateAs(path,candidate,overwrite,allowExternalChange));
        }

        /// <summary>使用当前路径保存；无路径时要求另存为。</summary>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        /// <param name="allowExternalChange">是否明确允许忽略外部文件变化检查。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TrySave(bool overwrite=false,bool allowExternalChange=false)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(FilePath==null)return OfflineImageDocumentResult.SavePathRequired;
            return TrySaveAs(FilePath,overwrite,allowExternalChange);
        }

        /// <summary>显式重新读取磁盘当前文件。</summary>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryReload(bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return ResetOnSuccess(_session.TryReload(discardUnsaved));
        }

        /// <summary>恢复最后一次成功保存或打开的内存快照。</summary>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryRevert(bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return ResetOnSuccess(_session.TryRevert(discardUnsaved));
        }

        /// <summary>关闭文档及草稿；未保存内容需要确认。</summary>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryClose(bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return ResetOnSuccess(_session.TryClose(discardUnsaved));
        }

        /// <summary>检查磁盘是否发生外部变化，不修改草稿。</summary>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult CheckExternalChange()=>_session.CheckExternalChange();

        /// <summary>构造经校验的候选文档；失败时不发布任何状态。</summary>
        /// <param name="candidate">成功时返回经校验的候选文档。</param>
        /// <returns>候选有效时返回 true，否则不发布。</returns>
        private bool TryBuildCandidate(out OfflineDocument candidate)
        {
            // 1、先校验严格 UTF-8 名称及文档身份，不访问磁盘。
            candidate=null;
            try
            {
                OfflineDocument.Utf8.GetByteCount(DraftTitle);
                var info=new OfflineImageDocumentInfo(Current.DocumentId,DraftTitle);
                // 2、复用不可变资源字节，只创建新的资源清单和文档元数据。
                var images=_draftImages.Session.Current;
                candidate=new OfflineDocument(new OfflineImageResourceSet(info,images.Resources.ToList(),images.TotalBytes),DraftNotes);
                return true;
            }
            catch(ArgumentException){return false;}
        }

        /// <summary>只在会话操作成功时重新建立草稿。</summary>
        /// <param name="result">文件或会话操作结果。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        private OfflineImageDocumentResult ResetOnSuccess(OfflineImageDocumentResult result)
        {
            // 失败必须保留草稿，包括文件冲突、路径错误和校验失败。
            if(result==OfflineImageDocumentResult.Success)ResetDraft();
            return result;
        }

        /// <summary>用正式快照重置草稿；无文档时清除全部编辑状态。</summary>
        private void ResetDraft()
        {
            // 1、关闭后清空文本和草稿资源会话，避免遗留前一个文档的图片。
            if(!HasDocument)
            {
                DraftTitle=DraftNotes=string.Empty;
                _draftImages.Session.Close(true);
                return;
            }
            // 2、存在文档时统一以正式内存快照作为新的草稿基线。
            DraftTitle=Current.Title;DraftNotes=Current.Notes;
            _draftImages.Session.New(Current.Images,true);
        }
    }
}
