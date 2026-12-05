using System.IO;
using FireflyLite.Application.Settings.DeviceSettings.Services;
using FireflyLite.Business.Devices;
using FireflyLite.Model.Devices;
using FireflyLite.Tests.Devices;
using Microsoft.VisualStudio.TestTools.UnitTesting;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Tests.DeviceSettings
{
    /// <summary>
    /// 原位编辑会话：保存应保留多 slot 修改；取消（不 Save）磁盘不变。
    /// </summary>
    [TestClass]
    public class DeviceEditSessionTests
    {
        [TestMethod]
        public void Save_KeepsExposureAndExtrinsicFileChange()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Write("Calibration/Ext2.json", @"{
  'Key': 'EXTRINSIC_002',
  'RotationMatrix': [ [0, 1, 0], [1, 0, 0], [0, 0, 1] ],
  'TranslationVector': [ 1, 2, 3 ]
}");

                DeviceEditSession session = new DeviceEditSession(fixture.DeviceConfigFile, true, 0, "KWM_CAMERA_001");
                session.LoadExistingResources();

                JObject capture = session.GetResourceJson("Capture");
                Assert.IsNotNull(capture);
                capture["ExposureTimeUs"] = 12345;
                session.ApplyResourceJson("Capture", capture);

                string extFull = Path.Combine(fixture.ConfigRoot, "Calibration", "Ext2.json");
                session.Import("Extrinsic", extFull);

                Assert.IsTrue(session.IsDirty());
                session.Save(false);

                DeviceAssembly loaded = fixture.Load();
                CameraAssembly camera = loaded.Cameras[0];
                Assert.AreEqual(12345, ((KwmCaptureConfig)camera.Capture).ExposureTimeUs);
                Assert.AreEqual("EXTRINSIC_002", camera.Reference.Extrinsic.Key);
                StringAssert.Contains(camera.Reference.Extrinsic.Path.Replace('\\', '/'), "Ext2.json");
            }
        }

        [TestMethod]
        public void WithoutSave_DiskUnchanged()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                string before = File.ReadAllText(fixture.DeviceConfigFile);
                string captureBefore = File.ReadAllText(Path.Combine(fixture.ConfigRoot, "Devices", "Capture", "KwmCapture.json"));

                DeviceEditSession session = new DeviceEditSession(fixture.DeviceConfigFile, true, 0, "KWM_CAMERA_001");
                session.LoadExistingResources();
                JObject capture = session.GetResourceJson("Capture");
                capture["ExposureTimeUs"] = 99999;
                session.ApplyResourceJson("Capture", capture);
                Assert.IsTrue(session.IsDirty());
                // 不调用 Save，模拟取消。

                Assert.AreEqual(before, File.ReadAllText(fixture.DeviceConfigFile));
                Assert.AreEqual(captureBefore, File.ReadAllText(Path.Combine(fixture.ConfigRoot, "Devices", "Capture", "KwmCapture.json")));
            }
        }

        [TestMethod]
        public void SharedExtrinsic_ContentEdit_CopiesFile_OnlyCurrentDevice()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                DeviceEditSession session = new DeviceEditSession(fixture.DeviceConfigFile, true, 0, "KWM_CAMERA_001");
                session.LoadExistingResources();
                JObject extrinsic = session.GetResourceJson("Extrinsic");
                extrinsic["TranslationVector"] = new JArray(9, 8, 7);
                session.ApplyResourceJson("Extrinsic", extrinsic);
                session.Save(false);

                DeviceAssembly loaded = fixture.Load();
                Assert.AreEqual(9, loaded.Cameras[0].Extrinsic.TranslationVector[0], 1e-6);
                // 第二台仍指向原共享文件（未改内容）。
                Assert.AreEqual("EXTRINSIC_001", loaded.Cameras[1].Reference.Extrinsic.Key);
                Assert.AreEqual(0, loaded.Cameras[1].Extrinsic.TranslationVector[0], 1e-6);
                Assert.AreNotEqual(
                    loaded.Cameras[0].Reference.Extrinsic.Path,
                    loaded.Cameras[1].Reference.Extrinsic.Path);
            }
        }
    }
}
