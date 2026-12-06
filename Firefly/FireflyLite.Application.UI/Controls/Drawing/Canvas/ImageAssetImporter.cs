using System;
using System.IO;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>离线图片导入：有界读取、实际预检、登记成功后交由宿主暂存。
    /// 不修改正式对象、不持久化工程、不保留外部文件路径。</summary>
    public sealed class ImageAssetImporter
    {
        private readonly ImageAssetStore _store;
        public ImageAssetImporter(ImageAssetStore store)
        {
            _store=store??throw new ArgumentNullException(nameof(store));
        }

        public ImagePreviewStatus ImportFile(string path,out ImageAssetReference asset)
        {
            asset=null;
            try
            {
                using(var stream=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read))
                    return Import(stream,Path.GetFileName(path),out asset);
            }
            catch(IOException){return ImagePreviewStatus.Failed;}
            catch(UnauthorizedAccessException){return ImagePreviewStatus.Failed;}
            catch(ArgumentException){return ImagePreviewStatus.InvalidContent;}
            catch(NotSupportedException){return ImagePreviewStatus.InvalidContent;}
        }

        /// <summary>借用当前流，不关闭；仅支持从流当前位置开始读取。</summary>
        public ImagePreviewStatus Import(Stream source,string fileName,out ImageAssetReference asset)
        {
            asset=null;
            if(source==null||!source.CanRead||string.IsNullOrWhiteSpace(fileName))
                return ImagePreviewStatus.InvalidContent;
            if(!TryFormat(fileName,out var format))return ImagePreviewStatus.AdapterUnavailable;
            if(format==ImageAssetFormat.Ai)return ImagePreviewStatus.AdapterUnavailable;
            ImageAssetReference candidate=null;
            bool registered=false,accepted=false;
            try
            {
                using(var buffer=new MemoryStream())
                {
                    byte[] block=new byte[8192];
                    int n;
                    while((n=source.Read(block,0,block.Length))>0)
                    {
                        if(buffer.Length+n>ImageAssetStore.MaxAssetBytes)
                            return ImagePreviewStatus.ResourceLimitExceeded;
                        buffer.Write(block,0,n);
                    }
                    candidate=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),fileName,format);
                    var status=_store.Register(candidate,buffer.ToArray());
                    if(status!=ImagePreviewStatus.Ready)return status;
                    registered=true;
                }
                var probe=new ImageObject();
                probe.ReplaceAsset(candidate);
                var result=ImagePreviewService.CreateScreenPreview(_store).Check(new ImagePreviewRequest(probe));
                if(result!=ImagePreviewStatus.Ready)return result;
                asset=candidate;accepted=true;
                return ImagePreviewStatus.Ready;
            }
            catch(IOException){return ImagePreviewStatus.Failed;}
            catch(ArgumentException){return ImagePreviewStatus.InvalidContent;}
            catch(OutOfMemoryException){return ImagePreviewStatus.ResourceLimitExceeded;}
            finally
            {
                if(registered&&!accepted)_store.Remove(candidate);
            }
        }

        public static bool TryFormat(string name,out ImageAssetFormat format)
        {
            format=default(ImageAssetFormat);
            if(string.IsNullOrWhiteSpace(name))return false;
            string extension;
            try{extension=Path.GetExtension(name).ToLowerInvariant();}
            catch(ArgumentException){return false;}
            switch(extension)
            {
                case ".png":format=ImageAssetFormat.Png;return true;
                case ".jpg":case ".jpeg":format=ImageAssetFormat.Jpeg;return true;
                case ".bmp":format=ImageAssetFormat.Bmp;return true;
                case ".tif":case ".tiff":format=ImageAssetFormat.Tiff;return true;
                case ".gif":format=ImageAssetFormat.Gif;return true;
                case ".tga":format=ImageAssetFormat.Tga;return true;
                case ".svg":format=ImageAssetFormat.Svg;return true;
                case ".dxf":format=ImageAssetFormat.Dxf;return true;
                case ".plt":format=ImageAssetFormat.Plt;return true;
                case ".ai":format=ImageAssetFormat.Ai;return true;
                default:return false;
            }
        }
    }
}
