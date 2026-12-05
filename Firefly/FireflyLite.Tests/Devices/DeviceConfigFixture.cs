using System;
using System.IO;
using System.Text;
using FireflyLite.Business.Devices;
using FireflyLite.Model.Devices;

namespace FireflyLite.Tests.Devices
{
    /// <summary>
    /// 在临时目录里搭一份最小的、没有任何装配问题的设备配置，用完自动删除。
    /// 目录结构和真实程序一致：应用目录下有 Config 目录和 PARAM 目录。
    /// 测试想验证哪种异常，就改动或删除其中一个文件，再调用 <see cref="Load"/>。
    /// 下面的 JSON 为了好读用单引号书写，写入磁盘前统一换成双引号。
    /// </summary>
    internal sealed class DeviceConfigFixture : IDisposable
    {
        /// <summary>
        /// 创建一份正常配置：两台相机（Kwm 单目、如本双目，共用同一份外参）和一台振镜。
        /// </summary>
        public DeviceConfigFixture()
        {
            // 1、每个测试用独立的临时目录，互不干扰。
            Root = Path.Combine(Path.GetTempPath(), "FireflyLiteTests_" + Guid.NewGuid().ToString("N"));
            ConfigRoot = Path.Combine(Root, "Config");
            Directory.CreateDirectory(ConfigRoot);

            // 2、装配文件。
            Write("DeviceConfig.json", @"{
  'PlyPath': 'Output/Ply',
  'StlPath': 'Output/Stl',
  'Camera': [
    {
      'Key': 'KWM_CAMERA_001',
      'ConfigPath': 'Devices/Cameras/Kwm.json',
      'Capture': { 'Key': 'KWM_CAPTURE_001', 'Path': 'Devices/Capture/KwmCapture.json' },
      'Intrinsic': { 'Key': 'KWM_MONO_001', 'Path': 'Calibration/KwmMono.json' },
      'Extrinsic': { 'Key': 'EXTRINSIC_001', 'Path': 'Calibration/Ext1.json' }
    },
    {
      'Key': 'RVB_CAMERA_001',
      'ConfigPath': 'Devices/Cameras/RvbStereo.json',
      'Capture': { 'Key': 'RVB_CAPTURE_001', 'Path': 'Devices/Capture/RvbCapture.json' },
      'Intrinsic': { 'Key': 'RVB_STEREO_001', 'Path': 'Calibration/RvbStereo.json' },
      'Extrinsic': { 'Key': 'EXTRINSIC_001', 'Path': 'Calibration/Ext1.json' }
    }
  ],
  'Galvo': [
    {
      'Key': 'Galvo1',
      'ConfigPath': 'Devices/Galvo1.json',
      'CorrectionPath': 'Calibration/Cor.cor'
    }
  ]
}");

            // 3、设备文件。
            Write("Devices/Cameras/Kwm.json", @"{
  'Key': 'KWM_CAMERA_001', 'Name': 'Kwm 单目相机', 'Brand': 'KWM', 'CameraType': 'Mono',
  'IpAddress': '192.168.0.12', 'Port': null, 'ConnectTimeoutMs': 3000, 'ReceiveTimeoutMs': 3000, 'Enabled': true
}");
            Write("Devices/Cameras/RvbStereo.json", @"{
  'Key': 'RVB_CAMERA_001', 'Name': '如本双目相机', 'Brand': 'RVBUST', 'CameraType': 'Stereo',
  'IpAddress': '192.168.0.13', 'Port': null, 'ConnectTimeoutMs': 3000, 'ReceiveTimeoutMs': 3000, 'Enabled': true
}");
            Write("Devices/Galvo1.json", @"{
  'Key': 'Galvo1', 'Name': '1号振镜', 'IpAddress': '192.168.0.66', 'Port': 0, 'SN': 0,
  'EtherNetConfigFilePath': 'PARAM/EtherNetcfg.ini',
  'LaserType': {
    'Current': 'CO2',
    'Options': { 'Fiber': '光纤', 'CO2': 'CO2', 'YAG': 'YAG', 'SPI': 'SPI', 'UV': '紫外', 'Green': '绿光' }
  },
  'GalvoProtocol': {
    'Current': 'XY2_100_16',
    'Options': {
      'XY2_100_16': 'XY2-100 / 16bit',
      'XY2_100_18': 'XY2-100 / 18bit',
      'SL2_100_20': 'SL2-100-20',
      'JCZ_100_24': 'JCZ-100-24'
    }
  },
  'Enabled': true
}");

            // 4、采集参数。
            Write("Devices/Capture/KwmCapture.json", @"{
  'Key': 'KWM_CAPTURE_001', 'Brand': 'KWM', 'ApplyParametersBeforeCapture': true,
  'EngineMode': { 'Current': 'Normal', 'Options': { 'Normal': '常规', 'Reflect': '高反' } },
  'DepthMinMm': 300, 'DepthMaxMm': 3000, 'Gain': 0, 'ExposureTimeUs': 5000, 'LedCurrent': 1023,
  'ShowOverexposure': false, 'Confidence': 2, 'SmoothLevel': 0,
  'ExposureMode': {
    'Current': 'Single',
    'Options': { 'Single': '单曝光', 'Hdr': '高动态', 'Repeat': '重复曝光' },
    'Repeat': { 'Count': 2 },
    'Hdr': { 'Count': 2, 'Items': [ { 'ExposureTimeUs': 5000, 'LedCurrent': 1023 }, { 'ExposureTimeUs': 5000, 'LedCurrent': 1023 } ] }
  }
}");
            Write("Devices/Capture/RvbCapture.json", @"{
  'Key': 'RVB_CAPTURE_001', 'Brand': 'RVBUST',
  'CaptureParameters': {
    'CaptureMode': { 'Current': 'HighPrecision', 'Options': { 'HighPrecision': '高精度模式' } },
    'ProjectionColor': 'Blue', 'Exposure2dMs': 10, 'Gain2d': 1.0, 'Gamma2d': 1.0,
    'UseProjectorFor2d': true, 'Capture2dDuring3d': true, 'Exposure3dMs': 11, 'Gain3d': 1.0,
    'ScanCount': 1, 'ContrastThreshold': 2, 'ProjectionBrightness': 240, 'BandwidthPercent': 100
  },
  'Hdr': {
    'ExtraExposureCount': 0,
    'Items': [
      { 'ExposureTimeMs': 15, 'Gain': 0.0, 'ScanCount': 1, 'ProjectionBrightness': 240 },
      { 'ExposureTimeMs': 10, 'Gain': 0.0, 'ScanCount': 1, 'ProjectionBrightness': 240 },
      { 'ExposureTimeMs': 29, 'Gain': 0.0, 'ScanCount': 1, 'ProjectionBrightness': 240 }
    ]
  }
}");

            // 5、内参：单目一套，双目左右各一套。
            Write("Calibration/KwmMono.json", @"{
  'Key': 'KWM_MONO_001', 'Brand': 'KWM', 'CameraType': 'Mono',
  'Cameras': [ " + Unit("相机") + @" ]
}");
            Write("Calibration/RvbStereo.json", @"{
  'Key': 'RVB_STEREO_001', 'Brand': 'RVBUST', 'CameraType': 'Stereo',
  'Cameras': [ " + Unit("左相机") + ", " + Unit("右相机") + @" ]
}");

            // 6、外参，两台相机共用。
            Write("Calibration/Ext1.json", @"{
  'Key': 'EXTRINSIC_001',
  'RotationMatrix': [ [1, 0, 0], [0, 1, 0], [0, 0, 1] ],
  'TranslationVector': [ 0, 0, 0 ]
}");

            // 7、振镜校正文件（只需要正确的文件头）和网口配置文件（相对于程序目录）。
            WriteBytes("Calibration/Cor.cor", Encoding.ASCII.GetBytes("JCZ_COR-test"));
            WriteApp("PARAM/EtherNetcfg.ini", "[EtherNet]");
        }

