using System;
using System.Collections.Generic;
using System.IO;

namespace FireflyLite.Model.Project
{
    /// <summary>
    /// 通用离线文档原始资源条目传输。仅处理不透明字节和规范条目名称，
    /// 不解析资源格式、不访问外部路径、不执行文档中的任何内容。
    /// </summary>
    public static class ProjectPackageResourceContent
    {
        /// <summary>分段传输的固定缓冲区容量，不随声明长度增长。</summary>
        private const int BufferSize = 64 * 1024;

        /// <summary>绑定准确声明与仓库只读流的临时写入记录。</summary>
        private sealed class OpenedResource
        {
            /// <summary>正式资源声明。</summary>
            public ProjectPackageResource Resource { get; }
            /// <summary>独立游标的原始内容流。</summary>
            public Stream Content { get; }

            /// <summary>保存预检通过的资源及其独立内容流。</summary>
            /// <param name="resource">准确资源声明。</param>
            /// <param name="content">由仓库返回的只读流。</param>
            public OpenedResource(ProjectPackageResource resource, Stream content)
            {
                Resource = resource;
                Content = content;
            }
        }

        /// <summary>
        /// 向宿主提供的临时容器写入正式资源条目。失败时宿主必须丢弃整个临时容器；
        /// 本方法不负责外部事务提交，不承诺回滚已经写出的流。
        /// </summary>
        /// <param name="resources">完整正式资源声明。</param>
        /// <param name="store">源离线字节仓库。</param>
        /// <param name="createEntry">按规范条目名创建独立、空白、可写的流；返回后由本方法释放。</param>
        public static void WriteEntries(ProjectPackageResources resources, ProjectResourceStore store,
            Func<string, Stream> createEntry)
        {
            if (resources == null) throw new ArgumentNullException(nameof(resources));
            if (store == null) throw new ArgumentNullException(nameof(store));
            if (createEntry == null) throw new ArgumentNullException(nameof(createEntry));

            // 1、重新核对源仓库的容量策略，并预检全部资源。
            // 预先打开准确版本的独立只读流；仓库内容不可修改，已打开流不会因仓库释放失效。
            var checkedResources = new ProjectPackageResources(resources.Entries, store.Limits);
            var opened = new List<OpenedResource>();
            try
            {
                foreach (var resource in checkedResources.Entries)
                {
                    var status = store.VerifyContent(resource.Descriptor, resource.Digest);
                    RequireReady(status, resource);
                    status = store.TryOpen(resource.Descriptor, out var content);
                    RequireReady(status, resource);

                    // 成功取得流即纳入释放范围，再检查起点和实际长度。
                    opened.Add(new OpenedResource(resource, content));
                    if (content == null || !content.CanRead || !content.CanSeek ||
                        content.Position != 0 || content.Length != resource.Digest.ByteLength)
                        throw new InvalidDataException("源资源流不符合声明：" + resource.EntryName);
                }

                // 2、全部源资源验证成功后才请求目标条目。只使用派生名称，不传递原始显示文件名。
                var buffer = new byte[BufferSize];
                foreach (var item in opened)
                {
                    using (var destination = createEntry(item.Resource.EntryName))
                    {
                        if (destination == null || !destination.CanWrite)
                            throw new InvalidDataException("资源目标流不可写：" + item.Resource.EntryName);
                        if (destination.CanSeek && (destination.Position != 0 || destination.Length != 0))
                            throw new InvalidDataException("资源目标流必须为空：" + item.Resource.EntryName);

                        // 3、原始字节逐段复制，验证声明长度及末尾，不转换或追加内容。
                        long remaining = item.Resource.Digest.ByteLength;
                        while (remaining > 0)
                        {
                            int requested = (int)Math.Min(buffer.Length, remaining);
                            int count = ReadChunk(item.Content, buffer, 0, requested, item.Resource);
                            destination.Write(buffer, 0, count);
                            remaining -= count;
                        }
                        if (item.Content.ReadByte() != -1)
                            throw new InvalidDataException("源资源存在额外字节：" + item.Resource.EntryName);
                    }
                }
            }
            finally
            {
                // 4、无论预检、创建或传输是否失败，均释放已取得的仓库流。
                // 不释放调用方仓库，不修改其内容或登记状态。
                foreach (var item in opened) item.Content?.Dispose();
            }
        }

