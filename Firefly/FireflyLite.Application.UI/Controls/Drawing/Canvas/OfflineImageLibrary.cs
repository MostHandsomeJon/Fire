using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>独立图片资源列表的编辑服务。仅修改普通离线图片文档，
    /// 共享已有不可变资源字节；不包含对象位置、设备或运行配置。</summary>
    public sealed class OfflineImageLibrary
    {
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
            asset=null;
            var current=Session.Current;
            if(current==null)return ImagePreviewStatus.NoAsset;
            if(!ImageAssetImporter.TryFormat(path,out var format)||
                ImageAssetReference.GetKind(format)!=ImageSourceKind.Raster)
                return ImagePreviewStatus.AdapterUnavailable;
            if(current.Resources.Count>=ImageAssetStore.MaxVersions||
                current.TotalBytes>=ImageAssetStore.MaxTotalBytes)
                return ImagePreviewStatus.ResourceLimitExceeded;

            using(var temporary=new ImageAssetStore())
            {
                var result=new ImageAssetImporter(temporary).ImportFile(path,out var candidate);
                if(result!=ImagePreviewStatus.Ready)return result;
                if(temporary.TotalBytes>ImageAssetStore.MaxTotalBytes-current.TotalBytes)
                    return ImagePreviewStatus.ResourceLimitExceeded;
                var added=OfflineImageResourceSet.Capture(current.Info,new[]{candidate},temporary).Resources.Single();
                var resources=current.Resources.ToList();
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