        /// <summary>
        /// 临时应用目录。Config 目录和 PARAM 目录都在它下面。
        /// </summary>
        public string Root
        {
            get;
        }

        /// <summary>
        /// 临时 Config 目录。
        /// </summary>
        public string ConfigRoot
        {
            get;
        }

        /// <summary>
        /// DeviceConfig.json 的完整路径。
        /// </summary>
        public string DeviceConfigFile
        {
            get
            {
                return Path.Combine(ConfigRoot, "DeviceConfig.json");
            }
        }

        /// <summary>
        /// 执行一次离线装配。
        /// </summary>
        /// <returns>装配结果。</returns>
        public DeviceAssembly Load()
        {
            return new DeviceAssemblyService(DeviceConfigFile).Load();
        }

        /// <summary>
        /// 写一份 Config 下的 JSON 文件。单引号会换成双引号。
        /// </summary>
        /// <param name="relativePath">相对于 Config 的路径。</param>
        /// <param name="json">文件内容。</param>
        public void Write(string relativePath, string json)
        {
            WriteText(Path.Combine(ConfigRoot, relativePath), json.Replace('\'', '"'));
        }

        /// <summary>
        /// 写一份程序目录下的文本文件。
        /// </summary>
        /// <param name="relativePath">相对于程序目录的路径。</param>
        /// <param name="text">文件内容。</param>
        public void WriteApp(string relativePath, string text)
        {
            WriteText(Path.Combine(Root, relativePath), text);
        }

