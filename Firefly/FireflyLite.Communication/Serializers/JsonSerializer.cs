using System;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using FireflyLite.Communication.Core;
using Newtonsoft.Json;

namespace FireflyLite.Communication.Serializers
{
    /// <summary>
    /// JSON序列化器
    /// <para>
    /// 使用Newtonsoft.Json库实现JSON格式的序列化和反序列化。
    /// </para>
    /// <para>
    /// 特点：
    /// - 可读性强，便于调试和日志记录
    /// - 跨语言兼容性好
    /// - 性能适中，适合中小规模数据
    /// - 支持复杂的对象图和循环引用
    /// </para>
    /// <para>
    /// 使用场景：
    /// - Web API通信
    /// - 配置文件序列化
    /// - 调试和日志记录
    /// - 需要跨语言兼容的场景
    /// </para>
    /// <para>
    /// 错误处理：
    /// - 序列化失败时抛出 JsonSerializationException
    /// - 反序列化失败时抛出 JsonSerializationException
    /// - 空参数时抛出 ArgumentNullException
    /// </para>
    /// </summary>
    public class JsonSerializer : ISerializer
    {
        // Newtonsoft 的 MaxDepth 只限制读取。写入也必须在进入容器前拒绝过深结构，避免先递归耗尽调用栈。
        private sealed class DepthLimitedJsonWriter : JsonTextWriter
        {
            private readonly int _maxDepth;
            private int _depth;
            public DepthLimitedJsonWriter(TextWriter output, int maxDepth) : base(output) { _maxDepth = maxDepth; }
            private void EnterContainer()
            {
                if (_depth >= _maxDepth) throw new JsonSerializationException("JSON输出结构超过配置深度");
                _depth++;
            }
            public override void WriteStartObject() { EnterContainer(); base.WriteStartObject(); }
            public override void WriteStartArray() { EnterContainer(); base.WriteStartArray(); }
            public override void WriteStartConstructor(string name) { EnterContainer(); base.WriteStartConstructor(name); }
            public override void WriteEndObject() { base.WriteEndObject(); _depth--; }
            public override void WriteEndArray() { base.WriteEndArray(); _depth--; }
            public override void WriteEndConstructor() { base.WriteEndConstructor(); _depth--; }
            // 原始片段绕过容器计数，无法获得同等结构保证；显式拒绝，而不是允许转换器偷偷穿透深度限制。
            public override void WriteRaw(string json) { throw new JsonSerializationException("通信JSON禁止未校验的原始JSON片段"); }
            public override void WriteRawValue(string json) { throw new JsonSerializationException("通信JSON禁止未校验的原始JSON片段"); }
        }

        private sealed class BoundedJsonStream : MemoryStream
        {
            private readonly int _limit;
            private bool _aborted;
            public BoundedJsonStream(int limit) : base(Math.Min(limit, 4096)) { _limit = limit; }
            public void Abort() { _aborted = true; }
            public override void Write(byte[] buffer, int offset, int count)
            {
                if (_aborted) return;
                if (count > _limit - Length) throw new JsonSerializationException("JSON载荷超过配置容量");
                // MemoryStream 默认倍增容量可能越过预算；在写入前显式限制暂存容量。
                long required = Length + count;
                if (required > Capacity) Capacity = (int)Math.Min(_limit, Math.Max(required, (long)Capacity * 2));
                base.Write(buffer, offset, count);
            }
            public override void WriteByte(byte value)
            {
                var one = new[] { value }; Write(one, 0, 1);
            }
        }

        /// <summary>
        /// JSON序列化设置
        /// <para>用于配置序列化行为（日期格式、循环引用处理等）</para>
        /// </summary>
        private readonly JsonSerializerSettings _settings;

        /// <summary>
        /// 最大载荷字节数
        /// <para>限制单个JSON消息的最大大小，防止内存耗尽</para>
        /// </summary>
        private readonly int _maxPayloadBytes = 4 * 1024 * 1024;

        /// <summary>
        /// 最大载荷字节数
        /// </summary>
        public int MaxPayloadBytes => _maxPayloadBytes;
        /// <summary>
        /// 自定义最大载荷构造函数
        /// </summary>
        /// <param name="maxPayloadBytes">最大载荷字节数</param>
        public JsonSerializer(int maxPayloadBytes) : this()
        {
            // 1. 验证最大载荷字节数
            if (maxPayloadBytes < 1)
            {
                throw new ArgumentOutOfRangeException(nameof(maxPayloadBytes));
            }

            // 2. 设置最大载荷字节数
            _maxPayloadBytes = maxPayloadBytes;
        }

