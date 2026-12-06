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
    }
}
