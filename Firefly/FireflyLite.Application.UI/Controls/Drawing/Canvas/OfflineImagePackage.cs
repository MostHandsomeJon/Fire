using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>普通离线图片资源包：单流、有界读取、摘要校验。
    /// 不读取外部路径，不解析设备数据，不包含对象运行配置。
    /// 流由调用方拥有；写入失败时调用方应丢弃不完整的目标流。</summary>
    public static class OfflineImagePackage
    {
        private static readonly byte[] Magic=Encoding.ASCII.GetBytes("FIMGPKG1");
        private static readonly Encoding Utf8=new UTF8Encoding(false,true);
        private const int MaxTextBytes=1020;

        /// <summary>写入版本化图片资源包。</summary>
        /// <param name="destination">调用方拥有的可写目标流。</param>
        /// <param name="document">待处理的不可变文档快照。</param>
        public static void Write(Stream destination,OfflineImageResourceSet document)
        {
            if(destination==null)throw new ArgumentNullException(nameof(destination));
            if(document==null)throw new ArgumentNullException(nameof(document));
            if(!destination.CanWrite)throw new ArgumentException("目标流不可写。",nameof(destination));
            using(var writer=new BinaryWriter(destination,Utf8,true))
            {
                // 按既定格式写入标识、版本及文档元数据。
                writer.Write(Magic);
                writer.Write(document.Info.SchemaVersion);
                writer.Write(document.Info.DocumentId.ToByteArray());
                WriteText(writer,document.Info.Title);
                writer.Write(document.Resources.Count);
                // 稳定顺序写入资源身份、长度、摘要及原始字节。
                foreach(var resource in document.Resources)
                {
                    var r=resource.Reference;
                    writer.Write(r.ResourceId.ToByteArray());
                    writer.Write(r.ContentVersion.ToByteArray());
                    writer.Write((int)r.Format);
                    WriteText(writer,r.FileName);
                    writer.Write(r.NativeAspectRatio.HasValue);
                    if(r.NativeAspectRatio.HasValue)writer.Write(r.NativeAspectRatio.Value);
                    writer.Write(resource.ByteLength);
                    WriteText(writer,resource.Sha256);
                    writer.Flush();
                    using(var source=resource.OpenRead())source.CopyTo(destination);
                }
            }
        }

        /// <summary>校验并读取资源包。</summary>
        /// <param name="source">调用方拥有的可读源流或待排序集合。</param>
        /// <returns>校验后的完整快照。</returns>
        public static OfflineImageResourceSet Read(Stream source)
        {
            if(source==null)throw new ArgumentNullException(nameof(source));
            if(!source.CanRead)throw new ArgumentException("源流不可读。",nameof(source));
            try
            {
                using(var reader=new BinaryReader(source,Utf8,true))
                {
                    // 先检查头部和版本，未知格式不继续解析。
                    var magic=ReadExact(reader,Magic.Length);
                    for(int i=0;i<Magic.Length;i++)
                        if(magic[i]!=Magic[i])throw new InvalidDataException("未知图片资源包。");
                    if(reader.ReadInt32()!=OfflineImageDocumentInfo.CurrentSchema)
                        throw new InvalidDataException("不支持的文档格式版本。");
                    var info=new OfflineImageDocumentInfo(new Guid(ReadExact(reader,16)),ReadText(reader));
                    int count=reader.ReadInt32();
                    if(count<0||count>ImageAssetStore.MaxVersions)
                        throw new InvalidDataException("资源数量超限。");
                    var list=new List<OfflineImageResource>(count);
                    var seen=new HashSet<Tuple<Guid,Guid>>();
                    long total=0;
                    for(int i=0;i<count;i++)
                    {
                        var id=new Guid(ReadExact(reader,16));
                        var version=new Guid(ReadExact(reader,16));
                        var format=(ImageAssetFormat)reader.ReadInt32();
                        var name=ReadText(reader);
                        byte flag=reader.ReadByte();
                        if(flag>1)throw new InvalidDataException("宽高比标记无效。");
                        double? ratio=flag==1?(double?)reader.ReadDouble():null;
                        var reference=new ImageAssetReference(id,version,name,format,ratio);
                        if(!seen.Add(Tuple.Create(id,version)))
                            throw new InvalidDataException("重复资源版本。");
                        // 先检查单项及累计容量，再读取原始字节。
                        int length=reader.ReadInt32();
                        if(length<=0||length>ImageAssetStore.MaxAssetBytes||
                            length>ImageAssetStore.MaxTotalBytes-total)
                            throw new InvalidDataException("资源长度超限。");
                        string hash=ReadText(reader);
                        if(!IsCanonicalHash(hash))throw new InvalidDataException("资源摘要格式无效。");
                        var asset=new OfflineImageResource(reference,ReadExact(reader,length));
                        if(!StringComparer.Ordinal.Equals(asset.Sha256,hash))
                            throw new InvalidDataException("资源内容摘要不匹配。");
                        list.Add(asset);
                        total+=length;
                    }
                    // 拒绝额外尾部字节，全部记录有效才发布快照。
                    if(source.ReadByte()!=-1)throw new InvalidDataException("资源包包含未声明尾部数据。");
                    list.Sort((a,b)=>StringComparer.Ordinal.Compare(a.EntryName,b.EntryName));
                    return new OfflineImageResourceSet(info,list,total);
                }
            }
            catch(ArgumentException ex){throw new InvalidDataException("资源包元数据无效。",ex);}
        }

        /// <summary>写入有界 UTF-8 文本。</summary>
        /// <param name="writer">当前二进制写入器。</param>
        /// <param name="value">待写入或匹配的文本。</param>
        private static void WriteText(BinaryWriter writer,string value)
        {
            var bytes=Utf8.GetBytes(value);
            if(bytes.Length==0||bytes.Length>MaxTextBytes)
                throw new InvalidDataException("文本长度超限。");
            writer.Write(bytes.Length);
            writer.Write(bytes);
        }

        /// <summary>读取有界 UTF-8 文本。</summary>
        /// <param name="reader">当前二进制读取器。</param>
        /// <returns>严格 UTF-8 解码后的文本。</returns>
        private static string ReadText(BinaryReader reader)
        {
            int length=reader.ReadInt32();
            if(length<=0||length>MaxTextBytes)throw new InvalidDataException("文本长度超限。");
            return Utf8.GetString(ReadExact(reader,length));
        }

        /// <summary>验证摘要格式。</summary>
        /// <param name="hash">待校验摘要。</param>
        /// <returns>摘要格式合法时返回 true。</returns>
        private static bool IsCanonicalHash(string hash)
        {
            if(hash.Length!=64)return false;
            foreach(char c in hash)
                if(!(c>='0'&&c<='9')&&!(c>='a'&&c<='f'))return false;
            return true;
        }

        /// <summary>精确读取指定长度。</summary>
        /// <param name="reader">当前二进制读取器。</param>
        /// <param name="length">需要读取的字节数。</param>
        /// <returns>指定长度的完整字节数组。</returns>
        private static byte[] ReadExact(BinaryReader reader,int length)
        {
            var source=reader.BaseStream;
            if(source.CanSeek&&source.Length-source.Position<length)
                throw new EndOfStreamException("资源包提前结束。");
            var bytes=reader.ReadBytes(length);
            if(bytes.Length!=length)throw new EndOfStreamException("资源包提前结束。");
            return bytes;
        }
    }
}
