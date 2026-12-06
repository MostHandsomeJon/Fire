using System;
using System.IO;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class OfflineImageDocumentSessionTests
    {
        private static OfflineImageResourceSet Sample(Guid id,string title)
        {
            using(var store=new ImageAssetStore())
                return OfflineImageResourceSet.Capture(new OfflineImageDocumentInfo(id,title),
                    new ImageAssetReference[0],store);
        }

        private static void InDirectory(Action<string> action)
        {
            var dir=Path.Combine(Path.GetTempPath(),"offline-session-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try{action(dir);}
            finally{Directory.Delete(dir,true);}
        }

        [TestMethod]
        public void NewAndCloseRequireExplicitDiscard()
        {
            var session=new OfflineImageDocumentSession();
            Assert.IsFalse(session.IsDirty);
            var a=Sample(Guid.NewGuid(),"a");var b=Sample(Guid.NewGuid(),"b");
            session.New(a);
            Assert.IsTrue(session.IsDirty);
            Assert.ThrowsException<InvalidOperationException>(()=>session.New(b));
            Assert.ThrowsException<InvalidOperationException>(()=>session.Close());
            Assert.AreSame(a,session.Current);
            session.New(b,true);
            session.Close(true);
            Assert.IsNull(session.Current);
            Assert.IsFalse(session.IsDirty);
        }

        [TestMethod]
        public void SaveAsAndReplaceSnapshotTrackSavedState()
        {
            InDirectory(dir=>
            {
                var session=new OfflineImageDocumentSession();
                var id=Guid.NewGuid();
                session.New(Sample(id,"initial"));
                Assert.ThrowsException<InvalidOperationException>(()=>session.Save());
                string a=Path.Combine(dir,"a.fimg"),b=Path.Combine(dir,"b.fimg");
                session.SaveAs(a);
                Assert.IsFalse(session.IsDirty);
                var changed=Sample(id,"changed");
                session.ReplaceSnapshot(changed);
                Assert.IsTrue(session.IsDirty);
                Assert.ThrowsException<IOException>(()=>session.Save());
                Assert.IsTrue(session.IsDirty);
                session.SaveAs(b);
                Assert.AreEqual(b,session.FilePath);
                Assert.IsFalse(session.IsDirty);
                Assert.AreEqual("initial",OfflineImagePackageFile.Open(a).Info.Title);
                Assert.AreEqual("changed",OfflineImagePackageFile.Open(b).Info.Title);
            });
        }

        [TestMethod]
        public void FailedOpenAndSavePreserveState()
        {
            InDirectory(dir=>
            {
                var session=new OfflineImageDocumentSession();
                var id=Guid.NewGuid();
                session.New(Sample(id,"a"));
                string path=Path.Combine(dir,"a.fimg");
                session.SaveAs(path);
                var changed=Sample(id,"changed");
                session.ReplaceSnapshot(changed);
                string broken=Path.Combine(dir,"broken.fimg");
                File.WriteAllBytes(broken,new byte[]{1});
                Assert.ThrowsException<InvalidOperationException>(()=>session.Open(broken));
                Assert.ThrowsException<EndOfStreamException>(()=>session.Open(broken,true));
                Assert.ThrowsException<DirectoryNotFoundException>(()=>
                    session.SaveAs(Path.Combine(dir,"missing","x.fimg")));
                Assert.AreEqual(path,session.FilePath);
                Assert.AreSame(changed,session.Current);
                Assert.IsTrue(session.IsDirty);
                session.Open(path,true);
                Assert.AreEqual("a",session.Current.Info.Title);
                Assert.IsFalse(session.IsDirty);
            });
        }

        [TestMethod]
        public void EquivalentSnapshotAndRevertedContentAreClean()
        {
            InDirectory(dir=>
            {
                var session=new OfflineImageDocumentSession();
                var id=Guid.NewGuid();
                session.New(Sample(id,"original"));
                session.SaveAs(Path.Combine(dir,"original.fimg"));
                var equivalent=Sample(id,"original");
                session.ReplaceSnapshot(equivalent);
                Assert.AreSame(equivalent,session.Current);
                Assert.IsFalse(session.IsDirty);
                session.ReplaceSnapshot(Sample(id,"modified"));
                Assert.IsTrue(session.IsDirty);
                session.ReplaceSnapshot(Sample(id,"original"));
                Assert.IsFalse(session.IsDirty);
                session.Close();
                Assert.IsNull(session.Current);
            });
        }

        [TestMethod]
        public void FileResultClassifiesExpectedFailuresWithoutChangingSession()
        {
            InDirectory(dir=>
            {
                var session=new OfflineImageDocumentSession();
                Assert.AreEqual(OfflineImageDocumentResult.NoDocument,session.TrySave());
                var original=Sample(Guid.NewGuid(),"original");
                session.New(original);
                Assert.AreEqual(OfflineImageDocumentResult.SavePathRequired,session.TrySave());
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,session.TryOpen("missing.fimg"));
                Assert.AreEqual(OfflineImageDocumentResult.InvalidPath,session.TrySaveAs(""));
                string missing=Path.Combine(dir,"missing.fimg");
                Assert.AreEqual(OfflineImageDocumentResult.FileNotFound,session.TryOpen(missing,true));
                string broken=Path.Combine(dir,"broken.fimg");
                File.WriteAllBytes(broken,new byte[]{1});
                Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,session.TryOpen(broken,true));
                Assert.AreEqual(OfflineImageDocumentResult.DirectoryNotFound,
                    session.TrySaveAs(Path.Combine(dir,"absent","a.fimg")));
                Assert.AreSame(original,session.Current);
                Assert.IsNull(session.FilePath);
                Assert.IsTrue(session.IsDirty);
            });
        }

        [TestMethod]
        public void FileResultRequiresExplicitOverwriteAndSupportsRepeatSave()
        {
            InDirectory(dir=>
            {
                var session=new OfflineImageDocumentSession();var id=Guid.NewGuid();
                session.New(Sample(id,"first"));
                string path=Path.Combine(dir,"a.fimg");
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TrySaveAs(path));
                session.ReplaceSnapshot(Sample(id,"second"));
                Assert.AreEqual(OfflineImageDocumentResult.DestinationExists,session.TrySave());
                Assert.IsTrue(session.IsDirty);
                Assert.AreEqual("first",OfflineImagePackageFile.Open(path).Info.Title);
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TrySave(true));
                Assert.IsFalse(session.IsDirty);
                Assert.AreEqual("second",OfflineImagePackageFile.Open(path).Info.Title);
                session.Close();
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TryOpen(path));
                Assert.IsFalse(session.IsDirty);
            });
        }

        [TestMethod]
        public void RejectsSnapshotFromAnotherDocument()
        {
            var session=new OfflineImageDocumentSession();
            var a=Sample(Guid.NewGuid(),"a");session.New(a);
            Assert.ThrowsException<ArgumentException>(()=>session.ReplaceSnapshot(Sample(Guid.NewGuid(),"b")));
            Assert.AreSame(a,session.Current);
        }
    }
}