        /// <summary>
        /// 默认构造函数
        /// <para>
        /// 使用默认的序列化设置：
        /// - 忽略null值
        /// - 日期格式：yyyy-MM-dd HH:mm:ss
        /// - 忽略循环引用
        /// </para>
        /// </summary>
        public JsonSerializer()
        {
            // 初始化JSON序列化设置
            _settings = new JsonSerializerSettings
            {
                // 1. 忽略空值，减少序列化数据量
                NullValueHandling = NullValueHandling.Ignore,

                // 2. 设置日期时间格式为标准格式
                DateFormatString = "yyyy-MM-dd HH:mm:ss",

                // 3. 忽略循环引用，避免序列化循环引用对象时出错
                ReferenceLoopHandling = ReferenceLoopHandling.Ignore,

                // 4. 禁用类型名称处理（安全考虑）
                TypeNameHandling = TypeNameHandling.None,

                // 5. 设置最大深度为 64 层
                MaxDepth = 64,

                // 6. 启用额外内容检查（安全考虑）
                CheckAdditionalContent = true
            };
        }

        /// <summary>
        /// 自定义构造函数
        /// <para>
        /// 允许传入自定义的序列化设置。
        /// </para>
        /// </summary>
        /// <param name="settings">JSON序列化设置</param>
        /// <exception cref="ArgumentNullException">settings 参数为 null</exception>
        public JsonSerializer(JsonSerializerSettings settings)
        {
            // 1. 参数验证
            if (settings == null)
            {
                throw new ArgumentNullException(nameof(settings));
            }

            // 2. 安全检查：禁止根据输入中的类型名称创建对象（防止反序列化攻击）
            if (settings.TypeNameHandling != TypeNameHandling.None)
            {
                throw new ArgumentException("通信JSON禁止根据输入中的类型名称创建对象", nameof(settings));
            }

            // 3. 复制设置，防止调用方事后修改 TypeNameHandling 绕过入口限制
            _settings = new JsonSerializerSettings();
            foreach (var property in typeof(JsonSerializerSettings).GetProperties())
            {
                if (property.CanRead && property.CanWrite && property.GetIndexParameters().Length == 0)
                {
                    property.SetValue(_settings, property.GetValue(settings));
                }
            }

            // 4. 复制转换器列表
            _settings.Converters = new System.Collections.Generic.List<JsonConverter>(settings.Converters);

            // 5. 设置最大深度
            _settings.MaxDepth = settings.MaxDepth ?? 64;

            // 6. 启用额外内容检查
            _settings.CheckAdditionalContent = true;
        }

        /// <summary>
        /// 序列化器名称
        /// </summary>
        public string Name => "JSON";

        /// <summary>
        /// 序列化对象为字节数组（同步）
        /// <para>
        /// 将对象序列化为JSON字符串，然后转换为UTF-8字节数组。
        /// </para>
        /// <para>
        /// 错误处理：
        /// - 如果 obj 为 null，抛出 ArgumentNullException
        /// - 如果序列化失败，抛出 JsonSerializationException
        /// </para>
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="obj">要序列化的对象</param>
        /// <returns>字节数组</returns>
        /// <exception cref="ArgumentNullException">obj 参数为 null</exception>
        /// <exception cref="JsonSerializationException">序列化失败</exception>
        public byte[] Serialize<T>(T obj)
        {
            // 1. 参数验证
            if (obj == null)
            {
                throw new ArgumentNullException(nameof(obj));
            }

            // 边生成边编码并计费，不先构建完整 JSON 字符串。暂存成功后才交给调用方流。
            using (var buffer = new BoundedJsonStream(_maxPayloadBytes))
            using (var text = new StreamWriter(buffer, new UTF8Encoding(false), 256, true))
            using (var writer = new DepthLimitedJsonWriter(text, _settings.MaxDepth ?? 64) { CloseOutput = false, AutoCompleteOnClose = false })
            {
                try
                {
                    Newtonsoft.Json.JsonSerializer.Create(_settings).Serialize(writer, obj);
                    writer.Flush(); text.Flush();
                    return buffer.ToArray();
                }
                catch
                {
                    // Dispose 会再次刷新编码缓冲；失败后丢弃这些字节，保留最初异常。
                    buffer.Abort();
                    throw;
                }
            }
        }

        /// <summary>
        /// 序列化对象为字节数组（异步）
        /// <para>
        /// 异步版本的序列化方法，在后台线程执行序列化操作。
        /// </para>
        /// <para>
        /// 注意：
        /// - 序列化失败时异常会在 Task 中抛出
        /// - 调用者应检查 Task.Exception
        /// </para>
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="obj">要序列化的对象</param>
        /// <returns>字节数组</returns>
        public async Task<byte[]> SerializeAsync<T>(T obj)
        {
            return await Task.Run(() => Serialize(obj)).ConfigureAwait(false);
        }

