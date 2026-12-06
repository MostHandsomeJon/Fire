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
        public OfflineDocument Current=>_session.Current;
        public string FilePath=>_session.FilePath;
        public bool HasDocument=>_session.HasDocument;
        public string DraftTitle { get; private set; }=string.Empty;
        public string DraftNotes { get; private set; }=string.Empty;
        public IReadOnlyList<OfflineImageResource> DraftImages=>
            _draftImages.Session.Current?.Resources??Array.Empty<OfflineImageResource>();

        public bool HasDraft=>HasDocument&&(
            !StringComparer.Ordinal.Equals(DraftTitle,Current.Title)||
            !StringComparer.Ordinal.Equals(DraftNotes,Current.Notes)||
            !Current.Images.HasSameContent(_draftImages.Session.Current));
        public bool IsDirty=>_session.IsDirty||HasDraft;

        public OfflineImageDocumentResult TryNew(string title,bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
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

        public OfflineImageDocumentResult TryOpen(string path,bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return ResetOnSuccess(_session.TryOpen(path,discardUnsaved));
        }

        public OfflineImageDocumentResult TryImportImagePackage(string path,bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return ResetOnSuccess(_session.TryImportImagePackage(path,discardUnsaved));
        }

        public OfflineImageDocumentResult TryEditText(string title,string notes)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(title==null||notes==null)return OfflineImageDocumentResult.InvalidContent;
            DraftTitle=title;DraftNotes=notes;
            return OfflineImageDocumentResult.Success;
        }

        public ImagePreviewStatus ImportImage(string path,out ImageAssetReference asset)
        {
            asset=null;
            if(!HasDocument)return ImagePreviewStatus.NoAsset;
            return _draftImages.Import(path,out asset);
        }

        public bool RemoveImage(Guid resourceId,Guid contentVersion)=>
            HasDocument&&_draftImages.Remove(resourceId,contentVersion);

        public OfflineImageDocumentResult TryApplyDraft()
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(!TryBuildCandidate(out var candidate))return OfflineImageDocumentResult.InvalidContent;
            return ResetOnSuccess(_session.TryReplace(candidate));
        }

        public OfflineImageDocumentResult TryDiscardDraft()
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            ResetDraft();
            return OfflineImageDocumentResult.Success;
        }

        public OfflineImageDocumentResult TrySaveAs(string path,bool overwrite=false,bool allowExternalChange=false)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(!TryBuildCandidate(out var candidate))return OfflineImageDocumentResult.InvalidContent;
            return ResetOnSuccess(_session.TrySaveCandidateAs(path,candidate,overwrite,allowExternalChange));
        }

        public OfflineImageDocumentResult TrySave(bool overwrite=false,bool allowExternalChange=false)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(FilePath==null)return OfflineImageDocumentResult.SavePathRequired;
            return TrySaveAs(FilePath,overwrite,allowExternalChange);
        }

        public OfflineImageDocumentResult TryReload(bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return ResetOnSuccess(_session.TryReload(discardUnsaved));
        }

        public OfflineImageDocumentResult TryRevert(bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return ResetOnSuccess(_session.TryRevert(discardUnsaved));
        }

        public OfflineImageDocumentResult TryClose(bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return ResetOnSuccess(_session.TryClose(discardUnsaved));
        }

        public OfflineImageDocumentResult CheckExternalChange()=>_session.CheckExternalChange();

        private bool TryBuildCandidate(out OfflineDocument candidate)
        {
            candidate=null;
            try
            {
                OfflineDocument.Utf8.GetByteCount(DraftTitle);
                var info=new OfflineImageDocumentInfo(Current.DocumentId,DraftTitle);
                var images=_draftImages.Session.Current;
                candidate=new OfflineDocument(new OfflineImageResourceSet(info,images.Resources.ToList(),images.TotalBytes),DraftNotes);
                return true;
            }
            catch(ArgumentException){return false;}
        }

        private OfflineImageDocumentResult ResetOnSuccess(OfflineImageDocumentResult result)
        {
            if(result==OfflineImageDocumentResult.Success)ResetDraft();
            return result;
        }

        private void ResetDraft()
        {
            if(!HasDocument)
            {
                DraftTitle=DraftNotes=string.Empty;
                _draftImages.Session.Close(true);
                return;
            }
            DraftTitle=Current.Title;DraftNotes=Current.Notes;
            _draftImages.Session.New(Current.Images,true);
        }
    }
}
