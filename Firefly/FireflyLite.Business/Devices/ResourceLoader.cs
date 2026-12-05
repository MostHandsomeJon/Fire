using System;
using System.IO;
using FireflyLite.Core.Configuration;
using FireflyLite.Model.Devices;

namespace FireflyLite.Business.Devices
{
    /// <summary>
    /// 把 DeviceConfig.json 里的相对路径解析到 Config 目录下，并读出 JSON。
    /// 不创建真实设备连接。
    /// </summary>
    public sealed class ResourceLoader
    {
        /// <summary>
        /// 使用指定的 Config 目录。
        /// </summary>
        /// <param name="configRoot">Config 目录的完整路径。</param>
        public ResourceLoader(string configRoot)
        {
            // 1、目录不能为空。
            if (string.IsNullOrWhiteSpace(configRoot))
            {
                throw new ArgumentException("Config 目录不能为空。", nameof(configRoot));
            }

            // 2、规整成标准完整路径，后面的越界检查都以它为基准。
            ConfigRoot = Path.GetFullPath(configRoot);
        }

        /// <summary>
        /// Config 目录的完整路径。
        /// </summary>
        public string ConfigRoot
        {
            get;
        }

        /// <summary>
        /// 程序目录。点云和网格输出路径相对于这里。
        /// 取 Config 目录的上一级，所以要求 Config 目录直接放在程序目录下面。
        /// </summary>
        public string ApplicationRoot
        {
            get
            {
                return Path.GetDirectoryName(ConfigRoot);
            }
        }

        /// <summary>
        /// 把相对于 Config 的路径解析成完整路径，并拒绝跑出 Config 目录。
        /// </summary>
        /// <param name="relativePath">配置里写的路径。</param>
        /// <returns>完整路径。</returns>
        /// <exception cref="ConfigurationException">路径为空、是绝对路径，或解析后跑出了 Config 目录。</exception>
        public string Resolve(string relativePath)
        {
            return CombineUnder(ConfigRoot, relativePath, "Config");
        }

        /// <summary>
        /// 把相对于程序目录的路径解析成完整路径，并拒绝跑出程序目录。
        /// </summary>
        /// <param name="relativePath">配置里写的路径。</param>
        /// <returns>完整路径。</returns>
        /// <exception cref="ConfigurationException">路径为空、是绝对路径，或解析后跑出了程序目录。</exception>
        public string ResolveUnderApplication(string relativePath)
        {
            return CombineUnder(ApplicationRoot, relativePath, "程序");
        }

        /// <summary>
        /// 读取一份 JSON 资源。文件不存在或格式损坏时抛 <see cref="ConfigurationException"/>。
        /// </summary>
        /// <typeparam name="T">资源类型。</typeparam>
        /// <param name="relativePath">相对于 Config 的路径。</param>
        /// <returns>读出的对象。</returns>
        public T Read<T>(string relativePath) where T : class
        {
            // 先解析成完整路径（含越界检查），再交给统一的 JSON 读取入口。
            return JsonConfigFile.Read<T>(Resolve(relativePath));
        }

        /// <summary>
        /// 按文件里的 Brand 读成对应品牌的采集参数。
        /// 不同品牌的采集参数字段不同，所以要先看 Brand，再选具体类型。
        /// </summary>
        /// <param name="relativePath">相对于 Config 的路径。</param>
        /// <returns>对应品牌的采集参数。</returns>
        /// <exception cref="ConfigurationException">文件读不出来、缺少 Brand，或品牌不认识。</exception>
        public CameraCaptureConfig ReadCapture(string relativePath)
        {
            // 1、先只读出 Brand，用来判断采集参数属于哪个牌子。
            string fullPath = Resolve(relativePath);
            CaptureBrandHeader header = JsonConfigFile.Read<CaptureBrandHeader>(fullPath);
            if (header == null || string.IsNullOrWhiteSpace(header.Brand))
            {
                throw new ConfigurationException("采集参数缺少 Brand。", fullPath, "Brand");
            }

            // 2、按品牌再读一次，读成该品牌自己的类型。品牌名要和文件里写的完全一致（区分大小写）。
            if (header.Brand == "KWM")
            {
                return JsonConfigFile.Read<KwmCaptureConfig>(fullPath);
            }

            if (header.Brand == "RVBUST")
            {
                return JsonConfigFile.Read<RvbCaptureConfig>(fullPath);
            }

            // 3、没有对应类型的品牌直接报错，不猜、不回退成默认类型。
            throw new ConfigurationException("不认识的采集参数品牌：" + header.Brand, fullPath, "Brand");
        }

