using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>仅用于显示的排序方式，不影响资源包顺序。</summary>
    public enum OfflineImageSort { Identity, Name, Format, ByteLength, ContentVersion }

    public sealed class OfflineImageImportResult
    {
        public string FileName { get; }
        public ImagePreviewStatus Status { get; }
        public bool IsDuplicate { get; }
        public ImageAssetReference Asset { get; }
        internal OfflineImageImportResult(string name,ImagePreviewStatus status,bool duplicate,ImageAssetReference asset)
        {FileName=name;Status=status;IsDuplicate=duplicate;Asset=asset;}
    }

    /// <summary>单线程、逐项推进的离线图片批次。仅在文件之间取消，
    /// 已成功导入的图片保留；外部快照变化时停止，不写入其他文档。</summary>
    public sealed class OfflineImageImportBatch
    {
        private readonly OfflineImageLibrary _library;
        private readonly IReadOnlyList<string> _paths;
        private readonly bool _skipDuplicates;
        private OfflineImageResourceSet _expected;
        private readonly List<OfflineImageImportResult> _results=new List<OfflineImageImportResult>();
        public int Total => _paths.Count;
        public int Processed => _results.Count;
        public bool IsCancelled { get; private set; }
        public bool IsStale { get; private set; }
        public bool IsFinished => IsCancelled||IsStale||Processed==Total;
        public IReadOnlyList<OfflineImageImportResult> Results => _results.AsReadOnly();

        internal OfflineImageImportBatch(OfflineImageLibrary library,IReadOnlyList<string> paths,bool skipDuplicates)
        {
            _library=library;_paths=paths;_skipDuplicates=skipDuplicates;
            _expected=library.Session.Current;
        }

        public void Cancel()
        {
            if(!IsFinished)IsCancelled=true;
        }

        public bool Step()
        {
            if(IsFinished)return false;
            if(!ReferenceEquals(_expected,_library.Session.Current))
            {IsStale=true;return false;}
            var result=_library.ImportOne(_paths[Processed],_skipDuplicates);
            _results.Add(result);
            _expected=_library.Session.Current;
            return true;
        }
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

        /// <summary>名称草稿仅随成功的文件保存发布，不提前修改当前快照。</summary>
        public OfflineImageDocumentResult TrySaveAs(string path,string title,bool overwrite=false)
        {
            var current=Session.Current;
            if(current==null)return OfflineImageDocumentResult.NoDocument;
            OfflineImageDocumentInfo info;
            try{info=new OfflineImageDocumentInfo(current.Info.DocumentId,title);}
            catch(ArgumentException){return OfflineImageDocumentResult.InvalidContent;}
            var candidate=StringComparer.Ordinal.Equals(title,current.Info.Title)?current:
                new OfflineImageResourceSet(info,current.Resources.ToList(),current.TotalBytes);
            return Session.TrySaveSnapshotAs(path,candidate,overwrite);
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
            var batch=BeginImportBatch(paths,skipDuplicates);
            while(batch.Step()){}
            return batch.Results;
        }

        public OfflineImageImportBatch BeginImportBatch(IEnumerable<string> paths,bool skipDuplicates=true)
        {
            if(paths==null)throw new ArgumentNullException(nameof(paths));
            var batch=paths.Take(MaxBatchFiles+1).ToList();
            if(batch.Count>MaxBatchFiles)throw new ArgumentException("一次最多导入128个文件。",nameof(paths));
            return new OfflineImageImportBatch(this,batch.AsReadOnly(),skipDuplicates);
        }

        internal OfflineImageImportResult ImportOne(string path,bool skipDuplicates)
        {
            string name;
            try{name=Path.GetFileName(path)??string.Empty;}
            catch(ArgumentException){name=string.Empty;}
            var status=ImportCore(path,skipDuplicates,out var asset,out var duplicate);
            return new OfflineImageImportResult(name,status,duplicate,asset);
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
            => Search(query,OfflineImageSort.Identity,false);

        public IReadOnlyList<OfflineImageResource> Search(string query,OfflineImageSort sort,bool descending)
        {
            if(!Enum.IsDefined(typeof(OfflineImageSort),sort))throw new ArgumentOutOfRangeException(nameof(sort));
            var current=Session.Current;
            if(current==null)return new List<OfflineImageResource>().AsReadOnly();
            string term=(query??string.Empty).Trim();
            var filtered=current.Resources.Where(r=>term.Length==0||
                Contains(r.Reference.FileName,term)||Contains(r.Reference.Format.ToString(),term)||
                Contains(r.Reference.ResourceId.ToString("N"),term)||
                Contains(r.Reference.ContentVersion.ToString("N"),term)||
                Contains(r.Sha256,term));
            IOrderedEnumerable<OfflineImageResource> ordered;
            switch(sort)
            {
                case OfflineImageSort.Name:
                    ordered=Order(filtered,r=>r.Reference.FileName,StringComparer.OrdinalIgnoreCase,descending);break;
                case OfflineImageSort.Format:
                    ordered=Order(filtered,r=>r.Reference.Format.ToString(),StringComparer.OrdinalIgnoreCase,descending);break;
                case OfflineImageSort.ByteLength:
                    ordered=Order(filtered,r=>r.ByteLength,Comparer<int>.Default,descending);break;
                case OfflineImageSort.ContentVersion:
                    ordered=Order(filtered,r=>r.Reference.ContentVersion.ToString("N"),StringComparer.Ordinal,descending);break;
                default:
                    ordered=Order(filtered,r=>r.EntryName,StringComparer.Ordinal,descending);break;
            }
            // 主排序键相同时以资源身份稳定排序，避免每次刷新时同名项跳动。
            return ordered.ThenBy(r=>r.EntryName,StringComparer.Ordinal).ToList().AsReadOnly();
        }

        private static IOrderedEnumerable<OfflineImageResource> Order<T>(
            IEnumerable<OfflineImageResource> source,Func<OfflineImageResource,T> selector,
            IComparer<T> comparer,bool descending)=>
            descending?source.OrderByDescending(selector,comparer):source.OrderBy(selector,comparer);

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
