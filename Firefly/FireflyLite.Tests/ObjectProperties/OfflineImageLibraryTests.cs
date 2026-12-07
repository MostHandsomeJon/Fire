using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading;
using System.Runtime.ExceptionServices;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class OfflineImageLibraryTests
    {
        [TestMethod]
        public void RenameAndRemovePreserveDocumentIdentityAndCleanState()
        {
            var library=new OfflineImageLibrary();
            library.New("a");
            var id=library.Session.Current.Info.DocumentId;
            Assert.IsFalse(library.Rename("a"));
            Assert.IsTrue(library.Rename("b"));
            Assert.AreEqual(id,library.Session.Current.Info.DocumentId);
            Assert.IsFalse(library.Remove(Guid.NewGuid(),Guid.NewGuid()));
            Assert.AreEqual(0L,library.Session.Current.TotalBytes);
        }

        [TestMethod]
        public void ImportAndRemoveOrdinaryPngRoundTrip()
        {
            var dir=Path.Combine(Path.GetTempPath(),"image-library-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string png=Path.Combine(dir,"sample.png");
                using(var bitmap=new Bitmap(2,2))bitmap.Save(png,ImageFormat.Png);
                var library=new OfflineImageLibrary();
                library.New("test");
                string package=Path.Combine(dir,"sample.fimg");
                library.Session.SaveAs(package);
                Assert.AreEqual(ImagePreviewStatus.Ready,library.Import(png,out var asset));
                Assert.IsNotNull(asset);
                Assert.IsTrue(library.Session.IsDirty);
                Assert.AreEqual(1,library.Session.Current.Resources.Count);
                Assert.IsTrue(library.Remove(asset.ResourceId,asset.ContentVersion));
                Assert.IsFalse(library.Session.IsDirty);
                Assert.IsTrue(library.Import(png,out asset)==ImagePreviewStatus.Ready);
                library.Session.Save(true);
                var opened=OfflineImagePackageFile.Open(package);
                Assert.IsTrue(opened.HasSameContent(library.Session.Current));
            }
            finally{Directory.Delete(dir,true);}
        }

        [TestMethod]
        public void BatchSkipsByteDuplicatesAndKeepsSuccessfulFiles()
        {
            var dir=Path.Combine(Path.GetTempPath(),"image-batch-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string a=Path.Combine(dir,"alpha.png"),b=Path.Combine(dir,"renamed.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(a,ImageFormat.Png);
                File.Copy(a,b);
                var library=new OfflineImageLibrary();library.New("batch");
                var results=library.ImportBatch(new[]{a,Path.Combine(dir,"missing.png"),b});
                Assert.AreEqual(3,results.Count);
                Assert.AreEqual(ImagePreviewStatus.Ready,results[0].Status);
                Assert.AreNotEqual(ImagePreviewStatus.Ready,results[1].Status);
                Assert.IsTrue(results[2].IsDuplicate);
                Assert.AreEqual(results[0].Asset.ResourceId,results[2].Asset.ResourceId);
                Assert.AreEqual(1,library.Session.Current.Resources.Count);
                var snapshot=library.Session.Current;
                Assert.IsTrue(library.ImportBatch(new[]{b})[0].IsDuplicate);
                Assert.AreSame(snapshot,library.Session.Current);
                Assert.AreEqual(1,library.Search("ALPHA").Count);
                Assert.AreEqual(1,library.Search("png").Count);
                Assert.AreEqual(1,library.Search(snapshot.Resources[0].Sha256.Substring(0,8)).Count);
                Assert.AreEqual(0,library.Search("renamed").Count);
                Assert.AreSame(snapshot,library.Session.Current);
                Assert.IsFalse(library.ImportBatch(new[]{b},false)[0].IsDuplicate);
                Assert.AreEqual(2,library.Session.Current.Resources.Count);
            }
            finally{Directory.Delete(dir,true);}
        }

        [TestMethod]
        public void RemoveBatchAffectsOnlyExplicitReferencesAndRecountsBytes()
        {
            var dir=Path.Combine(Path.GetTempPath(),"image-remove-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string a=Path.Combine(dir,"a.png"),b=Path.Combine(dir,"b.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(a,ImageFormat.Png);
                File.Copy(a,b);
                var library=new OfflineImageLibrary();library.New("batch");
                var results=library.ImportBatch(new[]{a,b},false);
                Assert.AreEqual(2,library.Session.Current.Resources.Count);
                long bytes=library.Session.Current.TotalBytes;
                var first=results[0].Asset;
                Assert.AreEqual(1,library.RemoveBatch(new[]{first,first,null}));
                Assert.AreEqual(bytes/2,library.Session.Current.TotalBytes);
                Assert.AreEqual(results[1].Asset.ResourceId,library.Session.Current.Resources[0].Reference.ResourceId);
                var unchanged=library.Session.Current;
                Assert.AreEqual(0,library.RemoveBatch(new[]{first}));
                Assert.AreSame(unchanged,library.Session.Current);
            }
            finally{Directory.Delete(dir,true);}
        }

        [TestMethod]
        public void OversizedBatchIsRejectedBeforeAnyImport()
        {
            var library=new OfflineImageLibrary();library.New("limit");
            var snapshot=library.Session.Current;
            Assert.ThrowsException<ArgumentException>(()=>
                library.ImportBatch(Enumerable.Repeat("sample.png",OfflineImageLibrary.MaxBatchFiles+1)));
            Assert.AreSame(snapshot,library.Session.Current);
            Assert.AreEqual(0,library.ImportBatch(new string[0]).Count);
            Assert.AreSame(snapshot,library.Session.Current);
        }

        [TestMethod]
        public void SteppedBatchCancellationPreservesSuccessfulItems()
        {
            var dir=Path.Combine(Path.GetTempPath(),"image-step-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string path=Path.Combine(dir,"a.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(path,ImageFormat.Png);
                var library=new OfflineImageLibrary();library.New("step");
                library.Session.SaveAs(Path.Combine(dir,"saved.fimg"));
                var batch=library.BeginImportBatch(new[]{path,path},false);
                Assert.AreEqual(2,batch.Total);
                Assert.AreEqual(0,batch.Processed);
                Assert.IsFalse(library.Session.IsDirty);
                Assert.IsTrue(batch.Step());
                Assert.AreEqual(ImagePreviewStatus.Ready,batch.Results[0].Status);
                var snapshot=library.Session.Current;
                batch.Cancel();
                Assert.IsTrue(batch.IsCancelled);
                Assert.IsTrue(batch.IsFinished);
                Assert.IsFalse(batch.Step());
                Assert.AreEqual(1,batch.Processed);
                Assert.AreSame(snapshot,library.Session.Current);
                Assert.AreEqual(1,snapshot.Resources.Count);
                Assert.IsTrue(library.Session.IsDirty);
            }
            finally{Directory.Delete(dir,true);}
        }

        [TestMethod]
        public void SteppedBatchStopsAfterExternalSnapshotChange()
        {
            var library=new OfflineImageLibrary();library.New("first");
            var batch=library.BeginImportBatch(new[]{"missing.png","missing.png"});
            Assert.IsTrue(batch.Step());
            library.New("second",true);
            var snapshot=library.Session.Current;
            Assert.IsFalse(batch.Step());
            Assert.IsTrue(batch.IsStale);
            Assert.IsTrue(batch.IsFinished);
            Assert.AreEqual(1,batch.Processed);
            Assert.AreSame(snapshot,library.Session.Current);
        }

        [TestMethod]
        public void EmptyAndCancelledBeforeStartDoNotModifyDocument()
        {
            var library=new OfflineImageLibrary();library.New("empty");
            var snapshot=library.Session.Current;
            var empty=library.BeginImportBatch(new string[0]);
            Assert.IsTrue(empty.IsFinished);
            empty.Cancel();
            Assert.IsFalse(empty.IsCancelled);
            var cancelled=library.BeginImportBatch(new[]{"missing.png"});
            cancelled.Cancel();
            Assert.IsFalse(cancelled.Step());
            Assert.AreEqual(0,cancelled.Processed);
            Assert.AreSame(snapshot,library.Session.Current);
        }

        [TestMethod]
        public void SearchSortIsNumericStableAndDoesNotModifySavedSnapshot()
        {
            var dir=Path.Combine(Path.GetTempPath(),"image-sort-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var library=new OfflineImageLibrary();
                using(var store=new ImageAssetStore())
                {
                    var a=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"z.png",ImageAssetFormat.Png);
                    var b=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"A.png",ImageAssetFormat.Png);
                    var c=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"a.png",ImageAssetFormat.Png);
                    store.Register(a,new byte[10]);store.Register(b,new byte[2]);store.Register(c,new byte[2]);
                    var snapshot=OfflineImageResourceSet.Capture(new OfflineImageDocumentInfo(Guid.NewGuid(),"sort"),
                        new[]{a,b,c},store);
                    library.Session.New(snapshot);
                    library.Session.SaveAs(Path.Combine(dir,"sorted.fimg"));
                    var byName=library.Search("png",OfflineImageSort.Name,false);
                    Assert.AreEqual("z.png",byName[2].Reference.FileName);
                    CollectionAssert.AreEqual(snapshot.Resources.Where(r=>r.Reference.ResourceId!=a.ResourceId)
                        .Select(r=>r.EntryName).ToArray(),byName.Take(2).Select(r=>r.EntryName).ToArray());
                    CollectionAssert.AreEqual(new[]{2,2,10},library.Search("",OfflineImageSort.ByteLength,false)
                        .Select(r=>r.ByteLength).ToArray());
                    CollectionAssert.AreEqual(new[]{10,2,2},library.Search("",OfflineImageSort.ByteLength,true)
                        .Select(r=>r.ByteLength).ToArray());
                    Assert.AreEqual(1,library.Search("Z.PNG",OfflineImageSort.Format,true).Count);
                    Assert.AreSame(snapshot,library.Session.Current);
                    Assert.IsFalse(library.Session.IsDirty);
                    Assert.ThrowsException<ArgumentOutOfRangeException>(()=>library.Search("",(OfflineImageSort)99,false));
                }
            }
            finally{Directory.Delete(dir,true);}
        }

        [TestMethod]
        public void LibraryWindowBlocksMutationDuringBatchAndRetainsTitleDraftOnCancel()
        {
            Exception error=null;
            var thread=new Thread(()=>
            {
                try
                {
                    using(var form=new OfflineImageLibraryForm())
                    {
                        var library=Field<OfflineImageLibrary>(form,"_library");
                        library.New("original");
                        Invoke(form,"RefreshView","test",false,null);
                        var title=Field<TextBox>(form,"_title");
                        title.Text="draft";
                        Invoke(form,"StartImport",new object[]{new[]{"missing.png"}});
                        Assert.IsFalse(Field<Button>(form,"_save").Enabled);
                        Assert.IsFalse(Field<Button>(form,"_new").Enabled);
                        Assert.IsTrue(Field<System.Windows.Forms.Timer>(form,"_importTimer").Enabled);
                        var batch=Field<OfflineImageImportBatch>(form,"_batch");
                        Assert.AreEqual(0,batch.Processed);
                        Invoke(form,"CancelImport");
                        Assert.IsTrue(batch.IsCancelled);
                        Assert.IsNull(Field<OfflineImageImportBatch>(form,"_batch"));
                        Assert.IsFalse(Field<System.Windows.Forms.Timer>(form,"_importTimer").Enabled);
                        Assert.IsTrue(Field<Button>(form,"_save").Enabled);
                        Assert.AreEqual("draft",title.Text);
                        Assert.AreEqual("original",library.Session.Current.Info.Title);
                        Assert.AreEqual(0,library.Session.Current.Resources.Count);
                    }
                }
                catch(Exception ex){error=ex;}
            });
            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground=true;
            thread.Start();
            Assert.IsTrue(thread.Join(10000),"窗口测试未结束。");
            if(error!=null)ExceptionDispatchInfo.Capture(error).Throw();
        }

        private static T Field<T>(object owner,string name)=>(T)owner.GetType()
            .GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(owner);

        private static void Invoke(object owner,string name,params object[] args)=>
            owner.GetType().GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(owner,args);

        [TestMethod]
        public void SaveWithTitlePublishesCandidateOnlyAfterSuccessfulWrite()
        {
            var dir=Path.Combine(Path.GetTempPath(),"image-title-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                var library=new OfflineImageLibrary();library.New("original");
                string path=Path.Combine(dir,"sample.fimg");
                Assert.AreEqual(OfflineImageDocumentResult.Success,library.TrySaveAs(path,"original"));
                var original=library.Session.Current;
                Assert.AreEqual(OfflineImageDocumentResult.DestinationExists,library.TrySaveAs(path,"draft"));
                Assert.AreEqual(OfflineImageDocumentResult.DirectoryNotFound,
                    library.TrySaveAs(Path.Combine(dir,"missing","sample.fimg"),"draft"));
                Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,library.TrySaveAs(path,"",true));
                Assert.AreSame(original,library.Session.Current);
                Assert.AreEqual(path,library.Session.FilePath);
                Assert.IsFalse(library.Session.IsDirty);
                Assert.AreEqual("original",OfflineImagePackageFile.Open(path).Info.Title);
                Assert.AreEqual(OfflineImageDocumentResult.Success,library.TrySaveAs(path,"draft",true));
                Assert.AreEqual("draft",library.Session.Current.Info.Title);
                Assert.AreEqual(original.Info.DocumentId,library.Session.Current.Info.DocumentId);
                Assert.IsFalse(library.Session.IsDirty);
                Assert.AreEqual("draft",OfflineImagePackageFile.Open(path).Info.Title);
            }
            finally{Directory.Delete(dir,true);}
        }

        [TestMethod]
        public void RejectedImportDoesNotReplaceSnapshot()
        {
            var library=new OfflineImageLibrary();
            Assert.AreEqual(ImagePreviewStatus.NoAsset,library.Import("sample.png",out var asset));
            library.New("test");
            var current=library.Session.Current;
            Assert.AreEqual(ImagePreviewStatus.AdapterUnavailable,library.Import("sample.svg",out asset));
            Assert.AreSame(current,library.Session.Current);
            Assert.IsNull(asset);
        }
    }
}