        /// <summary>
        /// 写一份 Config 下的二进制文件。
        /// </summary>
        /// <param name="relativePath">相对于 Config 的路径。</param>
        /// <param name="bytes">文件内容。</param>
        public void WriteBytes(string relativePath, byte[] bytes)
        {
            string path = Path.Combine(ConfigRoot, relativePath);
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllBytes(path, bytes);
        }

        /// <summary>
        /// 在 Config 下的某个文件里把一段文字换成另一段。要换的文字不存在时直接失败，免得测试改了个寂寞。
        /// 两段文字里的单引号都按双引号处理。
        /// </summary>
        /// <param name="relativePath">相对于 Config 的路径。</param>
        /// <param name="from">要换掉的文字。</param>
        /// <param name="to">换成的文字。</param>
        public void Replace(string relativePath, string from, string to)
        {
            string path = Path.Combine(ConfigRoot, relativePath);
            string text = File.ReadAllText(path, Encoding.UTF8);
            string oldText = from.Replace('\'', '"');
            if (!text.Contains(oldText))
            {
                throw new InvalidOperationException("文件里没有要替换的文字：" + from);
            }

            File.WriteAllText(path, text.Replace(oldText, to.Replace('\'', '"')), Encoding.UTF8);
        }

        /// <summary>
        /// 删除 Config 下的一个文件。
        /// </summary>
        /// <param name="relativePath">相对于 Config 的路径。</param>
        public void Delete(string relativePath)
        {
            File.Delete(Path.Combine(ConfigRoot, relativePath));
        }

        /// <summary>
        /// 删除整个临时目录。
        /// </summary>
        public void Dispose()
        {
            try
            {
                Directory.Delete(Root, true);
            }
            catch (IOException)
            {
                // 临时目录删不掉不影响测试结论。
            }
            catch (UnauthorizedAccessException)
            {
            }
        }

        /// <summary>
        /// 生成一个成像单元的 JSON：3×3 矩阵加完整的五个畸变系数。
        /// </summary>
        /// <param name="name">显示名称。</param>
        /// <returns>JSON 文本。</returns>
        private static string Unit(string name)
        {
            return "{ 'Name': '" + name + "', 'Matrix': [ [1500, 0, 700], [0, 1500, 500], [0, 0, 1] ], "
                + "'Distortion': { 'K1': -0.08, 'K2': 0.13, 'K3': -0.01, 'P1': 0.0004, 'P2': 0.00006 } }";
        }

        /// <summary>
        /// 写文本文件，目录不存在时先创建。
        /// </summary>
        private static void WriteText(string path, string text)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            File.WriteAllText(path, text, new UTF8Encoding(false));
        }
    }
}
