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
        /// <summary>构造单文件导入结果。</summary>
        /// <param name="name">显示文件名。</param>
        /// <param name="status">图片处理状态。</param>
        /// <param name="duplicate">是否为重复资源。</param>
        /// <param name="asset">资源引用；输出参数在成功时返回有效引用。</param>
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
        /// <summary>下一次批次推进预期的快照。</summary>
        private OfflineImageResourceSet _expected;
        private readonly List<OfflineImageImportResult> _results=new List<OfflineImageImportResult>();
        public int Total => _paths.Count;
        public int Processed => _results.Count;
        public bool IsCancelled { get; private set; }
        public bool IsStale { get; private set; }
        public bool IsFinished => IsCancelled||IsStale||Processed==Total;
        public IReadOnlyList<OfflineImageImportResult> Results => _results.AsReadOnly();

        /// <summary>构建逐项导入批次。</summary>
        /// <param name="library">当前图片列表服务。</param>
        /// <param name="paths">待导入文件路径集合。</param>
        /// <param name="skipDuplicates">是否按格式、长度及摘要跳过重复资源。</param>
        internal OfflineImageImportBatch(OfflineImageLibrary library,IReadOnlyList<string> paths,bool skipDuplicates)
        {
            _library=library;_paths=paths;_skipDuplicates=skipDuplicates;
            _expected=library.Session.Current;
        }

        /// <summary>取消余下批次。</summary>
        public void Cancel()
        {
            if(!IsFinished)IsCancelled=true;
        }

        /// <summary>推进单文件。</summary>
        /// <returns>处理一项时返回 true，结束或过期时返回 false。</returns>
        public bool Step()
        {
            if(IsFinished)return false;
            // 批次推进前确认预期快照，防止剩余图片进入另一份文档。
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

        /// <summary>新建空图片文档。</summary>
        /// <param name="title">文档显示名称。</param>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        public void New(string title,bool discardUnsaved=false)
        {
            var info=new OfflineImageDocumentInfo(Guid.NewGuid(),title);
            Session.New(new OfflineImageResourceSet(info,new List<OfflineImageResource>(),0),discardUnsaved);
        }

        /// <summary>名称草稿仅随成功的文件保存发布，不提前修改当前快照。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="title">文档显示名称。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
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

        /// <summary>修改名称。</summary>
        /// <param name="title">文档显示名称。</param>
        /// <returns>名称实际修改时返回 true。</returns>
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
        /// <param name="path">指定的文件路径。</param>
        /// <param name="asset">资源引用；输出参数在成功时返回有效引用。</param>
        /// <returns>图片处理状态。</returns>
        public ImagePreviewStatus Import(string path,out ImageAssetReference asset)
        {
            return ImportCore(path,false,out asset,out _);
        }

        /// <summary>逐文件导入，保留成功项；默认跳过字节及声明格式相同的资源。
        /// 批次数量预检失败时不修改文档。</summary>
        /// <param name="paths">待导入文件路径集合。</param>
        /// <param name="skipDuplicates">是否按格式、长度及摘要跳过重复资源。</param>
        /// <returns>按输入顺序返回处理结果。</returns>
        public IReadOnlyList<OfflineImageImportResult> ImportBatch(IEnumerable<string> paths,bool skipDuplicates=true)
        {
            var batch=BeginImportBatch(paths,skipDuplicates);
            while(batch.Step()){}
            return batch.Results;
        }

        /// <summary>检查数量并建立批次。</summary>
        /// <param name="paths">待导入文件路径集合。</param>
        /// <param name="skipDuplicates">是否按格式、长度及摘要跳过重复资源。</param>
        /// <returns>可以逐项推进及取消的导入批次。</returns>
        public OfflineImageImportBatch BeginImportBatch(IEnumerable<string> paths,bool skipDuplicates=true)
        {
            if(paths==null)throw new ArgumentNullException(nameof(paths));
            var batch=paths.Take(MaxBatchFiles+1).ToList();
            if(batch.Count>MaxBatchFiles)throw new ArgumentException("一次最多导入128个文件。",nameof(paths));
            return new OfflineImageImportBatch(this,batch.AsReadOnly(),skipDuplicates);
        }

        /// <summary>处理单文件并记录结果。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="skipDuplicates">是否按格式、长度及摘要跳过重复资源。</param>
        /// <returns>单文件导入结果。</returns>
        internal OfflineImageImportResult ImportOne(string path,bool skipDuplicates)
        {
            string name;
            try{name=Path.GetFileName(path)??string.Empty;}
            catch(ArgumentException){name=string.Empty;}
            var status=ImportCore(path,skipDuplicates,out var asset,out var duplicate);
            return new OfflineImageImportResult(name,status,duplicate,asset);
        }

        /// <summary>验证去重并发布资源快照。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="skipDuplicates">是否按格式、长度及摘要跳过重复资源。</param>
        /// <param name="asset">资源引用；输出参数在成功时返回有效引用。</param>
        /// <param name="duplicate">是否为重复资源。</param>
        /// <returns>图片处理状态。</returns>
        private ImagePreviewStatus ImportCore(string path,bool skipDuplicates,
            out ImageAssetReference asset,out bool duplicate)
        {
            asset=null;duplicate=false;
            var current=Session.Current;
            if(current==null)return ImagePreviewStatus.NoAsset;
            if(!OfflineImageRaster.TryFormat(path,out _))
                return ImagePreviewStatus.AdapterUnavailable;
             // 使用临时仓库验证图片，成功才发布到正式资源集合。
             using(var temporary=new ImageAssetStore())
            {
                var result=OfflineImageRaster.ImportFile(path,temporary,out var candidate);
                if(result!=ImagePreviewStatus.Ready)return result;
                var added=OfflineImageResourceSet.Capture(current.Info,new[]{candidate},temporary).Resources.Single();
                var resources=current.Resources.ToList();
                // 只按声明格式、字节长度及摘要判重，不按名称或视觉相似度判重。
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
                // 容量及身份检查完成后一次发布新快照，保留不可变原快照。
                resources.Add(added);
                resources.Sort((a,b)=>StringComparer.Ordinal.Compare(a.EntryName,b.EntryName));
                Session.ReplaceSnapshot(new OfflineImageResourceSet(current.Info,resources,
                    current.TotalBytes+added.ByteLength));
                asset=candidate;
                return ImagePreviewStatus.Ready;
            }
        }

        /// <summary>仅查询当前快照；搜索不修改文档及保存状态。</summary>
        /// <param name="query">搜索词，空字符串表示全部。</param>
        /// <returns>稳定排序的只读查询结果。</returns>
        public IReadOnlyList<OfflineImageResource> Search(string query)
            => Search(query,OfflineImageSort.Identity,false);

        /// <summary>查询及排序资源。</summary>
        /// <param name="query">搜索词，空字符串表示全部。</param>
        /// <param name="sort">列表显示排序键。</param>
        /// <param name="descending">是否降序排列。</param>
        /// <returns>稳定排序的只读查询结果。</returns>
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

        /// <summary>使用指定键排序。</summary>
        /// <param name="source">调用方拥有的可读源流或待排序集合。</param>
        /// <param name="selector">排序键提取函数。</param>
        /// <param name="comparer">排序键比较器。</param>
        /// <param name="descending">是否降序排列。</param>
        /// <returns>按指定键排序的序列。</returns>
        private static IOrderedEnumerable<OfflineImageResource> Order<T>(
            IEnumerable<OfflineImageResource> source,Func<OfflineImageResource,T> selector,
            IComparer<T> comparer,bool descending)=>
            descending?source.OrderByDescending(selector,comparer):source.OrderBy(selector,comparer);

        /// <summary>不区分大小写匹配。</summary>
        /// <param name="value">待写入或匹配的文本。</param>
        /// <param name="term">不区分大小写的搜索词。</param>
        /// <returns>包含搜索词时返回 true。</returns>
        private static bool Contains(string value,string term)=>
            value.IndexOf(term,StringComparison.OrdinalIgnoreCase)>=0;

        /// <summary>只删除显式提供的资源身份，作为一次快照更新；重复身份只计一次。</summary>
        /// <param name="references">调用方明确提供的资源引用集合。</param>
        /// <returns>实际移除的资源数。</returns>
        public int RemoveBatch(IEnumerable<ImageAssetReference> references)
        {
            if(references==null)throw new ArgumentNullException(nameof(references));
            var current=Session.Current;
            if(current==null)return 0;
            // 按资源身份及内容版本去重，避免误删同名资源。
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

        /// <summary>移除指定资源版本。</summary>
        /// <param name="id">资源的稳定身份。</param>
        /// <param name="version">资源的内容版本。</param>
        /// <returns>实际移除指定版本时返回 true。</returns>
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
