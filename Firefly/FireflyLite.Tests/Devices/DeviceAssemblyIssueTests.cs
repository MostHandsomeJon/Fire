using System;
using System.IO;
using System.Linq;
using FireflyLite.Model.Devices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Devices
{
    /// <summary>
    /// 设备装配的正常和异常回归测试。
    /// 每个测试都在临时目录里搭一份正常配置，只改动一处，确认：
    /// 该报的问题报出来了、问题带着设备 Key 和资源类型、其余设备不受影响。
    /// </summary>
    [TestClass]
    public class DeviceAssemblyIssueTests
    {
        private const string Kwm = "KWM_CAMERA_001";
        private const string Rvb = "RVB_CAMERA_001";

        [TestMethod]
        public void Load_NormalConfig_HasNoIssues_AndKeepsOriginalReferences()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                DeviceAssembly assembly = fixture.Load();

                AssertNoIssues(assembly);
                Assert.AreEqual(2, assembly.Cameras.Count);
                Assert.AreEqual(1, assembly.Galvos.Count);

                // 界面要显示 Key 和原始路径，所以装配对象必须保留原始装配项。
                CameraAssembly kwm = assembly.Cameras[0];
                Assert.AreEqual(Kwm, kwm.Reference.Key);
                Assert.AreEqual("Devices/Cameras/Kwm.json", kwm.Reference.ConfigPath);
                Assert.AreEqual("KWM_CAPTURE_001", kwm.Reference.Capture.Key);
                Assert.AreEqual("Devices/Capture/KwmCapture.json", kwm.Reference.Capture.Path);
                Assert.AreEqual("Calibration/Ext1.json", kwm.Reference.Extrinsic.Path);

                GalvoAssembly galvo = assembly.Galvos[0];
                Assert.AreEqual("Galvo1", galvo.Reference.Key);
                Assert.AreEqual("Calibration/Cor.cor", galvo.Reference.CorrectionPath);

                // 两台相机共用同一份外参：外参可以自由指向，不能报错。
                Assert.AreEqual("EXTRINSIC_001", assembly.Cameras[1].Extrinsic.Key);
            }
        }

        [TestMethod]
        public void Load_RealShellConfig_WithDeployFiles_HasNoIssues()
        {
            // 把真实的 Config 目录原样复制到临时目录，再补上运行时才有的 PARAM\EtherNetcfg.ini，
            // 这样既验证真实配置内容，又不依赖源码树里没有的部署文件。
            string realConfig = Path.GetFullPath(Path.Combine(
                AppDomain.CurrentDomain.BaseDirectory,
                @"..\..\..\..\FireflyLite.Shell\Config"));
            Assert.IsTrue(Directory.Exists(realConfig), realConfig);

            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                Directory.Delete(fixture.ConfigRoot, true);
                CopyDirectory(realConfig, fixture.ConfigRoot);
                fixture.WriteApp(@"PARAM\EtherNetcfg.ini", "[EtherNet]");

                DeviceAssembly assembly = fixture.Load();

                AssertNoIssues(assembly);
                Assert.AreEqual(3, assembly.Cameras.Count);
                Assert.AreEqual(1, assembly.Galvos.Count);
                Assert.AreEqual("EXTRINSIC_001", assembly.Cameras[0].Extrinsic.Key);
                Assert.AreEqual("EXTRINSIC_001", assembly.Cameras[1].Extrinsic.Key);
                Assert.AreEqual("EXTRINSIC_002", assembly.Cameras[2].Extrinsic.Key);
                Assert.IsInstanceOfType(assembly.Cameras[0].Capture, typeof(KwmCaptureConfig));
                Assert.IsInstanceOfType(assembly.Cameras[1].Capture, typeof(RvbCaptureConfig));
                Assert.AreEqual(assembly.Cameras[1].Capture.Key, assembly.Cameras[2].Capture.Key);
                Assert.IsTrue(assembly.Galvos[0].CorrectionFullPath.EndsWith("Cor3D-1.cor"));
            }
        }

        [TestMethod]
        public void Load_CaptureFileMissing_OnlyThatCameraLosesCapture_AndIssueIsAttributed()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Delete("Devices/Capture/KwmCapture.json");

                DeviceAssembly assembly = fixture.Load();

                // 问题要能定位到“哪台设备的哪类资源”。
                AssemblyIssue issue = Find(assembly, Kwm, AssemblyResourceType.Capture, "Camera[0].Capture.Path");
                Assert.IsNotNull(issue);

                // 其余内容不受影响：Kwm 的内参、外参照常装配，另一台相机和振镜完全正常。
                Assert.IsNull(assembly.Cameras[0].Capture);
                Assert.IsNotNull(assembly.Cameras[0].Intrinsic);
                Assert.IsNotNull(assembly.Cameras[0].Extrinsic);
                Assert.IsNotNull(assembly.Cameras[1].Capture);
                Assert.IsNotNull(assembly.Cameras[1].Intrinsic);
                Assert.AreEqual(1, assembly.Galvos.Count);
                Assert.AreEqual(1, assembly.Issues.Count, Describe(assembly));
            }
        }

        [TestMethod]
        public void Load_CorruptJsonInOneResource_DoesNotAffectOtherDevices()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Write("Calibration/RvbStereo.json", "{ 这不是合法的 JSON");

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, Rvb, AssemblyResourceType.Intrinsic, "Camera[1].Intrinsic.Path"));
                Assert.IsNull(assembly.Cameras[1].Intrinsic);
                Assert.IsNotNull(assembly.Cameras[0].Intrinsic);
                Assert.IsNotNull(assembly.Cameras[1].Capture);
                Assert.AreEqual(2, assembly.Cameras.Count);
            }
        }

        [TestMethod]
        public void Load_KeyMissingOnBothSides_IsReported_NotSilentlyAccepted()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                // 装配里的采集参数不写 Key，采集参数文件里也不写 Key：以前 null 等于 null 会悄悄通过。
                fixture.Replace("DeviceConfig.json", "{ 'Key': 'KWM_CAPTURE_001', 'Path'", "{ 'Path'");
                fixture.Replace("Devices/Capture/KwmCapture.json", "'Key': 'KWM_CAPTURE_001', ", string.Empty);

                DeviceAssembly assembly = fixture.Load();

                Assert.IsTrue(
                    assembly.Issues.Count(i => i.DeviceKey == Kwm && i.ResourceType == AssemblyResourceType.Capture && i.FieldName == "Key") >= 2,
                    Describe(assembly));
            }
        }

        [TestMethod]
        public void Load_KeyMismatch_NamesBothKeys()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Replace("Calibration/Ext1.json", "'Key': 'EXTRINSIC_001'", "'Key': 'EXTRINSIC_999'");

                DeviceAssembly assembly = fixture.Load();

                AssemblyIssue issue = Find(assembly, Kwm, AssemblyResourceType.Extrinsic, "Key");
                Assert.IsNotNull(issue, Describe(assembly));
                StringAssert.Contains(issue.Message, "EXTRINSIC_999");
                StringAssert.Contains(issue.Message, "EXTRINSIC_001");
            }
        }

        [TestMethod]
        public void Load_CaptureBrandDiffersFromDevice_IsReported()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                // Kwm 相机指向如本的采集参数：路径和 Key 都对，品牌不对。
                fixture.Replace("DeviceConfig.json", "'Key': 'KWM_CAPTURE_001', 'Path': 'Devices/Capture/KwmCapture.json'",
                    "'Key': 'RVB_CAPTURE_001', 'Path': 'Devices/Capture/RvbCapture.json'");

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, Kwm, AssemblyResourceType.Capture, "Brand"), Describe(assembly));
            }
        }

        [TestMethod]
        public void Load_KwmCaptureContentInvalid_IsReported()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                // 引擎模式不在 Options 里；深度上限小于下限；曝光时间为 0。
                fixture.Replace("Devices/Capture/KwmCapture.json", "'Current': 'Normal'", "'Current': 'Bogus'");
                fixture.Replace("Devices/Capture/KwmCapture.json", "'DepthMaxMm': 3000", "'DepthMaxMm': 100");
                fixture.Replace("Devices/Capture/KwmCapture.json", "'ExposureTimeUs': 5000, 'LedCurrent'", "'ExposureTimeUs': 0, 'LedCurrent'");

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, Kwm, AssemblyResourceType.Capture, "EngineMode.Current"), Describe(assembly));
                Assert.IsNotNull(Find(assembly, Kwm, AssemblyResourceType.Capture, "DepthMaxMm"), Describe(assembly));
                Assert.IsNotNull(Find(assembly, Kwm, AssemblyResourceType.Capture, "ExposureTimeUs"), Describe(assembly));
            }
        }

        [TestMethod]
        public void Load_KwmHdrCountExceedsItems_IsReported_OnlyWhenHdrSelected()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                // 当前是 Single 时，Hdr 块里的内容不会被用到，不检查。
                fixture.Replace("Devices/Capture/KwmCapture.json", "'Hdr': { 'Count': 2,", "'Hdr': { 'Count': 9,");
                Assert.IsNull(Find(fixture.Load(), Kwm, AssemblyResourceType.Capture, "ExposureMode.Hdr.Count"));

                // 切到 Hdr 后，有效组数 9 超过实际的 2 组，必须报出来。
                fixture.Replace("Devices/Capture/KwmCapture.json", "'Current': 'Single'", "'Current': 'Hdr'");
                Assert.IsNotNull(Find(fixture.Load(), Kwm, AssemblyResourceType.Capture, "ExposureMode.Hdr.Count"));
            }
        }

        [TestMethod]
        public void Load_RvbHdrNotThreeItems_AndWrongColor_AreReported()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Replace("Devices/Capture/RvbCapture.json", "'ProjectionColor': 'Blue'", "'ProjectionColor': 'Red'");
                // 删掉第一组（连同它后面的逗号），HDR 只剩两组。
                fixture.Replace("Devices/Capture/RvbCapture.json",
                    "{ 'ExposureTimeMs': 15, 'Gain': 0.0, 'ScanCount': 1, 'ProjectionBrightness': 240 },", string.Empty);

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, Rvb, AssemblyResourceType.Capture, "CaptureParameters.ProjectionColor"), Describe(assembly));
                Assert.IsNotNull(Find(assembly, Rvb, AssemblyResourceType.Capture, "Hdr.Items"), Describe(assembly));
            }
        }

        [TestMethod]
        public void Load_DistortionCoefficientMissing_IsReportedWithExactField()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                // 只把 Kwm 内参的 P2 删掉。缺失的系数必须和“真的等于 0”区分开。
                fixture.Replace("Calibration/KwmMono.json", ", 'P2': 0.00006", string.Empty);

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, Kwm, AssemblyResourceType.Intrinsic, "Cameras[0].Distortion.P2"), Describe(assembly));
                Assert.AreEqual(1, assembly.Issues.Count, Describe(assembly));
            }
        }

        [TestMethod]
        public void Load_DistortionCoefficientExplicitZero_IsAccepted()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Replace("Calibration/KwmMono.json", "'P2': 0.00006", "'P2': 0");

                AssertNoIssues(fixture.Load());
            }
        }

        [TestMethod]
        public void Load_StereoIntrinsicWithOneUnit_IsReported()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                // 双目内参只写了一个成像单元。
                fixture.Write("Calibration/RvbStereo.json", @"{
  'Key': 'RVB_STEREO_001', 'Brand': 'RVBUST', 'CameraType': 'Stereo',
  'Cameras': [
    { 'Name': '左相机', 'Matrix': [ [1500, 0, 700], [0, 1500, 500], [0, 0, 1] ],
      'Distortion': { 'K1': 0, 'K2': 0, 'K3': 0, 'P1': 0, 'P2': 0 } }
  ]
}");

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, Rvb, AssemblyResourceType.Intrinsic, "Cameras"), Describe(assembly));
            }
        }

        [TestMethod]
        public void Load_PathWithInvalidFormat_BecomesIssue_InsteadOfThrowing()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                // 路径里 a:b 的冒号位置不合法，系统会抛 NotSupportedException。
                fixture.Replace("DeviceConfig.json", "'Path': 'Calibration/Ext1.json' }", "'Path': 'Calibration/a:b.json' }");

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, Kwm, AssemblyResourceType.Extrinsic, "Camera[0].Extrinsic.Path"), Describe(assembly));
                Assert.IsNotNull(Find(assembly, Rvb, AssemblyResourceType.Extrinsic, "Camera[1].Extrinsic.Path"), Describe(assembly));
                Assert.AreEqual(2, assembly.Cameras.Count);
                Assert.AreEqual(1, assembly.Galvos.Count);
            }
        }

        [TestMethod]
        public void Load_PathEscapingConfigRoot_IsRejected()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Replace("DeviceConfig.json", "'Path': 'Calibration/Ext1.json' }", "'Path': '../PARAM/EtherNetcfg.ini' }");

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, Kwm, AssemblyResourceType.Extrinsic, "Camera[0].Extrinsic.Path"), Describe(assembly));
            }
        }

        [TestMethod]
        public void Load_CorrectionFileHeaderWrong_IsReported()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.WriteBytes("Calibration/Cor.cor", new byte[] { 1, 2, 3, 4, 5, 6, 7, 8 });

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, "Galvo1", AssemblyResourceType.Correction, "CorrectionPath"), Describe(assembly));
                Assert.AreEqual(1, assembly.Issues.Count, Describe(assembly));
            }
        }

        [TestMethod]
        public void Load_CorrectionFileLockedByAnotherProcess_BecomesIssue_InsteadOfThrowing()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                // 独占打开校正文件，模拟被别的程序占用。以前这里会让整次装配抛出 IOException。
                string cor = Path.Combine(fixture.ConfigRoot, "Calibration", "Cor.cor");
                using (new FileStream(cor, FileMode.Open, FileAccess.Read, FileShare.None))
                {
                    DeviceAssembly assembly = fixture.Load();

                    Assert.IsNotNull(Find(assembly, "Galvo1", AssemblyResourceType.Correction, "CorrectionPath"), Describe(assembly));
                    Assert.AreEqual(2, assembly.Cameras.Count);
                }
            }
        }

        [TestMethod]
        public void Load_CorrectionFileMissing_IsReported()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Delete("Calibration/Cor.cor");

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, "Galvo1", AssemblyResourceType.Correction, "CorrectionPath"), Describe(assembly));
            }
        }

        [TestMethod]
        public void Load_EnabledGalvoWithoutEtherNetFile_IsReported()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                File.Delete(Path.Combine(fixture.Root, "PARAM", "EtherNetcfg.ini"));

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, "Galvo1", AssemblyResourceType.Device, "EtherNetConfigFilePath"), Describe(assembly));
            }
        }

        [TestMethod]
        public void Load_DisabledGalvoWithoutEtherNetFile_IsNotRequired()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                File.Delete(Path.Combine(fixture.Root, "PARAM", "EtherNetcfg.ini"));
                fixture.Replace("Devices/Galvo1.json", "'Enabled': true", "'Enabled': false");

                AssertNoIssues(fixture.Load());
            }
        }

        [TestMethod]
        public void Load_EtherNetPathEscapingProgramDirectory_IsReported()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Replace("Devices/Galvo1.json", "'PARAM/EtherNetcfg.ini'", "'../../outside.ini'");

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, "Galvo1", AssemblyResourceType.Device, "EtherNetConfigFilePath"), Describe(assembly));
            }
        }

        [TestMethod]
        public void Load_DuplicateDeviceKey_IsReported_AndBothDevicesStayInResult()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                // 把振镜的装配 Key 改成和相机一样。设备文件里仍是 Galvo1，所以还会多一条 Key 不一致，一并确认。
                fixture.Replace("DeviceConfig.json", "'Key': 'Galvo1'", "'Key': 'KWM_CAMERA_001'");

                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, Kwm, AssemblyResourceType.Device, "Galvo[0].Key"), Describe(assembly));
                Assert.AreEqual(2, assembly.Cameras.Count);
                Assert.AreEqual(1, assembly.Galvos.Count);
            }
        }

        /// <summary>
        /// 设备 Key 按 Ordinal 比较，资源文件的 Key 仅大小写不一致也应报告。
        /// 测试仅修改临时 JSON，不接触设备。
        /// </summary>
        [TestMethod]
        public void Load_CameraDeviceKeyCaseMismatch_IsReported()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                // 保留装配项原 Key，只改变目标文件的大小写，隔离测试变量。
                fixture.Replace("Devices/Cameras/Kwm.json", "'Key': 'KWM_CAMERA_001'", "'Key': 'kwm_camera_001'");
                DeviceAssembly assembly = fixture.Load();

                Assert.IsNotNull(Find(assembly, Kwm, AssemblyResourceType.Device, "Key"), Describe(assembly));
                Assert.AreEqual(Kwm, assembly.Cameras[0].Key);
                Assert.AreEqual("kwm_camera_001", assembly.Cameras[0].Device.Key);
                Assert.IsFalse(assembly.IsValid);
            }
        }

        /// <summary>
        /// 禁用相机仅表示配置意愿；离线装配仍保留该条目供设置界面展示。
        /// </summary>
        [TestMethod]
        public void Load_DisabledCamera_RemainsInOfflineInventory()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                // 仅改变配置标记，不改变设备身份与其他资源引用。
                fixture.Replace("Devices/Cameras/Kwm.json", "'Enabled': true", "'Enabled': false");
                DeviceAssembly assembly = fixture.Load();

                AssertNoIssues(assembly);
                Assert.AreEqual(2, assembly.Cameras.Count);
                Assert.AreEqual(Kwm, assembly.Cameras[0].Key);
                Assert.IsFalse(assembly.Cameras[0].Device.Enabled);
                Assert.IsNotNull(assembly.Cameras[0].Capture);
                Assert.IsNotNull(assembly.Cameras[0].Intrinsic);
            }
        }

        [TestMethod]
        public void Load_OutputPathAbsolute_IsReportedWithoutDevice()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Replace("DeviceConfig.json", "'PlyPath': 'Output/Ply'", "'PlyPath': 'D:/Output/Ply'");

                DeviceAssembly assembly = fixture.Load();

                // 输出目录不属于某台设备，所以设备 Key 为 null、类型是 DeviceConfig。
                Assert.IsNotNull(Find(assembly, null, AssemblyResourceType.DeviceConfig, "PlyPath"), Describe(assembly));
                Assert.IsNull(assembly.PlyFullPath);
            }
        }

        /// <summary>
        /// 断言没有任何问题，失败时把全部问题列出来。
        /// </summary>
        private static void AssertNoIssues(DeviceAssembly assembly)
        {
            Assert.IsTrue(assembly.IsValid, Describe(assembly));
        }

        /// <summary>
        /// 按设备、资源类型和字段找一条问题。找不到返回 null。
        /// </summary>
        private static AssemblyIssue Find(DeviceAssembly assembly, string deviceKey, AssemblyResourceType type, string field)
        {
            return assembly.Issues.FirstOrDefault(
                i => i.DeviceKey == deviceKey && i.ResourceType == type && i.FieldName == field);
        }

        /// <summary>
        /// 把全部问题拼成一段文字，断言失败时一眼看到实际发生了什么。
        /// </summary>
        private static string Describe(DeviceAssembly assembly)
        {
            if (assembly.Issues.Count == 0)
            {
                return "没有问题。";
            }

            return string.Join(
                Environment.NewLine,
                assembly.Issues.Select(i => "[" + (i.DeviceKey ?? "-") + "/" + i.ResourceType + "] " + i.FieldName + "：" + i.Message));
        }

        /// <summary>
        /// 递归复制目录。
        /// </summary>
        private static void CopyDirectory(string source, string target)
        {
            Directory.CreateDirectory(target);
            foreach (string file in Directory.GetFiles(source))
            {
                File.Copy(file, Path.Combine(target, Path.GetFileName(file)), true);
            }

            foreach (string directory in Directory.GetDirectories(source))
            {
                CopyDirectory(directory, Path.Combine(target, Path.GetFileName(directory)));
            }
        }
    }
}
