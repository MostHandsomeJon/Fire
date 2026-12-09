using System;
using System.Threading;
using System.Threading.Tasks;
using FireflyLite.Hardware.Management;
using FireflyLite.Hardware.Camera.Base;
using FireflyLite.Hardware.Camera.Kwm;
using FireflyLite.Hardware.Camera.Rvb;
using FireflyLite.Hardware.Models;
using FireflyLite.Hardware.Services;
using FireflyLite.Model.Devices;
using FireflyLite.Model.Project;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;
using FireflyLite.Vision.Workflow;
using FireflyLite.Business.Devices;
using FireflyLite.Application.Settings.DeviceSettings.ViewModels;
using FireflyLite.Application.Settings.DeviceSettings.Services;
using Newtonsoft.Json.Linq;
using System.Collections.Generic;
using System.Linq;

namespace FireflyLite.Hardware.OfflineChecks
{
    /// <summary>
    /// HW-01d / HW-02b / HW-02c / HW-03a / HW-03b / HW-03c：使用普通内存对象验证公共登记、通知及数据模型。
    /// 不创建任何设备实例，不引用实际厂家 SDK，不访问网络或外设。
    /// </summary>
    internal static class Program
    {
        /// <summary>固定审核的检查入口；任一失败返回非零退出码。</summary>
        private static int Main()
        {
            // 1. 显式登记检查，避免扫描或执行其他项目中的测试。
            var checks = new Action[]
            {
                RegistryRejectsDuplicates, RegistryRejectsInvalidArguments,
                RegistryQueriesAndSnapshot, RegistryConcurrentDuplicate,
                ManagerReplacement, ManagerKeyAndNullRules, ManagerRemoval,
                IndependentStores, EventDeduplication, EventExceptionIsolation,
                EventUnsubscribeSnapshot, EventArguments, EventPublisherThread,
                ModelDefaults, ModelReportedValues
            };
            int failed = 0;
            // 2. 各检查独立创建数据；失败后继续收集剩余结果。
            foreach (Action check in checks)
            {
                try { check(); Console.WriteLine("PASS " + check.Method.Name); }
                catch (Exception ex)
                {
                    failed++;
                    Console.Error.WriteLine("FAIL " + check.Method.Name + ": " + ex);
                }
            }
            // 3. 不允许零检查或部分通过被误认为验收成功。
            Console.WriteLine("HW-01d: " + (checks.Length - failed) + "/" + checks.Length);
            return checks.Length == 15 && failed == 0 ? 0 : 1;
        }

        /// <summary>验证断言；失败信息指出具体被破坏的契约。</summary>
        private static void Require(bool condition, string message)
        {
            if (!condition) throw new InvalidOperationException(message);
        }

        /// <summary>要求精确异常类型，避免将派生异常误认为原有契约。</summary>
        private static void Throws<T>(Action action) where T : Exception
        {
            try { action(); }
            catch (Exception ex)
            {
                Require(ex.GetType() == typeof(T), "Unexpected exception: " + ex.GetType());
                return;
            }
            throw new InvalidOperationException("Expected " + typeof(T).Name);
        }

        /// <summary>重复键应被拒绝，原引用不得被替换。</summary>
        private static void RegistryRejectsDuplicates()
        {
            var registry = new DeviceRegistry();
            object original = new object();
            registry.RegisterDevice("a", original);
            Throws<InvalidOperationException>(() => registry.RegisterDevice("a", new object()));
            Require(ReferenceEquals(original, registry.GetDevice<object>("a")), "Original reference lost");
        }

        /// <summary>登记、查询及注销对空键与空实例的异常语义。</summary>
        private static void RegistryRejectsInvalidArguments()
        {
            var registry = new DeviceRegistry();
            foreach (string key in new[] { null, "", " " })
            {
                Throws<ArgumentException>(() => registry.RegisterDevice(key, new object()));
                Throws<ArgumentException>(() => registry.GetDevice<object>(key));
                Throws<ArgumentException>(() => registry.UnregisterDevice(key));
            }
            Throws<ArgumentNullException>(() => registry.RegisterDevice("a", (object)null));
        }

        /// <summary>按类型查询及数组快照独立性，不要求实例深度不可变。</summary>
        private static void RegistryQueriesAndSnapshot()
        {
            var registry = new DeviceRegistry();
            string original = "sample";
            registry.RegisterDevice("a", original);
            Require(registry.GetDevice<object>("a") == original, "Query mismatch");
            Require(registry.GetDevice<ProgramMarker>("a") == null, "Wrong type accepted");
            Require(registry.GetDevice<object>("missing") == null, "Missing key returned value");
            var snapshot = registry.GetAllDevices<string>();
            Require(registry.UnregisterDevice("a"), "First removal failed");
            Require(!registry.UnregisterDevice("a"), "Second removal succeeded");
            Require(snapshot.Count == 1 && snapshot[0] == original, "Snapshot changed");
            Require(registry.GetAllDevices<string>().Count == 0, "Removal not reflected");

            // HW-02b：单独验证键的原始文本及引用所有权，不增加顶层检查数量。
            RegistryIdentityAndOwnership();
        }

        /// <summary>
        /// HW-02b：大小写不同、带空格的键保持独立；同一引用可以有多个登记键。
        /// 仅刻画旧字典行为，不把多键别名作为新业务规则。
        /// </summary>
        private static void RegistryIdentityAndOwnership()
        {
            var registry = new DeviceRegistry();
            var first = new ProgramMarker();
            var second = new ProgramMarker();
            // 1、以不同大小写及带首尾空格的原始键登记纯内存标记。
            registry.RegisterDevice("sample", first);
            registry.RegisterDevice("Sample", second);
            registry.RegisterDevice(" sample ", first);
            // 2、查询必须精确匹配，不能自动改写或归一化键。
            Require(ReferenceEquals(first, registry.GetDevice<ProgramMarker>("sample")), "Lowercase key lost");
            Require(ReferenceEquals(second, registry.GetDevice<ProgramMarker>("Sample")), "Case distinction lost");
            Require(ReferenceEquals(first, registry.GetDevice<ProgramMarker>(" sample ")), "Raw key changed");
            Require(registry.GetDevice<object>("SAMPLE") == null, "Unexpected case normalization");
            Require(registry.GetAllDevices<ProgramMarker>().Count == 3, "Alias entries unexpectedly collapsed");
            // 3、移除一个键只解除对应关联，另一个引用仍然存在，标记对象不被释放。
            Require(registry.UnregisterDevice("sample"), "Removal failed");
            Require(ReferenceEquals(first, registry.GetDevice<ProgramMarker>(" sample ")) && !first.Disposed,
                "Alias or ownership changed");
            Require(ReferenceEquals(second, registry.GetDevice<ProgramMarker>("Sample")), "Unrelated entry removed");
        }

        /// <summary>并发登记同一普通对象键，仅一个写入成功。</summary>
        private static void RegistryConcurrentDuplicate()
        {
            var registry = new DeviceRegistry();
            int accepted = 0, rejected = 0;
            // 并发任务只操作内存字典，不使用任何设备或通信接口。
            Parallel.For(0, 32, i =>
            {
                try
                {
                    registry.RegisterDevice("shared", new object());
                    Interlocked.Increment(ref accepted);
                }
                catch (InvalidOperationException) { Interlocked.Increment(ref rejected); }
            });
            Require(accepted == 1 && rejected == 31, "Duplicate registration race");
            Require(registry.GetAllDevices<object>().Count == 1, "Unexpected entry count");
        }

        /// <summary>记录旧管理服务的覆盖行为，而非推荐此行为作为新契约。</summary>
        private static void ManagerReplacement()
        {
            var manager = new DeviceManagerService();
            object first = new object(), second = new object();
            manager.RegisterDevice("a", first);
            manager.RegisterDevice("a", second);
            Require(ReferenceEquals(second, manager.GetDevice<object>("a")), "Replacement changed");

            // HW-02b：覆盖时仍保持旧引用的所有权归属，且不影响不同键。
            var oldMarker = new ProgramMarker();
            var newMarker = new ProgramMarker();
            manager.RegisterDevice("sample", oldMarker);
            manager.RegisterDevice("Sample", oldMarker);
            manager.RegisterDevice("sample", newMarker);
            Require(ReferenceEquals(newMarker, manager.GetDevice<ProgramMarker>("sample")), "Replacement lost");
            Require(ReferenceEquals(oldMarker, manager.GetDevice<ProgramMarker>("Sample")), "Unrelated key overwritten");
            Require(!oldMarker.Disposed && !newMarker.Disposed, "Registration changed ownership");
        }

        /// <summary>记录旧服务接受空白键、拒绝空字符串及空实例的行为。</summary>
        private static void ManagerKeyAndNullRules()
        {
            var manager = new DeviceManagerService();
            foreach (string key in new[] { null, "" })
            {
                Throws<ArgumentNullException>(() => manager.RegisterDevice(key, new object()));
                Throws<ArgumentNullException>(() => manager.GetDevice<object>(key));
                Throws<ArgumentNullException>(() => manager.ContainsDevice(key));
                Throws<ArgumentNullException>(() => manager.RemoveDevice(key));
            }
            Throws<ArgumentNullException>(() => manager.RegisterDevice("a", null));
            manager.RegisterDevice(" ", new object());
            Require(manager.ContainsDevice(" "), "Legacy whitespace behavior changed");

            // HW-02b：非空键按原始文本保存，大小写和空格差异不会被隐式归一化。
            var marker = new ProgramMarker();
            manager.RegisterDevice(" raw ", marker);
            Require(ReferenceEquals(marker, manager.GetDevice<ProgramMarker>(" raw ")), "Raw key lost");
            Require(!manager.ContainsDevice("raw") && !manager.ContainsDevice(" RAW "), "Unexpected key normalization");
        }

        /// <summary>移除仅影响登记，不释放对象；重复删除应为无操作。</summary>
        private static void ManagerRemoval()
        {
            var manager = new DeviceManagerService();
            var marker = new ProgramMarker();
            manager.RegisterDevice("a", marker);
            Require(manager.GetDevice<string>("a") == null, "Wrong type accepted");
            manager.RemoveDevice("a");
            manager.RemoveDevice("a");
            Require(!manager.ContainsDevice("a") && !marker.Disposed, "Removal changed ownership");
        }

        /// <summary>锁定目前两个服务使用不同存储的事实，后续统一时需明确更新。</summary>
        private static void IndependentStores()
        {
            var registry = new DeviceRegistry();
            var manager = new DeviceManagerService();
            registry.RegisterDevice("a", new object());
            Require(!manager.ContainsDevice("a"), "Storage relationship changed");

            // HW-02b：反向登记及同名键的不同引用同样保持独立。
            var registryMarker = new ProgramMarker();
            var managerMarker = new ProgramMarker();
            registry.RegisterDevice("shared", registryMarker);
            manager.RegisterDevice("shared", managerMarker);
            manager.RegisterDevice("manager-only", managerMarker);
            Require(registry.GetDevice<object>("manager-only") == null, "Manager write leaked into registry");
            Require(ReferenceEquals(registryMarker, registry.GetDevice<ProgramMarker>("shared")), "Registry entry overwritten");
            Require(ReferenceEquals(managerMarker, manager.GetDevice<ProgramMarker>("shared")), "Manager entry overwritten");
            manager.RemoveDevice("shared");
            Require(ReferenceEquals(registryMarker, registry.GetDevice<ProgramMarker>("shared")), "Manager removal leaked");
            Require(!registryMarker.Disposed && !managerMarker.Disposed, "Storage unexpectedly owns markers");

            // 共用集合实现不等于共享数据。用普通内存标记检查独立实例及引用所有权。
            var anotherRegistry = new DeviceRegistry();
            var anotherManager = new DeviceManagerService();
            Require(anotherRegistry.GetDevice<object>("shared") == null
                && !anotherManager.ContainsDevice("manager-only"),
                "Independent instances unexpectedly share reference data");
            anotherRegistry.RegisterDevice("shared", new object());
            anotherManager.RegisterDevice("manager-only", new object());
            Require(ReferenceEquals(registryMarker, registry.GetDevice<ProgramMarker>("shared"))
                && ReferenceEquals(managerMarker, manager.GetDevice<ProgramMarker>("manager-only")),
                "Independent instance changed original collection");
        }

        /// <summary>相等委托去重，取消订阅后不再参与下一次发布。</summary>
        private static void EventDeduplication()
        {
            var events = new HardwareEventService();
            int calls = 0;
            Action<object> handler = value => calls++;
            events.SubscribeEvent(handler);
            events.SubscribeEvent(handler);
            events.PublishEvent(new object());
            Require(calls == 1, "Duplicate notification");
            events.UnsubscribeEvent(handler);
            events.UnsubscribeEvent(handler);
            events.PublishEvent(new object());
            Require(calls == 1, "Unsubscribe failed");
        }

        /// <summary>订阅者异常不得阻止同一快照内后续普通通知。</summary>
        private static void EventExceptionIsolation()
        {
            var events = new HardwareEventService();
            object payload = new object(), observed = null;
            events.SubscribeEvent(value => { throw new InvalidOperationException("fixture"); });
            events.SubscribeEvent(value => observed = value);
            events.PublishEvent(payload);
            Require(ReferenceEquals(payload, observed), "Later handler did not receive original payload");
        }

        /// <summary>分发期间取消订阅只影响下一次快照，不撤销本次快照。</summary>
        private static void EventUnsubscribeSnapshot()
        {
            var events = new HardwareEventService();
            int calls = 0;
            Action<object> second = value => calls++;
            events.SubscribeEvent(value => events.UnsubscribeEvent(second));
            events.SubscribeEvent(second);
            events.PublishEvent(new object());
            events.PublishEvent(new object());
            Require(calls == 1, "Snapshot unsubscribe semantics changed");
        }

        /// <summary>空事件及空订阅委托必须报出明确参数异常。</summary>
        private static void EventArguments()
        {
            var events = new HardwareEventService();
            Throws<ArgumentNullException>(() => events.PublishEvent(null));
            Throws<ArgumentNullException>(() => events.SubscribeEvent(null));
            Throws<ArgumentNullException>(() => events.UnsubscribeEvent(null));
        }

        /// <summary>当前事件在发布线程同步执行，不隐式进行线程调度。</summary>
        private static void EventPublisherThread()
        {
            var events = new HardwareEventService();
            int caller = Thread.CurrentThread.ManagedThreadId, observed = -1;
            events.SubscribeEvent(value => observed = Thread.CurrentThread.ManagedThreadId);
            events.PublishEvent(new object());
            Require(caller == observed, "Synchronous thread contract changed");
        }

        /// <summary>记录未初始化 DTO 的默认值，不将其解释为真实设备状态。</summary>
        private static void ModelDefaults()
        {
            var info = new DeviceInfo();
            var change = new DeviceStateChangedEventArgs();
            Require(!info.IsConnected && info.LastConnectedTimeUtc == default(DateTime)
                && info.ExtendedProperties == null, "DeviceInfo defaults changed");
            Require(change.OldState == DeviceState.Disconnected && change.NewState == DeviceState.Disconnected,
                "Event defaults changed");
        }

        /// <summary>数据模型保存报告字段，不自动推断、转换或确认外部状态。</summary>
        private static void ModelReportedValues()
        {
            var timestamp = new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc);
            var change = new DeviceStateChangedEventArgs
            {
                DeviceKey = "sample", OldState = DeviceState.Idle, NewState = DeviceState.Error,
                ChangedAtUtc = timestamp, ErrorMessage = "fixture"
            };
            Require(change.DeviceKey == "sample" && change.OldState == DeviceState.Idle
                && change.NewState == DeviceState.Error && change.ChangedAtUtc == timestamp
                && change.ErrorMessage == "fixture", "Reported fields changed");

