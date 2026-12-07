using System;
using System.IO;
using System.Linq;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class OfflineImagePackageTests
    {
        private static OfflineImageResourceSet Sample()
        {
            var a=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"样例.png",ImageAssetFormat.Png,2);
            using(var store=new ImageAssetStore())
            {
                store.Register(a,new byte[]{1,2,3,4});
                return OfflineImageResourceSet.Capture(new OfflineImageDocumentInfo(Guid.NewGuid(),"图片集合"),
                    new[]{a},store);
            }
        }

        private static byte[] Encode(OfflineImageResourceSet sample)
        {
            using(var stream=new MemoryStream())
            {
                OfflineImagePackage.Write(stream,sample);
                Assert.IsTrue(stream.CanWrite);
                return stream.ToArray();
            }
        }

        [TestMethod]
        public void RoundTripPreservesIdentityMetadataAndBytes()
        {
            var sample=Sample();
            using(var stream=new MemoryStream(Encode(sample)))
            {
                var restored=OfflineImagePackage.Read(stream);
                Assert.IsTrue(stream.CanRead);
                Assert.AreEqual(sample.Info.DocumentId,restored.Info.DocumentId);
                Assert.AreEqual(sample.Info.Title,restored.Info.Title);
                Assert.AreEqual(sample.TotalBytes,restored.TotalBytes);
                var a=sample.Resources.Single();var b=restored.Resources.Single();
                Assert.AreEqual(a.Reference.ResourceId,b.Reference.ResourceId);
                Assert.AreEqual(a.Reference.ContentVersion,b.Reference.ContentVersion);
                Assert.AreEqual(a.Reference.FileName,b.Reference.FileName);
                Assert.AreEqual(a.Reference.Format,b.Reference.Format);
                Assert.AreEqual(a.Reference.NativeAspectRatio,b.Reference.NativeAspectRatio);
                Assert.AreEqual(a.Sha256,b.Sha256);
                CollectionAssert.AreEqual(Encode(sample),Encode(restored));
                using(var store=restored.CreateStore())
                {
                    Assert.AreEqual(ImagePreviewStatus.Ready,store.TryOpen(b.Reference,out var bytes));
                    using(bytes)Assert.AreEqual(1,bytes.ReadByte());
                }
            }
        }

        [TestMethod]
        public void TamperedContentAndUnknownVersionAreRejected()
        {
            var data=Encode(Sample());
            var changed=(byte[])data.Clone();changed[changed.Length-1]^=1;
            using(var stream=new MemoryStream(changed))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineImagePackage.Read(stream));
            changed=(byte[])data.Clone();changed[8]=99;
            using(var stream=new MemoryStream(changed))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineImagePackage.Read(stream));
        }

        [TestMethod]
        public void TruncatedAndTrailingBytesAreRejected()
        {
            var data=Encode(Sample());
            using(var stream=new MemoryStream(data.Take(data.Length-1).ToArray()))
                Assert.ThrowsException<EndOfStreamException>(()=>OfflineImagePackage.Read(stream));
            using(var stream=new MemoryStream(data.Concat(new byte[]{0}).ToArray()))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineImagePackage.Read(stream));
        }

        [TestMethod]
        public void DuplicateResourceRecordAndInvalidDigestAreRejected()
        {
            var sample=Sample();
            var data=Encode(sample);
            int countOffset=32+BitConverter.ToInt32(data,28);
            int recordOffset=countOffset+4;
            var duplicate=data.Concat(data.Skip(recordOffset)).ToArray();
            duplicate[countOffset]=2;
            using(var stream=new MemoryStream(duplicate))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineImagePackage.Read(stream));

            // Locate the digest using the actual serialized field lengths.
            int nameLengthOffset=recordOffset+16+16+4;
            int ratioFlagOffset=nameLengthOffset+4+BitConverter.ToInt32(data,nameLengthOffset);
            int lengthOffset=ratioFlagOffset+1+(data[ratioFlagOffset]==1?8:0);
            int hashOffset=lengthOffset+4+4;
            var invalid=(byte[])data.Clone();
            invalid[hashOffset]=(byte)'g';
            using(var stream=new MemoryStream(invalid.Take(invalid.Length-4).ToArray()))
            {
                // A malformed digest is rejected even when the resource body is absent.
                Assert.ThrowsException<InvalidDataException>(()=>OfflineImagePackage.Read(stream));
            }
        }

        [TestMethod]
        public void InvalidCountAndResourceLengthAreRejected()
        {
            var data=Encode(Sample());
            int countOffset=32+BitConverter.ToInt32(data,28);
            var invalid=(byte[])data.Clone();
            Array.Copy(BitConverter.GetBytes(int.MaxValue),0,invalid,countOffset,4);
            using(var stream=new MemoryStream(invalid))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineImagePackage.Read(stream));
            int nameLengthOffset=countOffset+4+16+16+4;
            int ratioFlagOffset=nameLengthOffset+4+BitConverter.ToInt32(data,nameLengthOffset);
            int lengthOffset=ratioFlagOffset+1+(data[ratioFlagOffset]==1?8:0);
            invalid=(byte[])data.Clone();
            Array.Copy(BitConverter.GetBytes(int.MaxValue),0,invalid,lengthOffset,4);
            using(var stream=new MemoryStream(invalid))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineImagePackage.Read(stream));
        }

        [TestMethod]
        public void OversizedTitleRejectedBeforeAllocation()
        {
            var data=Encode(Sample());
            // Fixed header: 8-byte magic, 4-byte version, 16-byte document ID.
            data[28]=255;data[29]=255;data[30]=255;data[31]=127;
            using(var stream=new MemoryStream(data))
                Assert.ThrowsException<InvalidDataException>(()=>OfflineImagePackage.Read(stream));
        }
    }
}