        /// <summary>
        /// 序列化对象到流（同步）
        /// <para>
        /// 将对象序列化为JSON字符串，然后写入到指定的流中。
        /// </para>
        /// <para>
        /// 注意：
        /// - 此方法不会关闭流，调用者负责关闭流
        /// - 流会以UTF-8编码写入
        /// </para>
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="obj">要序列化的对象</param>
        /// <param name="stream">目标流</param>
        /// <exception cref="ArgumentNullException">obj 或 stream 参数为 null</exception>
        /// <exception cref="JsonSerializationException">序列化失败</exception>
        public void Serialize<T>(T obj, Stream stream)
        {
            // 1. 参数验证
            if (obj == null)
            {
                throw new ArgumentNullException(nameof(obj));
            }
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            // 2. 序列化对象为字节数组
            var bytes = Serialize(obj);

            // 3. 将字节数组写入流
            stream.Write(bytes, 0, bytes.Length);
        }

        /// <summary>
        /// 序列化对象到流（异步）
        /// <para>
        /// 异步版本的流序列化方法。
        /// </para>
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="obj">要序列化的对象</param>
        /// <param name="stream">目标流</param>
        public async Task SerializeAsync<T>(T obj, Stream stream)
        {
            // 异步版本，在线程池中执行序列化
            await Task.Run(() => Serialize(obj, stream)).ConfigureAwait(false);
        }

        /// <summary>
        /// 从字节数组反序列化对象（同步）
        /// <para>
        /// 将UTF-8字节数组转换为JSON字符串，然后反序列化为对象。
        /// </para>
        /// <para>
        /// 错误处理：
        /// - 如果 data 为 null，抛出 ArgumentNullException
        /// - 如果反序列化失败，抛出 JsonSerializationException
        /// </para>
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="data">字节数组</param>
        /// <returns>反序列化的对象</returns>
        /// <exception cref="ArgumentNullException">data 参数为 null</exception>
        /// <exception cref="JsonSerializationException">反序列化失败</exception>
        public T Deserialize<T>(byte[] data)
        {
            // 1. 参数验证
            if (data == null)
            {
                throw new ArgumentNullException(nameof(data));
            }

            // 2. 检查载荷大小是否超过限制
            if (data.Length > _maxPayloadBytes)
            {
                throw new JsonSerializationException("JSON载荷超过配置容量");
            }

            // 3. 将 UTF-8 字节数组转换为 JSON 字符串
            var json = Encoding.UTF8.GetString(data);

            // 4. 使用 Newtonsoft.Json 反序列化为对象
            return JsonConvert.DeserializeObject<T>(json, _settings);
        }

        /// <summary>
        /// 从字节数组反序列化对象（异步）
        /// <para>
        /// 异步版本的反序列化方法。
        /// </para>
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="data">字节数组</param>
        /// <returns>反序列化的对象</returns>
        public async Task<T> DeserializeAsync<T>(byte[] data)
        {
            // 异步版本，在线程池中执行反序列化
            return await Task.Run(() => Deserialize<T>(data)).ConfigureAwait(false);
        }

        /// <summary>
        /// 从流反序列化对象（同步）
        /// <para>
        /// 从流中读取JSON数据并反序列化为对象。
        /// </para>
        /// <para>
        /// 注意：
        /// - 此方法不会关闭流，调用者负责关闭流
        /// - 流使用UTF-8编码读取
        /// </para>
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="stream">源流</param>
        /// <returns>反序列化的对象</returns>
        /// <exception cref="ArgumentNullException">stream 参数为 null</exception>
        /// <exception cref="JsonSerializationException">反序列化失败</exception>
        public T Deserialize<T>(Stream stream)
        {
            // 1. 参数验证
            if (stream == null)
            {
                throw new ArgumentNullException(nameof(stream));
            }

            // 2. 网络流必须由上层先拆帧；本接口读取一份有界 JSON 文档，保持调用方流打开
            using (var buffer = new MemoryStream())
            {
                // 3. 创建读取缓冲区（8KB 或最大载荷的较小值）
                var chunk = new byte[Math.Min(8192, _maxPayloadBytes)];
                int count;

                // 4. 循环读取流数据到缓冲区
                while ((count = stream.Read(chunk, 0, chunk.Length)) != 0)
                {
                    // 4.1 检查是否超过最大载荷限制
                    if (count > _maxPayloadBytes - buffer.Length)
                    {
                        throw new JsonSerializationException("JSON流超过配置容量");
                    }

                    // 4.2 写入缓冲区
                    buffer.Write(chunk, 0, count);
                }

                // 5. 反序列化缓冲区内容
                return Deserialize<T>(buffer.ToArray());
            }
        }

        /// <summary>
        /// 从流反序列化对象（异步）
        /// <para>
        /// 异步版本的流反序列化方法。
        /// </para>
        /// </summary>
        /// <typeparam name="T">对象类型</typeparam>
        /// <param name="stream">源流</param>
        /// <returns>反序列化的对象</returns>
        public async Task<T> DeserializeAsync<T>(Stream stream)
        {
            // 异步版本，在线程池中执行反序列化
            return await Task.Run(() => Deserialize<T>(stream)).ConfigureAwait(false);
        }
    }
}