        /// <summary>从全部正式资源条目恢复独立候选仓库；任一失败均不返回部分候选。</summary>
        /// <param name="resources">已解码的正式资源声明。</param>
        /// <param name="directory">经过预检的完整容器目录。</param>
        /// <param name="openEntry">按准确规范名称打开独立可读流；返回后由本方法释放。</param>
        /// <param name="limits">候选仓库容量策略，默认采用既有统一限制。</param>
        /// <returns>全部资源通过字节长度和摘要验证的独立仓库，由调用方释放。</returns>
        public static ProjectResourceStore ReadEntries(ProjectPackageResources resources,
            ProjectPackageDirectory directory, Func<string, Stream> openEntry, ProjectResourceLimits limits = null)
        {
            if (resources == null) throw new ArgumentNullException(nameof(resources));
            if (directory == null) throw new ArgumentNullException(nameof(directory));
            if (openEntry == null) throw new ArgumentNullException(nameof(openEntry));
            limits = limits ?? new ProjectResourceLimits();

            // 1、在请求任何条目之前核对正式清单、目录及目标仓库容量。
            var checkedResources = new ProjectPackageResources(resources.Entries, limits);
            checkedResources.ValidateDirectory(directory);
            var candidate = new ProjectResourceStore(limits);
            try
            {
                foreach (var resource in checkedResources.Entries)
                {
                    // 2、仅按准确版本读取，不回退至其他文件名或内容版本。
                    // 允许不可定位的顺序解压流，不依赖其 Length 或 Position。
                    using (var source = openEntry(resource.EntryName))
                    {
                        if (source == null || !source.CanRead)
                            throw new InvalidDataException("资源条目缺失或不可读：" + resource.EntryName);
                        if (source.CanSeek && (source.Position != 0 || source.Length != resource.Digest.ByteLength))
                            throw new InvalidDataException("资源流起点或长度无效：" + resource.EntryName);

                        // 3、已完成单项及合计容量检查；只分配声明长度，循环允许合法短读取。
                        // 最后额外读取一个字节，拒绝实际内容超出声明的情况。
                        var bytes = new byte[checked((int)resource.Digest.ByteLength)];
                        int offset = 0;
                        while (offset < bytes.Length)
                        {
                            int requested = Math.Min(BufferSize, bytes.Length - offset);
                            offset += ReadChunk(source, bytes, offset, requested, resource);
                        }
                        if (source.ReadByte() != -1)
                            throw new InvalidDataException("资源条目存在额外字节：" + resource.EntryName);

                        // 4、复用仓库的独占副本及摘要登记边界，禁止未经验证的内容进入候选。
                        RequireReady(candidate.RegisterVerified(resource.Descriptor, bytes, resource.Digest), resource);
                    }
                }
                // 5、全部条目成功后才交付新仓库；现有工程及源容器不受修改。
                return candidate;
            }
            catch
            {
                candidate.Dispose();
                throw;
            }
        }

        /// <summary>读取一段内容，拒绝截断和不符合流契约的返回计数。</summary>
        /// <param name="source">原始资源内容流。</param>
        /// <param name="buffer">目标缓冲区。</param>
        /// <param name="offset">写入偏移。</param>
        /// <param name="requested">本次允许的最大字节数。</param>
        /// <param name="resource">用于准确定位异常的声明。</param>
        /// <returns>本次实际读取的正字节数。</returns>
        private static int ReadChunk(Stream source, byte[] buffer, int offset, int requested,
            ProjectPackageResource resource)
        {
            int count = source.Read(buffer, offset, requested);
            if (count == 0) throw new EndOfStreamException("资源条目提前结束：" + resource.EntryName);
            if (count < 0 || count > requested)
                throw new InvalidDataException("资源流读取计数无效：" + resource.EntryName);
            return count;
        }

        /// <summary>将仓库失败状态转换为带准确条目身份的文档异常。</summary>
        /// <param name="status">仓库操作结果。</param>
        /// <param name="resource">正在处理的正式资源。</param>
        private static void RequireReady(ProjectResourceStoreStatus status, ProjectPackageResource resource)
        {
            if (status != ProjectResourceStoreStatus.Ready)
                throw new InvalidDataException("资源条目处理失败：" + resource.EntryName + " / " + status);
        }
    }
}