            // HW-02c：在固定模型检查组内执行离线资源清单子检查。
            InventoryEmptyAndInvalid();
            InventoryIdentityAndDiagnostics();
            InventorySnapshotIsolation();
            CameraProfileKnownSchemas();
            CameraProfileUnknownDeclarations();
            CameraProfileCaptureMatching();
            OfflineSampleMetadata();
            OfflineSampleInvalidArguments();
            OfflineSampleSetIsolation();
            VerifyModelAssemblyBoundary();
            OfflineRasterElementCount();
            OfflineSampleDisplaySelection();
            RvbSharedConfigurationSchema();
            RvbInvalidConfigurationDiagnostics();
            IntrinsicInventoryMissingEntries();
            IntrinsicInventoryPreservesIdentity();
            SettingsIssueNavigationIdentity();
            SettingsInventoryListProjection();
            SettingsReloadSelectionIdentity();
            SettingsCameraOfflineSummary();
            SharedCameraConfigurationText();
            SettingsIntrinsicOfflineSummary();
            SettingsIntrinsicEditorStructureRestriction();
            JsonDraftOverlayPreservesObjects();
            JsonDraftOverlayExplicitValues();
            JsonDraftBaselineUnchangedFields();
            JsonDraftBaselineExplicitChanges();
            JsonDraftBaselineDeletionBoundary();
            OfflineDocumentBindingIdentity();
            OfflineDocumentCandidateIsolation();
            OfflineDocumentArrayReplacementBoundary();
            OfflineDocumentChangeStateAndRecovery();
            OfflineSampleResourceIdentity();
            OfflineResourceFileDeclarations();
            VisionPortDeclarationBoundary();
            VisionPortDiagnosticIdentity();
            OfflineResourceBrowseAssociation();
            VerifyVisionAssemblyBoundary();
            OfflineResourceDeclarationIsolation();
            OfflineCameraModuleDescriptions();
            OfflineCameraModuleCatalogBrowsing();
            MultiCameraOfflineDisplay();
            UnifiedDeviceInventoryOverview();
            DeviceInventoryIdentityDiagnostics();
        }

        /// <summary>空装配是空清单；非法空条目不得被静默忽略。</summary>
        private static void InventoryEmptyAndInvalid()
        {
            var assembly = new DeviceAssembly();
            var inventory = OfflineDeviceInventory.FromAssembly(assembly);
            Require(inventory.Items.Count == 0 && inventory.Issues.Count == 0
                && inventory.UnassignedIssues.Count == 0, "Empty inventory mismatch");
            Throws<ArgumentNullException>(() => OfflineDeviceInventory.FromAssembly(null));
            // 对手工构造的异常装配输入，明确拒绝，而非产生不完整清单。
            assembly.Cameras.Add(null);
            Throws<ArgumentException>(() => OfflineDeviceInventory.FromAssembly(assembly));
            assembly.Cameras.Clear();
            assembly.Galvos.Add(null);
            Throws<ArgumentException>(() => OfflineDeviceInventory.FromAssembly(assembly));
            assembly.Galvos.Clear();
            assembly.Issues.Add(null);
            Throws<ArgumentException>(() => OfflineDeviceInventory.FromAssembly(assembly));
        }

        /// <summary>检查混合清单的顺序、原始身份、诊断归属及未知值表达。</summary>
        private static void InventoryIdentityAndDiagnostics()
        {
            var assembly = new DeviceAssembly { ConfigFilePath = "fixture.json" };
            assembly.Cameras.Add(new CameraAssembly
            {
                Key = "sample",
                Device = new CameraDeviceFile { Key = "other", Name = "fixture", Brand = "KWM", CameraType = "Mono", Enabled = false }
            });
            assembly.Cameras.Add(new CameraAssembly { Key = "Sample" });
            assembly.Galvos.Add(new GalvoAssembly
            {
                Key = "sample", Device = new GalvoDeviceFile { Key = "sample", Name = "fixture2", Enabled = true }
            });
            var shared = new AssemblyIssue("sample", AssemblyResourceType.Device, null, "Key", "duplicate fixture");
            var global = new AssemblyIssue(null, AssemblyResourceType.DeviceConfig, null, "Path", "global fixture");
            var unmatched = new AssemblyIssue("SAMPLE", AssemblyResourceType.Device, null, "Key", "unmatched fixture");
            assembly.Issues.Add(shared);
            assembly.Issues.Add(global);
            assembly.Issues.Add(unmatched);

            // 1、同名条目应保留两个类别中的位置，大小写不同的 Key 不视为重复。
            var inventory = OfflineDeviceInventory.FromAssembly(assembly);
            Require(inventory.ConfigFilePath == "fixture.json" && inventory.Items.Count == 3, "Inventory source lost");
            var first = inventory.Items[0];
            var second = inventory.Items[1];
            var third = inventory.Items[2];
            Require(first.Kind == OfflineDeviceKind.Camera && first.AssemblyIndex == 0
                && third.Kind == OfflineDeviceKind.Galvo && third.AssemblyIndex == 0, "Kind or index mismatch");
            Require(first.HasDuplicateKey && third.HasDuplicateKey && !second.HasDuplicateKey, "Duplicate key semantics changed");
            Require(first.Key == "sample" && first.FileKey == "other" && first.Brand == "KWM"
                && first.CameraType == "Mono" && first.Name == "fixture", "Configured identity lost");
            // 2、配置禁用、未读取文件及启用是三个不同表达，均不代表在线。
            Require(first.HasDeviceFile && first.ConfiguredEnabled == false, "Disabled flag lost");
            Require(!second.HasDeviceFile && second.ConfiguredEnabled == null && second.Key == "Sample", "Unknown file state lost");
            Require(third.HasDeviceFile && third.ConfiguredEnabled == true && third.Brand == null
                && third.CameraType == null, "Unknown brand inferred");
            // 3、重复 Key 的诊断仅按 Key 关联，全局诊断保持原始次数，不错误归到大小写不同的行。
            Require(first.KeyIssues.Count == 1 && third.KeyIssues.Count == 1
                && ReferenceEquals(first.KeyIssues[0], shared) && second.KeyIssues.Count == 0, "Issue association mismatch");
            Require(inventory.Issues.Count == 3 && inventory.UnassignedIssues.Count == 2
                && ReferenceEquals(inventory.UnassignedIssues[0], global)
                && ReferenceEquals(inventory.UnassignedIssues[1], unmatched), "Unassigned diagnostics lost");
        }

        /// <summary>验证只读清单不持有可变配置对象，后续修改源数据不会影响旧快照。</summary>
        private static void InventorySnapshotIsolation()
        {
            var assembly = new DeviceAssembly();
            var file = new CameraDeviceFile { Key = "original", Name = "before", Enabled = false };
            assembly.Cameras.Add(new CameraAssembly { Key = "original", Device = file });
            assembly.Issues.Add(new AssemblyIssue("original", AssemblyResourceType.Device, null, "Name", "fixture"));
            var snapshot = OfflineDeviceInventory.FromAssembly(assembly);
            // 修改可变源对象和列表，原清单仍应保存投影时的描述及诊断。
            file.Name = "after";
            file.Enabled = true;
            assembly.Cameras.Clear();
            assembly.Issues.Clear();
            Require(snapshot.Items.Count == 1 && snapshot.Items[0].Name == "before"
                && snapshot.Items[0].ConfiguredEnabled == false && snapshot.Issues.Count == 1
                && snapshot.Items[0].KeyIssues.Count == 1, "Snapshot follows mutable source");
            // 通过底层 IList 接口尝试修改也必须失败，而不是仅靠 IReadOnlyList 的静态类型限制。
            Throws<NotSupportedException>(() => ((IList<OfflineDeviceInventoryItem>)snapshot.Items).Clear());
            Throws<NotSupportedException>(() => ((IList<AssemblyIssue>)snapshot.Issues).Clear());
            Throws<NotSupportedException>(() => ((IList<AssemblyIssue>)snapshot.Items[0].KeyIssues).Clear());
            Throws<NotSupportedException>(() => ((IList<AssemblyIssue>)snapshot.UnassignedIssues).Clear());
        }

        /// <summary>核对现有配置格式的曝光单位、成像组织与字段描述。</summary>
        private static void CameraProfileKnownSchemas()
        {
            // 1、Kwm 单目与如本单目、双目使用现有配置声明，均不代表真实型号支持情况。
            var device = new CameraDeviceFile { Brand = "KWM", CameraType = "Mono" };
            var kwm = CameraConfigurationProfile.FromDevice(device);
            var rvbMono = CameraConfigurationProfile.FromDeclaration("RVBUST", "Mono");
            var rvbStereo = CameraConfigurationProfile.FromDeclaration("RVBUST", "Stereo");
            Require(kwm.CaptureSchema == CameraCaptureSchema.Kwm
                && kwm.ImagingLayout == CameraImagingLayout.Mono
                && kwm.ExpectedIntrinsicUnitCount == 1
                && kwm.ExposureUnit == CameraExposureUnit.Microseconds
                && kwm.HasHdrFields == true && kwm.HasSeparate2d3dFields == false, "KWM schema mismatch");
            Require(rvbMono.CaptureSchema == CameraCaptureSchema.Rvb
                && rvbMono.ImagingLayout == CameraImagingLayout.Mono
                && rvbMono.ExpectedIntrinsicUnitCount == 1
                && rvbMono.ExposureUnit == CameraExposureUnit.Milliseconds
                && rvbMono.HasHdrFields == true && rvbMono.HasSeparate2d3dFields == true, "RVB mono schema mismatch");
            Require(rvbStereo.CaptureSchema == CameraCaptureSchema.Rvb
                && rvbStereo.ImagingLayout == CameraImagingLayout.Stereo
                && rvbStereo.ExpectedIntrinsicUnitCount == 2
                && rvbStereo.ExposureUnit == CameraExposureUnit.Milliseconds, "RVB stereo schema mismatch");

            // 2、描述对象是独立快照，后续编辑设备配置不会改写旧描述。
            device.Brand = "RVBUST";
            device.CameraType = "Stereo";
            Require(kwm.Brand == "KWM" && kwm.CameraType == "Mono", "Profile follows mutable device");
        }

        /// <summary>未知品牌或类型不得被自动归一化，也不能错误报告字段存在与否。</summary>
        private static void CameraProfileUnknownDeclarations()
        {
            var profile = CameraConfigurationProfile.FromDeclaration("other", "LineScan");
            Require(profile.Brand == "other" && profile.CameraType == "LineScan"
                && profile.CaptureSchema == CameraCaptureSchema.Unknown
                && profile.ImagingLayout == CameraImagingLayout.Unknown
                && profile.ExposureUnit == CameraExposureUnit.Unknown
                && profile.ExpectedIntrinsicUnitCount == null
                && profile.HasHdrFields == null && profile.HasSeparate2d3dFields == null,
                "Unknown declaration inferred");
            // 品牌和成像组织是独立维度：已知类型不能用来推断未知品牌。
            var mixed = CameraConfigurationProfile.FromDeclaration("other", "Mono");
            Require(mixed.ExpectedIntrinsicUnitCount == 1
                && mixed.CaptureSchema == CameraCaptureSchema.Unknown, "Independent dimensions lost");
            var caseMismatch = CameraConfigurationProfile.FromDeclaration("kwm", "mono");
            Require(caseMismatch.CaptureSchema == CameraCaptureSchema.Unknown
                && caseMismatch.ImagingLayout == CameraImagingLayout.Unknown, "Unexpected case normalization");
            var absent = CameraConfigurationProfile.FromDeclaration(null, null);
            Require(absent.Brand == null && absent.CameraType == null
                && absent.ExpectedIntrinsicUnitCount == null, "Missing values changed");
            Throws<ArgumentNullException>(() => CameraConfigurationProfile.FromDevice(null));
        }

        /// <summary>匹配既有 DTO 类型和原始品牌，拒绝错误类型、错误品牌及未知格式。</summary>
        private static void CameraProfileCaptureMatching()
        {
            var kwm = CameraConfigurationProfile.FromDeclaration("KWM", "Mono");
            var rvb = CameraConfigurationProfile.FromDeclaration("RVBUST", "Stereo");
            var unknown = CameraConfigurationProfile.FromDeclaration("other", "Mono");
            // 仅验证格式匹配：测试 DTO 不填充数值，不表示资源通过完整校验。
            Require(kwm.MatchesCaptureSchema(new KwmCaptureConfig { Brand = "KWM" }), "KWM schema not matched");
            Require(rvb.MatchesCaptureSchema(new RvbCaptureConfig { Brand = "RVBUST" }), "RVB schema not matched");
            Require(!kwm.MatchesCaptureSchema(new RvbCaptureConfig { Brand = "KWM" }), "Wrong DTO accepted");
            Require(!rvb.MatchesCaptureSchema(new RvbCaptureConfig { Brand = "rvbust" }), "Wrong brand accepted");
            Require(!unknown.MatchesCaptureSchema(new KwmCaptureConfig { Brand = "other" }), "Unknown schema accepted");
            Require(!kwm.MatchesCaptureSchema(null), "Missing capture accepted");
        }

        /// <summary>检查人工样本的语义、来源、尺寸、时间及未知字段。</summary>
        private static void OfflineSampleMetadata()
        {
            // 1、仅使用合成元数据，宽高为像素数，不创建图像对象或访问设备。
            var localTime = new DateTimeOffset(2020, 1, 2, 3, 4, 5, TimeSpan.FromHours(8));
            var image = new OfflineCameraSample("image", "sample-camera", OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.Image, OfflineCameraView.Left, 4, 3,
                format: "Gray8", timestamp: localTime, resourceId: "fixture-image");
            Require(image.SampleId == "image" && image.CameraKey == "sample-camera"
                && image.Origin == OfflineCameraSampleOrigin.Synthetic
                && image.Kind == OfflineCameraSampleKind.Image && image.View == OfflineCameraView.Left
                && image.Width == 4 && image.Height == 3 && image.PointCount == null
                && image.Format == "Gray8" && image.ValueUnit == null && image.ResourceId == "fixture-image",
                "Image metadata changed");
            Require(image.TimestampUtc.HasValue && image.TimestampUtc.Value.Offset == TimeSpan.Zero
                && image.TimestampUtc.Value == localTime, "Timestamp instant changed");

            // 2、深度、高度与点云为不同语义；未知单位和时间保持为空。
            var depth = new OfflineCameraSample("depth", null, OfflineCameraSampleOrigin.Imported,
                OfflineCameraSampleKind.Depth, OfflineCameraView.Combined, 4, 3, valueUnit: "mm");
            var height = new OfflineCameraSample("height", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.Height, OfflineCameraView.Unknown, 4, 3);
            var cloud = new OfflineCameraSample("cloud", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.PointCloud, OfflineCameraView.Unknown, pointCount: 0);
            var unknownCloud = new OfflineCameraSample("unknown", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.PointCloud, OfflineCameraView.Unknown);
            Require(depth.Kind == OfflineCameraSampleKind.Depth && depth.ValueUnit == "mm"
                && depth.Origin == OfflineCameraSampleOrigin.Imported && depth.CameraKey == null
                && depth.TimestampUtc == null && depth.ResourceId == null, "Unknown fields inferred");
            Require(height.Kind == OfflineCameraSampleKind.Height && height.ValueUnit == null, "Height semantics changed");
            Require(cloud.Width == null && cloud.Height == null && cloud.PointCount == 0
                && unknownCloud.PointCount == null, "Point count semantics changed");
        }

        /// <summary>拒绝元数据不一致、非法枚举及无效尺寸，避免生成含糊的展示描述。</summary>
        private static void OfflineSampleInvalidArguments()
        {
            var origin = OfflineCameraSampleOrigin.Synthetic;
            var kind = OfflineCameraSampleKind.Image;
            var view = OfflineCameraView.Mono;
            Throws<ArgumentException>(() => new OfflineCameraSample(" ", null, origin, kind, view, 4, 3));
            Throws<ArgumentOutOfRangeException>(() => new OfflineCameraSample("a", null, (OfflineCameraSampleOrigin)0, kind, view, 4, 3));
            Throws<ArgumentOutOfRangeException>(() => new OfflineCameraSample("a", null, origin, (OfflineCameraSampleKind)99, view, 4, 3));
            Throws<ArgumentOutOfRangeException>(() => new OfflineCameraSample("a", null, origin, kind, (OfflineCameraView)99, 4, 3));
            Throws<ArgumentException>(() => new OfflineCameraSample("a", null, origin, kind, view, 4));
            Throws<ArgumentException>(() => new OfflineCameraSample("a", null, origin, kind, view, 4, 3, 0));
            Throws<ArgumentOutOfRangeException>(() => new OfflineCameraSample("a", null, origin, kind, view, 0, 3));
            Throws<ArgumentOutOfRangeException>(() => new OfflineCameraSample("a", null, origin, kind, view, 4, -1));
            Throws<ArgumentException>(() => new OfflineCameraSample("a", null, origin,
                OfflineCameraSampleKind.PointCloud, view, 4, 3));
            Throws<ArgumentOutOfRangeException>(() => new OfflineCameraSample("a", null, origin,
                OfflineCameraSampleKind.PointCloud, view, pointCount: -1));
        }

