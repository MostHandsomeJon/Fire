using System;
using System.Collections.Generic;
using System.IO;
using FireflyLite.Core.Configuration;
using FireflyLite.Model.Devices;

namespace FireflyLite.Business.Devices
{
    /// <summary>
    /// 读取 DeviceConfig.json，把设备和资源装配成内存对象。
    /// 只做离线加载和检查，不连接相机或振镜。
    /// </summary>
    public sealed class DeviceAssemblyService : IDeviceAssemblyService
    {
        /// <summary>
        /// DeviceConfig.json 的完整路径。构造时就转成完整路径并固定下来，之后不再变化。
        /// 它的所在目录就是 Config 目录，所有资源路径都相对于这个目录。
        /// </summary>
        private readonly string _deviceConfigFilePath;

        /// <summary>
        /// 使用固定位置：程序目录\Config\DeviceConfig.json。
        /// </summary>
        public DeviceAssemblyService()
            : this(Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Config", "DeviceConfig.json"))
        {
        }

        /// <summary>
        /// 使用指定的 DeviceConfig.json。测试时传入这份文件的完整路径。
        /// </summary>
        /// <param name="deviceConfigFilePath">DeviceConfig.json 的完整路径。</param>
        public DeviceAssemblyService(string deviceConfigFilePath)
        {
            // 1、路径不能为空。
            if (string.IsNullOrWhiteSpace(deviceConfigFilePath))
            {
                throw new ArgumentException("配置文件路径不能为空。", nameof(deviceConfigFilePath));
            }

            // 2、必须是完整路径。相对路径会随当前工作目录变化，读到的可能不是同一份文件。
            if (!Path.IsPathRooted(deviceConfigFilePath))
            {
                throw new ArgumentException("配置文件路径必须是完整路径：" + deviceConfigFilePath, nameof(deviceConfigFilePath));
            }

            // 3、规整成标准完整路径（去掉 ..、多余分隔符），后面直接用来拼接和报错。
            _deviceConfigFilePath = Path.GetFullPath(deviceConfigFilePath);
        }

        /// <summary>
        /// 实际读取的 DeviceConfig.json 完整路径。
        /// </summary>
        public string ConfigFilePath
        {
            get { return _deviceConfigFilePath; }
        }

        /// <summary>
        /// 读取并装配。DeviceConfig.json 本身读不出来时抛 <see cref="ConfigurationException"/>。
        /// 某一份资源失败时记入 <see cref="DeviceAssembly.Issues"/>，其余设备继续装配。
        /// </summary>
        /// <returns>装配结果。<see cref="DeviceAssembly.IsValid"/> 为 true 才表示没有任何装配问题。</returns>
        public DeviceAssembly Load()
        {
            // 1、装配文件必须先读出来。它坏了就没有可检查的清单。
            DeviceConfig document = JsonConfigFile.Read<DeviceConfig>(_deviceConfigFilePath);

            // 2、DeviceConfig.json 所在目录就是 Config 目录，资源路径都从这里解析。
            string configRoot = Path.GetDirectoryName(_deviceConfigFilePath);
            ResourceLoader loader = new ResourceLoader(configRoot);
            ResourceValidator validator = new ResourceValidator();

            // 3、准备结果对象，并解析点云和网格输出目录。
            //    这两个目录相对于程序目录，不相对于 Config；路径不合法时记问题，不中断装配。
            DeviceAssembly result = new DeviceAssembly();
            result.ConfigFilePath = _deviceConfigFilePath;
            result.ConfigRoot = loader.ConfigRoot;
            result.PlyPath = document.PlyPath;
            result.StlPath = document.StlPath;
            result.PlyFullPath = TryResolveOutput(loader, document.PlyPath, "PlyPath", result.Issues);
            result.StlFullPath = TryResolveOutput(loader, document.StlPath, "StlPath", result.Issues);

            // 4、设备 Key 在相机和振镜之间不能重复，所以两类设备共用同一个集合去重。
            HashSet<string> deviceKeys = new HashSet<string>(StringComparer.Ordinal);
            AssembleCameras(document.Camera, loader, validator, deviceKeys, result);
            AssembleGalvos(document.Galvo, loader, validator, deviceKeys, result);
            return result;
        }

        /// <summary>
        /// 装配全部相机：读设备文件、采集参数、内参、外参，并逐项交给检查器核对。
        /// 单个资源读取或检查失败只记问题，不会中断其他相机。
        /// </summary>
        /// <param name="entries">DeviceConfig.json 里的相机装配项。没有写这一节时为 null。</param>
        /// <param name="loader">路径解析与 JSON 读取。</param>
        /// <param name="validator">离线检查器。</param>
        /// <param name="deviceKeys">已出现的设备 Key，用来发现相机与相机、相机与振镜之间的重复。</param>
        /// <param name="result">装配结果，已装配的相机和发现的问题都写进这里。</param>
        private void AssembleCameras(List<CameraAssemblyConfig> entries, ResourceLoader loader, ResourceValidator validator, HashSet<string> deviceKeys, DeviceAssembly result)
        {
            // 1、没有写相机这一节就什么都不装配，也不算问题。
            if (entries == null)
            {
                return;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                CameraAssemblyConfig entry = entries[i];

                // at 是这一项在 DeviceConfig.json 里的位置，如 Camera[1]，用来让问题能直接定位到字段。
                string at = "Camera[" + i + "]";

                // 2、Key 为空就无法标识这台相机，记问题并跳过，不加入结果。
                //    没有 Key 就没有设备可归属，所以问题的设备 Key 为 null。
                if (entry == null || string.IsNullOrWhiteSpace(entry.Key))
                {
                    result.Issues.Add(new AssemblyIssue(null, AssemblyResourceType.Device, _deviceConfigFilePath, at + ".Key", "相机设备 Key 不能为空。"));
                    continue;
                }

                // 3、Key 重复也记问题，但继续装配，这样一次就能看到全部问题。
                string key = entry.Key;
                if (!deviceKeys.Add(key))
                {
                    result.Issues.Add(new AssemblyIssue(key, AssemblyResourceType.Device, _deviceConfigFilePath, at + ".Key", "设备 Key 重复：" + key));
                }

                // 4、读设备文件。读失败时 Device 为 null，下面依赖设备的检查会自动放宽。
                //    读成功后核对设备文件里的 Key 是否等于装配里的 Key。
                //    原始装配项同时保存下来，界面要显示 Key 和路径，资源读失败时也要能看到。
                CameraAssembly assembled = new CameraAssembly();
                assembled.Key = key;
                assembled.Reference = entry;
                assembled.Device = TryRead<CameraDeviceFile>(loader, key, AssemblyResourceType.Device, entry.ConfigPath, at + ".ConfigPath", result);
                if (assembled.Device != null)
                {
                    validator.ValidateCameraDevice(key, entry, assembled.Device, loader.Resolve(entry.ConfigPath), result.Issues);
                }

                // 5、采集参数是必需的。按文件里的 Brand 读成对应品牌的类型，再核对 Key、品牌和内容。
                if (entry.Capture != null)
                {
                    assembled.Capture = TryReadCapture(loader, key, entry.Capture.Path, at + ".Capture.Path", result);
                    if (assembled.Capture != null)
                    {
                        validator.ValidateCapture(key, entry.Capture, assembled.Device, assembled.Capture, loader.Resolve(entry.Capture.Path), result.Issues);
                    }
                }
                else
                {
                    result.Issues.Add(new AssemblyIssue(key, AssemblyResourceType.Capture, _deviceConfigFilePath, at + ".Capture", "缺少采集参数。"));
                }

                // 6、内参是必需的。读出后核对 Key、品牌、单双目、矩阵形状和畸变系数。
                if (entry.Intrinsic != null)
                {
                    assembled.Intrinsic = TryRead<CameraIntrinsicConfig>(loader, key, AssemblyResourceType.Intrinsic, entry.Intrinsic.Path, at + ".Intrinsic.Path", result);
                    if (assembled.Intrinsic != null)
                    {
                        validator.ValidateIntrinsic(key, entry.Intrinsic, assembled.Device, assembled.Intrinsic, loader.Resolve(entry.Intrinsic.Path), result.Issues);
                    }
                }
                else
                {
                    result.Issues.Add(new AssemblyIssue(key, AssemblyResourceType.Intrinsic, _deviceConfigFilePath, at + ".Intrinsic", "缺少内参。"));
                }

                // 7、外参是可选的：不写表示这台相机还没有外参，不记问题，Extrinsic 保持 null。
                if (entry.Extrinsic != null)
                {
                    assembled.Extrinsic = TryRead<CameraExtrinsicConfig>(loader, key, AssemblyResourceType.Extrinsic, entry.Extrinsic.Path, at + ".Extrinsic.Path", result);
                    if (assembled.Extrinsic != null)
                    {
                        validator.ValidateExtrinsic(key, entry.Extrinsic, assembled.Extrinsic, loader.Resolve(entry.Extrinsic.Path), result.Issues);
                    }
                }

                // 8、不管资源读取是否成功，这台相机都放进结果，方便界面看到“哪台相机缺什么”。
                result.Cameras.Add(assembled);
            }
        }

        /// <summary>
        /// 装配全部振镜：读设备文件，解析校正文件和网口配置文件路径，并交给检查器核对。
        /// 单台振镜失败只记问题，不会中断其他设备。
        /// </summary>
        /// <param name="entries">DeviceConfig.json 里的振镜装配项。没有写这一节时为 null。</param>
        /// <param name="loader">路径解析与 JSON 读取。</param>
        /// <param name="validator">离线检查器。</param>
        /// <param name="deviceKeys">已出现的设备 Key，用来发现与相机或其他振镜的重复。</param>
        /// <param name="result">装配结果，已装配的振镜和发现的问题都写进这里。</param>
        private void AssembleGalvos(List<GalvoAssemblyConfig> entries, ResourceLoader loader, ResourceValidator validator, HashSet<string> deviceKeys, DeviceAssembly result)
        {
            // 1、没有写振镜这一节就什么都不装配，也不算问题。
            if (entries == null)
            {
                return;
            }

            for (int i = 0; i < entries.Count; i++)
            {
                GalvoAssemblyConfig entry = entries[i];

                // at 是这一项在 DeviceConfig.json 里的位置，如 Galvo[0]。
                string at = "Galvo[" + i + "]";

                // 2、Key 为空就无法标识这台振镜，记问题并跳过。
                if (entry == null || string.IsNullOrWhiteSpace(entry.Key))
                {
                    result.Issues.Add(new AssemblyIssue(null, AssemblyResourceType.Device, _deviceConfigFilePath, at + ".Key", "振镜设备 Key 不能为空。"));
                    continue;
                }

                // 3、Key 与相机或其他振镜重复，记问题但继续装配。
                string key = entry.Key;
                if (!deviceKeys.Add(key))
                {
                    result.Issues.Add(new AssemblyIssue(key, AssemblyResourceType.Device, _deviceConfigFilePath, at + ".Key", "设备 Key 重复：" + key));
                }

                // 4、读设备文件，并把校正文件路径解析成完整路径。原始装配项同样保存下来。
                //    这里只解析路径，不判断文件是否存在，存在性和文件头交给检查器。
                GalvoAssembly assembled = new GalvoAssembly();
                assembled.Key = key;
                assembled.Reference = entry;
                assembled.Device = TryRead<GalvoDeviceFile>(loader, key, AssemblyResourceType.Device, entry.ConfigPath, at + ".ConfigPath", result);
                assembled.CorrectionFullPath = TryResolve(loader, key, AssemblyResourceType.Correction, entry.CorrectionPath, at + ".CorrectionPath", result);

                // 5、已启用的振镜才需要网口配置文件。它相对于程序目录，不相对于 Config。
                //    路径写得不合法时记一条问题并传 null，检查器看到 null 就不再重复记。
                string etherNetFullPath = null;
                string deviceFile = null;
                if (assembled.Device != null)
                {
                    deviceFile = loader.Resolve(entry.ConfigPath);
                    if (assembled.Device.Enabled && !string.IsNullOrWhiteSpace(assembled.Device.EtherNetConfigFilePath))
                    {
                        etherNetFullPath = TryResolveUnderApplication(loader, key, AssemblyResourceType.Device, assembled.Device.EtherNetConfigFilePath, "EtherNetConfigFilePath", deviceFile, result);
                    }
                }

                // 6、设备文件和校正文件路径至少有一个可用，才有东西可核对。
                //    设备文件没读出来时没有可报告的文件路径，所以传 null。
                if (assembled.Device != null || assembled.CorrectionFullPath != null)
                {
                    validator.ValidateGalvo(key, entry, assembled.Device, deviceFile, assembled.CorrectionFullPath, etherNetFullPath, result.Issues);
                }

                // 7、同相机一样，失败的振镜也放进结果。
                result.Galvos.Add(assembled);
            }
        }

        /// <summary>
        /// 把相对于程序目录的输出路径解析成完整路径。路径不合法时记问题并返回 null，不抛异常。
        /// 输出目录属于整份配置，不属于某台设备，所以问题的设备 Key 为 null。
        /// </summary>
        /// <param name="loader">路径解析器。</param>
        /// <param name="relativePath">DeviceConfig.json 里写的输出路径。</param>
        /// <param name="fieldName">问题里显示的字段名，如 PlyPath。</param>
        /// <param name="issues">问题列表。</param>
        /// <returns>完整路径；解析失败时为 null。</returns>
        private string TryResolveOutput(ResourceLoader loader, string relativePath, string fieldName, IList<AssemblyIssue> issues)
        {
            try
            {
                return loader.ResolveUnderApplication(relativePath);
            }
            catch (ConfigurationException ex)
            {
                // 路径为空、是绝对路径或跑出程序目录，都在这里变成一条问题。
                issues.Add(new AssemblyIssue(null, AssemblyResourceType.DeviceConfig, _deviceConfigFilePath, fieldName, ex.Message));
                return null;
            }
        }

        /// <summary>
        /// 把设备文件里写的、相对于程序目录的路径解析成完整路径。路径不合法时记问题并返回 null，不抛异常。
        /// </summary>
        /// <param name="loader">路径解析器。</param>
        /// <param name="deviceKey">设备 Key。</param>
        /// <param name="resourceType">资源类型。</param>
        /// <param name="relativePath">设备文件里写的路径。</param>
        /// <param name="fieldName">问题里显示的字段名。</param>
        /// <param name="filePath">写着这个路径的文件，用在问题里定位。</param>
        /// <param name="result">装配结果，问题记在它的 Issues 里。</param>
        /// <returns>完整路径；解析失败时为 null。</returns>
        private string TryResolveUnderApplication(ResourceLoader loader, string deviceKey, AssemblyResourceType resourceType, string relativePath, string fieldName, string filePath, DeviceAssembly result)
        {
            try
            {
                return loader.ResolveUnderApplication(relativePath);
            }
            catch (ConfigurationException ex)
            {
                result.Issues.Add(new AssemblyIssue(deviceKey, resourceType, filePath, fieldName, ex.Message));
                return null;
            }
        }

        /// <summary>
        /// 把相对于 Config 的路径解析成完整路径。路径不合法时记问题并返回 null，不抛异常。
        /// 只解析路径，不判断文件是否存在。
        /// </summary>
        /// <param name="loader">路径解析器。</param>
        /// <param name="deviceKey">设备 Key。</param>
        /// <param name="resourceType">资源类型。</param>
        /// <param name="relativePath">DeviceConfig.json 里写的路径。</param>
        /// <param name="fieldName">问题里显示的字段名，如 Galvo[0].CorrectionPath。</param>
        /// <param name="result">装配结果，问题记在它的 Issues 里。</param>
        /// <returns>完整路径；解析失败时为 null。</returns>
        private string TryResolve(ResourceLoader loader, string deviceKey, AssemblyResourceType resourceType, string relativePath, string fieldName, DeviceAssembly result)
        {
            try
            {
                return loader.Resolve(relativePath);
            }
            catch (ConfigurationException ex)
            {
                result.Issues.Add(new AssemblyIssue(deviceKey, resourceType, _deviceConfigFilePath, fieldName, ex.Message));
                return null;
            }
        }

        /// <summary>
        /// 读取一份 JSON 资源。文件不存在、内容为空或格式损坏时记问题并返回 null，不抛异常。
        /// </summary>
        /// <typeparam name="T">资源类型。</typeparam>
        /// <param name="loader">路径解析与 JSON 读取。</param>
        /// <param name="deviceKey">设备 Key。</param>
        /// <param name="resourceType">资源类型。</param>
        /// <param name="relativePath">相对于 Config 的路径。</param>
        /// <param name="fieldName">问题里显示的字段名，如 Camera[0].ConfigPath。</param>
        /// <param name="result">装配结果，问题记在它的 Issues 里。</param>
        /// <returns>读出的对象；失败时为 null。</returns>
        private T TryRead<T>(ResourceLoader loader, string deviceKey, AssemblyResourceType resourceType, string relativePath, string fieldName, DeviceAssembly result) where T : class
        {
            try
            {
                return loader.Read<T>(relativePath);
            }
            catch (ConfigurationException ex)
            {
                // 异常消息里已经带了文件路径和原因，直接作为问题说明。
                result.Issues.Add(new AssemblyIssue(deviceKey, resourceType, _deviceConfigFilePath, fieldName, ex.Message));
                return null;
            }
        }

        /// <summary>
        /// 读取一份采集参数，按文件里的 Brand 读成对应品牌的类型。失败时记问题并返回 null，不抛异常。
        /// </summary>
        /// <param name="loader">路径解析与 JSON 读取。</param>
        /// <param name="deviceKey">设备 Key。</param>
        /// <param name="relativePath">相对于 Config 的路径。</param>
        /// <param name="fieldName">问题里显示的字段名，如 Camera[0].Capture.Path。</param>
        /// <param name="result">装配结果，问题记在它的 Issues 里。</param>
        /// <returns>读出的采集参数；失败时为 null。</returns>
        private CameraCaptureConfig TryReadCapture(ResourceLoader loader, string deviceKey, string relativePath, string fieldName, DeviceAssembly result)
        {
            try
            {
                return loader.ReadCapture(relativePath);
            }
            catch (ConfigurationException ex)
            {
                // 缺少 Brand 或品牌不认识，也在这里变成一条问题。
                result.Issues.Add(new AssemblyIssue(deviceKey, AssemblyResourceType.Capture, _deviceConfigFilePath, fieldName, ex.Message));
                return null;
            }
        }
    }
}
