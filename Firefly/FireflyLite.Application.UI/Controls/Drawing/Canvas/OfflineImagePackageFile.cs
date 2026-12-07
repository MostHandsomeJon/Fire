using System;
using System.IO;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>普通离线图片资源包的本地文件访问；不启动应用或访问设备。
    /// 同目录暂存并验证后发布，不以删除旧文件作为替换失败的后备方案。</summary>
    public static class OfflineImagePackageFile
    {
        /// <summary>打开指定图片资源包。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <returns>校验后的完整快照。</returns>
        public static OfflineImageResourceSet Open(string path)
        {
            string full=Normalize(path);
            using(var stream=new FileStream(full,FileMode.Open,FileAccess.Read,FileShare.Read))
                return OfflineImagePackage.Read(stream);
        }

        /// <summary>默认不覆盖已有文件。仅支持调用方明确选择的本地文件路径。
        /// 不提供跨进程并发编辑协调或断电持久性保证。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="document">待处理的不可变文档快照。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        public static void Save(string path,OfflineImageResourceSet document,bool overwrite=false)
        {
            if(document==null)throw new ArgumentNullException(nameof(document));
            SaveVerified(path,overwrite,stream=>OfflineImagePackage.Write(stream,document),
                temporary=>document.HasSameContent(Open(temporary)));
        }

        /// <summary>暂存校验并正式发布。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        /// <param name="write">向暂存流写入完整内容的回调。</param>
        /// <param name="verify">回读暂存文件并验证内容的回调。</param>
        /// <param name="beforePublish">正式发布前的可选校验回调。</param>
        internal static void SaveVerified(string path,bool overwrite,Action<Stream> write,
            Func<string,bool> verify,Action beforePublish=null)
        {
            string full=Normalize(path);
            string directory=Path.GetDirectoryName(full);
            if(!Directory.Exists(directory))throw new DirectoryNotFoundException(directory);
            if(!overwrite&&File.Exists(full))throw new IOException("目标文件已存在。");

            // 同目录创建独立暂存文件，避免跨卷移动。
            string temporary=Path.Combine(directory,".fimg-"+Guid.NewGuid().ToString("N")+".tmp");
            bool ownsTemporary=false;
            try
            {
                using(var stream=new FileStream(temporary,FileMode.CreateNew,FileAccess.Write,FileShare.None))
                {
                    ownsTemporary=true;
                    write(stream);
                    stream.Flush(true);
                }
                // 完整重新读取并比对快照身份、元数据和摘要，再提交文件。
                if(!verify(temporary))throw new InvalidDataException("暂存文档内容验证失败。");
                // 回读验证后执行发布前检查，失败不替换正式文件。
                beforePublish?.Invoke();
                if(overwrite&&File.Exists(full))
                    File.Replace(temporary,full,null);
                else
                    File.Move(temporary,full);
                ownsTemporary=false;
            }
            finally
            {
                // 只清理本次创建的暂存文件。
                if(ownsTemporary)
                {
                    // 仅清理本次成功创建的暂存文件；清理异常不掩盖写入失败。
                    try{File.Delete(temporary);}
                    catch(IOException){}
                    catch(UnauthorizedAccessException){}
                }
            }
        }

        /// <summary>规范化文件路径。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <returns>规范化绝对路径。</returns>
        internal static string Normalize(string path)
        {
            if(string.IsNullOrWhiteSpace(path))throw new ArgumentException("文件路径不能为空。",nameof(path));
            string full=Path.GetFullPath(path);
            if(string.IsNullOrEmpty(Path.GetFileName(full)))
                throw new ArgumentException("必须指定文件路径。",nameof(path));
            return full;
        }

    }
}