        /// <summary>验证左、右来源标记、原始顺序及只读分组的独立性；不推断同步。</summary>
        private static void OfflineSampleSetIsolation()
        {
            var left = new OfflineCameraSample("frame", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.Image, OfflineCameraView.Left, 4, 3);
            var right = new OfflineCameraSample("Frame", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.Image, OfflineCameraView.Right, 4, 3);
            var source = new List<OfflineCameraSample> { left, right };
            var set = new OfflineCameraSampleSet("fixture", source);
            // 修改原集合后，快照仍保留原顺序；样本本身只含不可变字段。
            source.Clear();
            Require(set.SetId == "fixture" && set.Samples.Count == 2
                && ReferenceEquals(set.Samples[0], left) && ReferenceEquals(set.Samples[1], right)
                && set.Samples[0].View == OfflineCameraView.Left && set.Samples[1].View == OfflineCameraView.Right,
                "Sample set changed with source");
            Throws<NotSupportedException>(() => ((IList<OfflineCameraSample>)set.Samples).Clear());
            Throws<ArgumentException>(() => new OfflineCameraSampleSet("fixture", new[] { left, left }));
            Throws<ArgumentException>(() => new OfflineCameraSampleSet("fixture", new OfflineCameraSample[] { null }));
            Throws<ArgumentException>(() => new OfflineCameraSampleSet("", source));
            Throws<ArgumentNullException>(() => new OfflineCameraSampleSet("fixture", null));
            Require(new OfflineCameraSampleSet("empty", source).Samples.Count == 0, "Empty group mismatch");
        }

        /// <summary>
        /// HW-03c：核对公共相机类型实际所属程序集及公开可见性。
        /// 同一检查集分别以源码链接和正式 Model 引用运行，防止仅因复制源码而通过。
        /// </summary>
        private static void VerifyModelAssemblyBoundary()
        {
            // 1、以配置 DTO、资源清单及相机样本的公共类型为审核范围。
            // 不使用反射创建其他类型，不扫描或调用设备相关程序集。
            Type[] types =
            {
                typeof(CameraDeviceFile), typeof(CameraCaptureConfig),
                typeof(KwmCaptureConfig), typeof(RvbCaptureConfig),
                typeof(CameraIntrinsicConfig), typeof(CameraExtrinsicConfig),
                typeof(CameraConfigurationProfile), typeof(CameraImagingLayout),
                typeof(CameraCaptureSchema), typeof(CameraExposureUnit),
                typeof(OfflineCameraSample), typeof(OfflineCameraSampleSet),
                typeof(OfflineCameraSampleOrigin), typeof(OfflineCameraSampleKind),
                typeof(OfflineCameraView), typeof(OfflineDeviceInventory),
                typeof(OfflineDeviceInventoryItem), typeof(DeviceAssembly),
                typeof(OfflineIntrinsicInventory), typeof(OfflineIntrinsicInventoryItem), typeof(IntrinsicDisplaySlot),
                typeof(OfflineResourceFileDescription), typeof(OfflineResourceFileKind), typeof(OfflineResourceFileStatus),
                typeof(OfflineResourceBrowseRow), typeof(OfflineResourceAssociationState),
                typeof(VisionDataType), typeof(VisionWorkflow), typeof(VisionOperatorNode),
                typeof(VisionExecutionConnection), typeof(VisionPortReference), typeof(VisionDataBinding)
            };
            var owner = typeof(CameraConfigurationProfile).Assembly;
#if FORMAL_MODEL
            // 2a、正式模式必须来自生产 Model DLL，不能从检查程序自身复制出来。
            Require(owner.GetName().Name == "FireflyLite.Model"
                && owner != typeof(Program).Assembly, "Formal model assembly not referenced");
#else
            // 2b、原始模式仅编译明确审核的源码，不能意外加载正式 Model 程序集。
            Require(owner == typeof(Program).Assembly, "Linked source assembly changed");
#endif
            // 3、逐项确认类型属于同一预期程序集，且外部项目可以访问。
            foreach (Type type in types)
            {
                Require(type.IsPublic && type.Assembly == owner,
                    "Public model boundary changed: " + type.FullName);
            }
            Console.WriteLine("MODEL_ASSEMBLY: " + owner.GetName().Name);
        }

        /// <summary>
        /// HW-04a：使用人工构造的单通道元数据验证旧预览描述的数量语义。
        /// 不分配实际图像缓冲区，不访问设备、SDK 或资源文件。
        /// </summary>
        private static void OfflineRasterElementCount()
        {
            // 1、旧预览结构中的亮度和深度分别为单通道数组；这里只验证逻辑元素数量。
            var image = new OfflineCameraSample("image", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.Image, OfflineCameraView.Unknown, 4, 3);
            var depth = new OfflineCameraSample("depth", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.Depth, OfflineCameraView.Unknown, 4, 3);
            Require(image.RasterPixelCount == 12 && depth.RasterPixelCount == 12, "Raster count mismatch");
            Require(image.MatchesSingleChannelElementCount(12) && depth.MatchesSingleChannelElementCount(12),
                "Matching count rejected");
            Require(!image.MatchesSingleChannelElementCount(0)
                && !image.MatchesSingleChannelElementCount(11)
                && !image.MatchesSingleChannelElementCount(13)
                && !image.MatchesSingleChannelElementCount(-1), "Invalid count accepted");

            // 2、使用极大尺寸的元数据检查整数溢出，不分配对应内存。
            var large = new OfflineCameraSample("large", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.Image, OfflineCameraView.Unknown, int.MaxValue, int.MaxValue);
            Require(large.RasterPixelCount == (long)int.MaxValue * int.MaxValue
                && large.MatchesSingleChannelElementCount((long)int.MaxValue * int.MaxValue),
                "Int64 raster count overflow");

            // 3、点云数量不是二维图像的像素数量，即使数值相同也不得混用。
            var cloud = new OfflineCameraSample("cloud", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.PointCloud, OfflineCameraView.Unknown, pointCount: 12);
            Require(cloud.RasterPixelCount == null && !cloud.MatchesSingleChannelElementCount(12),
                "Point count mistaken for raster count");
        }

        /// <summary>
        /// HW-04b：使用人工样本检查离线展示选择、类别筛选与缺失项行为。
        /// 不创建真实图像、不读取文件、不访问设备。
        /// </summary>
        private static void OfflineSampleDisplaySelection()
        {
            // 1、构造不同类别与来源的只读描述，刻意使用大小写不同的样本 ID。
            var left = new OfflineCameraSample("image", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.Image, OfflineCameraView.Left, 4, 3);
            var right = new OfflineCameraSample("Image", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.Image, OfflineCameraView.Right, 4, 3);
            var unknown = new OfflineCameraSample(" unknown ", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.Image, OfflineCameraView.Unknown, 4, 3);
            var depth = new OfflineCameraSample("depth", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.Depth, OfflineCameraView.Combined, 4, 3);
            var group = new OfflineCameraSampleSet("display-fixture", new[] { left, depth, right, unknown });

            // 2、选中项依据原始样本 ID 查询，不按设备 Key 或大小写模糊匹配。
            Require(ReferenceEquals(group.FindById("image"), left)
                && ReferenceEquals(group.FindById("Image"), right)
                && ReferenceEquals(group.FindById(" unknown "), unknown), "Selection identity changed");
            Require(group.FindById("IMAGE") == null && group.FindById("unknown") == null,
                "Unexpected ID normalization");
            Throws<ArgumentException>(() => group.FindById(null));
            Throws<ArgumentException>(() => group.FindById(" "));

            // 3、分类筛选不改变原列表顺序；缺失类型不以其他类别样本替代。
            var images = group.FilterForDisplay(OfflineCameraSampleKind.Image);
            Require(images.Count == 3 && ReferenceEquals(images[0], left)
                && ReferenceEquals(images[1], right) && ReferenceEquals(images[2], unknown), "Image order changed");
            var rights = group.FilterForDisplay(OfflineCameraSampleKind.Image, OfflineCameraView.Right);
            Require(rights.Count == 1 && ReferenceEquals(rights[0], right), "Right view filtering failed");
            var unknowns = group.FilterForDisplay(OfflineCameraSampleKind.Image, OfflineCameraView.Unknown);
            Require(unknowns.Count == 1 && ReferenceEquals(unknowns[0], unknown), "Unknown view treated as wildcard");
            var depths = group.FilterForDisplay(OfflineCameraSampleKind.Depth);
            Require(depths.Count == 1 && ReferenceEquals(depths[0], depth), "Depth filtering failed");
            Require(group.FilterForDisplay(OfflineCameraSampleKind.Height).Count == 0
                && group.FilterForDisplay(OfflineCameraSampleKind.Image, OfflineCameraView.Combined).Count == 0,
                "Missing sample inferred");
            Require(group.Samples.Count == 4 && ReferenceEquals(group.Samples[1], depth), "Original list changed");

            // 4、筛选结果本身为只读集合；非法枚举与合法空结果严格区分。
            Throws<NotSupportedException>(() => ((IList<OfflineCameraSample>)images).Clear());
            Throws<ArgumentOutOfRangeException>(() => group.FilterForDisplay((OfflineCameraSampleKind)99));
            Throws<ArgumentOutOfRangeException>(() => group.FilterForDisplay(OfflineCameraSampleKind.Image, (OfflineCameraView)99));
            var empty = new OfflineCameraSampleSet("empty", new OfflineCameraSample[0]);
            Require(empty.FindById("image") == null
                && empty.FilterForDisplay(OfflineCameraSampleKind.Image).Count == 0, "Empty group mismatch");
        }

        /// <summary>
        /// HW-05a：验证如本单目与双目共用同一配置格式，但内参成像单元数量独立。
        /// 使用不完整的内存 DTO，不生成可用于设备的参数配置。
        /// </summary>
        private static void RvbSharedConfigurationSchema()
        {
            var capture = new RvbCaptureConfig { Brand = "RVBUST", Key = "fixture" };
            var mono = CameraConfigurationProfile.FromDeclaration("RVBUST", "Mono");
            var stereo = CameraConfigurationProfile.FromDeclaration("RVBUST", "Stereo");

            // 1、共用格式的识别与成像组织独立，不复制或转换厂家参数。
            Require(mono.MatchesCaptureSchema(capture) && stereo.MatchesCaptureSchema(capture),
                "RVB shared configuration schema changed");
            Require(mono.ExpectedIntrinsicUnitCount == 1 && stereo.ExpectedIntrinsicUnitCount == 2,
                "RVB imaging layout distinction lost");
            Require(mono.ExposureUnit == CameraExposureUnit.Milliseconds
                && stereo.ExposureUnit == CameraExposureUnit.Milliseconds, "RVB declared unit changed");

            // 2、格式匹配不表示配置内容完整；缺少参数块仍应记录离线诊断。
            var issues = new List<AssemblyIssue>();
            new CaptureContentValidator("fixture-camera", "fixture.json", issues).Validate(capture);
            Require(HasCaptureIssue(issues, "CaptureParameters") && HasCaptureIssue(issues, "Hdr"),
                "Incomplete capture blocks were not reported");
            Require(capture.CaptureParameters == null && capture.Hdr == null,
                "Validator silently populated missing blocks");
        }

        /// <summary>
        /// HW-05a：验证如本配置中的非有限数值与缺失 HDR 条目能够定位到原字段。
        /// 所有样本均为刻意无效的内存测试数据，不读取或保存配置文件。
        /// </summary>
        private static void RvbInvalidConfigurationDiagnostics()
        {
            var capture = new RvbCaptureConfig
            {
                Brand = "RVBUST",
                CaptureParameters = new RvbCaptureParameters(),
                Hdr = new RvbHdr { Items = new List<RvbHdrItem> { null, null, null } }
            };

            // 1、对非有限浮点值逐次检查，避免 NaN 因大小比较结果均为 false 而漏检。
            foreach (double invalid in new[] { double.NaN, double.PositiveInfinity, double.NegativeInfinity })
            {
                capture.CaptureParameters.BandwidthPercent = invalid;
                var issues = new List<AssemblyIssue>();
                new CaptureContentValidator("fixture-camera", "fixture.json", issues).Validate(capture);
                Require(HasCaptureIssue(issues, "CaptureParameters.BandwidthPercent"), "Nonfinite value not reported");
                Require(HasCaptureIssue(issues, "Hdr.Items[0]") && HasCaptureIssue(issues, "Hdr.Items[1]")
                    && HasCaptureIssue(issues, "Hdr.Items[2]"), "Missing HDR entries not reported");
                Require(invalid.Equals(capture.CaptureParameters.BandwidthPercent),
                    "Validator modified source value");
            }

            // 2、列表数量错误与空行错误属于不同的诊断位置。
            capture.Hdr.Items.Clear();
            var missing = new List<AssemblyIssue>();
            new CaptureContentValidator("fixture-camera", "fixture.json", missing).Validate(capture);
            Require(HasCaptureIssue(missing, "Hdr.Items"), "Missing HDR collection entries not reported");
            Require(capture.Hdr.Items.Count == 0, "Validator modified source list");
        }

        /// <summary>在本次离线检查结果中匹配预期字段和来源，避免仅依据问题总数断言。</summary>
        /// <param name="issues">本次验证的诊断列表。</param>
        /// <param name="field">期望的字段路径。</param>
        /// <returns>存在对应采集资源诊断时返回 true。</returns>
        private static bool HasCaptureIssue(List<AssemblyIssue> issues, string field)
        {
            // 同时匹配设备 Key、资源类型、字段及来源文件描述。
            return issues.Exists(x => x.DeviceKey == "fixture-camera"
                && x.ResourceType == AssemblyResourceType.Capture
                && x.FilePath == "fixture.json" && x.FieldName == field);
        }

        /// <summary>
        /// HW-05b：验证内参展示清单区分缺失列表、空列表、空条目及未填满的位置。
        /// 仅构造没有标定数值的内存对象。
        /// </summary>
        private static void IntrinsicInventoryMissingEntries()
        {
            var config = new CameraIntrinsicConfig { Key = "fixture", Brand = "RVBUST", CameraType = "Stereo" };

            // 1、缺失列表与明确存在的空列表都展示两个预期位置，但保留来源差异。
            var missing = OfflineIntrinsicInventory.FromConfig(config);
            Require(!missing.HasUnitList && missing.DeclaredEntryCount == null
                && missing.ExpectedUnitCount == 2 && missing.Items.Count == 2,
                "Missing intrinsic list description changed");
            Require(missing.Items[0].DisplaySlot == IntrinsicDisplaySlot.Left
                && missing.Items[1].DisplaySlot == IntrinsicDisplaySlot.Right
                && !missing.Items[0].HasListEntry && !missing.Items[1].HasUnit,
                "Missing display slots inferred as present");
            config.Cameras = new List<CameraIntrinsicUnit>();
            var empty = OfflineIntrinsicInventory.FromConfig(config);
            Require(empty.HasUnitList && empty.DeclaredEntryCount == 0
                && empty.Items.Count == 2 && !empty.Items[0].HasListEntry,
                "Empty list mistaken for missing list");

            // 2、空条目仍占据原索引，缺失位置不能通过复制已有条目来填补。
            config.Cameras.Add(null);
            var partial = OfflineIntrinsicInventory.FromConfig(config);
            Require(partial.Items[0].HasListEntry && !partial.Items[0].HasUnit
                && !partial.Items[1].HasListEntry && !partial.Items[1].HasUnit
                && config.Cameras.Count == 1, "Null and absent entries confused");
            Throws<ArgumentNullException>(() => OfflineIntrinsicInventory.FromConfig(null));
        }

