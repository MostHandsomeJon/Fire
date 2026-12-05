using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Application.Settings.DeviceSettings.Presenters;
using FireflyLite.Application.Settings.DeviceSettings.ViewModels;
using FireflyLite.Application.Settings.DeviceSettings.Views;
using FireflyLite.Business.Devices;
using FireflyLite.Core.Configuration;
using FireflyLite.Model.Devices;
using FireflyLite.Tests.Devices;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.DeviceSettings
{
    /// <summary>
    /// 设备设置页 Presenter 与视图模型构建器的测试。
    /// 用假视图代替真实窗体，所以不需要创建任何 WinForms 控件，也能验证“界面该显示什么”。
    /// </summary>
    [TestClass]
    public class DeviceSettingsPresenterTests
    {
        [TestMethod]
        public void Start_ShowsDevicesAndIssues_AndSelectsFirstDevice()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                FakeView view = StartPresenter(fixture);

                // 设备列表：两台相机加一台振镜，默认选中第一台。
                Assert.AreEqual(3, view.Devices.Count);
                Assert.AreEqual(DeviceKind.Camera, view.Devices[0].Kind);
                Assert.AreEqual(DeviceKind.Galvo, view.Devices[2].Kind);
                Assert.AreEqual("KWM_CAMERA_001", view.SelectedKey);
                StringAssert.Contains(view.SourcePath, "DeviceConfig.json");
                StringAssert.Contains(view.SourceText, "Config");
                Assert.AreEqual("KWM_CAMERA_001", view.Detail.Key);

                // 没有装配问题。
                Assert.AreEqual(0, view.Issues.Count);

                // 默认显示第一行资源（设备文件）的内容。
                Assert.IsNotNull(view.Content);
            }
        }

        [TestMethod]
        public void CameraDetail_ShowsKeyAndOriginalPath_ForEveryResource()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                FakeView view = StartPresenter(fixture);

                DeviceDetail detail = view.Detail;
                Assert.AreEqual(4, detail.Resources.Count);
                AssertRow(detail.Resources[0], "设备文件", "KWM_CAMERA_001", "Devices/Cameras/Kwm.json");
                AssertRow(detail.Resources[1], "采集参数", "KWM_CAPTURE_001", "Devices/Capture/KwmCapture.json");
                AssertRow(detail.Resources[2], "内参标定", "KWM_MONO_001", "Calibration/KwmMono.json");
                AssertRow(detail.Resources[3], "外参标定", "EXTRINSIC_001", "Calibration/Ext1.json");
                Assert.IsTrue(detail.Resources.All(r => r.IsOk && r.StatusText == "正常"));
                Assert.IsTrue(detail.IsOk);
            }
        }

        [TestMethod]
        public void GalvoDetail_HasDeviceFileAndCorrectionFile_WithoutKeyForCor()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                FakeView view = StartPresenter(fixture);

                view.RaiseDeviceSelected("G0");

                DeviceDetail detail = view.Detail;
                Assert.AreEqual("Galvo1", detail.Key);
                Assert.AreEqual(2, detail.Resources.Count);
                AssertRow(detail.Resources[0], "设备文件", "Galvo1", "Devices/Galvo1.json");

                // COR 是二进制，没有业务 Key，Key 列显示占位。
                AssertRow(detail.Resources[1], "校正文件", "—", "Calibration/Cor.cor");
            }
        }

        [TestMethod]
        public void SelectingResource_ShowsThatResourcesContent()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                FakeView view = StartPresenter(fixture);

                view.RaiseResourceSelected("Capture");

                // Kwm 采集参数：引擎模式要显示成“中文（英文 Key）”。
                ContentSection section = view.Content.Sections.Single();
                Assert.AreEqual("常规（Normal）", Value(section, "引擎模式"));
                Assert.AreEqual("300 ~ 3000 mm", Value(section, "显示深度"));
                Assert.AreEqual("5000 μs", Value(section, "曝光时间"));
                Assert.AreEqual("单曝光（Single）", Value(section, "曝光模式"));

                // 当前是单曝光，重复曝光次数和高动态各组不显示。
                Assert.IsFalse(section.Rows.Any(r => r.Name == "重复曝光次数"));
                Assert.IsFalse(section.Rows.Any(r => r.Name.StartsWith("高动态")));
            }
        }

        [TestMethod]
        public void KwmCapture_WithHdrSelected_ShowsHdrGroups()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Replace("Devices/Capture/KwmCapture.json", "'Current': 'Single'", "'Current': 'Hdr'");
                FakeView view = StartPresenter(fixture);

                view.RaiseResourceSelected("Capture");

                ContentSection section = view.Content.Sections.Single();
                Assert.AreEqual("高动态（Hdr）", Value(section, "曝光模式"));
                Assert.AreEqual("2", Value(section, "高动态有效组数"));
                Assert.AreEqual("曝光 5000 μs / 亮度 1023", Value(section, "高动态 [1]"));
            }
        }

        [TestMethod]
        public void RvbCapture_ShowsBrandSpecificFields_AndThreeHdrGroups()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                FakeView view = StartPresenter(fixture);
                view.RaiseDeviceSelected("C1");

                view.RaiseResourceSelected("Capture");

                Assert.AreEqual(2, view.Content.Sections.Count);
                ContentSection parameters = view.Content.Sections[0];
                Assert.AreEqual("高精度模式（HighPrecision）", Value(parameters, "拍摄模式"));
                Assert.AreEqual("10 ms", Value(parameters, "2D 曝光时间"));
                Assert.AreEqual("100 %", Value(parameters, "带宽"));

                ContentSection hdr = view.Content.Sections[1];
                Assert.AreEqual(1 + 3, hdr.Rows.Count);
                Assert.AreEqual("曝光 15 ms / 增益 0 / 扫描 1 / 亮度 240", Value(hdr, "HDR [1]"));
            }
        }

        [TestMethod]
        public void MonoIntrinsic_ShowsOneUnit_StereoShowsTwo()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                FakeView view = StartPresenter(fixture);

                // 单目：基本信息 + 1 个单元 × （矩阵 + 畸变）。
                view.RaiseResourceSelected("Intrinsic");
                Assert.AreEqual(1 + 2, view.Content.Sections.Count);
                Assert.AreEqual("单目", Value(view.Content.Sections[0], "类型"));
                Assert.AreEqual("相机 · 内参矩阵", view.Content.Sections[1].Title);
                Assert.IsTrue(view.Content.Sections[1].IsMatrix);
                Assert.AreEqual(3, view.Content.Sections[1].Matrix.Length);

                // 双目：基本信息 + 2 个单元 × （矩阵 + 畸变）。
                view.RaiseDeviceSelected("C1");
                view.RaiseResourceSelected("Intrinsic");
                Assert.AreEqual(1 + 4, view.Content.Sections.Count);
                Assert.AreEqual("双目", Value(view.Content.Sections[0], "类型"));
                Assert.AreEqual("左相机 · 内参矩阵", view.Content.Sections[1].Title);
                Assert.AreEqual("右相机 · 内参矩阵", view.Content.Sections[3].Title);
            }
        }

        [TestMethod]
        public void Extrinsic_ShowsRotationMatrixAndTranslationVector()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                FakeView view = StartPresenter(fixture);

                view.RaiseResourceSelected("Extrinsic");

                Assert.AreEqual(2, view.Content.Sections.Count);
                Assert.AreEqual("旋转矩阵", view.Content.Sections[0].Title);
                Assert.AreEqual(3, view.Content.Sections[0].Matrix.Length);
                Assert.AreEqual(3, view.Content.Sections[0].Matrix[0].Length);
                Assert.AreEqual("平移向量", view.Content.Sections[1].Title);
                Assert.AreEqual(3, view.Content.Sections[1].Matrix.Length);
                Assert.AreEqual(1, view.Content.Sections[1].Matrix[0].Length);
            }
        }

        [TestMethod]
        public void MissingDistortionCoefficient_IsShownAsNotFilled_NotAsZero()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Replace("Calibration/KwmMono.json", ", 'P2': 0.00006", string.Empty);
                FakeView view = StartPresenter(fixture);

                view.RaiseResourceSelected("Intrinsic");

                ContentSection distortion = view.Content.Sections[2];
                Assert.AreEqual("未填写", Value(distortion, "P2（切向）"));
                Assert.AreNotEqual("未填写", Value(distortion, "P1（切向）"));
            }
        }

        [TestMethod]
        public void BrokenResource_ShowsAbnormalStatus_AndExplanation_AndOtherDevicesStayOk()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Delete("Devices/Capture/KwmCapture.json");
                FakeView view = StartPresenter(fixture);

                // 问题列表带设备和资源类型。
                IssueRow issue = view.Issues.Single();
                Assert.AreEqual("KWM_CAMERA_001", issue.DeviceKey);
                Assert.AreEqual("采集参数", issue.ResourceText);

                // 设备列表：出问题的那台带问题数，另外两台没有。
                Assert.AreEqual(1, view.Devices[0].IssueCount);
                Assert.AreEqual(0, view.Devices[1].IssueCount);
                Assert.AreEqual(0, view.Devices[2].IssueCount);
                Assert.AreEqual(1, view.Issues.Count);

                // 资源表：只有采集参数异常，其余正常；异常行说明原因，没有内容小节。
                DeviceDetail detail = view.Detail;
                Assert.IsFalse(detail.IsOk);
                ResourceRow capture = detail.Resources.Single(r => r.Id == "Capture");
                Assert.AreEqual("加载失败", capture.StatusText);
                Assert.IsFalse(capture.IsOk);
                Assert.AreEqual(0, capture.Content.Sections.Count);
                StringAssert.Contains(capture.Content.Message, "没有读出来");
                Assert.AreEqual(3, detail.Resources.Count(r => r.IsOk));
            }
        }

        [TestMethod]
        public void ExtrinsicNotConfigured_IsNotAnError()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                // 把外参装配项写成 null（两台相机都没有外参）：外参可选，不是错误。
                fixture.Replace("DeviceConfig.json", "'Extrinsic': { 'Key': 'EXTRINSIC_001', 'Path': 'Calibration/Ext1.json' }", "'Extrinsic': null");
                FakeView view = StartPresenter(fixture);

                ResourceRow extrinsic = view.Detail.Resources.Single(r => r.Id == "Extrinsic");
                Assert.AreEqual("未配置", extrinsic.StatusText);
                Assert.IsTrue(extrinsic.IsOk);
                Assert.AreEqual("—", extrinsic.Key);
                Assert.AreEqual("—", extrinsic.Path);
                Assert.AreEqual(0, view.Issues.Count);
            }
        }

        [TestMethod]
        public void DeviceConfigFileUnreadable_ShowsLoadFailed()
        {
            FakeView view = new FakeView();
            new DeviceSettingsPresenter(view, new ThrowingService()).Start();

            StringAssert.Contains(view.LoadFailedMessage, "损坏");
            Assert.IsNull(view.Detail);
        }

        [TestMethod]
        public void EditThenCancel_LeavesViewInBrowseMode()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                FakeView view = StartPresenter(fixture);
                view.ActiveResourceSlot = "Capture";
                view.CollectModel = new KwmCaptureConfig
                {
                    Key = "KWM_CAPTURE_001",
                    Brand = "KWM",
                    ExposureTimeUs = 5000,
                    LedCurrent = 1023,
                    Gain = 0,
                    Confidence = 2,
                    SmoothLevel = 0,
                    DepthMinMm = 300,
                    DepthMaxMm = 3000,
                    ExposureMode = new KwmExposureMode
                    {
                        Current = "Single",
                        Repeat = new KwmRepeatExposure { Count = 2 },
                        Hdr = new KwmHdrExposure { Count = 0, Items = new System.Collections.Generic.List<KwmHdrItem>() }
                    }
                };

                view.RaiseEdit();
                Assert.IsTrue(view.Editing);

                view.RaiseCancel();
                Assert.IsFalse(view.Editing);
                Assert.AreEqual("KWM_CAMERA_001", view.SelectedKey);
            }
        }


        [TestMethod]
        public void Refresh_KeepsDeviceKeyWhenCameraMovesToAnotherRow()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                FakeView view = StartPresenter(fixture);
                view.RaiseDeviceSelected("C1");
                view.RaiseResourceSelected("Intrinsic");
                fixture.Replace("DeviceConfig.json", "'Camera': [",
                    "'Camera': [{ 'Key': 'NEW_CAMERA', 'ConfigPath': 'Devices/New.json' },");

                view.RaiseRefresh();

                Assert.AreEqual("C2", view.SelectedId);
                Assert.AreEqual("RVB_CAMERA_001", view.Detail.Key);
                Assert.IsInstanceOfType(view.Content.Data, typeof(FireflyLite.Model.Devices.CameraIntrinsicConfig));
            }
        }

        [TestMethod]
        public void Refresh_ReloadsFromDisk_AndKeepsSelectedDevice()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                FakeView view = StartPresenter(fixture);
                view.RaiseDeviceSelected("C1");
                view.RaiseResourceSelected("Intrinsic");
                Assert.AreEqual("RVB_CAMERA_001", view.Detail.Key);

                // 磁盘上的配置被改坏后点刷新：问题出现，选中的设备和资源都保持不变。
                fixture.Delete("Devices/Capture/RvbCapture.json");
                view.RaiseRefresh();

                Assert.AreEqual("RVB_CAMERA_001", view.SelectedKey);
                Assert.AreEqual("RVB_CAMERA_001", view.Detail.Key);
                Assert.IsTrue(view.Content.Sections.Any(s => s.Title.Contains("内参")));
                Assert.AreEqual(1, view.Issues.Count);
            }
        }

        [TestMethod]
        public void IssueActivated_JumpsToThatDevice()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Delete("Devices/Capture/RvbCapture.json");
                FakeView view = StartPresenter(fixture);
                Assert.AreEqual("KWM_CAMERA_001", view.SelectedKey);

                IssueRow issue = view.Issues.Single();
                view.RaiseIssueActivated(issue.DeviceId, issue.ResourceId);

                Assert.AreEqual("RVB_CAMERA_001", view.SelectedKey);
                Assert.AreEqual("RVB_CAMERA_001", view.Detail.Key);
                StringAssert.Contains(view.Content.Message, "没有读出来");
            }
        }

        [TestMethod]
        public void IssueWithoutDevice_IsListedAsWholeConfig_AndDoesNotJump()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Replace("DeviceConfig.json", "'PlyPath': 'Output/Ply'", "'PlyPath': 'D:/Output/Ply'");
                FakeView view = StartPresenter(fixture);

                IssueRow issue = view.Issues.Single();
                Assert.AreEqual("整份配置", issue.DeviceText);
                Assert.IsNull(issue.DeviceKey);

                // 视图不会为没有设备的问题触发跳转；就算触发了空 Key，也不能改变当前选中。
                view.RaiseIssueActivated(string.Empty, "DeviceConfig");
                Assert.AreEqual("KWM_CAMERA_001", view.SelectedKey);
            }
        }

        [TestMethod]
        public void NoDevicesConfigured_ShowsGlobalAssembly()
        {
            using (DeviceConfigFixture fixture = new DeviceConfigFixture())
            {
                fixture.Write("DeviceConfig.json", "{ 'PlyPath': 'Output/Ply', 'StlPath': 'Output/Stl', 'Camera': [], 'Galvo': [] }");
                FakeView view = StartPresenter(fixture);

                Assert.AreEqual(0, view.Devices.Count);
                Assert.AreEqual(AssemblyViewData.NavigationId, view.SelectedId);
                var overview = (AssemblyViewData)view.Content.Data;
                Assert.AreEqual(0, overview.CameraRows.Count);
                Assert.AreEqual(0, overview.GalvoRows.Count);
                Assert.IsFalse(string.IsNullOrEmpty(overview.PlyPath));
                Assert.IsNull(view.Detail);
                Assert.AreEqual(0, view.Issues.Count);
            }
        }

        /// <summary>
        /// 用夹具的配置创建 Presenter 并启动。
        /// </summary>
        private static FakeView StartPresenter(DeviceConfigFixture fixture)
        {
            FakeView view = new FakeView();
            new DeviceSettingsPresenter(view, new DeviceAssemblyService(fixture.DeviceConfigFile)).Start();
            return view;
        }

        /// <summary>
        /// 断言资源表的一行：类型、Key 和原始路径。
        /// </summary>
        private static void AssertRow(ResourceRow row, string type, string key, string path)
        {
            Assert.AreEqual(type, row.TypeText);
            Assert.AreEqual(key, row.Key);
            Assert.AreEqual(path, row.Path);
        }

        /// <summary>
        /// 取小节里某一行的值。找不到名称时直接失败并列出现有名称。
        /// </summary>
        private static string Value(ContentSection section, string name)
        {
            NameValue row = section.Rows.FirstOrDefault(r => r.Name == name);
            Assert.IsNotNull(row, "找不到“" + name + "”，现有：" + string.Join("、", section.Rows.Select(r => r.Name)));
            return row.Value;
        }

        /// <summary>
        /// 总是抛配置异常的装配服务，模拟 DeviceConfig.json 损坏。
        /// </summary>
        private sealed class ThrowingService : IDeviceAssemblyService
        {
            public string ConfigFilePath
            {
                get { return @"D:\missing\Config\DeviceConfig.json"; }
            }

            public DeviceAssembly Load()
            {
                throw new ConfigurationException("配置文件 JSON 格式损坏。", "DeviceConfig.json");
            }
        }

        /// <summary>
        /// 假视图：只记录 Presenter 交给它的东西，并提供模拟用户操作的方法。
        /// </summary>
        private sealed class FakeView : IDeviceSettingsView
        {
            public event EventHandler RefreshRequested;
            public event EventHandler EditRequested;
            public event EventHandler SaveRequested;
            public event EventHandler CancelRequested;
            public event EventHandler AddCameraRequested;
            public event EventHandler AddGalvoRequested;
            public event EventHandler DeleteRequested;
            public event EventHandler<ItemEventArgs> DeviceSelected;
            public event EventHandler<ItemEventArgs> ResourceSelected;
            public event EventHandler<IssueEventArgs> IssueActivated;
            public event EventHandler<ItemEventArgs> ResourceFileBrowseRequested;
            public event EventHandler DraftChanged;

            public IList<DeviceListItem> Devices = new List<DeviceListItem>();
            public string SelectedId;
            public string SelectedKey;
            public string SourceText;
            public string SourcePath { get; private set; }
            public string SelectedResourceId;
            public DeviceDetail Detail;
            public ResourceContent Content;
            public IList<IssueRow> Issues = new List<IssueRow>();
            public string LoadFailedMessage;
            public string NoDeviceMessage;
            public bool Editing;
            public bool CanSave;
            public string ActiveResourceSlot { get; set; }
            public string SelectedDeviceId { get { return SelectedId; } }
            public string HeaderKey { get; set; }
            public string HeaderPath { get; set; }
            public object CollectModel { get; set; }
            public string BrowseResult { get; set; }
            public bool AddDialogResult;
            public bool ConfirmDeleteResult = true;

            public void ShowDevices(IList<DeviceListItem> items, string selectedId)
            {
                Devices = items;
                SelectedId = selectedId;
                DeviceListItem item = null;
                foreach (DeviceListItem candidate in items)
                {
                    if (candidate.Id == selectedId)
                    {
                        item = candidate;
                        break;
                    }
                }

                SelectedKey = item == null ? null : item.Key;
            }

            public void ShowSource(string text, string fullPath)
            {
                SourceText = text;
                SourcePath = fullPath;
            }

            public void ShowDevice(DeviceDetail detail, string resourceId)
            {
                Detail = detail;
                SelectedResourceId = resourceId;
                ActiveResourceSlot = resourceId;
                NoDeviceMessage = null;
            }

            public void ShowNoDevice(string message)
            {
                Detail = null;
                NoDeviceMessage = message;
            }

            public void ShowResourceContent(ResourceContent content)
            {
                Content = content;
            }

            public void ShowResourceContentFromDraft(ResourceContent content)
            {
                Content = content;
            }

            public void ShowIssues(IList<IssueRow> issues)
            {
                Issues = issues;
            }

            public void ShowLoadFailed(string message)
            {
                LoadFailedMessage = message;
                Detail = null;
            }

            public void SetEditMode(bool editing, bool canSave)
            {
                Editing = editing;
                CanSave = canSave;
            }

            public void SetCanSave(bool canSave)
            {
                CanSave = canSave;
            }

            public bool TryCollectActiveResource(out string slot, out object model)
            {
                slot = ActiveResourceSlot;
                model = CollectModel;
                return model != null && !string.IsNullOrEmpty(slot);
            }

            public void SetHeaderPath(string path)
            {
                HeaderPath = path;
            }

            public void SetHeaderKey(string key)
            {
                HeaderKey = key;
            }

            public void ShowValidationError(string resourceTab, string field, string message)
            {
                LoadFailedMessage = message;
            }

            public bool ShowAddDeviceDialog(bool camera)
            {
                return AddDialogResult;
            }

            public bool ConfirmDelete(string deviceKey)
            {
                return ConfirmDeleteResult;
            }

            public string BrowseResourceFile(string slot)
            {
                return BrowseResult;
            }

            public void RunOnUi(Action action)
            {
                action();
            }

            public void BindDisposed(EventHandler handler)
            {
            }

            public void ShowBusy(string message)
            {
            }

            public void HideBusy()
            {
            }

            public void RaiseRefresh()
            {
                RefreshRequested?.Invoke(this, EventArgs.Empty);
            }

            public void RaiseDeviceSelected(string id)
            {
                DeviceSelected?.Invoke(this, new ItemEventArgs(id));
            }

            public void RaiseResourceSelected(string id)
            {
                ActiveResourceSlot = id;
                ResourceSelected?.Invoke(this, new ItemEventArgs(id));
            }

            public void RaiseIssueActivated(string deviceId, string resourceId)
            {
                IssueActivated?.Invoke(this, new IssueEventArgs(deviceId, resourceId));
            }

            public void RaiseEdit()
            {
                EditRequested?.Invoke(this, EventArgs.Empty);
            }

            public void RaiseSave()
            {
                SaveRequested?.Invoke(this, EventArgs.Empty);
            }

            public void RaiseCancel()
            {
                CancelRequested?.Invoke(this, EventArgs.Empty);
            }
        }
    }
}
