using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using FireflyLite.Application.UI.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class OfflineDocumentEditorTests
    {
        [TestMethod]
        public void TextDraftApplyAndDiscardAreSeparateFromSavedState()
        {
            var editor=new OfflineDocumentEditor();
            Assert.AreEqual(OfflineImageDocumentResult.NoDocument,editor.TryApplyDraft());
            Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TryNew("Original"));
            var original=editor.Current;
            editor.TryEditText("Draft","notes");
            Assert.IsTrue(editor.HasDraft);
            Assert.AreSame(original,editor.Current);
            Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TryDiscardDraft());
            Assert.IsFalse(editor.HasDraft);
            editor.TryEditText("Changed","text");
            Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TryApplyDraft());
            Assert.AreEqual("Changed",editor.Current.Title);
            Assert.AreEqual("text",editor.Current.Notes);
            Assert.AreEqual(original.DocumentId,editor.Current.DocumentId);
            Assert.IsFalse(editor.HasDraft);
            Assert.IsTrue(editor.IsDirty);
        }

        [TestMethod]
        public void InvalidDraftDoesNotPublishOrLoseInput()
        {
            var editor=new OfflineDocumentEditor();editor.TryNew("Original");
            var current=editor.Current;
            editor.TryEditText("", "draft");
            Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,editor.TryApplyDraft());
            Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,editor.TrySaveAs("unused.odoc"));
            Assert.AreSame(current,editor.Current);
            Assert.AreEqual("draft",editor.DraftNotes);
            Assert.AreEqual("",editor.DraftTitle);
            editor.TryEditText("Valid",new string('a',OfflineDocument.MaxNotesBytes+1));
            Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,editor.TryApplyDraft());
            Assert.IsTrue(editor.HasDraft);
        }

        [TestMethod]
        public void ImageDraftAndTextSaveTogether()
        {
            InDirectory(dir=>
            {
                var editor=new OfflineDocumentEditor();editor.TryNew("Original");
                string png=Path.Combine(dir,"photo.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(png,ImageFormat.Png);
                Assert.AreEqual(ImagePreviewStatus.Ready,editor.ImportImage(png,out var asset));
                Assert.AreEqual(1,editor.DraftImages.Count);
                Assert.AreEqual(0,editor.Current.Images.Resources.Count);
                editor.TryEditText("Album","description");
                string path=Path.Combine(dir,"sample.odoc");
                Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TrySaveAs(path));
                Assert.IsFalse(editor.HasDraft);
                Assert.IsFalse(editor.IsDirty);
                Assert.IsTrue(editor.Current.HasSameContent(OfflineDocumentFile.Open(path)));
                Assert.AreEqual(1,editor.Current.Images.Resources.Count);
                Assert.IsTrue(editor.RemoveImage(asset.ResourceId,asset.ContentVersion));
                Assert.AreEqual(0,editor.DraftImages.Count);
                Assert.AreEqual(1,editor.Current.Images.Resources.Count);
                editor.TryDiscardDraft();
                Assert.AreEqual(1,editor.DraftImages.Count);
                Assert.IsFalse(editor.IsDirty);
            });
        }

        [TestMethod]
        public void FailedSaveAndOpenKeepDraftAndOriginalPath()
        {
            InDirectory(dir=>
            {
                var editor=new OfflineDocumentEditor();editor.TryNew("Original");
                string path=Path.Combine(dir,"sample.odoc");
                editor.TrySaveAs(path);
                var original=editor.Current;
                editor.TryEditText("Draft","text");
                Assert.AreEqual(OfflineImageDocumentResult.DestinationExists,editor.TrySave());
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,editor.TryClose());
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,editor.TryNew("Other"));
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,editor.TryOpen(path));
                Assert.AreEqual(OfflineImageDocumentResult.FileNotFound,
                    editor.TryOpen(Path.Combine(dir,"missing.odoc"),true));
                Assert.AreSame(original,editor.Current);
                Assert.AreEqual("Draft",editor.DraftTitle);
                Assert.AreEqual(path,editor.FilePath);
                Assert.IsTrue(editor.IsDirty);
                Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TrySave(true));
                Assert.IsFalse(editor.IsDirty);
                Assert.AreEqual("Draft",OfflineDocumentFile.Open(path).Title);
            });
        }

        [TestMethod]
        public void ExternalConflictPreservesDraftUntilExplicitReload()
        {
            InDirectory(dir=>
            {
                var editor=new OfflineDocumentEditor();editor.TryNew("Original");
                string path=Path.Combine(dir,"sample.odoc");
                editor.TrySaveAs(path);
                var original=editor.Current;
                editor.TryEditText("Draft","local");
                var external=new OfflineDocument(original.Images,"external");
                OfflineDocumentFile.Save(path,external,true);
                Assert.AreEqual(OfflineImageDocumentResult.ExternalChange,editor.TrySave(true));
                Assert.AreSame(original,editor.Current);
                Assert.AreEqual("local",editor.DraftNotes);
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,editor.TryReload());
                Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TryReload(true));
                Assert.AreEqual("external",editor.DraftNotes);
                Assert.IsFalse(editor.IsDirty);
            });
        }

        private static void InDirectory(Action<string> action)
        {
            string dir=Path.Combine(Path.GetTempPath(),"ordinary-document-editor-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try{action(dir);}finally{Directory.Delete(dir,true);}
        }
    }
}