        /// <summary>验证原始名称、额外条目、未知布局及展示快照独立性，不推断物理身份。</summary>
        private static void IntrinsicInventoryPreservesIdentity()
        {
            var first = new CameraIntrinsicUnit { Name = "Right" };
            var config = new CameraIntrinsicConfig
            {
                Key = "original", Brand = "RVBUST", CameraType = "Stereo",
                Cameras = new List<CameraIntrinsicUnit>
                {
                    first, new CameraIntrinsicUnit { Name = "Right" }, new CameraIntrinsicUnit()
                }
            };

            // 1、保留重复名称和额外条目；左侧显示位置不代表实际名称或物理角色。
            var snapshot = OfflineIntrinsicInventory.FromConfig(config);
            Require(snapshot.Key == "original" && snapshot.Brand == "RVBUST"
                && snapshot.CameraType == "Stereo" && snapshot.DeclaredEntryCount == 3
                && snapshot.Items.Count == 3, "Original list metadata lost");
            Require(snapshot.Items[0].Name == "Right" && snapshot.Items[1].Name == "Right"
                && snapshot.Items[0].DisplaySlot == IntrinsicDisplaySlot.Left
                && snapshot.Items[1].DisplaySlot == IntrinsicDisplaySlot.Right
                && snapshot.Items[2].Index == 2 && snapshot.Items[2].DisplaySlot == IntrinsicDisplaySlot.Unassigned
                && snapshot.Items[2].HasUnit && snapshot.Items[2].Name == null,
                "Display order or raw name changed");

            // 2、修改原始配置和列表不会改变已有快照，列表也不能从外部编辑。
            first.Name = "edited";
            config.Key = "edited";
            config.CameraType = "Mono";
            config.Cameras.RemoveAt(2);
            Require(snapshot.Key == "original" && snapshot.Items[0].Name == "Right"
                && snapshot.Items.Count == 3 && snapshot.ExpectedUnitCount == 2, "Snapshot followed source");
            Throws<NotSupportedException>(() => ((IList<OfflineIntrinsicInventoryItem>)snapshot.Items).Clear());

            // 3、单目额外项不被隐藏；未知类型不进行单目或双目推断。
            var mono = OfflineIntrinsicInventory.FromConfig(config);
            Require(mono.ExpectedUnitCount == 1 && mono.Items.Count == 2
                && mono.Items[0].DisplaySlot == IntrinsicDisplaySlot.Main
                && mono.Items[1].DisplaySlot == IntrinsicDisplaySlot.Unassigned, "Mono extra item hidden");
            config.CameraType = "stereo";
            var unknown = OfflineIntrinsicInventory.FromConfig(config);
            Require(unknown.ExpectedUnitCount == null && unknown.CameraType == "stereo"
                && unknown.Items.Count == 2 && unknown.Items[0].DisplaySlot == IntrinsicDisplaySlot.Unassigned,
                "Unknown layout inferred");
        }

        /// <summary>
        /// HW-06a：验证设置页诊断只在设备 Key 唯一时跳转。
        /// 仅使用不含设备配置参数的内存对象，不创建窗体或设备实例。
        /// </summary>
        private static void SettingsIssueNavigationIdentity()
        {
            var assembly = new DeviceAssembly();
            assembly.Cameras.Add(new CameraAssembly { Key = "shared" });
            assembly.Cameras.Add(new CameraAssembly { Key = "unique" });
            assembly.Cameras.Add(new CameraAssembly { Key = "Unique" });
            assembly.Cameras.Add(new CameraAssembly { Key = " " });
            assembly.Galvos.Add(new GalvoAssembly { Key = "shared" });
            assembly.Galvos.Add(new GalvoAssembly { Key = "other" });

            // 1、构造原始诊断，覆盖跨类别重复、精确匹配、空白及全局问题。
            foreach (string key in new[] { "shared", "unique", "Unique", "other", "UNIQUE", " ", null })
            {
                assembly.Issues.Add(new AssemblyIssue(key, AssemblyResourceType.Device,
                    "fixture.json", "Key", "fixture issue"));
            }

            var rows = DeviceSettingsViewModelBuilder.BuildIssues(assembly);
            Require(rows.Count == 7 && rows[0].DeviceId == null
                && rows[0].DeviceText.Contains("无法唯一定位"), "Ambiguous issue navigated to a device");
            Require(rows[1].DeviceId == "C1" && rows[2].DeviceId == "C2"
                && rows[3].DeviceId == "G1", "Unique navigation identity changed");
            Require(rows[4].DeviceId == null && rows[5].DeviceId == null
                && rows[6].DeviceId == null, "Unknown or global issue navigated to a device");

            // 空白 Key 与全局问题各自保留明确的浏览文字，不改变原始诊断内容。
            Require(rows[5].DeviceText == "空白 Key（无法定位）" && rows[6].DeviceText == "整份配置",
                "Blank and global issue labels collapsed");

            // 只接受清单生成的规范行标识；非规范别名不得指向其他资料行。
            Require(DeviceSettingsViewModelBuilder.BuildDetail(assembly, "C1")?.Key == "unique"
                && DeviceSettingsViewModelBuilder.BuildDetail(assembly, "G1")?.Key == "other",
                "Canonical navigation identity rejected");
            foreach (string invalid in new[] { "C01", "G01", "C1\u0000", "G1 ", "c1", "C-1", "C2147483648" })
                Require(DeviceSettingsViewModelBuilder.BuildDetail(assembly, invalid) == null,
                    "Noncanonical row identity accepted");

            // 详情不将全局问题或空白 Key 的诊断归入某条资料，也不把缺失资源显示为通过。
            var blankDetail = DeviceSettingsViewModelBuilder.BuildDetail(assembly, "C3");
            Require(blankDetail.StatusText.Contains("已记录问题 0")
                && blankDetail.StatusText.Contains("Key 缺失")
                && blankDetail.StatusText.Contains("资源异常 3") && !blankDetail.IsOk,
                "Blank identity detail attributed unassigned issues or hid missing resources");
            var globalOnly = new DeviceAssembly();
            globalOnly.Galvos.Add(new GalvoAssembly { Key = null });
            globalOnly.Issues.Add(new AssemblyIssue(null, AssemblyResourceType.Device, null, "Key", "global"));
            var detail = DeviceSettingsViewModelBuilder.BuildDetail(globalOnly, "G0");
            Require(detail.Title == "—" && detail.StatusText.Contains("已记录问题 0")
                && detail.StatusText.Contains("资源异常 2") && !detail.IsOk,
                "Global diagnostic attributed to missing identity");
            var missing = DeviceSettingsViewModelBuilder.BuildDetail(assembly, "C1");
            Require(missing.StatusText.Contains("已记录问题 1") && !missing.IsOk,
                "Exact identity diagnostic lost");

            // 2、保留每条诊断的原始内容及顺序；提示文案不修改原始 Key 或消息。
            for (int i = 0; i < rows.Count; i++)
            {
                Require(rows[i].DeviceKey == assembly.Issues[i].DeviceKey
                    && rows[i].Message == assembly.Issues[i].Message
                    && rows[i].Field == assembly.Issues[i].FieldName
                    && rows[i].FilePath == assembly.Issues[i].FilePath
                    && rows[i].ResourceId == "Device", "Original issue data lost");
            }

            // 3、同类别重复也不能猜测定位；空装配仍返回空诊断列表。
            assembly.Cameras.Add(new CameraAssembly { Key = "unique" });
            Require(DeviceSettingsViewModelBuilder.BuildIssues(assembly)[1].DeviceId == null,
                "Same-category duplicate navigated to a device");
            Require(DeviceSettingsViewModelBuilder.BuildIssues(new DeviceAssembly()).Count == 0,
                "Empty assembly generated diagnostics");
        }

