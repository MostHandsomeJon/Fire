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
        public OfflineImageResourceSet Images { get; }
        public string Notes { get; }
        public OfflineDocument(OfflineImageResourceSet images,string notes)
        {
            Images=images??throw new ArgumentNullException(nameof(images));
            Notes=notes??throw new ArgumentNullException(nameof(notes));
            if(Utf8.GetByteCount(notes)>MaxNotesBytes)
                throw new ArgumentException("文档说明长度超限。",nameof(notes));
        }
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

        public static void Write(Stream destination,OfflineDocument document)
        {
            if(destination==null)throw new ArgumentNullException(nameof(destination));
            if(document==null)throw new ArgumentNullException(nameof(document));
            if(!destination.CanWrite)throw new ArgumentException("目标流不可写。",nameof(destination));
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
                byte[] hash;
                using(var sha=SHA256.Create())hash=sha.ComputeHash(bytes,0,length);
                using(var writer=new BinaryWriter(destination,OfflineDocument.Utf8,true))
                {
                    writer.Write(Magic);writer.Write(SchemaVersion);writer.Write(length);
                    writer.Write(hash);writer.Write(bytes,0,length);
                }
            }
        }

        public static OfflineDocument Read(Stream source)
        {
            if(source==null)throw new ArgumentNullException(nameof(source));
            if(!source.CanRead)throw new ArgumentException("源流不可读。",nameof(source));
            try
            {
                using(var reader=new BinaryReader(source,OfflineDocument.Utf8,true))
                {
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

        private static byte[] ReadExact(BinaryReader reader,int count)
        {
            if(reader.BaseStream.CanSeek&&reader.BaseStream.Length-reader.BaseStream.Position<count)
                throw new EndOfStreamException("文档提前结束。");
            var bytes=reader.ReadBytes(count);
            if(bytes.Length!=count)throw new EndOfStreamException("文档提前结束。");
            return bytes;
        }

        private static bool Equal(byte[] a,byte[] b)
        {
            if(a.Length!=b.Length)return false;
            for(int i=0;i<a.Length;i++)if(a[i]!=b[i])return false;
            return true;
        }
    }

    internal sealed class OfflineDocumentConflictException : IOException
    {
        public OfflineDocumentConflictException() : base("当前文档文件已被外部修改或移除。"){}
    }

    public static class OfflineDocumentFile
    {
        public static OfflineDocument Open(string path)
        {
            string full=OfflineImagePackageFile.Normalize(path);
            using(var stream=new FileStream(full,FileMode.Open,FileAccess.Read,FileShare.Read))
                return OfflineDocumentCodec.Read(stream);
        }

        /// <summary>显式导入旧图片资源包；保留资源身份，生成空说明的普通文档。
        /// 不修改原文件，不将旧格式伪装为当前格式。</summary>
        public static OfflineDocument ImportImagePackage(string path)
            => new OfflineDocument(OfflineImagePackageFile.Open(path),string.Empty);

        public static void Save(string path,OfflineDocument document,bool overwrite=false)
        {
            if(document==null)throw new ArgumentNullException(nameof(document));
            SaveChecked(path,document,overwrite,null);
        }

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
        private OfflineDocument _saved;
        public bool HasDocument => Current!=null;
        public bool HasSavedSnapshot => _saved!=null;
        public bool IsDirty => Current!=null&&!Current.HasSameContent(_saved);

        public OfflineImageDocumentResult TryNew(OfflineDocument document,bool discardUnsaved=false)
        {
            if(document==null)return OfflineImageDocumentResult.InvalidContent;
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            Current=document;FilePath=null;_saved=null;
            return OfflineImageDocumentResult.Success;
        }

        public OfflineImageDocumentResult TryOpen(string path,bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            return OfflineImageDocumentSession.ExecuteFileOperation(()=>
            {
                string full=OfflineImagePackageFile.Normalize(path);
                var candidate=OfflineDocumentFile.Open(full);
                Current=candidate;_saved=candidate;FilePath=full;
                return OfflineImageDocumentResult.Success;
            });
        }

        /// <summary>将旧资源包导入为尚未保存的文档，不继承旧文件保存路径。</summary>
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
        public OfflineImageDocumentResult TryReload(bool discardUnsaved=false)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(FilePath==null)return OfflineImageDocumentResult.SavePathRequired;
            return TryOpen(FilePath,discardUnsaved);
        }

        public OfflineImageDocumentResult TryReplace(OfflineDocument candidate)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(!BelongsToCurrent(candidate))return OfflineImageDocumentResult.InvalidContent;
            if(!Current.HasSameContent(candidate))Current=candidate;
            return OfflineImageDocumentResult.Success;
        }

        /// <summary>比较当前磁盘文档与上次保存/打开的快照，不修改会话。</summary>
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

        public OfflineImageDocumentResult TrySaveAs(string path,bool overwrite=false,
            bool allowExternalChange=false)
            => TrySaveCandidateAs(path,Current,overwrite,allowExternalChange);

        public OfflineImageDocumentResult TrySaveCandidateAs(string path,OfflineDocument candidate,bool overwrite=false,
            bool allowExternalChange=false)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(!BelongsToCurrent(candidate))return OfflineImageDocumentResult.InvalidContent;
            return OfflineImageDocumentSession.ExecuteFileOperation(()=>
            {
                string full=OfflineImagePackageFile.Normalize(path);
                bool tracked=_saved!=null&&StringComparer.OrdinalIgnoreCase.Equals(full,FilePath);
                Action guard=tracked&&!allowExternalChange?(Action)(()=>RequireUnchangedFile(full)):null;
                guard?.Invoke();
                if(!overwrite&&File.Exists(full))return OfflineImageDocumentResult.DestinationExists;
                OfflineDocumentFile.SaveChecked(full,candidate,overwrite,guard);
                Current=candidate;_saved=candidate;FilePath=full;
                return OfflineImageDocumentResult.Success;
            });
        }

        public OfflineImageDocumentResult TrySave(bool overwrite=false,bool allowExternalChange=false)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(FilePath==null)return OfflineImageDocumentResult.SavePathRequired;
            return TrySaveAs(FilePath,overwrite,allowExternalChange);
        }

        /// <summary>恢复内存中最后一次成功保存/打开的快照，不读取或覆盖磁盘。</summary>
        public OfflineImageDocumentResult TryRevert(bool discardUnsaved=false)
        {
            if(!HasDocument)return OfflineImageDocumentResult.NoDocument;
            if(_saved==null)return OfflineImageDocumentResult.SavePathRequired;
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            Current=_saved;
            return OfflineImageDocumentResult.Success;
        }

        public OfflineImageDocumentResult TryClose(bool discardUnsaved=false)
        {
            if(IsDirty&&!discardUnsaved)return OfflineImageDocumentResult.UnsavedChanges;
            Current=null;_saved=null;FilePath=null;
            return OfflineImageDocumentResult.Success;
        }

        private bool BelongsToCurrent(OfflineDocument candidate)=>
            candidate!=null&&candidate.DocumentId==Current.DocumentId;
    }
}
