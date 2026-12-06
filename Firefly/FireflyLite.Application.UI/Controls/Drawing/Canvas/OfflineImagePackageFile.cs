using System;
using System.IO;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>普通离线图片资源包的本地文件访问；不启动应用或访问设备。
    /// 同目录暂存并验证后发布，不以删除旧文件作为替换失败的后备方案。</summary>
    public static class OfflineImagePackageFile
    {
        public static OfflineImageResourceSet Open(string path)
        {
            string full=Normalize(path);
            using(var stream=new FileStream(full,FileMode.Open,FileAccess.Read,FileShare.Read))
                return OfflineImagePackage.Read(stream);
        }

        /// <summary>默认不覆盖已有文件。仅支持调用方明确选择的本地文件路径。
        /// 不提供跨进程并发编辑协调或断电持久性保证。</summary>
        public static void Save(string path,OfflineImageResourceSet document,bool overwrite=false)
        {
            if(document==null)throw new ArgumentNullException(nameof(document));
            string full=Normalize(path);
            string directory=Path.GetDirectoryName(full);
            if(!Directory.Exists(directory))throw new DirectoryNotFoundException(directory);
            if(!overwrite&&File.Exists(full))throw new IOException("目标文件已存在。");

            string temporary=Path.Combine(directory,".fimg-"+Guid.NewGuid().ToString("N")+".tmp");
            bool ownsTemporary=false;
            try
            {
                using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    ownsTemporary=true;
                    OfflineImagePackage.Write(stream,document);
                    stream.Flush(true);
                }
                // 完整重新读取并比对快照身份、元数据和摘要，再提交文件。
                var check=Open(temporary);
                Verify(document,check);
                if(overwrite&&File.Exists(full))
                    File.Replace(temporary,full,null);
                else
                    File.Move(temporary,full);
                ownsTemporary=false;
            }
            finally
            {
                if(ownsTemporary)
                {
                    // 仅清理本次成功创建的暂存文件；清理异常不掩盖写入失败。
                    try{File.Delete(temporary);}
                    catch(IOException){}
                    catch(UnauthorizedAccessException){}
                }
            }
        }

        private static string Normalize(string path)
        {
            if(string.IsNullOrWhiteSpace(path))throw new ArgumentException("文件路径不能为空。",nameof(path));
            string full=Path.GetFullPath(path);
            if(string.IsNullOrEmpty(Path.GetFileName(full)))
                throw new ArgumentException("必须指定文件路径。",nameof(path));
            return full;
        }

        private static void Verify(OfflineImageResourceSet expected,OfflineImageResourceSet actual)
        {
            if(expected.Info.DocumentId!=actual.Info.DocumentId||
                expected.Info.Title!=actual.Info.Title||
                expected.TotalBytes!=actual.TotalBytes||
                expected.Resources.Count!=actual.Resources.Count)
                throw new InvalidDataException("暂存文档验证失败。");
            for(int i=0;i<expected.Resources.Count;i++)
            {
                var a=expected.Resources[i];var b=actual.Resources[i];
                if(a.Reference.ResourceId!=b.Reference.ResourceId||
                    a.Reference.ContentVersion!=b.Reference.ContentVersion||
                    a.Reference.Format!=b.Reference.Format||
                    a.Reference.FileName!=b.Reference.FileName||
                    a.Reference.NativeAspectRatio!=b.Reference.NativeAspectRatio||
                    a.ByteLength!=b.ByteLength||
                    !StringComparer.Ordinal.Equals(a.Sha256,b.Sha256))
                    throw new InvalidDataException("暂存资源验证失败。");
            }
        }
    }
}