        /// <summary>
        /// HW-06b：核对设备列表投影、配置状态及现有树节点文案。
        /// 使用无实际运行参数的人工装配，不创建窗体或设备。
        /// </summary>
        private static void SettingsInventoryListProjection()
        {
            var assembly = new DeviceAssembly();
            assembly.Cameras.Add(new CameraAssembly
            {
                Key = "shared", Device = new CameraDeviceFile
                { Key = "shared", Name = "Fixture A", Brand = "KWM", CameraType = "Mono", Enabled = false }
            });
            assembly.Cameras.Add(new CameraAssembly { Key = "missing" });
            assembly.Cameras.Add(new CameraAssembly
            {
                Key = "other", Device = new CameraDeviceFile
                { Key = "other", Brand = "RVBUST", CameraType = "Stereo", Enabled = true }
            });
            assembly.Galvos.Add(new GalvoAssembly { Key = "shared" });
            assembly.Issues.Add(new AssemblyIssue("shared", AssemblyResourceType.Device, null, "Key", "fixture"));
            assembly.Issues.Add(new AssemblyIssue(null, AssemblyResourceType.DeviceConfig, null, "Key", "global"));

            // 1、保留类别、索引、重复身份及原始 Key，不合并列表项。
            var inventory = OfflineDeviceInventory.FromAssembly(assembly);
            var items = DeviceSettingsViewModelBuilder.BuildDeviceListFromInventory(inventory);
            Require(items.Count == 4 && items[0].Id == "C0" && items[1].Id == "C1"
                && items[2].Id == "C2" && items[3].Id == "G0", "Settings list order changed");
            Require(items[0].HasDuplicateKey && items[3].HasDuplicateKey
                && items[0].IssueCount == 1 && items[3].IssueCount == 1, "Shared identity diagnostics lost");
            Require(items[0].Subtitle == "KWM · 单目" && items[2].Subtitle == "RVBUST · 双目"
                && items[3].Kind == DeviceKind.Galvo, "Configured description lost");

            // 2、禁用、启用和缺失分别表达，设备状态不解释为在线状态。
            Require(items[0].ConfiguredEnabled == false && items[0].HasDeviceFile
                && items[2].ConfiguredEnabled == true && items[2].HasDeviceFile
                && items[1].ConfiguredEnabled == null && !items[1].HasDeviceFile,
                "Configured state collapsed");
            Require(items[1].Name == "missing" && items[2].Name == "other", "Name fallback changed");
            Require(DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[0]).Contains("配置禁用")
                && DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[0]).Contains("重复 Key")
                && DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[1]).Contains("配置缺失")
                && DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[2]).Contains("配置启用"),
                "Offline caption missing");
            Require(DeviceSettingsViewModelBuilder.BuildDeviceCaption(new DeviceListItem { HasDeviceFile = true })
                .Contains("配置状态未知"), "Unknown configuration state lost");

            // 3、重新投影只读清单时不受源配置修改影响；正式列表入口仍使用同一转换逻辑。
            Require(DeviceSettingsViewModelBuilder.BuildDeviceList(assembly)[0].Id == items[0].Id,
                "List entry point diverged");
            assembly.Cameras[0].Device.Name = "changed";
            Require(DeviceSettingsViewModelBuilder.BuildDeviceListFromInventory(inventory)[0].Name == "Fixture A",
                "Inventory projection follows mutable source");
            Throws<ArgumentNullException>(() => DeviceSettingsViewModelBuilder.BuildDeviceListFromInventory(null));
            Throws<ArgumentNullException>(() => DeviceSettingsViewModelBuilder.BuildDeviceCaption(null));
        }

        /// <summary>验证刷新后仅恢复唯一且类别一致的配置身份，歧义时返回概览。</summary>
        private static void SettingsReloadSelectionIdentity()
        {
            var oldAssembly = new DeviceAssembly();
            oldAssembly.Cameras.Add(new CameraAssembly { Key = "selected" });
            var previous = DeviceSettingsViewModelBuilder.BuildDeviceList(oldAssembly)[0];
            var next = new DeviceAssembly();
            next.Cameras.Add(new CameraAssembly { Key = "another" });
            next.Cameras.Add(new CameraAssembly { Key = "selected" });
            var items = DeviceSettingsViewModelBuilder.BuildDeviceList(next);
            const string overview = AssemblyViewData.NavigationId;

            // 1、首次打开、概览保留、列表重新排序。
            Require(DeviceSettingsViewModelBuilder.ResolveReloadSelection(items, null, null) == "C0"
                && DeviceSettingsViewModelBuilder.ResolveReloadSelection(items, overview, previous) == overview
                && DeviceSettingsViewModelBuilder.ResolveReloadSelection(items, "C0", previous) == "C1",
                "Refresh selection compatibility changed");

            // 2、新装配出现重复身份，不允许沿用旧行索引。
            next.Galvos.Add(new GalvoAssembly { Key = "selected" });
            Require(DeviceSettingsViewModelBuilder.ResolveReloadSelection(
                DeviceSettingsViewModelBuilder.BuildDeviceList(next), "C0", previous) == overview,
                "Ambiguous new identity restored");
            next.Galvos.Clear();
            oldAssembly.Cameras.Add(new CameraAssembly { Key = "selected" });
            var oldDuplicate = DeviceSettingsViewModelBuilder.BuildDeviceList(oldAssembly)[0];
            Require(DeviceSettingsViewModelBuilder.ResolveReloadSelection(items, "C0", oldDuplicate) == overview,
                "Ambiguous old identity restored");

            // 3、同名跨类别、大小写变化、删除、无历史身份或空清单均不猜测定位。
            next.Cameras.Clear();
            next.Galvos.Add(new GalvoAssembly { Key = "selected" });
            Require(DeviceSettingsViewModelBuilder.ResolveReloadSelection(
                DeviceSettingsViewModelBuilder.BuildDeviceList(next), "C0", previous) == overview,
                "Identity moved across categories");
            next.Galvos.Clear();
            next.Cameras.Add(new CameraAssembly { Key = "Selected" });
            Require(DeviceSettingsViewModelBuilder.ResolveReloadSelection(
                DeviceSettingsViewModelBuilder.BuildDeviceList(next), "C0", previous) == overview,
                "Case mismatch restored");
            Require(DeviceSettingsViewModelBuilder.ResolveReloadSelection(items, "C9", null) == overview
                && DeviceSettingsViewModelBuilder.ResolveReloadSelection(new List<DeviceListItem>(), "C0", previous) == overview,
                "Missing previous identity restored");
        }

        /// <summary>HW-06c：验证相机配置描述接入设备资源详情，仅检查人工配置元数据。</summary>
        private static void SettingsCameraOfflineSummary()
        {
            var device = new CameraDeviceFile { Key = "fixture", Brand = "RVBUST", CameraType = "Stereo" };
            var assembly = new DeviceAssembly();
            assembly.Cameras.Add(new CameraAssembly { Key = "fixture", Device = device });
            var detail = DeviceSettingsViewModelBuilder.BuildDetail(assembly, "C0");
            // 保留原控件绑定对象，新增摘要独立展示公共配置识别结果。
            var content = detail.Resources.Find(x => x.Id == "Device").Content;
            Require(ReferenceEquals(content.Data, device)
                && content.OfflineSummary.Contains("Rvb")
                && content.OfflineSummary.Contains("双目")
                && content.OfflineSummary.Contains("内参预期单元数：2"), "Camera summary not bound");
            Require(DeviceSettingsViewModelBuilder.BuildCameraOfflineSummary(
                new CameraDeviceFile { Brand = "other", CameraType = "unknown" }).Contains("未知配置格式")
                && DeviceSettingsViewModelBuilder.BuildCameraOfflineSummary(null).Contains("缺失"),
                "Unknown camera description inferred");
        }

        /// <summary>HW-06c：验证内参摘要保留缺失、空、额外条目及原名称，不修改源配置。</summary>
        private static void SettingsIntrinsicOfflineSummary()
        {
            var config = new CameraIntrinsicConfig { Brand = "RVBUST", CameraType = "Stereo" };
            // 1、缺失列表与空列表的来源语义不能合并。
            var missing = DeviceSettingsViewModelBuilder.BuildIntrinsicOfflineSummary(config);
            Require(missing.Contains("列表缺失") && missing.Contains("[1] 右侧显示位置：位置缺失"),
                "Missing intrinsic list not displayed");
            config.Cameras = new List<CameraIntrinsicUnit>();
            var empty = DeviceSettingsViewModelBuilder.BuildIntrinsicOfflineSummary(config);
            Require(empty.Contains("原始条目：0") && !empty.Contains("列表缺失"), "Empty list confused with missing");

            // 2、名称和位置独立；空条目及额外条目必须全部可见。
            config.Cameras.Add(new CameraIntrinsicUnit { Name = "Right" });
            config.Cameras.Add(null);
            config.Cameras.Add(new CameraIntrinsicUnit { Name = "Extra" });
            var summary = DeviceSettingsViewModelBuilder.BuildIntrinsicOfflineSummary(config);
            Require(summary.Contains("[0] 左侧显示位置：存在 · Right")
                && summary.Contains("[1] 右侧显示位置：空条目")
                && summary.Contains("[2] 额外条目：存在 · Extra"), "Intrinsic summary dropped source entries");
            Require(config.Cameras.Count == 3 && config.Cameras[1] == null
                && config.Cameras[0].Name == "Right", "Summary changed source");

            // 3、未知布局不自动解释为单目；真实资源详情仍保留原始对象。
            config.CameraType = "unknown";
            var assembly = new DeviceAssembly();
            assembly.Cameras.Add(new CameraAssembly
            {
                Key = "fixture", Intrinsic = config,
                Reference = new CameraAssemblyConfig { Intrinsic = new ResourceReference { Key = "fixture" } }
            });
            var detail = DeviceSettingsViewModelBuilder.BuildDetail(assembly, "C0");
            var content = detail.Resources.Find(x => x.Id == "Intrinsic").Content;
            Require(ReferenceEquals(content.Data, config)
                && content.OfflineSummary.Contains("预期位置：未知")
                && content.OfflineSummary.Contains("[2] 未分配位置：存在 · Extra"),
                "Unknown intrinsic summary not bound");
            Require(DeviceSettingsViewModelBuilder.BuildIntrinsicOfflineSummary(null).Contains("缺失"),
                "Missing resource description changed");
        }

        /// <summary>
        /// HW-06d：固定长度内参编辑器不得接收无法完整表示的列表结构。
        /// 测试仅使用没有标定数值的内存对象，不执行资源保存或设备操作。
        /// </summary>
        private static void SettingsIntrinsicEditorStructureRestriction()
        {
            var config = new CameraIntrinsicConfig { CameraType = "Stereo" };

            // 1、缺失列表、空列表、缺失位置与空条目均不得进入固定长度编辑器。
            Require(DeviceSettingsViewModelBuilder.GetIntrinsicEditorRestriction(null) != null
                && DeviceSettingsViewModelBuilder.GetIntrinsicEditorRestriction(config) != null,
                "Missing intrinsic structure not restricted");
            config.Cameras = new List<CameraIntrinsicUnit>();
            Require(DeviceSettingsViewModelBuilder.GetIntrinsicEditorRestriction(config) != null,
                "Empty intrinsic list not restricted");
            config.Cameras.Add(new CameraIntrinsicUnit { Name = "First" });
            Require(DeviceSettingsViewModelBuilder.GetIntrinsicEditorRestriction(config) != null,
                "Missing second entry not restricted");
            config.Cameras.Add(null);
            Require(DeviceSettingsViewModelBuilder.GetIntrinsicEditorRestriction(config) != null,
                "Null entry not restricted");

            // 2、只判断列表形状，不宣称任何标定参数有效。
            config.Cameras[1] = new CameraIntrinsicUnit { Name = "Second" };
            Require(DeviceSettingsViewModelBuilder.GetIntrinsicEditorRestriction(config) == null,
                "Representable stereo shape restricted");
            config.Cameras.Add(new CameraIntrinsicUnit { Name = "Extra" });
            Require(DeviceSettingsViewModelBuilder.GetIntrinsicEditorRestriction(config) != null
                && config.Cameras.Count == 3 && config.Cameras[2].Name == "Extra",
                "Extra entry lost or not restricted");

            // 3、未知及大小写不同的布局不按单目处理，原配置保持不变。
            config.CameraType = "stereo";
            Require(DeviceSettingsViewModelBuilder.GetIntrinsicEditorRestriction(config) != null
                && config.CameraType == "stereo", "Unknown layout inferred");
            config.CameraType = "Mono";
            Require(DeviceSettingsViewModelBuilder.GetIntrinsicEditorRestriction(config) != null,
                "Mono extra entries not restricted");
            config.Cameras.RemoveRange(1, 2);
            Require(DeviceSettingsViewModelBuilder.GetIntrinsicEditorRestriction(config) == null
                && config.Cameras[0].Name == "First", "Representable mono shape changed");
        }

        /// <summary>
        /// HW-06d2：使用与设备无关的人工文档验证递归对象覆盖、原始快照及未知字段保留。
        /// </summary>
        private static void JsonDraftOverlayPreservesObjects()
        {
            var original = JObject.Parse(@"{
                'Title':'old','title':'lowercase','Extension':'keep',
                'Display':{'Name':'old','Extension':{'Tag':'keep','Count':2}},
                'MissingPatch':null
            }");
            var patch = JObject.Parse(@"{
                'Title':'new','Display':{'Name':'new','Extension':{'Count':3}}
            }");
            var originalCopy = (JObject)original.DeepClone();
            var patchCopy = (JObject)patch.DeepClone();

            // 1、逐层保留未提交属性；大小写不同的原始字段不合并。
            var result = JsonDraftOverlay.Apply(original, patch);
            Require((string)result["Title"] == "new" && (string)result["title"] == "lowercase"
                && (string)result["Extension"] == "keep", "Root fields changed");
            Require((string)result["Display"]["Name"] == "new"
                && (string)result["Display"]["Extension"]["Tag"] == "keep"
                && (int)result["Display"]["Extension"]["Count"] == 3, "Nested extension lost");
            Require(result.Property("MissingPatch") != null
                && result["MissingPatch"].Type == JTokenType.Null, "Original null lost");

            // 2、空对象补丁及重复覆盖不产生额外变化，原始快照保持不变。
            Require(JToken.DeepEquals(original, JsonDraftOverlay.Apply(original, new JObject()))
                && JToken.DeepEquals(result, JsonDraftOverlay.Apply(result, patch)), "Overlay not idempotent");
            Require(JToken.DeepEquals(original, originalCopy)
                && JToken.DeepEquals(patch, patchCopy), "Input object modified");

            // 3、返回值与两个输入独立，模拟取消修改时原始快照仍可使用。
            result["Display"]["Extension"]["Tag"] = "edited";
            result["Display"]["Name"] = "changed";
            Require(JToken.DeepEquals(original, originalCopy) && JToken.DeepEquals(patch, patchCopy),
                "Result shares mutable input");
            Throws<ArgumentNullException>(() => JsonDraftOverlay.Apply(null, patch));
            Throws<ArgumentNullException>(() => JsonDraftOverlay.Apply(original, null));
        }

        /// <summary>验证显式空值、默认值、类型变化及数组整体替换语义。</summary>
        private static void JsonDraftOverlayExplicitValues()
        {
            var original = JObject.Parse(@"{
                'Clear':{'Tag':'old'},'Omitted':null,'Number':9,'Flag':true,
                'List':[{'Name':'A','Extension':'old'},{'Name':'B'}],
                'EmptyList':[1,2], 'ReplaceObject':'old', 'ReplaceScalar':{'Tag':1}
            }");
            var patch = JObject.Parse(@"{
                'Clear':null,'Number':0,'Flag':false,'NewNull':null,
                'List':[{'Name':'B'},{'Name':'A'}],'EmptyList':[],
                'ReplaceObject':{'Name':'new'},'ReplaceScalar':'new'
            }");
            var result = JsonDraftOverlay.Apply(original, patch);

            // 1、缺失属性与显式 null 不同；数值 0、false 不是缺失。
            Require(result["Clear"].Type == JTokenType.Null
                && result["Omitted"].Type == JTokenType.Null
                && result.Property("NewNull") != null && result["NewNull"].Type == JTokenType.Null
                && result.Property("NeverDeclared") == null
                && (int)result["Number"] == 0 && !(bool)result["Flag"], "Explicit value semantics changed");

            // 2、数组按补丁顺序整体替换，不将旧条目扩展字段错误移到另一项。
            var list = (JArray)result["List"];
            Require(list.Count == 2 && (string)list[0]["Name"] == "B"
                && (string)list[1]["Name"] == "A" && list[0]["Extension"] == null
                && list[1]["Extension"] == null && ((JArray)result["EmptyList"]).Count == 0,
                "Array replacement semantics changed");

            // 3、对象与标量互换仍遵循显式覆盖规则，数组未出现在补丁中则保留。
            Require((string)result["ReplaceObject"]["Name"] == "new"
                && (string)result["ReplaceScalar"] == "new", "Type replacement changed");
            var untouched = JsonDraftOverlay.Apply(original, JObject.Parse("{'Number':1}"));
            Require(JToken.DeepEquals(untouched["List"], original["List"]),
                "Omitted array changed");
        }

        /// <summary>
        /// HW-06d3：用普通文档验证回读基线中的默认值不会因未变化而进入补丁。
        /// 不读取实际配置，不访问文件、设备或界面控件。
        /// </summary>
        private static void JsonDraftBaselineUnchangedFields()
        {
            var original = JObject.Parse(@"{
                'Title':'old','Extension':'keep',
                'Display':{'Name':'old','Unknown':'keep'},
                'Items':[{'Name':'A','Extension':'keep'}]
            }");
            var baseline = JObject.Parse(@"{
                'Title':'old','DefaultFlag':false,
                'Display':{'Name':'old','Count':0,'Optional':null},
                'Items':[{'Name':'A'}]
            }");
            var current = (JObject)baseline.DeepClone();
            var originalCopy = (JObject)original.DeepClone();

            // 1、完整回读相同，不提交任何字段，包括原文不存在的默认值。
            var unchanged = JsonDraftOverlay.BuildValuePatch(baseline, current);
            Require(!unchanged.HasValues
                && JToken.DeepEquals(original, JsonDraftOverlay.Apply(original, unchanged)),
                "Unchanged baseline generated a patch");

            // 2、只改变一个嵌套字段；未变化数组和默认值不进入补丁。
            current["Display"]["Name"] = "new";
            var patch = JsonDraftOverlay.BuildValuePatch(baseline, current);
            var expected = JObject.Parse("{'Display':{'Name':'new'}}");
            Require(JToken.DeepEquals(patch, expected), "Unchanged values submitted");
            var result = JsonDraftOverlay.Apply(original, patch);
            Require((string)result["Display"]["Name"] == "new"
                && (string)result["Display"]["Unknown"] == "keep"
                && result["Display"]["Count"] == null && result["Display"]["Optional"] == null
                && result.Property("DefaultFlag") == null
                && JToken.DeepEquals(result["Items"], original["Items"]),
                "Original missing fields or untouched array lost");
            Require(JToken.DeepEquals(original, originalCopy), "Original snapshot modified");
        }

        /// <summary>验证明确的值变化、数组整体语义及快照独立性。</summary>
        private static void JsonDraftBaselineExplicitChanges()
        {
            var baseline = JObject.Parse(@"{
                'Title':'old','Flag':true,'Count':2,'Optional':'value',
                'Items':[1,2],'Nested':{'Name':'old','Keep':1}
            }");
            var current = JObject.Parse(@"{
                'Title':'old','Flag':false,'Count':0,'Optional':null,
                'Items':[2,1],'Nested':{'Name':'new','Keep':1},'NewNull':null
            }");
            var baselineCopy = (JObject)baseline.DeepClone();
            var currentCopy = (JObject)current.DeepClone();

            // 1、明确变化为 false、0 或 null 时保留实际值；新增 null 不视为缺失。
            var patch = JsonDraftOverlay.BuildValuePatch(baseline, current);
            Require(patch.Property("Title") == null && !(bool)patch["Flag"]
                && (int)patch["Count"] == 0 && patch["Optional"].Type == JTokenType.Null
                && patch["NewNull"].Type == JTokenType.Null
                && patch["Nested"]["Keep"] == null, "Explicit value changes lost");
            // 2、验证数组变更按完整值表示，应用于基线可还原当前值快照。
            Require(JToken.DeepEquals(patch["Items"], current["Items"])
                && JToken.DeepEquals(JsonDraftOverlay.Apply(baseline, patch), current),
                "Changed array or reconstructed snapshot differs");

            // 3、补丁及输入相互独立；恢复原基线时得到空补丁。
            ((JArray)patch["Items"]).Clear();
            patch["Nested"]["Name"] = "mutated patch";
            Require(JToken.DeepEquals(baseline, baselineCopy)
                && JToken.DeepEquals(current, currentCopy)
                && !JsonDraftOverlay.BuildValuePatch(baseline, baselineCopy).HasValues,
                "Baseline or current snapshot mutated");
        }

        /// <summary>验证属性删除不能被错误解释为 null 或无变化。</summary>
        private static void JsonDraftBaselineDeletionBoundary()
        {
            var baseline = JObject.Parse("{'Name':'old','Nested':{'Keep':1,'Remove':2}}");
            // 1、顶层删除和嵌套删除均超出覆盖补丁语义，明确拒绝而非静默忽略。
            Throws<InvalidOperationException>(() => JsonDraftOverlay.BuildValuePatch(
                baseline, JObject.Parse("{'Nested':{'Keep':1,'Remove':2}}")));
            Throws<InvalidOperationException>(() => JsonDraftOverlay.BuildValuePatch(
                baseline, JObject.Parse("{'Name':'old','Nested':{'Keep':1}}")));

            // 2、属性显式设为 null 与删除不同；大小写变化也不当作同一属性。
            var cleared = JObject.Parse("{'Name':'old','Nested':null}");
            Require(JsonDraftOverlay.BuildValuePatch(baseline, cleared)["Nested"].Type == JTokenType.Null,
                "Explicit clear rejected");
            Throws<InvalidOperationException>(() => JsonDraftOverlay.BuildValuePatch(
                JObject.Parse("{'Name':1}"), JObject.Parse("{'name':1}")));
            Throws<ArgumentNullException>(() => JsonDraftOverlay.BuildValuePatch(null, cleared));
            Throws<ArgumentNullException>(() => JsonDraftOverlay.BuildValuePatch(baseline, null));
        }

        /// <summary>HW-06e4：验证普通文档的绑定身份、同名重开、跨实例及清理边界。</summary>
        private static void OfflineDocumentBindingIdentity()
        {
            var editor = new OfflineDocumentEditBaseline();
            var original = JObject.Parse("{'Title':'A'}");
            var baseline = JObject.Parse("{'Title':'A','Flag':false}");
            Require(!editor.IsBound, "New baseline unexpectedly bound");
            Throws<InvalidOperationException>(() => editor.BuildCandidate(null, "A", baseline));

            // 1、标识精确匹配；不同资源或其他编辑器的身份不能混用。
            var first = editor.Begin("A", original, baseline);
            var other = new OfflineDocumentEditBaseline();
            var foreign = other.Begin("A", original, baseline);
            Require(editor.IsBound && first.ResourceId == "A", "Binding identity missing");
            Throws<InvalidOperationException>(() => editor.BuildCandidate(first, "a", baseline));
            Throws<InvalidOperationException>(() => editor.BuildCandidate(first, " A", baseline));
            Throws<InvalidOperationException>(() => editor.BuildCandidate(foreign, "A", baseline));

            // 2、同名资源重新打开必须颁发新身份；切换其他文档也使旧身份失效。
            var reopened = editor.Begin("A", original, baseline);
            Require(!ReferenceEquals(first, reopened), "Reopen reused previous identity");
            Throws<InvalidOperationException>(() => editor.BuildCandidate(first, "A", baseline));
            var second = editor.Begin("B", original, baseline);
            Throws<InvalidOperationException>(() => editor.BuildCandidate(reopened, "A", baseline));
            Require(JToken.DeepEquals(editor.BuildCandidate(second, "B", baseline), original),
                "New identity did not preserve original");

            // 3、清理可重复执行；清理后的身份不能恢复。
            editor.Reset();
            editor.Reset();
            Require(!editor.IsBound, "Reset retained binding");
            Throws<InvalidOperationException>(() => editor.BuildCandidate(second, "B", baseline));
            var third = editor.Begin("B", original, baseline);
            Throws<InvalidOperationException>(() => editor.BuildCandidate(second, "B", baseline));
            Require(JToken.DeepEquals(editor.BuildCandidate(third, "B", baseline), original),
                "Fresh binding after reset failed");
        }

        /// <summary>验证候选快照独立、恢复初始值及异常不污染普通文档基线。</summary>
        private static void OfflineDocumentCandidateIsolation()
        {
            var original = JObject.Parse("{'Title':'A','Extra':'keep','Items':[{'Name':'X','Extra':'keep'}]}");
            var baseline = JObject.Parse("{'Title':'A','Flag':false,'Items':[{'Name':'X'}]}");
            var originalCopy = (JObject)original.DeepClone();
            var baselineCopy = (JObject)baseline.DeepClone();
            var editor = new OfflineDocumentEditBaseline();
            var binding = editor.Begin("fixture", original, baseline);

            // 1、输入深拷贝；外部修改不能改变已建立的基线。
            original["Title"] = "outside";
            baseline["Flag"] = true;
            var current = (JObject)baselineCopy.DeepClone();
            current["Title"] = "B";
            current["Flag"] = true;
            var candidate = editor.BuildCandidate(binding, "fixture", current);
            Require((string)candidate["Title"] == "B" && (bool)candidate["Flag"]
                && (string)candidate["Extra"] == "keep"
                && JToken.DeepEquals(candidate["Items"], originalCopy["Items"]), "Candidate lost source metadata");
            candidate["Extra"] = "outside";
            current["Title"] = "C";

            // 2、候选不是累积写回。恢复回读初值后，原本缺失的默认字段仍然缺失。
            var restored = editor.BuildCandidate(binding, "fixture", baselineCopy);
            Require(JToken.DeepEquals(restored, originalCopy) && restored.Property("Flag") == null,
                "Restoring baseline retained unwanted changes");

            // 3、无效绑定、缺失回读及不支持的属性删除均不污染已有快照。
            Throws<ArgumentException>(() => editor.Begin(" ", original, baseline));
            Throws<ArgumentNullException>(() => editor.Begin("new", null, baseline));
            Throws<ArgumentNullException>(() => editor.Begin("new", original, null));
            Throws<ArgumentNullException>(() => editor.BuildCandidate(binding, "fixture", null));
            var incomplete = (JObject)baselineCopy.DeepClone();
            incomplete.Remove("Title");
            Throws<InvalidOperationException>(() => editor.BuildCandidate(binding, "fixture", incomplete));
            Require(editor.IsBound && JToken.DeepEquals(editor.BuildCandidate(binding, "fixture", baselineCopy), originalCopy),
                "Failed operation corrupted active snapshot");
        }

        /// <summary>
        /// HW-07a：验证离线资源标识与样本标识独立，关联查询只处理人工元数据。
        /// 不读取图像、点云、资源文件或执行视觉算子。
        /// </summary>
        private static void OfflineSampleResourceIdentity()
        {
            var first = new OfflineCameraSample("one", "fixture",
                OfflineCameraSampleOrigin.Synthetic, OfflineCameraSampleKind.Image,
                OfflineCameraView.Unknown, 2, 2, resourceId: "resource");
            var second = new OfflineCameraSample("two", "fixture",
                OfflineCameraSampleOrigin.Synthetic, OfflineCameraSampleKind.Image,
                OfflineCameraView.Unknown, 2, 2, resourceId: "resource");
            var different = new OfflineCameraSample("three", null,
                OfflineCameraSampleOrigin.Imported, OfflineCameraSampleKind.Image,
                OfflineCameraView.Unknown, 2, 2, resourceId: "Resource");
            var absent = new OfflineCameraSample("four", null,
                OfflineCameraSampleOrigin.Synthetic, OfflineCameraSampleKind.Image,
                OfflineCameraView.Unknown, 2, 2);
            var set = new OfflineCameraSampleSet("fixture", new[] { first, different, absent, second });

            // 1、资源标识不是唯一的样本标识；同一资源的描述全部保留并维持原顺序。
            var matches = set.FindByResourceId("resource");
            Require(matches.Count == 2 && ReferenceEquals(matches[0], first)
                && ReferenceEquals(matches[1], second), "Resource association lost sample identities");
            Require(ReferenceEquals(set.FindById("two"), second)
                && set.FindById("resource") == null, "Resource ID confused with sample ID");

            // 2、只做精确文本匹配，不补全未声明资源、不推断路径或归一化名称。
            Require(set.FindByResourceId("Resource").Count == 1
                && ReferenceEquals(set.FindByResourceId("Resource")[0], different)
                && set.FindByResourceId(" resource ").Count == 0
                && set.FindByResourceId("missing").Count == 0
                && set.FindByResourceId("fixture").Count == 0, "Resource identity normalized or inferred");
            Throws<ArgumentException>(() => set.FindByResourceId(null));
            Throws<ArgumentException>(() => set.FindByResourceId(" "));
            Throws<NotSupportedException>(() => ((IList<OfflineCameraSample>)matches).Clear());

            // 3、查询不改变清单及未知资源状态。
            Require(set.Samples.Count == 4 && ReferenceEquals(set.Samples[2], absent)
                && absent.ResourceId == null, "Resource query changed source inventory");
        }

        /// <summary>HW-07b：验证通用离线文件声明的独立性、未知状态及基本结构边界。</summary>
        private static void OfflineResourceFileDeclarations()
        {
            // 1、保留原始类别、标识、名称和来源，不依据文件名后缀推断数据类型。
            var mesh = new OfflineResourceFileDescription(" fixture ", OfflineResourceFileKind.Mesh,
                "example.png", "declared-format", "人工样本", 12, OfflineResourceFileStatus.ReportedMissing);
            Require(mesh.ResourceId == " fixture " && mesh.Kind == OfflineResourceFileKind.Mesh
                && mesh.DisplayName == "example.png" && mesh.DeclaredFormat == "declared-format"
                && mesh.SourceLabel == "人工样本" && mesh.DeclaredByteLength == 12
                && mesh.Status == OfflineResourceFileStatus.ReportedMissing,
                "Declared file metadata changed");

            // 2、缺失信息与明确零值不同；存在声明不能自动补齐文件类别、格式或大小。
            var unknown = new OfflineResourceFileDescription("unknown", OfflineResourceFileKind.Unknown);
            Require(unknown.DisplayName == null && unknown.DeclaredFormat == null
                && unknown.SourceLabel == null && unknown.DeclaredByteLength == null
                && unknown.Status == OfflineResourceFileStatus.Unknown, "Unknown metadata inferred");
            var zero = new OfflineResourceFileDescription("zero", OfflineResourceFileKind.Image,
                declaredByteLength: 0, status: OfflineResourceFileStatus.ReportedPresent);
            Require(zero.DeclaredByteLength == 0 && zero.DeclaredFormat == null
                && zero.Status == OfflineResourceFileStatus.ReportedPresent, "Explicit zero length lost");

            // 3、每种声明类别分别保留；不将高度图合并为深度图，也不推断点云组织方式。
            foreach (OfflineResourceFileKind kind in Enum.GetValues(typeof(OfflineResourceFileKind)))
            {
                var file = new OfflineResourceFileDescription("fixture", kind);
                Require(file.Kind == kind && file.DeclaredFormat == null,
                    "File browsing category normalized");
            }

            // 4、非法身份、枚举和负长度必须拒绝；不产生替代描述。
            Throws<ArgumentException>(() => new OfflineResourceFileDescription(null, OfflineResourceFileKind.Image));
            Throws<ArgumentException>(() => new OfflineResourceFileDescription(" ", OfflineResourceFileKind.Image));
            Throws<ArgumentOutOfRangeException>(() => new OfflineResourceFileDescription("fixture", (OfflineResourceFileKind)999));
            Throws<ArgumentOutOfRangeException>(() => new OfflineResourceFileDescription("fixture", OfflineResourceFileKind.Image,
                status: (OfflineResourceFileStatus)999));
            Throws<ArgumentOutOfRangeException>(() => new OfflineResourceFileDescription("fixture", OfflineResourceFileKind.Image,
                declaredByteLength: -1));
        }

        /// <summary>
        /// HW-07c：核对普通端口声明的枚举、身份及不可变集合。
        /// 不创建执行器、不读取资源、不执行视觉算法。
        /// </summary>
        private static void VisionPortDeclarationBoundary()
        {
            // 1、所有已声明枚举值均可用于逻辑端口描述，不代表实际载荷或执行能力。
            foreach (VisionDataType type in Enum.GetValues(typeof(VisionDataType)))
            {
                var port = new VisionPortDefinition("fixture", "Fixture", type);
                Require(port.DataType == type && port.Key == "fixture",
                    "Declared logical type changed");
            }

            // 2、未知枚举不属于有效声明；身份为空或方向内重复均应被拒绝。
            Throws<ArgumentOutOfRangeException>(() => new VisionPortDefinition("fixture", "Fixture", (VisionDataType)0));
            Throws<ArgumentOutOfRangeException>(() => new VisionPortDefinition("fixture", "Fixture", (VisionDataType)999));
            Throws<ArgumentException>(() => new VisionPortDefinition(" ", "Fixture", VisionDataType.Text));
            var lower = new VisionPortDefinition("key", "Fixture", VisionDataType.Text);
            var upper = new VisionPortDefinition("Key", "Fixture", VisionDataType.Text);
            Throws<ArgumentException>(() => new OperatorDefinition("fixture", "Fixture", "Document",
                new[] { lower, lower }, null));

            // 3、精确身份区分大小写；冻结列表不共享提供者的可变集合。
            var inputs = new List<VisionPortDefinition> { lower, upper };
            var definition = new OperatorDefinition("fixture", "Fixture", "Document", inputs, new[] { lower });
            inputs.Clear();
            Require(definition.Inputs.Count == 2 && definition.Inputs[0].Key == "key"
                && definition.Inputs[1].Key == "Key" && definition.Outputs[0].Key == "key",
                "Port declaration identity or direction changed");
            Throws<NotSupportedException>(() => ((IList<VisionPortDefinition>)definition.Inputs).Clear());
        }

        /// <summary>验证人工标量文档的端口不兼容诊断包含原始身份，不改变文档。</summary>
        private static void VisionPortDiagnosticIdentity()
        {
            var registry = new OperatorRegistry();
            registry.Register(new OperatorDefinition("fixture.source", "Fixture source", "Document",
                null, new[] { new VisionPortDefinition("value", "Value", VisionDataType.Number) }));
            registry.Register(new OperatorDefinition("fixture.target", "Fixture target", "Document",
                new[] { new VisionPortDefinition("input", "Input", VisionDataType.Boolean) }, null));
            registry.Seal();
            var source = registry.CreateNode("fixture.source", 0, 0);
            var target = registry.CreateNode("fixture.target", 0, 0);
            var document = new VisionWorkflow();
            document.Nodes.Add(source);
            document.Nodes.Add(target);
            document.ExecutionConnections.Add(new VisionExecutionConnection
            {
                SourceNodeId = source.Id, TargetNodeId = target.Id
            });
            var binding = new VisionDataBinding
            {
                Source = new VisionPortReference { NodeId = source.Id, PortKey = "value" },
                Target = new VisionPortReference { NodeId = target.Id, PortKey = "input" }
            };
            document.DataBindings.Add(binding);

            // 1、只做静态文档检查，诊断必须准确指出两个节点与端口。
            var validator = new WorkflowValidator(registry);
            var issues = validator.Validate(document, false);
            Require(issues.Count == 1 && issues[0].Contains("Number -> Boolean")
                && issues[0].Contains(source.Id + ".value")
                && issues[0].Contains(target.Id + ".input"), "Type diagnostic lacks identity");
            Require(document.DataBindings.Count == 1 && ReferenceEquals(document.DataBindings[0], binding)
                && binding.Source.PortKey == "value" && binding.Target.PortKey == "input",
                "Static check changed document");

            // 2、未知端口及大小写不匹配仍采用已有拒绝规则，不进行隐式转换。
            binding.Source.PortKey = "Value";
            var unknown = validator.Validate(document, false);
            Require(unknown.Count == 1 && unknown[0].Contains("数据端口不存在或方向错误"),
                "Unknown port unexpectedly accepted");
        }

        /// <summary>
        /// HW-07d：使用人工元数据检查样本中心的资源浏览行、原始顺序及关联歧义。
        /// 不读取任何文件或实际载荷，不创建视觉执行器。
        /// </summary>
        private static void OfflineResourceBrowseAssociation()
        {
            var shared = new OfflineResourceFileDescription("shared", OfflineResourceFileKind.Image,
                "First description", status: OfflineResourceFileStatus.ReportedPresent);
            var duplicate = new OfflineResourceFileDescription("shared", OfflineResourceFileKind.Unknown,
                "Second description", status: OfflineResourceFileStatus.ReportedMissing);
            var unique = new OfflineResourceFileDescription("Unique", OfflineResourceFileKind.Image,
                "Unique description", sourceLabel: "Artificial file metadata");
            var unused = new OfflineResourceFileDescription("unused", OfflineResourceFileKind.Unknown);
            var files = new List<OfflineResourceFileDescription> { shared, unique, duplicate, unused };

            // 1、准备未声明、空白、未匹配、唯一及重复身份的人工样本描述。
            var samples = new OfflineCameraSampleSet("fixture-set", new[]
            {
                new OfflineCameraSample("s0", null, OfflineCameraSampleOrigin.Synthetic,
                    OfflineCameraSampleKind.Image, OfflineCameraView.Unknown, 1, 1),
                new OfflineCameraSample("s1", null, OfflineCameraSampleOrigin.Synthetic,
                    OfflineCameraSampleKind.Image, OfflineCameraView.Unknown, 1, 1, resourceId: " "),
                new OfflineCameraSample("s2", null, OfflineCameraSampleOrigin.Imported,
                    OfflineCameraSampleKind.Image, OfflineCameraView.Unknown, 1, 1, resourceId: "unique"),
                new OfflineCameraSample("s3", null, OfflineCameraSampleOrigin.Imported,
                    OfflineCameraSampleKind.Image, OfflineCameraView.Unknown, 1, 1, resourceId: "Unique"),
                new OfflineCameraSample("s4", null, OfflineCameraSampleOrigin.Synthetic,
                    OfflineCameraSampleKind.Image, OfflineCameraView.Unknown, 1, 1, resourceId: "shared"),
                new OfflineCameraSample("s5", null, OfflineCameraSampleOrigin.Imported,
                    OfflineCameraSampleKind.Image, OfflineCameraView.Unknown, 1, 1, resourceId: "shared")
            });

            var rows = OfflineResourceBrowseRow.Build(samples, files);
            Require(rows.Count == 6 && rows[0].AssociationState == OfflineResourceAssociationState.Undeclared
                && rows[1].AssociationState == OfflineResourceAssociationState.Undeclared
                && rows[2].AssociationState == OfflineResourceAssociationState.Unmatched,
                "Missing or case-sensitive identity semantics changed");
            Require(rows[3].AssociationState == OfflineResourceAssociationState.Unique
                && ReferenceEquals(rows[3].UniqueDescription, unique)
                && rows[3].Sample.Origin == OfflineCameraSampleOrigin.Imported
                && rows[3].UniqueDescription.SourceLabel == "Artificial file metadata",
                "Unique description or independent source information lost");

            // 2、同一身份的候选全部保留，不能因报告存在状态或样本来源自动挑选。
            for (int i = 4; i <= 5; i++)
            {
                Require(rows[i].AssociationState == OfflineResourceAssociationState.Ambiguous
                    && rows[i].UniqueDescription == null && rows[i].Candidates.Count == 2
                    && ReferenceEquals(rows[i].Candidates[0], shared)
                    && ReferenceEquals(rows[i].Candidates[1], duplicate),
                    "Ambiguous descriptions were collapsed or reordered");
            }

            // 3、浏览行与原样本一一对应；外部清单变化不修改已生成结果。
            for (int i = 0; i < rows.Count; i++)
                Require(rows[i].SetId == "fixture-set" && ReferenceEquals(rows[i].Sample, samples.Samples[i]),
                    "Sample identity or order changed");
            Require(files.Count == 4 && ReferenceEquals(files[3], unused), "Unlinked file was removed");
            files.Clear();
            Require(rows[4].Candidates.Count == 2 && rows[3].UniqueDescription == unique,
                "Browse result follows mutable file collection");
            Throws<NotSupportedException>(() => ((IList<OfflineResourceBrowseRow>)rows).Clear());
            Throws<NotSupportedException>(() => ((IList<OfflineResourceFileDescription>)rows[4].Candidates).Clear());

            // 4、空清单允许浏览；非法空条目不得被静默忽略。
            Require(OfflineResourceBrowseRow.Build(new OfflineCameraSampleSet("empty",
                new OfflineCameraSample[0]), files).Count == 0, "Empty sample set produced rows");
            Require(OfflineResourceBrowseRow.Build(samples, files)[3].AssociationState
                == OfflineResourceAssociationState.Unmatched, "Empty file list matched resource");
            Throws<ArgumentNullException>(() => OfflineResourceBrowseRow.Build(null, files));
            Throws<ArgumentNullException>(() => OfflineResourceBrowseRow.Build(samples, null));
            Throws<ArgumentException>(() => OfflineResourceBrowseRow.Build(samples,
                new OfflineResourceFileDescription[] { null }));
        }

        /// <summary>HW-07e：确认静态视觉声明与检查器来自本次模式指定的程序集。</summary>
        private static void VerifyVisionAssemblyBoundary()
        {
            // 1、仅检查公开类型身份，不创建执行器、不扫描设备程序集。
            Type[] types = { typeof(VisionPortDefinition), typeof(OperatorDefinition),
                typeof(OperatorRegistry), typeof(WorkflowValidator), typeof(VisionParameterDefinition),
                typeof(VisionParameterType), typeof(VisionParameterChoice) };
            var owner = typeof(WorkflowValidator).Assembly;
#if FORMAL_MODEL
            // 2a、正式模式必须使用真实 Vision DLL，且不能重复编译进测试程序集。
            Require(owner.GetName().Name == "FireflyLite.Vision"
                && owner != typeof(Program).Assembly, "Formal Vision assembly not referenced");
#else
            // 2b、源码模式仍仅链接审查过的声明及静态文档检查。
            Require(owner == typeof(Program).Assembly, "Linked Vision source assembly changed");
#endif
            // 3、确认声明、注册和静态检查器均来自同一程序集。
            foreach (Type type in types)
                Require(type.IsPublic && type.Assembly == owner,
                    "Public Vision boundary changed: " + type.FullName);
            Console.WriteLine("VISION_ASSEMBLY: " + owner.GetName().Name);
        }

        /// <summary>验证浏览声明与逻辑端口身份独立，不将相同文本或枚举值解释为数据连接。</summary>
        private static void OfflineResourceDeclarationIsolation()
        {
            // 1、人工资料使用相同文本标识，但各自描述不同的离线概念。
            var sample = new OfflineCameraSample("fixture", null, OfflineCameraSampleOrigin.Synthetic,
                OfflineCameraSampleKind.Height, OfflineCameraView.Unknown, 1, 1,
                resourceId: "fixture");
            var set = new OfflineCameraSampleSet("fixture", new[] { sample });
            var file = new OfflineResourceFileDescription("fixture", OfflineResourceFileKind.Depth,
                declaredFormat: "example", status: OfflineResourceFileStatus.ReportedMissing);
            var row = OfflineResourceBrowseRow.Build(set, new[] { file })[0];

            // 2、文本身份唯一不等于类别匹配或文件存在；保留不同声明供人工复核。
            Require(row.AssociationState == OfflineResourceAssociationState.Unique
                && row.Sample.Kind == OfflineCameraSampleKind.Height
                && row.UniqueDescription.Kind == OfflineResourceFileKind.Depth
                && row.UniqueDescription.Status == OfflineResourceFileStatus.ReportedMissing,
                "Browsing association rewrote independent metadata");

            // 3、独立的普通文本端口即使同名，也不被浏览结果修改或自动写入文档。
            var port = new VisionPortDefinition("fixture", "Fixture", VisionDataType.Text);
            var document = new VisionWorkflow();
            Require(port.Key == row.Sample.SampleId && port.DataType == VisionDataType.Text
                && document.Nodes.Count == 0 && document.DataBindings.Count == 0
                && document.Outputs.Count == 0, "Independent metadata altered port or document");
        }

        /// <summary>核对三种离线模块资料的独立程序集身份、配置示例与不可变集合。</summary>
        private static void OfflineCameraModuleDescriptions()
        {
            // 1、只读取人工配置示例，不创建设备，不读取实际文件或厂家 SDK。
            var kwm = KwmOfflineModule.Describe();
            var rvb = RvbOfflineModule.Describe();
            Require(kwm.ConfigurationExamples.Count == 1
                && kwm.ConfigurationExamples[0].CaptureSchema == CameraCaptureSchema.Kwm
                && kwm.ConfigurationExamples[0].ImagingLayout == CameraImagingLayout.Mono,
                "Kwm offline example changed");
            Require(rvb.ConfigurationExamples.Count == 2
                && rvb.ConfigurationExamples[0].CaptureSchema == CameraCaptureSchema.Rvb
                && rvb.ConfigurationExamples[0].ImagingLayout == CameraImagingLayout.Mono
                && rvb.ConfigurationExamples[1].CaptureSchema == CameraCaptureSchema.Rvb
                && rvb.ConfigurationExamples[1].ImagingLayout == CameraImagingLayout.Stereo,
                "Rvb offline examples changed");

            // 2、资料快照不共享调用方集合；无效输入不能产生替代资料。
            var examples = new List<CameraConfigurationProfile> { kwm.ConfigurationExamples[0] };
            var snapshot = new OfflineCameraModuleDescription("Fixture", examples);
            examples.Clear();
            Require(snapshot.ConfigurationExamples.Count == 1, "Module description shares mutable list");
            Throws<NotSupportedException>(() => ((IList<CameraConfigurationProfile>)snapshot.ConfigurationExamples).Clear());
            Throws<ArgumentException>(() => new OfflineCameraModuleDescription(" ", examples));
            Throws<ArgumentNullException>(() => new OfflineCameraModuleDescription("Fixture", null));
            Throws<ArgumentException>(() => new OfflineCameraModuleDescription("Fixture", new CameraConfigurationProfile[] { null }));

            // 3、正式模式检查三个独立类库的真实程序集来源；源码模式保持链接检查。
            var types = new[] { typeof(OfflineCameraModuleDescription), typeof(KwmOfflineModule), typeof(RvbOfflineModule) };
            var names = new[] { "FireflyLite.Hardware.Camera.Base", "FireflyLite.Hardware.Camera.Kwm", "FireflyLite.Hardware.Camera.Rvb" };
            for (int i = 0; i < types.Length; i++)
            {
#if FORMAL_MODEL
                Require(types[i].Assembly.GetName().Name == names[i] && types[i].Assembly != typeof(Program).Assembly,
                    "Formal camera description assembly mismatch: " + names[i]);
#else
                Require(types[i].Assembly == typeof(Program).Assembly,
                    "Linked camera description assembly mismatch: " + names[i]);
#endif
            }
            Console.WriteLine("CAMERA_OFFLINE_MODULES: 3");
        }

        /// <summary>HW-C02：验证普通离线模块资料的顺序、位置、未知状态及筛选快照。</summary>
        private static void OfflineCameraModuleCatalogBrowsing()
        {
            var kwm = KwmOfflineModule.Describe();
            var rvb = RvbOfflineModule.Describe();
            var empty = new OfflineCameraModuleDescription("Empty", new CameraConfigurationProfile[0]);
            var unknown = new OfflineCameraModuleDescription(kwm.DisplayName, new[]
            {
                CameraConfigurationProfile.FromDeclaration("Fixture", null)
            });
            var modules = new List<OfflineCameraModuleDescription> { rvb, empty, kwm, unknown };
            var catalog = new OfflineCameraModuleCatalog(modules);

            // 1、展示快照保留模块、示例顺序、空模块及重复显示名称，不将名称作为设备身份。
            Require(catalog.Modules.Count == 4 && catalog.Rows.Count == 4
                && ReferenceEquals(catalog.Modules[1], empty)
                && catalog.Rows[0].ModuleIndex == 0 && catalog.Rows[0].ExampleIndex == 0
                && catalog.Rows[1].ModuleIndex == 0 && catalog.Rows[1].ExampleIndex == 1
                && catalog.Rows[2].ModuleIndex == 2 && catalog.Rows[2].ExampleIndex == 0
                && catalog.Rows[3].ModuleIndex == 3
                && ReferenceEquals(catalog.Rows[3].Module, unknown)
                && ReferenceEquals(catalog.Rows[1].Example, rvb.ConfigurationExamples[1]),
                "Camera browsing positions or source descriptions changed");

            // 2、未知类别不是通配符；过滤不修改原有快照或重新编号。
            var mono = catalog.FilterForDisplay(CameraImagingLayout.Mono);
            var stereo = catalog.FilterForDisplay(CameraImagingLayout.Stereo);
            var unknownRows = catalog.FilterForDisplay(CameraImagingLayout.Unknown);
            Require(mono.Count == 2 && mono[0].ModuleIndex == 0 && mono[1].ModuleIndex == 2
                && stereo.Count == 1 && stereo[0].ExampleIndex == 1
                && unknownRows.Count == 1 && unknownRows[0].ModuleIndex == 3
                && catalog.FilterForDisplay(null).Count == 4,
                "Camera browsing filter changed category or source order");

            // 3、外部列表变化不影响现存资料；只读集合及非法输入检查。
            modules.Clear();
            Require(catalog.Modules.Count == 4 && catalog.Rows.Count == 4,
                "Camera catalog shares mutable input");
            Throws<NotSupportedException>(() => ((IList<OfflineCameraModuleDescription>)catalog.Modules).Clear());
            Throws<NotSupportedException>(() => ((IList<OfflineCameraExampleRow>)catalog.Rows).Clear());
            Throws<NotSupportedException>(() => ((IList<OfflineCameraExampleRow>)mono).Clear());
            Throws<ArgumentNullException>(() => new OfflineCameraModuleCatalog(null));
            Throws<ArgumentException>(() => new OfflineCameraModuleCatalog(new OfflineCameraModuleDescription[] { null }));
            Throws<ArgumentOutOfRangeException>(() => catalog.FilterForDisplay((CameraImagingLayout)999));
            var emptyCatalog = new OfflineCameraModuleCatalog(modules);
            Require(emptyCatalog.Modules.Count == 0 && emptyCatalog.Rows.Count == 0
                && emptyCatalog.FilterForDisplay(null).Count == 0, "Empty catalog was not preserved");
            Require(typeof(OfflineCameraModuleCatalog).Assembly == typeof(OfflineCameraModuleDescription).Assembly
                && typeof(OfflineCameraExampleRow).Assembly == typeof(OfflineCameraModuleDescription).Assembly,
                "Camera browse types outside public description assembly");
        }

        /// <summary>
        /// HW-C05：核对多份人工相机资料在现有 Settings 列表中的独立展示。
        /// 仅检查名称、配置身份和只读摘要，不创建真实设备或访问外部资源。
        /// </summary>
        private static void MultiCameraOfflineDisplay()
        {
            var catalog = new OfflineCameraModuleCatalog(new[]
            {
                KwmOfflineModule.Describe(), RvbOfflineModule.Describe()
            });
            var assembly = new DeviceAssembly();

            // 1、以已有资料示例构造仅含文本身份的人工记录；三行故意使用相同显示名称。
            for (int i = 0; i < catalog.Rows.Count; i++)
            {
                var example = catalog.Rows[i].Example;
                string key = "fixture-" + i;
                assembly.Cameras.Add(new CameraAssembly
                {
                    Key = key,
                    Device = new CameraDeviceFile
                    {
                        Key = key, Name = "同名资料", Brand = example.Brand,
                        CameraType = example.CameraType
                    }
                });
            }

            // 2、保留重复 Key、未知声明、缺失文件及原始诊断，不能只展示正常条目。
            assembly.Cameras.Add(new CameraAssembly
            {
                Key = "fixture-0",
                Device = new CameraDeviceFile
                {
                    Key = "fixture-0", Name = "同名资料", Brand = "Fixture", CameraType = "Unknown"
                }
            });
            assembly.Cameras.Add(new CameraAssembly { Key = "missing" });
            assembly.Issues.Add(new AssemblyIssue("fixture-0", AssemblyResourceType.Device, null, "Key", "duplicate fixture"));
            assembly.Issues.Add(new AssemblyIssue("missing", AssemblyResourceType.Device, null, "Key", "missing fixture"));

            var inventory = OfflineDeviceInventory.FromAssembly(assembly);
            var items = DeviceSettingsViewModelBuilder.BuildDeviceListFromInventory(inventory);
            Require(items.Count == 5 && items[0].Id == "C0" && items[3].Id == "C3"
                && items[0].HasDuplicateKey && items[3].HasDuplicateKey
                && !items[1].HasDuplicateKey && !items[2].HasDuplicateKey,
                "Multiple camera display rows lost their identities");
            Require(items[0].Subtitle == "KWM · 单目" && items[1].Subtitle == "RVBUST · 单目"
                && items[2].Subtitle == "RVBUST · 双目" && items[3].Subtitle == "Fixture · Unknown",
                "Original configuration descriptions were not preserved");
            var first = DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[0]);
            var second = DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[1]);
            var fourth = DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[3]);
            // 厂家与单目/双目声明直接出现在设备树文案，未知值保持原始展示。
            Require(first.Contains("KWM · 单目") && second.Contains("RVBUST · 单目")
                && DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[2]).Contains("RVBUST · 双目")
                && fourth.Contains("Fixture · Unknown"), "Camera captions lost declared vendor or layout");
            Require(first.Contains("[fixture-0]") && first.Contains("[C0]")
                && second.Contains("[fixture-1]") && !second.Contains("[C1]")
                && fourth.Contains("[fixture-0]") && fourth.Contains("[C3]") && first != fourth,
                "Same-name or duplicate-key captions are indistinguishable");
            Require(DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[4]).Contains("配置缺失")
                && !items[4].HasDeviceFile && items[4].ConfiguredEnabled == null,
                "Missing document display changed");

            // 3、原始详情按行定位；相同 Key 不应将后一个文档的摘要替换为第一个。
            var detail = DeviceSettingsViewModelBuilder.BuildDetail(assembly, "C3");
            var content = detail.Resources.Find(x => x.Id == "Device").Content;
            Require(ReferenceEquals(content.Data, assembly.Cameras[3].Device)
                && content.OfflineSummary.Contains("未知配置格式")
                && content.OfflineSummary.Contains("未知成像类型"),
                "Duplicate identity resolved to wrong document display");
            var issues = DeviceSettingsViewModelBuilder.BuildIssues(assembly);
            Require(issues.Count == 2 && issues[0].DeviceId == null && issues[1].DeviceId == "C4",
                "Ambiguous or missing document diagnostics lost");

            // 4、清单快照仍独立于原始可变记录；展示不修改配置。
            assembly.Cameras[0].Device.Name = "changed";
            Require(DeviceSettingsViewModelBuilder.BuildDeviceListFromInventory(inventory)[0].Name == "同名资料"
                && assembly.Cameras[1].Device.Name == "同名资料",
                "Offline list shares mutable source");
        }

        /// <summary>验证普通文档的数组回读保护，不涉及设备配置或文件保存。</summary>
        private static void OfflineDocumentArrayReplacementBoundary()
        {
            var original = JObject.Parse("{'Title':'A','Items':[{'Name':'X','Remark':'keep'}],'Nested':{'List':[1,2]},'Complete':[1,2]}");
            var baseline = JObject.Parse("{'Title':'A','Items':[{'Name':'X'}],'Nested':{'List':[1]},'Complete':[1,2]}");
            var editor = new OfflineDocumentEditBaseline();
            var binding = editor.Begin("fixture", original, baseline);

            // 1、未编辑的数组保留原始内容，普通标量变化不受影响。
            var title = (JObject)baseline.DeepClone();
            title["Title"] = "B";
            var candidate = editor.BuildCandidate(binding, "fixture", title);
            Require((string)candidate["Title"] == "B" && JToken.DeepEquals(candidate["Items"], original["Items"])
                && JToken.DeepEquals(candidate["Nested"], original["Nested"]), "Unchanged arrays lost original data");

            // 2、初始回读省略扩展字段或数组项时，拒绝整体替换，包括嵌套属性。
            var incomplete = (JObject)baseline.DeepClone();
            incomplete["Items"][0]["Name"] = "Y";
            Throws<InvalidOperationException>(() => editor.BuildCandidate(binding, "fixture", incomplete));
            var nested = (JObject)baseline.DeepClone();
            nested["Nested"]["List"] = new JArray(3);
            Throws<InvalidOperationException>(() => editor.BuildCandidate(binding, "fixture", nested));
            var cleared = (JObject)baseline.DeepClone();
            cleared["Items"] = JValue.CreateNull();
            Throws<InvalidOperationException>(() => editor.BuildCandidate(binding, "fixture", cleared));

            // 3、原始值与初始回读一致的数组仍可整体编辑；新属性不覆盖原始内容。
            var complete = (JObject)baseline.DeepClone();
            complete["Complete"] = new JArray(2, 1);
            complete["NewItems"] = new JArray("new");
            var accepted = editor.BuildCandidate(binding, "fixture", complete);
            Require(JToken.DeepEquals(accepted["Complete"], complete["Complete"])
                && JToken.DeepEquals(accepted["NewItems"], complete["NewItems"])
                && JToken.DeepEquals(accepted["Items"], original["Items"]), "Complete array replacement changed");
            Require(JToken.DeepEquals(editor.BuildCandidate(binding, "fixture", baseline), original),
                "Rejected replacement contaminated baseline");
        }

        /// <summary>验证普通文档实际变化状态、两类恢复快照及绑定失效边界。</summary>
        private static void OfflineDocumentChangeStateAndRecovery()
        {
            var original = JObject.Parse("{'Title':'A','Remark':'keep','Items':[{'Name':'X','Remark':'keep'}]}");
            var baseline = JObject.Parse("{'Title':'A','Flag':false,'Items':[{'Name':'X'}]}");
            var editor = new OfflineDocumentEditBaseline();
            var binding = editor.Begin("fixture", original, baseline);

            // 1、初始化默认字段不算实际修改；编辑和恢复按候选与原始文档的差异判断。
            Require(!editor.HasDocumentChanges(binding, "fixture", baseline), "Default readback marked as modified");
            var changed = (JObject)baseline.DeepClone();
            changed["Title"] = "B";
            Require(editor.HasDocumentChanges(binding, "fixture", changed), "Document change not detected");
            changed["Title"] = "A";
            Require(!editor.HasDocumentChanges(binding, "fixture", changed), "Restored readback still modified");
            changed["Flag"] = true;
            Require(editor.HasDocumentChanges(binding, "fixture", changed), "New explicit value not detected");

            // 2、两类恢复快照必须保留各自语义，外部修改不能污染内部基线。
            var source = editor.GetOriginalSnapshot(binding, "fixture");
            var readback = editor.GetInitialReadbackSnapshot(binding, "fixture");
            Require(JToken.DeepEquals(source, original) && JToken.DeepEquals(readback, baseline)
                && source.Property("Flag") == null && readback.Property("Flag") != null,
                "Original and initial readback snapshots confused");
            source["Items"][0]["Remark"] = "outside";
            readback["Title"] = "outside";
            Require(JToken.DeepEquals(editor.GetOriginalSnapshot(binding, "fixture"), original)
                && JToken.DeepEquals(editor.GetInitialReadbackSnapshot(binding, "fixture"), baseline),
                "Recovery snapshot shared mutable state");

            // 3、无法生成候选的回读不能被解释为未修改；恢复快照仍完整。
            var invalid = (JObject)baseline.DeepClone();
            invalid["Items"][0]["Name"] = "Y";
            Throws<InvalidOperationException>(() => editor.HasDocumentChanges(binding, "fixture", invalid));
            invalid = (JObject)baseline.DeepClone();
            invalid.Remove("Title");
            Throws<InvalidOperationException>(() => editor.HasDocumentChanges(binding, "fixture", invalid));
            Throws<ArgumentNullException>(() => editor.HasDocumentChanges(binding, "fixture", null));
            Require(!editor.HasDocumentChanges(binding, "fixture", editor.GetInitialReadbackSnapshot(binding, "fixture")),
                "Rejected readback contaminated initial snapshot");

            // 4、恢复查询与变化查询均受同一绑定身份保护；取消后旧身份不可复用。
            Throws<InvalidOperationException>(() => editor.GetOriginalSnapshot(binding, "Fixture"));
            Throws<InvalidOperationException>(() => editor.GetInitialReadbackSnapshot(binding, "other"));
            editor.Reset();
            Throws<InvalidOperationException>(() => editor.HasDocumentChanges(binding, "fixture", baseline));
            Throws<InvalidOperationException>(() => editor.GetOriginalSnapshot(binding, "fixture"));
            Throws<InvalidOperationException>(() => editor.GetInitialReadbackSnapshot(binding, "fixture"));
            var reopened = editor.Begin("fixture", original, baseline);
            Throws<InvalidOperationException>(() => editor.GetOriginalSnapshot(binding, "fixture"));
            Require(!editor.HasDocumentChanges(reopened, "fixture", baseline), "Reopened document marked as modified");

            // 5、实际候选等于原始值时不报修改，即使回读与初始显示值不同。
            var originalWithDefault = JObject.Parse("{'Flag':true}");
            var initialDefault = JObject.Parse("{'Flag':false}");
            var current = JObject.Parse("{'Flag':true}");
            var other = editor.Begin("different", originalWithDefault, initialDefault);
            Require(!editor.HasDocumentChanges(other, "different", current), "Equivalent candidate marked as modified");
        }

        /// <summary>HW-M01：核对相机和振镜离线配置清单的统一展示，不访问真实设备。</summary>
        private static void UnifiedDeviceInventoryOverview()
        {
            var assembly = new DeviceAssembly();
            // 1、人工资料包含跨类别重复 Key、同名记录、配置缺失及全局问题。
            assembly.Cameras.Add(new CameraAssembly
            {
                Key = "shared", Device = new CameraDeviceFile { Key = "shared", Name = "同名资料", Enabled = true }
            });
            assembly.Galvos.Add(new GalvoAssembly
            {
                Key = "shared", Device = new GalvoDeviceFile { Key = "shared", Name = "同名资料", Enabled = false }
            });
            assembly.Galvos.Add(new GalvoAssembly { Key = "missing" });
            assembly.Issues.Add(new AssemblyIssue("shared", AssemblyResourceType.Device, null, "Key", "fixture"));
            assembly.Issues.Add(new AssemblyIssue(null, AssemblyResourceType.DeviceConfig, null, "Key", "global fixture"));

            // 2、两类节点沿用同一身份展示规则；原始配置与导航身份保持不变。
            var items = DeviceSettingsViewModelBuilder.BuildDeviceList(assembly);
            var cameraCaption = DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[0]);
            var galvoCaption = DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[1]);
            Require(cameraCaption.Contains("[shared]") && cameraCaption.Contains("[C0]")
                && galvoCaption.Contains("[shared]") && galvoCaption.Contains("[G0]")
                && cameraCaption != galvoCaption && items[1].Key == "shared"
                && items[1].Id == "G0", "Unified configuration captions lost original identity");
            Require(DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[2]).Contains("配置缺失"),
                "Missing galvo configuration not displayed");

            // 3、概览按清单条目而非唯一 Key 计数，诊断不重复累加。
            // 全局装配表与设备树使用同一身份文案；缺失引用仍保留原始行。
            var overview = DeviceSettingsViewModelBuilder.BuildAssemblyView(assembly, "fixture.json");
            Require(overview.CameraRows.Count == 1 && overview.GalvoRows.Count == 2
                && overview.CameraRows[0][0] == cameraCaption && overview.GalvoRows[0][0] == galvoCaption
                && overview.GalvoRows[1][0] == DeviceSettingsViewModelBuilder.BuildDeviceCaption(items[2])
                && overview.CameraRows[0].Length == 4 && overview.GalvoRows[0].Length == 3
                && overview.CameraRows[0][1] == null && overview.GalvoRows[1][1] == null
                && overview.ConfigPath == "fixture.json", "Assembly overview lost row identity or missing declarations");
            var summary = DeviceSettingsViewModelBuilder.BuildAssemblyOverview(assembly);
            Require(overview.Summary == summary, "Assembly table statistics differ");
            Require(summary.Contains("1 条相机配置") && summary.Contains("2 条振镜配置")
                && summary.Contains("配置启用 1") && summary.Contains("配置禁用 1")
                && summary.Contains("文件缺失 1") && summary.Contains("配置状态未知 0")
                && summary.Contains("重复 Key 条目 2") && summary.Contains("装配问题 2"),
                "Unified inventory overview counts differ");
            // 4、异常的原始路径仍可浏览；只展示声明，不打开、不纠正任何文件。
            var malformed = new DeviceAssembly();
            malformed.Galvos.Add(new GalvoAssembly
            {
                Key = "fixture",
                Reference = new GalvoAssemblyConfig
                {
                    ConfigPath = "sample/folder/document.json",
                    CorrectionPath = "sample/invalid\u0000name.txt"
                }
            });
            var malformedView = DeviceSettingsViewModelBuilder.BuildAssemblyView(malformed, "fixture.json");
            Require(malformedView.GalvoRows[0][1] == "document.json"
                && malformedView.GalvoRows[0][2] == malformed.Galvos[0].Reference.CorrectionPath,
                "Malformed declared path prevents browsing or loses source text");
            var empty = DeviceSettingsViewModelBuilder.BuildAssemblyOverview(new DeviceAssembly());
            Require(empty.Contains("0 条相机配置") && empty.Contains("0 条振镜配置")
                && empty.Contains("装配问题 0") && !empty.Contains("装配关系正常"),
                "Empty configuration overview inferred operational status");
        }

        /// <summary>HW-M03：核对公共资料描述和正式设置视图模型的只读文本一致性。</summary>
        private static void SharedCameraConfigurationText()
        {
            // 1、使用已有厂家资料示例，验证公共格式器与 Settings 的文本完全一致。
            var modules = new OfflineCameraModuleCatalog(new[]
            {
                KwmOfflineModule.Describe(), RvbOfflineModule.Describe()
            });
            foreach (var row in modules.Rows)
            {
                var profile = row.Example;
                var device = new CameraDeviceFile
                {
                    Brand = profile.Brand, CameraType = profile.CameraType
                };
                var text = OfflineCameraConfigurationText.Describe(profile);
                Require(text == DeviceSettingsViewModelBuilder.BuildCameraOfflineSummary(device)
                    && text.Contains("原始声明：" + profile.Brand + " · " + profile.CameraType)
                    && text.Contains("实际设备支持未验证"), "Shared camera configuration text diverged");
            }

            // 2、未知声明保持原样；缺失声明独立展示，不推断厂家支持。
            var unknown = CameraConfigurationProfile.FromDeclaration(" fixture ", "Unknown");
            var unknownText = OfflineCameraConfigurationText.Describe(unknown);
            Require(unknownText.Contains("原始声明： fixture  · Unknown")
                && unknownText.Contains("未知配置格式") && unknownText.Contains("未知成像类型"),
                "Unknown camera declaration was normalized");
            Require(OfflineCameraConfigurationText.Describe(
                CameraConfigurationProfile.FromDeclaration(null, null)).Contains("原始声明：— · —")
                && OfflineCameraConfigurationText.Describe(null) == "设备配置缺失",
                "Missing camera declaration differs from missing document");
            Require(typeof(OfflineCameraConfigurationText).Assembly == typeof(OfflineCameraModuleCatalog).Assembly,
                "Shared description outside camera public assembly");
        }

        /// <summary>验证设备配置清单的缺失身份与文件声明差异，仅使用人工资料。</summary>
        private static void DeviceInventoryIdentityDiagnostics()
        {
            var assembly = new DeviceAssembly();
            assembly.Cameras.Add(new CameraAssembly { Key = " ", Device = new CameraDeviceFile { Key = "source", Name = "资料" } });
            assembly.Cameras.Add(new CameraAssembly { Key = null, Device = new CameraDeviceFile { Key = null, Name = "资料" } });
            assembly.Galvos.Add(new GalvoAssembly { Key = "fixture", Device = new GalvoDeviceFile { Key = "Fixture", Name = "资料" } });
            assembly.Galvos.Add(new GalvoAssembly { Key = "missing" });

            // 1、Model 清单持有统一诊断；缺失文件不推断文件 Key，大小写差异保留。
            var inventory = OfflineDeviceInventory.FromAssembly(assembly);
            Require(inventory.Items[0].HasMissingKey && inventory.Items[0].HasFileKeyMismatch
                && inventory.Items[1].HasMissingKey && !inventory.Items[1].HasFileKeyMismatch
                && inventory.Items[2].HasFileKeyMismatch && !inventory.Items[2].HasMissingKey
                && !inventory.Items[3].HasFileKeyMismatch, "Model identity diagnostics differ");
            // 2、验证已有 Settings 投影复用公共诊断，而不是重新解释原始声明。
            var items = DeviceSettingsViewModelBuilder.BuildDeviceList(assembly);
            for (int i = 0; i < items.Count; i++)
            {
                Require(items[i].HasMissingKey == inventory.Items[i].HasMissingKey
                    && items[i].HasFileKeyMismatch == inventory.Items[i].HasFileKeyMismatch,
                    "Identity projection differs from Model");
            }
            Require(items[0].HasMissingKey && items[0].HasFileKeyMismatch && items[0].FileKey == "source"
                && items[1].HasMissingKey && !items[1].HasFileKeyMismatch
                && items[2].HasFileKeyMismatch && !items[2].HasMissingKey
                && !items[3].HasFileKeyMismatch, "Configuration identity diagnostics differ");

            // 2、设备树与全局装配表共享诊断文案，缺少身份的同名记录仍能区分。
            var captions = items.Select(DeviceSettingsViewModelBuilder.BuildDeviceCaption).ToArray();
            Require(captions[0].Contains("Key 缺失") && captions[0].Contains("[C0]")
                && captions[0].Contains("文件 Key 不一致（source）")
                && captions[1].Contains("[C1]") && captions[0] != captions[1]
                && captions[2].Contains("文件 Key 不一致（Fixture）")
                && !captions[3].Contains("文件 Key 不一致"), "Identity caption lost source declarations");
            var overview = DeviceSettingsViewModelBuilder.BuildAssemblyView(assembly, "fixture.json");
            Require(overview.CameraRows[0][0] == captions[0] && overview.CameraRows[1][0] == captions[1]
                && overview.GalvoRows[0][0] == captions[2] && overview.GalvoRows[1][0] == captions[3],
                "Overview and tree identity diagnostics diverged");
            Require(assembly.Cameras[0].Key == " " && assembly.Galvos[0].Device.Key == "Fixture",
                "Display modified source configuration");
        }

        /// <summary>普通内存测试对象，用于验证引用所有权，不代表设备。</summary>
        private sealed class ProgramMarker : IDisposable
        {
            /// <summary>记录是否有人调用了测试对象的 Dispose。</summary>
            public bool Disposed { get; private set; }
            /// <summary>仅更新内存标记，不释放任何外部资源。</summary>
            public void Dispose() { Disposed = true; }
        }
    }
}