        /// <summary>
        /// 把相对路径拼到指定根目录下，并确保结果仍在这个根目录里面。
        /// 这样配置文件里写 ..\ 之类的路径也不能读到根目录之外的文件。
        /// </summary>
        /// <param name="root">根目录（Config 目录或程序目录）。</param>
        /// <param name="relativePath">配置里写的相对路径。</param>
        /// <param name="rootName">根目录的名称，只用在报错信息里。</param>
        /// <returns>拼好的完整路径。</returns>
        /// <exception cref="ConfigurationException">路径为空、是绝对路径，或跑出了根目录。</exception>
        private static string CombineUnder(string root, string relativePath, string rootName)
        {
            // 1、路径不能为空。
            if (string.IsNullOrWhiteSpace(relativePath))
            {
                throw new ConfigurationException("路径不能为空。", root, "Path");
            }

            // 2、统一分隔符。配置里 / 和 \ 都可以写，这里都换成当前系统的分隔符。
            string normalized = relativePath.Replace('/', Path.DirectorySeparatorChar).Replace('\\', Path.DirectorySeparatorChar);

            // 3、必须是相对路径，不允许写 D:\xxx 这样的绝对路径。
            if (Path.IsPathRooted(normalized))
            {
                throw new ConfigurationException("路径必须是相对路径：" + relativePath, root, "Path");
            }

            // 4、拼接并规整。GetFullPath 会把 .. 算出来，所以下一步才能识别越界。
            //    路径里有 ? * 等非法字符、冒号位置不对或过长时，系统会抛 ArgumentException、NotSupportedException、
            //    PathTooLongException。这里统一转成 ConfigurationException，调用方才能把它当成一条问题记录，
            //    而不是让整次装配因为一个写错的路径崩掉。
            string fullRoot = Path.GetFullPath(root);
            string fullPath;
            try
            {
                fullPath = Path.GetFullPath(Path.Combine(fullRoot, normalized));
            }
            catch (Exception ex) when (ex is ArgumentException || ex is NotSupportedException || ex is PathTooLongException)
            {
                throw new ConfigurationException("路径不合法：" + relativePath + "（" + ex.Message + "）", root, "Path", ex);
            }

            // 5、结果必须以“根目录 + 分隔符”开头（或恰好等于根目录），否则就是跑出了根目录。
            //    加分隔符是为了避免 Config2 被误认为在 Config 里面。比较时忽略大小写（Windows 路径不区分）。
            string prefix = fullRoot.TrimEnd(Path.DirectorySeparatorChar) + Path.DirectorySeparatorChar;
            if (!fullPath.StartsWith(prefix, StringComparison.OrdinalIgnoreCase) &&
                !string.Equals(fullPath, fullRoot, StringComparison.OrdinalIgnoreCase))
            {
                throw new ConfigurationException("路径超出" + rootName + "目录：" + relativePath, fullPath, "Path");
            }

            return fullPath;
        }

        /// <summary>
        /// 只用来判断采集参数属于哪个牌子，其余字段忽略。
        /// </summary>
        private sealed class CaptureBrandHeader
        {
            /// <summary>
            /// 相机品牌，如 KWM、RVBUST。
            /// </summary>
            public string Brand
            {
                get;
                set;
            }
        }
    }
}
