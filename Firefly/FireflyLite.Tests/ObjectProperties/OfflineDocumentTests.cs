using System;
using System.IO;
using System.Linq;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class OfflineDocumentTests
    {
        private static OfflineDocument Sample(string notes)
        {
            using(var store=new ImageAssetStore())
            {
                var reference=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"sample.png",ImageAssetFormat.Png);
                store.Register(reference,new byte[]{1,2,3});
                return new OfflineDocument(OfflineImageResourceSet.Capture(
                    new OfflineImageDocumentInfo(Guid.NewGuid(),"普通文档"),new[]{reference},store),notes);
            }
        }
        private static byte[] Encode(OfflineDocument document)
        {
            using(var stream=new MemoryStream())
            {
                OfflineDocumentCodec.Write(stream,document);
                Assert.IsTrue(stream.CanWrite);
                return stream.ToArray();
            }
        }
        [TestMethod]
        public void DocumentRoundTripPreservesNotesAndResources()
        {
            var document=Sample("第一行\nSecond line");
            using(var stream=new MemoryStream(Encode(document)))
            {
                var restored=OfflineDocumentCodec.Read(stream);
                Assert.IsTrue(stream.CanRead);
                Assert.IsTrue(document.HasSameContent(restored));
                CollectionAssert.AreEqual(Encode(document),Encode(restored));
            }
        }
        [TestMethod]
        public void CorruptEnvelopeAndUnexpectedTailAreRejected()
        {
            var bytes=Encode(Sample("notes"));
            var changed=(byte[])bytes.Clone();changed[changed.Length-1]^=1;
            using(var stream=new MemoryStream(changed))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineDocumentCodec.Read(stream));
            changed=(byte[])bytes.Clone();changed[8]=99;
            using(var stream=new MemoryStream(changed))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineDocumentCodec.Read(stream));
            using(var stream=new MemoryStream(bytes.Concat(new byte[]{0}).ToArray()))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineDocumentCodec.Read(stream));
            using(var stream=new MemoryStream(bytes.Take(bytes.Length-1).ToArray()))
                Assert.ThrowsException<EndOfStreamException>(()=>OfflineDocumentCodec.Read(stream));
        }
        [TestMethod]
        public void NotesAndDeclaredPayloadAreBounded()
        {
            var sample=Sample(string.Empty);
            Assert.ThrowsException<ArgumentException>(()=>new OfflineDocument(sample.Images,
                new string('a',OfflineDocument.MaxNotesBytes+1)));
            var bytes=Encode(sample);
            Array.Copy(BitConverter.GetBytes(int.MaxValue),0,bytes,12,4);
            using(var stream=new MemoryStream(bytes))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineDocumentCodec.Read(stream));
        }
        [TestMethod]
        public void FileSaveRequiresExplicitReplacementAndRoundTrips()
        {
            string dir=Path.Combine(Path.GetTempPath(),"offline-doc-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try
            {
                string path=Path.Combine(dir,"sample.odoc");
                var first=Sample("first");var second=new OfflineDocument(first.Images,"second");
                OfflineDocumentFile.Save(path,first);
                Assert.ThrowsException<IOException>(()=>OfflineDocumentFile.Save(path,second));
                Assert.IsTrue(first.HasSameContent(OfflineDocumentFile.Open(path)));
                OfflineDocumentFile.Save(path,second,true);
                Assert.IsTrue(second.HasSameContent(OfflineDocumentFile.Open(path)));
                Assert.AreEqual(1,Directory.GetFiles(dir).Length);
            }
            finally{Directory.Delete(dir,true);}
        }

        [TestMethod]
        public void DocumentSessionNewCloseAndIdentityGuards()
        {
            var session=new OfflineDocumentSession();
            Assert.AreEqual(OfflineImageDocumentResult.NoDocument,session.TrySave());
            Assert.AreEqual(OfflineImageDocumentResult.NoDocument,session.TryReplace(Sample("other")));
            Assert.AreEqual(OfflineImageDocumentResult.NoDocument,session.TryRevert());
            var original=Sample("original");
            Assert.AreEqual(OfflineImageDocumentResult.Success,session.TryNew(original));
            Assert.IsTrue(session.HasDocument);
            Assert.IsTrue(session.IsDirty);
            Assert.IsFalse(session.HasSavedSnapshot);
            Assert.AreEqual(OfflineImageDocumentResult.SavePathRequired,session.TrySave());
            Assert.AreEqual(OfflineImageDocumentResult.SavePathRequired,session.TryRevert(true));
            Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,session.TryNew(Sample("other")));
            Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,session.TryReplace(Sample("other")));
            Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,session.TryClose());
            Assert.AreSame(original,session.Current);
            Assert.AreEqual(OfflineImageDocumentResult.Success,session.TryClose(true));
            Assert.IsFalse(session.HasDocument);
            Assert.IsFalse(session.IsDirty);
            Assert.IsNull(session.FilePath);
        }

        [TestMethod]
        public void DocumentSessionSaveRevertAndEquivalentContent()
        {
            InDirectory(dir=>
            {
                var session=new OfflineDocumentSession();
                var original=Sample("saved");
                session.TryNew(original);
                string path=Path.Combine(dir,"original.odoc");
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TrySaveAs(path));
                Assert.IsFalse(session.IsDirty);
                Assert.IsTrue(session.HasSavedSnapshot);
                var equivalent=new OfflineDocument(original.Images,"saved");
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TryReplace(equivalent));
                Assert.IsFalse(session.IsDirty);
                Assert.AreSame(original,session.Current);
                var modified=new OfflineDocument(original.Images,"changed");
                session.TryReplace(modified);
                Assert.IsTrue(session.IsDirty);
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,session.TryRevert());
                Assert.AreSame(modified,session.Current);
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TryRevert(true));
                Assert.AreSame(original,session.Current);
                Assert.IsFalse(session.IsDirty);
                Assert.IsTrue(original.HasSameContent(OfflineDocumentFile.Open(path)));
            });
        }

        [TestMethod]
        public void DocumentSessionFailedOpenPreservesDirtyDocumentAndPath()
        {
            InDirectory(dir=>
            {
                var session=new OfflineDocumentSession();var original=Sample("saved");
                session.TryNew(original);
                string path=Path.Combine(dir,"original.odoc");
                session.TrySaveAs(path);
                var changed=new OfflineDocument(original.Images,"changed");
                session.TryReplace(changed);
                string corrupt=Path.Combine(dir,"corrupt.odoc");
                File.WriteAllBytes(corrupt,new byte[]{1,2,3});
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,session.TryOpen(corrupt));
                Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,session.TryOpen(corrupt,true));
                Assert.AreEqual(OfflineImageDocumentResult.FileNotFound,
                    session.TryOpen(Path.Combine(dir,"missing.odoc"),true));
                Assert.AreSame(changed,session.Current);
                Assert.AreEqual(path,session.FilePath);
                Assert.IsTrue(session.IsDirty);
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TryOpen(path,true));
                Assert.IsTrue(original.HasSameContent(session.Current));
                Assert.IsFalse(session.IsDirty);
            });
        }

        [TestMethod]
        public void DocumentSessionCandidateSavePublishesOnlyAfterSuccess()
        {
            InDirectory(dir=>
            {
                var session=new OfflineDocumentSession();var original=Sample("saved");
                session.TryNew(original);
                string path=Path.Combine(dir,"original.odoc");
                session.TrySaveAs(path);
                var candidate=new OfflineDocument(original.Images,"new notes");
                Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,
                    session.TrySaveCandidateAs(path,Sample("wrong identity"),true));
                Assert.AreEqual(OfflineImageDocumentResult.DestinationExists,
                    session.TrySaveCandidateAs(path,candidate));
                Assert.AreEqual(OfflineImageDocumentResult.DirectoryNotFound,
                    session.TrySaveCandidateAs(Path.Combine(dir,"missing","a.odoc"),candidate));
                Assert.AreSame(original,session.Current);
                Assert.AreEqual(path,session.FilePath);
                Assert.IsFalse(session.IsDirty);
                Assert.IsTrue(original.HasSameContent(OfflineDocumentFile.Open(path)));
                Assert.AreEqual(OfflineImageDocumentResult.Success,
                    session.TrySaveCandidateAs(path,candidate,true));
                Assert.AreSame(candidate,session.Current);
                Assert.IsFalse(session.IsDirty);
                Assert.IsTrue(candidate.HasSameContent(OfflineDocumentFile.Open(path)));
            });
        }

        [TestMethod]
        public void DocumentSessionSaveAsAndExplicitOverwritePreserveOriginal()
        {
            InDirectory(dir=>
            {
                var session=new OfflineDocumentSession();var original=Sample("original");
                session.TryNew(original);
                string first=Path.Combine(dir,"first.odoc"),second=Path.Combine(dir,"second.odoc");
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TrySaveAs(first));
                var changed=new OfflineDocument(original.Images,"changed");
                session.TryReplace(changed);
                Assert.AreEqual(OfflineImageDocumentResult.DestinationExists,session.TrySave());
                Assert.IsTrue(session.IsDirty);
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TrySaveAs(second));
                Assert.AreEqual(second,session.FilePath);
                Assert.IsFalse(session.IsDirty);
                Assert.IsTrue(original.HasSameContent(OfflineDocumentFile.Open(first)));
                Assert.IsTrue(changed.HasSameContent(OfflineDocumentFile.Open(second)));
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TryClose());
                Assert.IsFalse(session.HasSavedSnapshot);
            });
        }


        [TestMethod]
        public void LegacyImagePackageImportRequiresSeparateSaveAndPreservesOriginal()
        {
            InDirectory(dir=>
            {
                var original=Sample("original notes");
                string legacy=Path.Combine(dir,"old.fimg");
                OfflineImagePackageFile.Save(legacy,original.Images);
                var bytes=File.ReadAllBytes(legacy);
                var session=new OfflineDocumentSession();
                Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,session.TryOpen(legacy));
                Assert.IsFalse(session.HasDocument);
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TryImportImagePackage(legacy));
                Assert.AreEqual(original.DocumentId,session.Current.DocumentId);
                Assert.AreEqual(original.Title,session.Current.Title);
                Assert.AreEqual(string.Empty,session.Current.Notes);
                Assert.IsTrue(original.Images.HasSameContent(session.Current.Images));
                Assert.IsTrue(session.IsDirty);
                Assert.IsNull(session.FilePath);
                Assert.AreEqual(OfflineImageDocumentResult.SavePathRequired,session.TrySave());
                Assert.AreEqual(OfflineImageDocumentResult.DestinationExists,session.TrySaveAs(legacy));
                string output=Path.Combine(dir,"converted.odoc");
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TrySaveAs(output));
                CollectionAssert.AreEqual(bytes,File.ReadAllBytes(legacy));
                Assert.IsTrue(session.Current.HasSameContent(OfflineDocumentFile.Open(output)));
            });
        }

        [TestMethod]
        public void FailedLegacyImportDoesNotDiscardCurrentDocument()
        {
            InDirectory(dir=>
            {
                var original=Sample("draft");
                var session=new OfflineDocumentSession();session.TryNew(original);
                string corrupt=Path.Combine(dir,"bad.fimg");
                File.WriteAllBytes(corrupt,new byte[]{1,2,3});
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,session.TryImportImagePackage(corrupt));
                Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,session.TryImportImagePackage(corrupt,true));
                Assert.AreSame(original,session.Current);
                Assert.IsTrue(session.IsDirty);
                Assert.IsNull(session.FilePath);
            });
        }

        [TestMethod]
        public void ReloadAndRevertHaveDifferentDiskSemantics()
        {
            InDirectory(dir=>
            {
                var original=Sample("saved");
                var session=new OfflineDocumentSession();
                Assert.AreEqual(OfflineImageDocumentResult.NoDocument,session.TryReload());
                session.TryNew(original);
                Assert.AreEqual(OfflineImageDocumentResult.SavePathRequired,session.TryReload());
                string path=Path.Combine(dir,"sample.odoc");
                session.TrySaveAs(path);
                var changed=new OfflineDocument(original.Images,"external");
                OfflineDocumentFile.Save(path,changed,true);
                session.TryReplace(new OfflineDocument(original.Images,"draft"));
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,session.TryReload());
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TryRevert(true));
                Assert.AreSame(original,session.Current);
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TryReload());
                Assert.IsTrue(changed.HasSameContent(session.Current));
                Assert.IsFalse(session.IsDirty);
                var snapshot=session.Current;
                File.WriteAllBytes(path,new byte[]{1,2,3});
                Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,session.TryReload());
                Assert.AreSame(snapshot,session.Current);
                Assert.AreEqual(path,session.FilePath);
                Assert.IsFalse(session.IsDirty);
            });
        }


        [TestMethod]
        public void ExternalChangeBlocksSaveUntilExplicitlyAllowed()
        {
            InDirectory(dir=>
            {
                var session=new OfflineDocumentSession();var original=Sample("original");
                session.TryNew(original);
                string path=Path.Combine(dir,"sample.odoc");
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TrySaveAs(path));
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.CheckExternalChange());
                var draft=new OfflineDocument(original.Images,"draft");
                session.TryReplace(draft);
                var external=new OfflineDocument(original.Images,"external");
                OfflineDocumentFile.Save(path,external,true);
                Assert.AreEqual(OfflineImageDocumentResult.ExternalChange,session.CheckExternalChange());
                Assert.AreEqual(OfflineImageDocumentResult.ExternalChange,session.TrySave(true));
                Assert.AreSame(draft,session.Current);
                Assert.IsTrue(session.IsDirty);
                Assert.AreEqual(path,session.FilePath);
                Assert.IsTrue(external.HasSameContent(OfflineDocumentFile.Open(path)));
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TrySave(true,true));
                Assert.IsFalse(session.IsDirty);
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.CheckExternalChange());
                Assert.IsTrue(draft.HasSameContent(OfflineDocumentFile.Open(path)));
            });
        }

        [TestMethod]
        public void MissingOrCorruptTrackedFileDoesNotGetSilentlyRecreated()
        {
            InDirectory(dir=>
            {
                var session=new OfflineDocumentSession();var original=Sample("original");
                Assert.AreEqual(OfflineImageDocumentResult.NoDocument,session.CheckExternalChange());
                session.TryNew(original);
                Assert.AreEqual(OfflineImageDocumentResult.SavePathRequired,session.CheckExternalChange());
                string path=Path.Combine(dir,"sample.odoc");
                session.TrySaveAs(path);
                File.Delete(path);
                Assert.AreEqual(OfflineImageDocumentResult.ExternalChange,session.TrySave());
                Assert.IsFalse(File.Exists(path));
                File.WriteAllBytes(path,new byte[]{1,2,3});
                Assert.AreEqual(OfflineImageDocumentResult.ExternalChange,session.TrySave(true));
                CollectionAssert.AreEqual(new byte[]{1,2,3},File.ReadAllBytes(path));
                Assert.AreSame(original,session.Current);
                Assert.IsFalse(session.IsDirty);
                string other=Path.Combine(dir,"recovery.odoc");
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TrySaveAs(other));
                CollectionAssert.AreEqual(new byte[]{1,2,3},File.ReadAllBytes(path));
                Assert.IsTrue(original.HasSameContent(OfflineDocumentFile.Open(other)));
            });
        }


        [TestMethod]
        public void EquivalentExternalRewriteDoesNotConflict()
        {
            InDirectory(dir=>
            {
                var session=new OfflineDocumentSession();var original=Sample("original");
                session.TryNew(original);
                string path=Path.Combine(dir,"sample.odoc");
                session.TrySaveAs(path);
                OfflineDocumentFile.Save(path,new OfflineDocument(original.Images,"original"),true);
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.CheckExternalChange());
                var candidate=new OfflineDocument(original.Images,"candidate");
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TrySaveCandidateAs(path,candidate,true));
                Assert.IsTrue(candidate.HasSameContent(OfflineDocumentFile.Open(path)));
                Assert.AreEqual(1,Directory.GetFiles(dir).Length);
            });
        }


        [TestMethod]
        public void ValidOuterDigestDoesNotAcceptMalformedInnerFields()
        {
            // The outer digest is an integrity check, not a substitute for parsing the fields.
            var bytes=Encode(Sample("a"));
            const int payloadOffset=48;
            var malformed=(byte[])bytes.Clone();
            malformed[payloadOffset+4]=0xff; // invalid UTF-8 note
            RefreshEnvelopeDigest(malformed);
            using(var stream=new MemoryStream(malformed))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineDocumentCodec.Read(stream));
            malformed=(byte[])bytes.Clone();
            malformed[payloadOffset+5]=(byte)'X'; // invalid nested resource package magic
            RefreshEnvelopeDigest(malformed);
            using(var stream=new MemoryStream(malformed))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineDocumentCodec.Read(stream));
        }

        private static void RefreshEnvelopeDigest(byte[] bytes)
        {
            using(var sha=System.Security.Cryptography.SHA256.Create())
                Array.Copy(sha.ComputeHash(bytes,48,bytes.Length-48),0,bytes,16,32);
        }

        [TestMethod]
        public void ChunkedNonSeekableStreamRoundTripsAndRejectsTruncation()
        {
            var original=Sample(new string('界',OfflineDocument.MaxNotesBytes/3));
            var bytes=Encode(original);
            using(var source=new ChunkedReadStream(bytes))
            {
                Assert.IsTrue(original.HasSameContent(OfflineDocumentCodec.Read(source)));
                Assert.IsTrue(source.CanRead);
            }
            using(var source=new ChunkedReadStream(bytes.Take(bytes.Length-1).ToArray()))
                Assert.ThrowsException<EndOfStreamException>(()=>OfflineDocumentCodec.Read(source));
        }

        private sealed class ChunkedReadStream : Stream
        {
            private readonly MemoryStream _inner;
            private bool _closed;
            public ChunkedReadStream(byte[] bytes){_inner=new MemoryStream(bytes,false);}
            public override bool CanRead=>!_closed;
            public override bool CanSeek=>false;
            public override bool CanWrite=>false;
            public override long Length=>throw new NotSupportedException();
            public override long Position{get=>throw new NotSupportedException();set=>throw new NotSupportedException();}
            public override int Read(byte[] buffer,int offset,int count)=>_inner.Read(buffer,offset,Math.Min(7,count));
            public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();
            public override void SetLength(long value)=>throw new NotSupportedException();
            public override void Write(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
            public override void Flush(){}
            protected override void Dispose(bool disposing)
            {
                if(disposing){_closed=true;_inner.Dispose();}
                base.Dispose(disposing);
            }
        }

        [TestMethod]
        public void LockedDocumentSavePreservesDraftAndSavedBaseline()
        {
            InDirectory(dir=>
            {
                var session=new OfflineDocumentSession();var original=Sample("saved");
                session.TryNew(original);
                string path=Path.Combine(dir,"locked.odoc");
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TrySaveAs(path));
                var draft=new OfflineDocument(original.Images,"draft");
                session.TryReplace(draft);
                using(var held=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                {
                    var result=session.TrySave(true);
                    Assert.IsTrue(result==OfflineImageDocumentResult.IoFailure||
                        result==OfflineImageDocumentResult.AccessDenied);
                    Assert.AreSame(draft,session.Current);
                    Assert.IsTrue(session.IsDirty);
                    Assert.AreEqual(path,session.FilePath);
                    Assert.IsTrue(original.HasSameContent(OfflineDocumentFile.Open(path)));
                    Assert.AreEqual(1,Directory.GetFiles(dir).Length);
                }
                Assert.AreEqual(OfflineImageDocumentResult.Success,session.TryRevert(true));
                Assert.AreSame(original,session.Current);
                Assert.IsFalse(session.IsDirty);
            });
        }

        private static void InDirectory(Action<string> action)
        {
            string dir=Path.Combine(Path.GetTempPath(),"offline-session-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try{action(dir);}
            finally{Directory.Delete(dir,true);}
        }
    }
}
