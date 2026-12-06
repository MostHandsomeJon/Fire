using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    public sealed class OfflineImageImportResult
    {
        public string FileName { get; }
        public ImagePreviewStatus Status { get; }
        public bool IsDuplicate { get; }
        public ImageAssetReference Asset { get; }
        internal OfflineImageImportResult(string name,ImagePreviewStatus status,bool duplicate,ImageAssetReference asset)
        {FileName=name;Status=status;IsDuplicate=duplicate;Asset=asset;}
    }

    /// <summary>独立图片资源列表的编辑服务。仅修改普通离线图片文档，
    /// 共享已有不可变资源字节；不包含对象位置、设备或运行配置。</summary>
    public sealed class OfflineImageLibrary
    {
        public const int MaxBatchFiles=128;
        public OfflineImageDocumentSession Session { get; } = new OfflineImageDocumentSession();

        public void New(string title,bool discardUnsaved=false)
        {
            var info=new OfflineImageDocumentInfo(Guid.NewGuid(),title);
            Session.New(new OfflineImageResourceSet(info,new List<OfflineImageResource>(),0),discardUnsaved);
        }

        public bool Rename(string title)
        {
            var current=Session.Current;
            if(current==null)return false;
            var info=new OfflineImageDocumentInfo(current.Info.DocumentId,title);
            if(StringComparer.Ordinal.Equals(info.Title,current.Info.Title))return false;
            Session.ReplaceSnapshot(new OfflineImageResourceSet(info,current.Resources.ToList(),current.TotalBytes));
            return true;
        }

        /// <summary>普通 PNG/JPEG/BMP/GIF/TIFF/TGA 静态图片导入。
        /// 失败时保留当前文档；不改变已保存快照。</summary>
        public ImagePreviewStatus Import(string path,out ImageAssetReference asset)
        {
            return ImportCore(path,false,out asset,out _);
        }

        /// <summary>逐文件导入，保留成功项；默认跳过字节及声明格式相同的资源。
        /// 批次数量预检失败时不修改文档。</summary>
        public IReadOnlyList<OfflineImageImportResult> ImportBatch(IEnumerable<string> paths,bool skipDuplicates=true)
        {
            if(paths==null)throw new ArgumentNullException(nameof(paths));
            var batch=paths.Take(MaxBatchFiles+1).ToList();
            if(batch.Count>MaxBatchFiles)throw new ArgumentException("一次最多导入128个文件。",nameof(paths));
            var results=new List<OfflineImageImportResult>(batch.Count);
            foreach(var path in batch)
            {
                string name;
                try{name=Path.GetFileName(path)??string.Empty;}
                catch(ArgumentException){name=string.Empty;}
                var status=ImportCore(path,skipDuplicates,out var asset,out var duplicate);
                results.Add(new OfflineImageImportResult(name,status,duplicate,asset));
            }
            return results.AsReadOnly();
        }

        private ImagePreviewStatus ImportCore(string path,bool skipDuplicates,
            out ImageAssetReference asset,out bool duplicate)
        {
            asset=null;duplicate=false;
            var current=Session.Current;
            if(current==null)return ImagePreviewStatus.NoAsset;
            if(!ImageAssetImporter.TryFormat(path,out var format)||
                ImageAssetReference.GetKind(format)!=ImageSourceKind.Raster)
                return ImagePreviewStatus.AdapterUnavailable;
             using(var temporary=new ImageAssetStore())
            {
                var result=new ImageAssetImporter(temporary).ImportFile(path,out var candidate);
                if(result!=ImagePreviewStatus.Ready)return result;
                var added=OfflineImageResourceSet.Capture(current.Info,new[]{candidate},temporary).Resources.Single();
                var resources=current.Resources.ToList();
                if(skipDuplicates)
                {
                    var existing=resources.FirstOrDefault(r=>r.Reference.Format==candidate.Format&&
                        r.ByteLength==added.ByteLength&&StringComparer.Ordinal.Equals(r.Sha256,added.Sha256));
                    if(existing!=null)
                    {asset=existing.Reference;duplicate=true;return ImagePreviewStatus.Ready;}
                }
                if(resources.Count>=ImageAssetStore.MaxVersions||
                    added.ByteLength>ImageAssetStore.MaxTotalBytes-current.TotalBytes)
                    return ImagePreviewStatus.ResourceLimitExceeded;
                if(resources.Any(r=>r.Reference.ResourceId==candidate.ResourceId&&
                    r.Reference.ContentVersion==candidate.ContentVersion))
                    return ImagePreviewStatus.AssetVersionConflict;
                resources.Add(added);
                resources.Sort((a,b)=>StringComparer.Ordinal.Compare(a.EntryName,b.EntryName));
                Session.ReplaceSnapshot(new OfflineImageResourceSet(current.Info,resources,
                    current.TotalBytes+added.ByteLength));
                asset=candidate;
                return ImagePreviewStatus.Ready;
            }
        }

        /// <summary>仅查询当前快照；搜索不修改文档及保存状态。</summary>
        public IReadOnlyList<OfflineImageResource> Search(string query)
        {
            var current=Session.Current;
            if(current==null)return new List<OfflineImageResource>().AsReadOnly();
            string term=(query??string.Empty).Trim();
            return current.Resources.Where(r=>term.Length==0||
                Contains(r.Reference.FileName,term)||Contains(r.Reference.Format.ToString(),term)||
                Contains(r.Reference.ResourceId.ToString("N"),term)||
                Contains(r.Reference.ContentVersion.ToString("N"),term)||
                Contains(r.Sha256,term)).ToList().AsReadOnly();
        }

        private static bool Contains(string value,string term)=>
            value.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;

        /// <summary>只删除显式提供的资源身份，作为一次快照更新；重复身份只计一次。</summary>
        public int RemoveBatch(IEnumerable<ImageAssetReference> references)
        {
            if(references==null)throw new ArgumentNullException(nameof(references));
            var current=Session.Current;
            if(current==null)return 0;
            var keys=new HashSet<Tuple<Guid,Guid>>(references.Where(r=>r!=null)
                .Select(r=>Tuple.Create(r.ResourceId,r.ContentVersion)));
            var resources=current.Resources.Where(r=>!keys.Contains(Tuple.Create(
                r.Reference.ResourceId,r.Reference.ContentVersion))).ToList();
            int removed=current.Resources.Count-resources.Count;
            if(removed==0)return 0;
            Session.ReplaceSnapshot(new OfflineImageResourceSet(current.Info,resources,
                resources.Sum(r=>(long)r.ByteLength)));
            return removed;
        }

        public bool Remove(Guid id,Guid version)
        {
            var current=Session.Current;
            if(current==null)return false;
            var resources=current.Resources.ToList();
            int index=resources.FindIndex(r=>r.Reference.ResourceId==id&&r.Reference.ContentVersion==version);
            if(index<0)return false;
            long total=current.TotalBytes-resources[index].ByteLength;
            resources.RemoveAt(index);
            Session.ReplaceSnapshot(new OfflineImageResourceSet(current.Info,resources,total));
            return true;
        }
    }
}
