using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>普通离线文档：文字说明及图片原始资源。没有设备、坐标、运行或加工配置。</summary>
    public sealed class OfflineDocument
    {
        public const int MaxNotesBytes=64*1024;
        public Guid DocumentId => Images.Info.DocumentId;
        public string Title => Images.Info.Title;
        internal static readonly Encoding Utf8=new UTF8Encoding(false,true);
        /// <summary>不可变图片资源快照。</summary>
        public OfflineImageResourceSet Images { get; }
        /// <summary>持久化文字说明。</summary>
        public string Notes { get; }
        /// <summary>建立不可变文档。</summary>
        /// <param name="images">不可变图片资源集合。</param>
        /// <param name="notes">文档文字说明。</param>
        public OfflineDocument(OfflineImageResourceSet images,string notes)
        {
            Images=images??throw new ArgumentNullException(nameof(images));
            Notes=notes??throw new ArgumentNullException(nameof(notes));
            if(Utf8.GetByteCount(notes)>MaxNotesBytes)
                throw new ArgumentException("文档说明长度超限。",nameof(notes));
        }
        /// <summary>比较持久化内容。</summary>
        /// <param name="other">用于比较的另一份快照，可为空。</param>
        /// <returns>持久化内容完全一致时返回 true。</returns>
        public bool HasSameContent(OfflineDocument other)=>
            other!=null&&StringComparer.Ordinal.Equals(Notes,other.Notes)&&Images.HasSameContent(other.Images);
    }

    /// <summary>版本化单流普通文档封装。完整载荷摘要用于检测损坏，不认证来源。
    /// 有界内存缓冲；调用方拥有传入流。没有外部路径或可执行内容解析。</summary>
    public static class OfflineDocumentCodec
    {
        public const int SchemaVersion=1;
        public const int MaxPayloadBytes=70*1024*1024;
        private static readonly byte[] Magic=Encoding.ASCII.GetBytes("ODOC0001");

        /// <summary>写入完整版本化文档。</summary>
        /// <param name="destination">调用方拥有的可写目标流。</param>
        /// <param name="document">待处理的不可变文档快照。</param>
        public static void Write(Stream destination,OfflineDocument document)
        {
            if(destination==null)throw new ArgumentNullException(nameof(destination));
            if(document==null)throw new ArgumentNullException(nameof(document));
            if(!destination.CanWrite)throw new ArgumentException("目标流不可写。",nameof(destination));
            // 先在内存构造有界载荷，校验后再写外层头部。
            using(var payload=new MemoryStream())
            {
                using(var writer=new BinaryWriter(payload,OfflineDocument.Utf8,true))
                {
                    var notes=OfflineDocument.Utf8.GetBytes(document.Notes);
                    writer.Write(notes.Length);writer.Write(notes);
                    writer.Flush();
                    OfflineImagePackage.Write(payload,document.Images);
                }
                if(payload.Length>MaxPayloadBytes)throw new InvalidDataException("文档载荷超限。");
                int length=(int)payload.Length;
                byte[] bytes=payload.GetBuffer();
                // 摘要覆盖完整载荷，仅用于损坏检查而非来源认证。
                byte[] hash;
                using(var sha=SHA256.Create())hash=sha.ComputeHash(bytes,0,length);
                using(var writer=new BinaryWriter(destination,OfflineDocument.Utf8,true))
                {
                    writer.Write(Magic);writer.Write(SchemaVersion);writer.Write(length);
                    writer.Write(hash);writer.Write(bytes,0,length);
                }
            }
        }

        /// <summary>校验并读取文档。</summary>
        /// <param name="source">调用方拥有的可读源流或待排序集合。</param>
        /// <returns>校验后的完整快照。</returns>
        public static OfflineDocument Read(Stream source)
        {
            if(source==null)throw new ArgumentNullException(nameof(source));
            if(!source.CanRead)throw new ArgumentException("源流不可读。",nameof(source));
            try
            {
                using(var reader=new BinaryReader(source,OfflineDocument.Utf8,true))
                {
                    // 先检查文件标识及版本，再按限定长度分配。
                    var magic=ReadExact(reader,Magic.Length);
                    if(!Equal(magic,Magic)||reader.ReadInt32()!=SchemaVersion)
                        throw new InvalidDataException("未知文档格式或版本。");
                    int length=reader.ReadInt32();
                    if(length<=0||length>MaxPayloadBytes)throw new InvalidDataException("文档载荷长度无效。");
                    var expected=ReadExact(reader,32);
                    var payload=ReadExact(reader,length);
                    if(source.ReadByte()!=-1)throw new InvalidDataException("文档包含未声明尾部数据。");
                    byte[] actual;
                    using(var sha=SHA256.Create())actual=sha.ComputeHash(payload);
                    // 摘要正确仍需解析内部字段，不能仅凭摘要接受文件。
                    if(!Equal(expected,actual))throw new InvalidDataException("文档完整性校验失败。");
                    using(var body=new MemoryStream(payload,false))
                    using(var fields=new BinaryReader(body,OfflineDocument.Utf8,true))
                    {
                        int n=fields.ReadInt32();
                        if(n<0||n>OfflineDocument.MaxNotesBytes)
                            throw new InvalidDataException("文档说明长度超限。");
                        string notes=OfflineDocument.Utf8.GetString(ReadExact(fields,n));
                        return new OfflineDocument(OfflineImagePackage.Read(body),notes);
                    }
                }
            }
            catch(ArgumentException ex){throw new InvalidDataException("文档元数据无效。",ex);}
        }

        /// <summary>精确读取字节。</summary>
        /// <param name="reader">当前二进制读取器。</param>
        /// <param name="count">需要精确读取的字节数。</param>
        /// <returns>指定长度的完整字节数组。</returns>
        private static byte[] ReadExact(BinaryReader reader,int count)
        {
            if(reader.BaseStream.CanSeek&&reader.BaseStream.Length-reader.BaseStream.Position<count)
                throw new EndOfStreamException("文档提前结束。");
            var bytes=reader.ReadBytes(count);
            if(bytes.Length!=count)throw new EndOfStreamException("文档提前结束。");
            return bytes;
        }

        /// <summary>逐字节比较标识或摘要。</summary>
        /// <param name="a">第一个比较对象。</param>
        /// <param name="b">第二个比较对象。</param>
        /// <returns>两个字节序列一致时返回 true。</returns>
        private static bool Equal(byte[] a,byte[] b)
        {
            if(a.Length!=b.Length)return false;
            for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
            return true;
        }
    }

    internal sealed class OfflineDocumentConflictException : IOException
    {
        /// <summary>构造外部文件冲突异常。</summary>
        public OfflineDocumentConflictException() : base("当前文档文件已被外部修改或移除。"){}
    }

    public static class OfflineDocumentFile
    {
        /// <summary>读取普通文档文件。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <returns>校验后的完整快照。</returns>
        public static OfflineDocument Open(string path)
        {
            string full=OfflineImagePackageFile.Normalize(path);
            using(var stream=new FileStream(full,FileMode.Open,FileAccess.Read,FileShare.Read))
                return OfflineDocumentCodec.Read(stream);
        }

        /// <summary>显式导入旧图片资源包；保留资源身份，生成空说明的普通文档。
        /// 不修改原文件，不将旧格式伪装为当前格式。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <returns>校验后的完整快照。</returns>
        public static OfflineDocument ImportImagePackage(string path)
            => new OfflineDocument(OfflineImagePackageFile.Open(path),string.Empty);

        /// <summary>验证后保存文档。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="document">待处理的不可变文档快照。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        public static void Save(string path,OfflineDocument document,bool overwrite=false)
        {
            if(document==null)throw new ArgumentNullException(nameof(document));
            SaveChecked(path,document,overwrite,null);
        }

        /// <summary>保存并执行可选发布前校验。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="document">待处理的不可变文档快照。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        /// <param name="beforePublish">正式发布前的可选校验回调。</param>
        internal static void SaveChecked(string path,OfflineDocument document,bool overwrite,Action beforePublish)
        {
            if(document==null)throw new ArgumentNullException(nameof(document));
            OfflineImagePackageFile.SaveVerified(path,overwrite,
                stream=>OfflineDocumentCodec.Write(stream,document),
                temporary=>document.HasSameContent(Open(temporary)),beforePublish);
        }
    }

    /// <summary>独立普通文档的单线程会话。文件操作成功后才发布正式快照。
    /// 不访问设备、主工程或外部资源；不提供跨进程编辑协调。</summary>
    public sealed class OfflineDocumentSession
    {
        public OfflineDocument Current { get; private set; }
        public string FilePath { get; private set; }
        /// <summary>最后一次成功保存或打开的文档基线。</summary>
        private OfflineDocument _saved;
        public bool HasDocument => Current!=null;
        public bool HasSavedSnapshot => _saved!=null;
        public bool IsDirty => Current!=null&&!Current.HasSameContent(_saved);

        /// <summary>新建会话文档。</summary>
        /// <param name="document">待处理的不可变文档快照。</param>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryNew(OfflineDocument document,bool discardUnsaved=false)
        {
            if(document==null)return OfflineImageDocumentResult.InvalidContent;
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            Current=document;FilePath=null;_saved=null;
            return OfflineImageDocumentResult.Success;
        }

        /// <summary>打开文件并更新基线。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryOpen(string path,bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return OfflineImageDocumentSession.ExecuteFileOperation(()=>
            {
                string full=OfflineImagePackageFile.Normalize(path);
                var candidate=OfflineDocumentFile.Open(full);
                // 文件操作成功后才更新正式快照、保存基线及路径。
                Current=candidate;_saved=candidate;FilePath=full;
                return OfflineImageDocumentResult.Success;
            });
        }

        /// <summary>将旧资源包导入为尚未保存的文档，不继承旧文件保存路径。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryImportImagePackage(string path,bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return OfflineImageDocumentSession.ExecuteFileOperation(()=>
            {
                var candidate=OfflineDocumentFile.ImportImagePackage(path);
                return TryNew(candidate,discardUnsaved);
            });
        }

        /// <summary>重新读取当前路径。失败时保留当前文档及已保存快照。</summary>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryReload(bool discardUnsaved=false)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(FilePath==null)return OfflineImageDocumentResult.SavePathRequired;
            return TryOpen(FilePath,discardUnsaved);
        }

        /// <summary>验证身份并替换内存快照。</summary>
        /// <param name="candidate">待验证的候选快照，必须属于当前文档。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryReplace(OfflineDocument candidate)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(!BelongsToCurrent(candidate))return OfflineImageDocumentResult.InvalidContent;
            if(!Current.HasSameContent(candidate))Current=candidate;
            return OfflineImageDocumentResult.Success;
        }

        /// <summary>比较当前磁盘文档与上次保存/打开的快照，不修改会话。</summary>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult CheckExternalChange()
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(FilePath==null||_saved==null)return OfflineImageDocumentResult.SavePathRequired;
            return OfflineImageDocumentSession.ExecuteFileOperation(()=>
            {
                RequireUnchangedFile(FilePath);
                return OfflineImageDocumentResult.Success;
            });
        }

        /// <summary>检查磁盘内容与已保存快照是否一致。</summary>
        /// <param name="path">指定的文件路径。</param>
        private void RequireUnchangedFile(string path)
        {
            OfflineDocument disk;
            try{disk=OfflineDocumentFile.Open(path);}
            catch(FileNotFoundException){throw new OfflineDocumentConflictException();}
            catch(DirectoryNotFoundException){throw new OfflineDocumentConflictException();}
            catch(EndOfStreamException){throw new OfflineDocumentConflictException();}
            catch(InvalidDataException){throw new OfflineDocumentConflictException();}
            if(!_saved.HasSameContent(disk))throw new OfflineDocumentConflictException();
        }

        /// <summary>另存为文档。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        /// <param name="allowExternalChange">是否明确允许忽略外部文件变化检查。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TrySaveAs(string path,bool overwrite=false,
            bool allowExternalChange=false)
            => TrySaveCandidateAs(path,Current,overwrite,allowExternalChange);

        /// <summary>保存候选并在成功后发布。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="candidate">待验证的候选快照，必须属于当前文档。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        /// <param name="allowExternalChange">是否明确允许忽略外部文件变化检查。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TrySaveCandidateAs(string path,OfflineDocument candidate,bool overwrite=false,
            bool allowExternalChange=false)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(!BelongsToCurrent(candidate))return OfflineImageDocumentResult.InvalidContent;
            return OfflineImageDocumentSession.ExecuteFileOperation(()=>
            {
                string full=OfflineImagePackageFile.Normalize(path);
                bool tracked=_saved!=null&&StringComparer.OrdinalIgnoreCase.Equals(full,FilePath);
                // 仅当前已保存路径需要检测外部变化；另存为按独立文件处理。
                Action guard=tracked&&!allowExternalChange?(Action)(()=>RequireUnchangedFile(full)):null;
                guard?.Invoke();
                if(!overwrite&&File.Exists(full))return OfflineImageDocumentResult.DestinationExists;
                OfflineDocumentFile.SaveChecked(full,candidate,overwrite,guard);
                Current=candidate;_saved=candidate;FilePath=full;
                return OfflineImageDocumentResult.Success;
            });
        }

        /// <summary>保存当前路径。</summary>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        /// <param name="allowExternalChange">是否明确允许忽略外部文件变化检查。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TrySave(bool overwrite=false,bool allowExternalChange=false)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(FilePath==null)return OfflineImageDocumentResult.SavePathRequired;
            return TrySaveAs(FilePath,overwrite,allowExternalChange);
        }

        /// <summary>恢复内存中最后一次成功保存/打开的快照，不读取或覆盖磁盘。</summary>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryRevert(bool discardUnsaved=false)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(_saved==null)return OfflineImageDocumentResult.SavePathRequired;
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            Current=_saved;
            return OfflineImageDocumentResult.Success;
        }

        /// <summary>关闭并清除会话。</summary>
        /// <param name="discardUnsaved">是否明确允许放弃未保存内容。</param>
        /// <returns>操作结果，非成功时保留相关会话状态。</returns>
        public OfflineImageDocumentResult TryClose(bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            Current=null;_saved=null;FilePath=null;
            return OfflineImageDocumentResult.Success;
        }

        /// <summary>检查候选文档身份。</summary>
        /// <param name="candidate">待验证的候选快照，必须属于当前文档。</param>
        /// <returns>文档身份一致时返回 true。</returns>
        private bool BelongsToCurrent(OfflineDocument candidate)=>
            candidate!=null&&candidate.DocumentId==Current.DocumentId;
    }
}
