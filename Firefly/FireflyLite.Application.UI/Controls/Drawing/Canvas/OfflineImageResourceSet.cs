using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.IO;
using System.Security.Cryptography;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>普通离线图片文档的身份与显示名称，不含设备或运行配置。</summary>
    public sealed class OfflineImageDocumentInfo
    {
        public const int CurrentSchema = 1;
        public Guid DocumentId { get; }
        public string Title { get; }
        public int SchemaVersion => CurrentSchema;

        /// <summary>验证并构造文档元数据。</summary>
        /// <param name="documentId">非空文档稳定身份。</param>
        /// <param name="title">文档显示名称。</param>
        public OfflineImageDocumentInfo(Guid documentId, string title)
        {
            if(documentId==Guid.Empty)throw new ArgumentException("文档身份不能为空。",nameof(documentId));
            if(string.IsNullOrWhiteSpace(title)||title.Length>255)
                throw new ArgumentException("文档名称无效。",nameof(title));
            foreach(char c in title)
                if(char.IsControl(c))throw new ArgumentException("文档名称包含控制字符。",nameof(title));
            DocumentId=documentId;
            Title=title;
        }
    }

    /// <summary>不可变图片资源描述；文件名仅显示，资源路径由两个 ID 生成。</summary>
    public sealed class OfflineImageResource
    {
        /// <summary>不可变原始资源字节。</summary>
        private readonly byte[] _bytes;
        /// <summary>稳定资源身份及版本。</summary>
        public ImageAssetReference Reference { get; }
        public int ByteLength => _bytes.Length;
        public string Sha256 { get; }
        public string EntryName => "images/"+Reference.ResourceId.ToString("N")+"/"+
            Reference.ContentVersion.ToString("N")+".bin";

        /// <summary>复制资源字节并计算摘要。</summary>
        /// <param name="reference">资源引用。</param>
        /// <param name="bytes">原始资源字节。</param>
        internal OfflineImageResource(ImageAssetReference reference,byte[] bytes)
        {
            Reference=reference??throw new ArgumentNullException(nameof(reference));
            if(bytes==null||bytes.Length==0||bytes.Length>ImageAssetStore.MaxAssetBytes)
                throw new ArgumentException("资源字节长度无效。",nameof(bytes));
            // 克隆输入字节，避免调用方改变不可变快照。
            _bytes=(byte[])bytes.Clone();
            using(var sha=SHA256.Create())
                Sha256=BitConverter.ToString(sha.ComputeHash(_bytes)).Replace("-","").ToLowerInvariant();
        }

        /// <summary>创建独立只读流。</summary>
        /// <returns>独立只读流，由调用方释放。</returns>
        public Stream OpenRead()=>new MemoryStream(_bytes,0,_bytes.Length,false,false);
        /// <summary>复制资源字节。</summary>
        /// <returns>独立原始字节副本。</returns>
        internal byte[] CopyBytes()=>(byte[])_bytes.Clone();
    }

    /// <summary>仅捕获调用方明确提供的图片引用；不访问文件系统、不包含历史或临时位图。
    /// 完整验证后才发布快照；失败不修改源仓库。</summary>
    public sealed class OfflineImageResourceSet
    {
        public OfflineImageDocumentInfo Info { get; }
        /// <summary>稳定排序的只读资源清单。</summary>
        public IReadOnlyList<OfflineImageResource> Resources { get; }
        public long TotalBytes { get; }

        /// <summary>构造稳定排序的不可变资源集合。</summary>
        /// <param name="info">文档身份及显示元数据。</param>
        /// <param name="resources">待构造的资源集合。</param>
        /// <param name="total">资源累计字节数。</param>
        internal OfflineImageResourceSet(OfflineImageDocumentInfo info,
            List<OfflineImageResource> resources,long total)
        {
            Info=info??throw new ArgumentNullException(nameof(info));
            if(resources==null)throw new ArgumentNullException(nameof(resources));
            if(resources.Count>ImageAssetStore.MaxVersions)
                throw new InvalidDataException("资源数量超限。");
            // 复制资源清单，重新核对唯一身份及累计字节。
            var copy=new List<OfflineImageResource>(resources);
            var keys=new HashSet<Tuple<Guid,Guid>>();
            long measured=0;
            foreach(var resource in copy)
            {
                if(resource==null||!keys.Add(Tuple.Create(resource.Reference.ResourceId,
                    resource.Reference.ContentVersion)))
                    throw new InvalidDataException("资源为空或身份重复。");
                measured+=resource.ByteLength;
                if(measured>ImageAssetStore.MaxTotalBytes)
                    throw new InvalidDataException("资源总大小超限。");
            }
            if(measured!=total)throw new InvalidDataException("资源总大小不一致。");
            copy.Sort((a,b)=>StringComparer.Ordinal.Compare(a.EntryName,b.EntryName));
            Resources=new ReadOnlyCollection<OfflineImageResource>(copy);
            TotalBytes=measured;
        }

        /// <summary>捕获明确引用的资源。</summary>
        /// <param name="info">文档身份及显示元数据。</param>
        /// <param name="references">调用方明确提供的资源引用集合。</param>
        /// <param name="resolver">提供原始字节的资源解析器。</param>
        /// <returns>校验后的完整快照。</returns>
        public static OfflineImageResourceSet Capture(OfflineImageDocumentInfo info,
            IEnumerable<ImageAssetReference> references,IImageAssetResolver resolver)
        {
            if(info==null)throw new ArgumentNullException(nameof(info));
            if(references==null)throw new ArgumentNullException(nameof(references));
            if(resolver==null)throw new ArgumentNullException(nameof(resolver));
            var list=new List<OfflineImageResource>();
            var seen=new Dictionary<Tuple<Guid,Guid>,ImageAssetReference>();
            long total=0;
            foreach(var reference in references)
            {
                if(reference==null)continue;
                var key=Tuple.Create(reference.ResourceId,reference.ContentVersion);
                // 重复身份与版本只捕获一次，元数据冲突拒绝整个快照。
                if(seen.TryGetValue(key,out var existing))
                {
                    if(!SameReference(existing,reference))throw new InvalidDataException("同一资源版本的元数据冲突。");
                    continue;
                }
                if(list.Count>=ImageAssetStore.MaxVersions)
                    throw new InvalidDataException("资源数量超限。");
                // 先验证独立流和长度，再分配并读取资源。
                var status=resolver.TryOpen(reference,out var stream);
                using(stream)
                {
                    if(status!=ImagePreviewStatus.Ready||stream==null||!stream.CanRead||
                        !stream.CanSeek||stream.Position!=0)
                        throw new InvalidDataException("图片资源不可读取："+status);
                    long length=stream.Length;
                    if(length<=0||length>ImageAssetStore.MaxAssetBytes||
                        length>ImageAssetStore.MaxTotalBytes-total)
                        throw new InvalidDataException("资源大小超限。");
                    var bytes=new byte[(int)length];
                    int offset=0;
                    while(offset<bytes.Length)
                    {
                        int n=stream.Read(bytes,offset,bytes.Length-offset);
                        if(n<=0)throw new EndOfStreamException("图片资源提前结束。");
                        offset+=n;
                    }
                    if(stream.ReadByte()!=-1)throw new InvalidDataException("图片资源长度发生变化。");
                    list.Add(new OfflineImageResource(reference,bytes));
                    seen.Add(key,reference);
                    total+=length;
                }
            }
            // 按稳定逻辑名称排序，确保序列化不依赖输入顺序。
            list.Sort((a,b)=>StringComparer.Ordinal.Compare(a.EntryName,b.EntryName));
            return new OfflineImageResourceSet(info,list,total);
        }

        /// <summary>比较持久化内容，而非快照实例；按稳定顺序比较资源元数据及摘要。</summary>
        /// <param name="other">用于比较的另一份快照，可为空。</param>
        /// <returns>持久化内容完全一致时返回 true。</returns>
        public bool HasSameContent(OfflineImageResourceSet other)
        {
            if(ReferenceEquals(this,other))return true;
            if(other==null||Info.DocumentId!=other.Info.DocumentId||
                Info.SchemaVersion!=other.Info.SchemaVersion||Info.Title!=other.Info.Title||
                TotalBytes!=other.TotalBytes||Resources.Count!=other.Resources.Count)return false;
            for(int i=0;i<Resources.Count;i++)
            {
                var a=Resources[i];var b=other.Resources[i];
                if(!SameReference(a.Reference,b.Reference)||a.ByteLength!=b.ByteLength||
                    !StringComparer.Ordinal.Equals(a.Sha256,b.Sha256))return false;
            }
            return true;
        }

        /// <summary>比较全部持久化资源元数据。</summary>
        /// <param name="a">第一个比较对象。</param>
        /// <param name="b">第二个比较对象。</param>
        /// <returns>全部持久化元数据一致时返回 true。</returns>
        private static bool SameReference(ImageAssetReference a,ImageAssetReference b)=>
            a.ResourceId==b.ResourceId&&a.ContentVersion==b.ContentVersion&&
            a.Format==b.Format&&StringComparer.Ordinal.Equals(a.FileName,b.FileName)&&
            a.NativeAspectRatio==b.NativeAspectRatio;

        /// <summary>创建独立内存仓库；不覆盖或修改调用方已有仓库。</summary>
        /// <returns>独立资源仓库，由调用方释放。</returns>
        public ImageAssetStore CreateStore()
        {
            var result=new ImageAssetStore();
            try
            {
                foreach(var asset in Resources)
                    if(result.Register(asset.Reference,asset.CopyBytes())!=ImagePreviewStatus.Ready)
                        throw new InvalidDataException("图片资源恢复失败。");
                return result;
            }
            catch{result.Dispose();throw;}
        }
    }
}
