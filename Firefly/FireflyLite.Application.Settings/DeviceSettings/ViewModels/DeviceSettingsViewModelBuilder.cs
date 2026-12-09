using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using FireflyLite.Model.Devices;
using FireflyLite.Hardware.Camera.Base;

namespace FireflyLite.Application.Settings.DeviceSettings.ViewModels
{
    /// <summary>
    /// 把装配结果（业务模型）转成界面直接能显示的视图模型。
    /// 全是纯函数：不读文件、不碰控件，所以可以脱离界面直接做单元测试。
    /// 界面上看到的每一个字（单双目、是否、单位、状态）都在这里决定。
    /// </summary>
    public static class DeviceSettingsViewModelBuilder
    {
        #region 字段

        /// <summary>
        /// 没有对应内容时显示的占位。
        /// </summary>
        private const string Dash = "—";

        /// <summary>
        /// 数值显示格式，和 MatrixGrid 保持一致。
        /// </summary>
        private const string NumberFormat = "G10";

        #endregion

        #region 列表与详情

        /// <summary>从统一离线装配清单生成现有设备列表，保留装配顺序。</summary>
        /// <param name="assembly">已读取的离线装配结果。</param>
        /// <returns>相机在前、振镜在后的列表项；不推断在线状态。</returns>
        public static List<DeviceListItem> BuildDeviceList(DeviceAssembly assembly)
        {
            return BuildDeviceListFromInventory(OfflineDeviceInventory.FromAssembly(assembly));
        }

        /// <summary>将只读资源快照转换为 Settings 的列表视图模型。</summary>
        /// <param name="inventory">统一离线设备清单。</param>
        /// <returns>供当前界面绑定的独立列表。</returns>
        /// <exception cref="ArgumentNullException">清单为空。</exception>
        public static List<DeviceListItem> BuildDeviceListFromInventory(OfflineDeviceInventory inventory)
        {
            if (inventory == null) throw new ArgumentNullException(nameof(inventory));

            // 1、保持原始类别及装配索引，不使用业务 Key 合并或排序。
            // 2、仅转换展示字段；未知启用状态不默认置为 false。
            return inventory.Items.Select(item => new DeviceListItem
            {
                Id = NavigationId(item),
                Key = item.Key,
                Name = string.IsNullOrWhiteSpace(item.Name) ? item.Key : item.Name,
                Kind = item.Kind == OfflineDeviceKind.Camera ? DeviceKind.Camera : DeviceKind.Galvo,
                Subtitle = item.Kind == OfflineDeviceKind.Camera
                    ? (item.HasDeviceFile ? OrDash(item.Brand) + " · " + CameraTypeText(item.CameraType) : "相机")
                    : "振镜",
                ConfiguredEnabled = item.ConfiguredEnabled,
                HasDeviceFile = item.HasDeviceFile,
                FileKey = item.FileKey,
                // 复用 Model 清单中的身份诊断，展示层不再独立判断文件声明。
                HasFileKeyMismatch = item.HasFileKeyMismatch,
                HasDuplicateKey = item.HasDuplicateKey,
                // 问题按原始 Key 关联，不为无身份的条目猜测问题归属。
                IssueCount = item.KeyIssues.Count
            }).ToList();
        }

        /// <summary>生成现有设备树节点的离线状态文案。</summary>
        /// <param name="item">当前列表项。</param>
        /// <returns>名称、配置状态和诊断提示；不表示在线状态。</returns>
        public static string BuildDeviceCaption(DeviceListItem item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));

            // 1、沿用名称及原有问题数展示；缺少名称时使用占位。
            string caption = OrDash(item.Name);

            // 相机与振镜统一展示原始配置 Key，便于区分同名记录；不改变导航身份。
            if (!string.IsNullOrWhiteSpace(item.Key)
                && !string.Equals(item.Name, item.Key, StringComparison.Ordinal))
                caption += " [" + item.Key + "]";

            // 相机配置的厂家及成像类别来自已有副标题，不从设备名称推断。
            // 缺失文件时不附加厂家信息；未知声明仍由原视图模型保留。
            if (item.Kind == DeviceKind.Camera && item.HasDeviceFile
                && !string.IsNullOrWhiteSpace(item.Subtitle))
                caption += " · " + item.Subtitle;

            if (item.IssueCount > 0)
                caption += "（" + item.IssueCount.ToString(CultureInfo.InvariantCulture) + "）";

            // 2、配置文件缺失、未知启用意愿及禁用分别展示。
            if (!item.HasDeviceFile) caption += " · 配置缺失";
            else if (!item.ConfiguredEnabled.HasValue) caption += " · 配置状态未知";
            else if (!item.ConfiguredEnabled.Value) caption += " · 配置禁用";
            else caption += " · 配置启用";

            // 3、重复身份独立提示，不把共享诊断解释为该行独有的问题。
            if (item.HasDuplicateKey)
            {
                caption += " · 重复 Key";
                // 当前行编号只帮助区分本次清单中的重复项，不是新的持久化身份。
                if (!string.IsNullOrWhiteSpace(item.Id))
                    caption += " [" + item.Id + "]";
            }
            // 4、缺失身份及文件声明不一致直接显示在只读清单，不自动纠正原始 Key。
            if (item.HasMissingKey)
            {
                caption += " · Key 缺失";
                if (!string.IsNullOrWhiteSpace(item.Id)) caption += " [" + item.Id + "]";
            }
            if (item.HasFileKeyMismatch)
                caption += " · 文件 Key 不一致（" + OrDash(item.FileKey) + "）";
            return caption;
        }

        /// <summary>刷新后恢复唯一且类别一致的离线设备身份；身份不确定时回到装配概览。</summary>
        /// <param name="items">本次刷新后的设备列表。</param>
        /// <param name="previousId">刷新前的界面行标识。</param>
        /// <param name="previous">刷新前的设备列表项；首次加载时为空。</param>
        /// <returns>新的行标识或装配概览标识。</returns>
        public static string ResolveReloadSelection(IList<DeviceListItem> items, string previousId,
            DeviceListItem previous)
        {
            if (items == null) throw new ArgumentNullException(nameof(items));

            // 1、空清单或原先选中概览时继续展示概览；首次加载保留原有首项行为。
            if (items.Count == 0 || previousId == AssemblyViewData.NavigationId)
                return AssemblyViewData.NavigationId;
            if (previous == null && string.IsNullOrEmpty(previousId)) return items[0].Id;

            // 2、刷新前身份已经不明确时，不用旧索引或第一条同名记录替代。
            if (previous == null || previous.Id != previousId || previous.HasDuplicateKey
                || string.IsNullOrWhiteSpace(previous.Key))
                return AssemblyViewData.NavigationId;

            // 3、刷新后仍须全局唯一且类别一致；索引变化不影响唯一 Key 的恢复。
            var matches = items.Where(item => string.Equals(item.Key, previous.Key,
                StringComparison.Ordinal)).Take(2).ToArray();
            return matches.Length == 1 && !matches[0].HasDuplicateKey && matches[0].Kind == previous.Kind
                ? matches[0].Id : AssemblyViewData.NavigationId;
        }

        /// <summary>
        /// 生成一台设备的详情。
        /// </summary>
        /// <param name="assembly">装配结果。</param>
        /// <param name="deviceId">设备行标识，形如 C0、G1。</param>
        /// <returns>设备详情；找不到这台设备时为 null。</returns>
        public static DeviceDetail BuildDetail(DeviceAssembly assembly, string deviceId)
        {
            // 1、用行标识定位，不用 Key。两台设备 Key 重复时，点第二台仍显示第二台。
            int index;
            if (TryIndex(deviceId, 'C', out index) && index >= 0 && index < assembly.Cameras.Count)
            {
                return BuildCameraDetail(assembly, assembly.Cameras[index]);
            }

            if (TryIndex(deviceId, 'G', out index) && index >= 0 && index < assembly.Galvos.Count)
            {
                return BuildGalvoDetail(assembly, assembly.Galvos[index]);
            }

            return null;
        }

        /// <summary>
        /// 生成全部装配问题行，顺序与装配时发现的顺序一致。
        /// </summary>
        /// <param name="assembly">装配结果。</param>
        /// <returns>问题行。</returns>
        public static List<IssueRow> BuildIssues(DeviceAssembly assembly)
        {
            // 1、使用统一离线清单保留全部诊断，并按原始 Key 建立候选索引。
            // 空 Key、重复 Key 都不能唯一对应某个列表行，不自动选择第一台设备。
            OfflineDeviceInventory inventory = OfflineDeviceInventory.FromAssembly(assembly);
            var candidates = inventory.Items
                .Where(item => !string.IsNullOrWhiteSpace(item.Key))
                .ToLookup(item => item.Key, StringComparer.Ordinal);

            // 2、保持诊断原始顺序及字段；仅在候选唯一时提供跳转标识。
            return inventory.Issues.Select(issue =>
            {
                var matches = string.IsNullOrWhiteSpace(issue.DeviceKey)
                    ? new OfflineDeviceInventoryItem[0]
                    : candidates[issue.DeviceKey].Take(2).ToArray();
                // 区分整份配置问题与明确传入的空白 Key；原始字段仍完整保留。
                string deviceText = issue.DeviceKey == null ? "整份配置" :
                    string.IsNullOrWhiteSpace(issue.DeviceKey) ? "空白 Key（无法定位）" : issue.DeviceKey;
                if (matches.Length > 1)
                {
                    deviceText += "（重复 Key，无法唯一定位）";
                }

                return new IssueRow
                {
                    DeviceId = matches.Length == 1 ? NavigationId(matches[0]) : null,
                    ResourceId = issue.ResourceType.ToString(),
                    DeviceKey = issue.DeviceKey,
                    DeviceText = deviceText,
                    ResourceText = ResourceTypeText(issue.ResourceType),
                    Field = issue.FieldName,
                    Message = issue.Message,
                    FilePath = issue.FilePath
                };
            }).ToList();
        }

        /// <summary>
        /// 全局装配页底部说明。
        /// </summary>
        /// <param name="assembly">装配结果。</param>
        /// <returns>概览文字。</returns>
        public static string BuildAssemblyOverview(DeviceAssembly assembly)
        {
            return BuildAssemblyOverviewFromInventory(OfflineDeviceInventory.FromAssembly(assembly));
        }

        /// <summary>从同一次只读清单生成统计文本，避免重复投影。</summary>
        /// <param name="inventory">本次装配的配置清单。</param>
        /// <returns>仅表示配置和诊断的概览文字。</returns>
        private static string BuildAssemblyOverviewFromInventory(OfflineDeviceInventory inventory)
        {
            // 1、保留缺失配置及重复条目，不按 Key 合并。
            int cameraCount = inventory.Items.Count(item => item.Kind == OfflineDeviceKind.Camera);
            int galvoCount = inventory.Items.Count(item => item.Kind == OfflineDeviceKind.Galvo);
            int enabledCount = inventory.Items.Count(item => item.HasDeviceFile && item.ConfiguredEnabled == true);
            int disabledCount = inventory.Items.Count(item => item.HasDeviceFile && item.ConfiguredEnabled == false);
            int missingCount = inventory.Items.Count(item => !item.HasDeviceFile);
            int unknownCount = inventory.Items.Count(item => item.HasDeviceFile && !item.ConfiguredEnabled.HasValue);
            int duplicateCount = inventory.Items.Count(item => item.HasDuplicateKey);

            // 2、配置意愿不是运行状态；重复项按清单行计数，诊断按原始集合计数。
            string head = cameraCount + " 条相机配置 · " + galvoCount + " 条振镜配置";
            // 按统计类别分行，窄窗口中仍可换行查看完整文字。
            string counts = "配置启用 " + enabledCount + " · 配置禁用 " + disabledCount
                + " · 文件缺失 " + missingCount + " · 配置状态未知 " + unknownCount;

            // 3、仅描述已经记录的问题，不将没有诊断解释为真实设备正常或在线。
            return head + Environment.NewLine + counts + Environment.NewLine
                + "重复 Key 条目 " + duplicateCount + " · 装配问题 " + inventory.Issues.Count;
        }

        /// <summary>
        /// 从同一次离线装配结果构建全局概览。配置身份与设备树使用同一展示规则，
        /// 保留原始引用顺序，不读取文件、不修改配置或推断实际设备状态。
        /// </summary>
        /// <param name="assembly">已读取的装配结果，调用期间不得并发修改。</param>
        /// <param name="displayConfigPath">调用方提供的配置来源展示路径。</param>
        /// <returns>供现有全局装配控件绑定的独立展示数据。</returns>
        /// <exception cref="ArgumentNullException">装配结果为空。</exception>
        public static AssemblyViewData BuildAssemblyView(DeviceAssembly assembly, string displayConfigPath)
        {
            // 1、一次投影后同时生成身份文案和统计，避免 Presenter 再实现名称回退逻辑。
            var inventory = OfflineDeviceInventory.FromAssembly(assembly);
            var items = BuildDeviceListFromInventory(inventory);
            var view = new AssemblyViewData
            {
                ConfigPath = displayConfigPath,
                PlyPath = OrDash(assembly.PlyPath),
                StlPath = OrDash(assembly.StlPath),
                Summary = BuildAssemblyOverviewFromInventory(inventory)
            };

            // 2、按清单类别和本次索引读取原始引用；重复 Key 不合并，不重新定位资源。
            for (int i = 0; i < inventory.Items.Count; i++)
            {
                var item = inventory.Items[i];
                string caption = BuildDeviceCaption(items[i]);
                if (item.Kind == OfflineDeviceKind.Camera)
                {
                    var reference = assembly.Cameras[item.AssemblyIndex].Reference;
                    view.CameraRows.Add(new[]
                    {
                        caption, reference?.Capture?.Key, reference?.Intrinsic?.Key, reference?.Extrinsic?.Key
                    });
                }
                else
                {
                    var reference = assembly.Galvos[item.AssemblyIndex].Reference;
                    view.GalvoRows.Add(new[]
                    {
                        caption, AssemblyFileName(reference?.ConfigPath), AssemblyFileName(reference?.CorrectionPath)
                    });
                }
            }
            return view;
        }

        /// <summary>从声明路径截取展示文件名，不解析、检查或打开文件。</summary>
        /// <param name="path">原始声明路径。</param>
        /// <returns>原路径末尾名称；空白路径返回 null。</returns>
        private static string AssemblyFileName(string path)
        {
            if (string.IsNullOrWhiteSpace(path)) return null;
            // 1、正常声明沿用原来的文件名展示规则。
            try
            {
                return System.IO.Path.GetFileName(path.Replace('/', System.IO.Path.DirectorySeparatorChar));
            }
            catch (ArgumentException)
            {
                // 2、非法路径字符属于源资料问题；保留完整原文，避免只读概览因此无法打开。
                // 不修改、不尝试解析为实际文件路径，也不将其视作有效资源。
                return path;
            }
        }

        /// <summary>
        /// 把资源类型转成界面文字。
        /// </summary>
        /// <param name="type">资源类型。</param>
        /// <returns>显示文字。</returns>
        public static string ResourceTypeText(AssemblyResourceType type)
        {
            // 1、按已知类型返回中文；未知类型退回枚举名。
            switch (type)
            {
                case AssemblyResourceType.DeviceConfig:
                    return "装配文件";
                case AssemblyResourceType.Device:
                    return "设备文件";
                case AssemblyResourceType.Capture:
                    return "采集参数";
                case AssemblyResourceType.Intrinsic:
                    return "内参标定";
                case AssemblyResourceType.Extrinsic:
                    return "外参标定";
                case AssemblyResourceType.Correction:
                    return "校正文件";
                default:
                    return type.ToString();
            }
        }

        #endregion

        #region 详情构建

        /// <summary>
        /// 生成相机详情：设备信息加四行装配资源（设备文件、采集参数、内参、外参）。
        /// </summary>
        /// <param name="assembly">装配结果。</param>
        /// <param name="camera">相机装配项。</param>
        /// <returns>相机详情。</returns>
        private static DeviceDetail BuildCameraDetail(DeviceAssembly assembly, CameraAssembly camera)
        {
            CameraAssemblyConfig reference = camera.Reference;
            DeviceDetail detail = NewDetail(assembly, camera.Key, camera.Device == null ? null : camera.Device.Name, CameraSubtitle(camera.Device), DeviceKind.Camera);
            // 1、设备文件（内容在 CameraDeviceControl，不再单独占一块“设备信息”区）。
            detail.Resources.Add(BuildRow(
                assembly, camera.Key, AssemblyResourceType.Device,
                camera.Key, reference == null ? null : reference.ConfigPath,
                camera.Device != null, true,
                () => WithData(new ResourceContent { OfflineSummary = BuildCameraOfflineSummary(camera.Device) }, camera.Device)));

            // 2、采集参数。
            ResourceReference capture = reference == null ? null : reference.Capture;
            detail.Resources.Add(BuildRow(
                assembly, camera.Key, AssemblyResourceType.Capture,
                capture == null ? null : capture.Key, capture == null ? null : capture.Path,
                camera.Capture != null, capture != null,
                () => WithData(CaptureContent(camera.Capture), camera.Capture)));

            // 3、内参。
            ResourceReference intrinsic = reference == null ? null : reference.Intrinsic;
            detail.Resources.Add(BuildRow(
                assembly, camera.Key, AssemblyResourceType.Intrinsic,
                intrinsic == null ? null : intrinsic.Key, intrinsic == null ? null : intrinsic.Path,
                camera.Intrinsic != null, intrinsic != null,
                () => WithData(IntrinsicContent(camera.Intrinsic), camera.Intrinsic)));

            // 4、外参。外参是可选的：没写就是“未配置”，不算异常。
            ResourceReference extrinsic = reference == null ? null : reference.Extrinsic;
            detail.Resources.Add(BuildRow(
                assembly, camera.Key, AssemblyResourceType.Extrinsic,
                extrinsic == null ? null : extrinsic.Key, extrinsic == null ? null : extrinsic.Path,
                camera.Extrinsic != null, extrinsic != null,
                () => ExtrinsicContent(camera.Extrinsic)));

            CompleteDetailDisplay(detail);
            return detail;
        }

        /// <summary>
        /// 生成振镜详情：设备信息加两行装配资源（设备文件、校正文件）。
        /// </summary>
        /// <param name="assembly">装配结果。</param>
        /// <param name="galvo">振镜装配项。</param>
        /// <returns>振镜详情。</returns>
        private static DeviceDetail BuildGalvoDetail(DeviceAssembly assembly, GalvoAssembly galvo)
        {
            GalvoAssemblyConfig reference = galvo.Reference;
            DeviceDetail detail = NewDetail(assembly, galvo.Key, galvo.Device == null ? null : galvo.Device.Name, "振镜", DeviceKind.Galvo);
            // 1、设备文件（内容在 GalvoDeviceControl）。
            detail.Resources.Add(BuildRow(
                assembly, galvo.Key, AssemblyResourceType.Device,
                galvo.Key, reference == null ? null : reference.ConfigPath,
                galvo.Device != null, true,
                () => WithData(new ResourceContent(), galvo.Device)));

            // 2、校正文件。它是二进制文件，没有业务 Key，所以 Key 列显示“—”；
            //    路径原样显示装配里写的，完整路径放进内容里。
            detail.Resources.Add(BuildRow(
                assembly, galvo.Key, AssemblyResourceType.Correction,
                null, reference == null ? null : reference.CorrectionPath,
                galvo.CorrectionFullPath != null,
                reference != null && !string.IsNullOrWhiteSpace(reference.CorrectionPath),
                () => WithData(CorrectionContent(galvo.CorrectionFullPath), galvo.CorrectionFullPath)));

            CompleteDetailDisplay(detail);
            return detail;
        }

        /// <summary>
        /// 创建详情并填好标题和状态。
        /// </summary>
        /// <param name="assembly">装配结果。</param>
        /// <param name="key">设备 Key。</param>
        /// <param name="name">显示名称。</param>
        /// <param name="subtitle">副标题。</param>
        /// <param name="kind">设备种类。</param>
        /// <returns>已填标题与状态的详情。</returns>
        private static DeviceDetail NewDetail(DeviceAssembly assembly, string key, string name, string subtitle, DeviceKind kind)
        {
            // 1、按问题数写状态文案。
            int issues = CountIssues(assembly, key);
            string scope = kind == DeviceKind.Camera ? "当前相机" : "当前振镜";
            return new DeviceDetail
            {
                Key = key,
                Kind = kind,
                Title = OrDash(string.IsNullOrWhiteSpace(name) ? key : name),
                Subtitle = subtitle,
                IsOk = issues == 0 && !string.IsNullOrWhiteSpace(key),
                StatusText = scope + " · 已记录问题 " + issues.ToString(CultureInfo.InvariantCulture)
            };
        }

        /// <summary>在资源行生成后完善只读详情的显示摘要。</summary>
        /// <param name="detail">已生成资源列表的详情视图模型。</param>
        private static void CompleteDetailDisplay(DeviceDetail detail)
        {
            // 1、空白身份没有可归属的设备诊断，不能用零问题表示配置已验证。
            if (string.IsNullOrWhiteSpace(detail.Key))
                detail.StatusText += " · Key 缺失";

            // 2、复用现有资源行的展示结果；仅影响详情标题文字及颜色。
            // 不新增业务校验，不改变资源对象、配置文件或运行许可。
            int resourceIssues = detail.Resources.Count(row => !row.IsOk);
            if (resourceIssues > 0)
                detail.StatusText += " · 资源异常 " + resourceIssues.ToString(CultureInfo.InvariantCulture);
            detail.IsOk = detail.IsOk && resourceIssues == 0;
        }

        /// <summary>
        /// 生成“装配资源”表的一行。
        /// 状态：未写且可选为“未配置”，未写且必需为“缺失”，写了但没读出来为“加载失败”，读出来仍有问题为“校验异常”，否则“正常”。
        /// </summary>
        /// <param name="assembly">装配结果，用来数这一行的问题。</param>
        /// <param name="deviceKey">设备 Key。</param>
        /// <param name="type">资源类型。</param>
        /// <param name="key">装配里写的资源 Key，没有时为 null。</param>
        /// <param name="path">装配里写的原始路径，没有时为 null。</param>
        /// <param name="loaded">资源内容是否已经读出来。</param>
        /// <param name="configured">装配里是否写了这一项。</param>
        /// <param name="buildContent">生成内容的方法，只在资源读出来时才调用。</param>
        /// <returns>资源行。</returns>
        private static ResourceRow BuildRow(
            DeviceAssembly assembly,
            string deviceKey,
            AssemblyResourceType type,
            string key,
            string path,
            bool loaded,
            bool configured,
            System.Func<ResourceContent> buildContent)
        {
            // 空白身份不关联全局或未归属诊断，与公共只读清单保持一致。
            int issues = string.IsNullOrWhiteSpace(deviceKey) ? 0 : assembly.Issues.Count(i => i.DeviceKey == deviceKey && i.ResourceType == type);
            ResourceRow row = new ResourceRow
            {
                Id = type.ToString(),
                TypeText = ResourceTypeText(type),
                Key = string.IsNullOrWhiteSpace(key) ? Dash : key,
                Path = string.IsNullOrWhiteSpace(path) ? Dash : path,
            };

            // 1、状态。外参可以不配，其余资源没写就是缺失。
            bool optional = type == AssemblyResourceType.Extrinsic;
            if (!configured)
            {
                row.StatusText = optional ? "未配置" : "缺失";
                row.IsOk = optional;
            }
            else if (!loaded)
            {
                row.StatusText = "加载失败";
                row.IsOk = false;
            }
            else if (issues > 0)
            {
                row.StatusText = "校验异常（" + issues + "）";
                row.IsOk = false;
            }
            else
            {
                row.StatusText = "正常";
                row.IsOk = true;
            }

            // 2、内容。没配置或没读出来时给提示，读出来才生成真正的内容。
            ResourceContent content = new ResourceContent();
            if (!configured)
            {
                content.Message = "装配里没有配置这一项。";
            }
            else if (!loaded)
            {
                content.Message = "资源没有读出来，原因见下方“装配问题”。";
            }
            else
            {
                content = buildContent();
                if (issues > 0)
                {
                    content.Message = "这一项有 " + issues + " 个问题，见下方“装配问题”。";
                }
            }

            row.Content = content;
            return row;
        }

        #endregion

        #region 定位与统计

        /// <summary>
        /// 解析 C0、G1 这种行标识。前缀不符或后面不是数字时返回 false。
        /// </summary>
        /// <param name="deviceId">行标识。</param>
        /// <param name="prefix">期望前缀，如 'C' 或 'G'。</param>
        /// <param name="index">解析出的下标。</param>
        /// <returns>解析成功为 true。</returns>
        private static bool TryIndex(string deviceId, char prefix, out int index)
        {
            // 1、前缀不符或为空则失败。
            index = -1;
            if (string.IsNullOrEmpty(deviceId) || deviceId[0] != prefix)
            {
                return false;
            }

            // 2、解析后再核对规范化行标识，拒绝前导零及解析器可能忽略的尾部字符。
            // 仅接受当前列表实际生成的 C/G 行编号，不用非规范别名定位资料。
            int parsed;
            if (!int.TryParse(deviceId.Substring(1), NumberStyles.None, CultureInfo.InvariantCulture, out parsed)
                || !string.Equals(deviceId, prefix.ToString() + parsed.ToString(CultureInfo.InvariantCulture),
                    StringComparison.Ordinal))
                return false;

            index = parsed;
            return true;
        }

        /// <summary>根据离线清单内的类别和装配索引生成现有界面行标识。</summary>
        /// <param name="item">唯一匹配的离线资源清单条目。</param>
        /// <returns>当前装配中的 C/G 行标识；不是持久化设备身份。</returns>
        private static string NavigationId(OfflineDeviceInventoryItem item)
        {
            // 按现有列表协议保留 C/G 前缀，索引格式不受系统区域设置影响。
            return (item.Kind == OfflineDeviceKind.Camera ? "C" : "G")
                + item.AssemblyIndex.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 统计一台设备的问题数。
        /// </summary>
        /// <param name="assembly">装配结果。</param>
        /// <param name="deviceKey">设备 Key。</param>
        /// <returns>问题条数。</returns>
        private static int CountIssues(DeviceAssembly assembly, string deviceKey)
        {
            // 1、只关联非空原始 Key；空白及全局诊断保留在全局问题清单。
            return string.IsNullOrWhiteSpace(deviceKey) ? 0 : assembly.Issues.Count(i => i.DeviceKey == deviceKey);
        }

        /// <summary>
        /// 相机副标题：品牌 · 单双目。设备文件没读出来时是“相机”。
        /// </summary>
        /// <param name="device">相机设备文件。</param>
        /// <returns>副标题文字。</returns>
        private static string CameraSubtitle(CameraDeviceFile device)
        {
            // 1、设备未读出时退回“相机”。
            if (device == null)
            {
                return "相机";
            }

            return OrDash(device.Brand) + " · " + CameraTypeText(device.CameraType);
        }

        /// <summary>
        /// 单双目的显示文字。
        /// </summary>
        /// <param name="cameraType">相机类型英文值。</param>
        /// <returns>中文显示文字。</returns>
        private static string CameraTypeText(string cameraType)
        {
            // 1、已知类型翻成中文，其余原样或占位。
            if (cameraType == "Mono")
            {
                return "单目";
            }

            if (cameraType == "Stereo")
            {
                return "双目";
            }

            return OrDash(cameraType);
        }

        #endregion

        #region 资源内容

        /// <summary>
        /// 把业务对象塞进内容的 Data，并返回同一份内容。
        /// </summary>
        /// <param name="content">资源内容。</param>
        /// <param name="data">要绑定的业务对象。</param>
        /// <returns>填好 Data 的内容。</returns>
        private static ResourceContent WithData(ResourceContent content, object data)
        {
            // 1、供控件直接绑定的原始对象。
            content.Data = data;
            return content;
        }

        /// <summary>
        /// 校正文件的内容。COR 是二进制，不展开内容，只显示完整路径。
        /// </summary>
        /// <param name="fullPath">校正文件完整路径。</param>
        /// <returns>校正文件内容。</returns>
        private static ResourceContent CorrectionContent(string fullPath)
        {
            // 1、只展示路径与说明，不解析二进制。
            ResourceContent content = new ResourceContent();
            content.Sections.Add(new ContentSection("校正文件", new List<NameValue>
            {
                new NameValue("完整路径", OrDash(fullPath)),
                new NameValue("说明", "二进制文件，不展开内容；是否存在和文件头是否为 JCZ_COR 由装配检查负责。")
            }));
            return content;
        }

        /// <summary>
        /// 采集参数的内容。不同品牌字段不同，按具体类型分别展示。
        /// </summary>
        /// <param name="capture">采集参数。</param>
        /// <returns>采集参数内容。</returns>
        private static ResourceContent CaptureContent(CameraCaptureConfig capture)
        {
            // 1、按具体子类型分流；都不认识则提示。
            KwmCaptureConfig kwm = capture as KwmCaptureConfig;
            if (kwm != null)
            {
                return KwmCaptureContent(kwm);
            }

            RvbCaptureConfig rvb = capture as RvbCaptureConfig;
            if (rvb != null)
            {
                return RvbCaptureContent(rvb);
            }

            ResourceContent unknown = new ResourceContent();
            unknown.Message = "不认识的采集参数类型。";
            return unknown;
        }

        /// <summary>
        /// Kwm 采集参数。重复曝光次数和高动态各组只在当前曝光模式用到时才显示，和检查规则一致。
        /// </summary>
        /// <param name="kwm">Kwm 采集配置。</param>
        /// <returns>Kwm 采集内容。</returns>
        private static ResourceContent KwmCaptureContent(KwmCaptureConfig kwm)
        {
            // 1、先填公共字段。
            List<NameValue> rows = new List<NameValue>
            {
                new NameValue("品牌", OrDash(kwm.Brand)),
                new NameValue("拍照前写入参数", YesNo(kwm.ApplyParametersBeforeCapture)),
                new NameValue("引擎模式", Option(kwm.EngineMode)),
                new NameValue("显示深度", Number(kwm.DepthMinMm) + " ~ " + Number(kwm.DepthMaxMm) + " mm"),
                new NameValue("增益", Number(kwm.Gain)),
                new NameValue("曝光时间", kwm.ExposureTimeUs + " μs"),
                new NameValue("投影亮度", kwm.LedCurrent.ToString(CultureInfo.InvariantCulture)),
                new NameValue("显示过曝区域", YesNo(kwm.ShowOverexposure)),
                new NameValue("置信度阈值", Number(kwm.Confidence)),
                new NameValue("平滑等级", kwm.SmoothLevel.ToString(CultureInfo.InvariantCulture))
            };

            // 2、再按曝光模式补重复/HDR 相关行。
            KwmExposureMode mode = kwm.ExposureMode;
            if (mode == null)
            {
                rows.Add(new NameValue("曝光模式", Dash));
            }
            else
            {
                rows.Add(new NameValue("曝光模式", ExposureModeText(mode)));
                if (mode.Current == "Repeat" && mode.Repeat != null)
                {
                    rows.Add(new NameValue("重复曝光次数", mode.Repeat.Count.ToString(CultureInfo.InvariantCulture)));
                }

                if (mode.Current == "Hdr" && mode.Hdr != null && mode.Hdr.Items != null)
                {
                    rows.Add(new NameValue("高动态有效组数", mode.Hdr.Count.ToString(CultureInfo.InvariantCulture)));
                    for (int i = 0; i < mode.Hdr.Items.Count; i++)
                    {
                        KwmHdrItem item = mode.Hdr.Items[i];
                        string text = item == null ? Dash : "曝光 " + item.ExposureTimeUs + " μs / 亮度 " + item.LedCurrent;
                        string state = i < mode.Hdr.Count ? string.Empty : "（未启用）";
                        rows.Add(new NameValue("高动态 [" + (i + 1) + "]", text + state));
                    }
                }
            }

            ResourceContent content = new ResourceContent();
            content.Sections.Add(new ContentSection("Kwm 采集参数", rows));
            return content;
        }

        /// <summary>
        /// 如本采集参数：拍摄参数一节，HDR 一节。
        /// </summary>
        /// <param name="rvb">如本采集配置。</param>
        /// <returns>如本采集内容。</returns>
        private static ResourceContent RvbCaptureContent(RvbCaptureConfig rvb)
        {
            ResourceContent content = new ResourceContent();

            // 1、拍摄参数。
            RvbCaptureParameters p = rvb.CaptureParameters;
            List<NameValue> rows = new List<NameValue> { new NameValue("品牌", OrDash(rvb.Brand)) };
            if (p == null)
            {
                rows.Add(new NameValue("拍摄参数", Dash));
            }
            else
            {
                rows.Add(new NameValue("拍摄模式", Option(p.CaptureMode)));
                rows.Add(new NameValue("投影颜色", OrDash(p.ProjectionColor)));
                rows.Add(new NameValue("2D 曝光时间", Number(p.Exposure2dMs) + " ms"));
                rows.Add(new NameValue("2D 增益", Number(p.Gain2d)));
                rows.Add(new NameValue("2D Gamma", Number(p.Gamma2d)));
                rows.Add(new NameValue("2D 使用光机", YesNo(p.UseProjectorFor2d)));
                rows.Add(new NameValue("3D 采集时拍 2D 图", YesNo(p.Capture2dDuring3d)));
                rows.Add(new NameValue("3D 曝光时间", Number(p.Exposure3dMs) + " ms"));
                rows.Add(new NameValue("3D 增益", Number(p.Gain3d)));
                rows.Add(new NameValue("扫描次数", p.ScanCount.ToString(CultureInfo.InvariantCulture)));
                rows.Add(new NameValue("光强对比度阈值", Number(p.ContrastThreshold)));
                rows.Add(new NameValue("投影亮度", p.ProjectionBrightness.ToString(CultureInfo.InvariantCulture)));
                rows.Add(new NameValue("带宽", Number(p.BandwidthPercent) + " %"));
            }

            content.Sections.Add(new ContentSection("如本拍摄参数", rows));

            // 2、HDR。
            List<NameValue> hdrRows = new List<NameValue>();
            RvbHdr hdr = rvb.Hdr;
            if (hdr == null)
            {
                hdrRows.Add(new NameValue("HDR", Dash));
            }
            else
            {
                hdrRows.Add(new NameValue("额外曝光次数", hdr.ExtraExposureCount.ToString(CultureInfo.InvariantCulture)));
                if (hdr.Items != null)
                {
                    for (int i = 0; i < hdr.Items.Count; i++)
                    {
                        RvbHdrItem item = hdr.Items[i];
                        string text = item == null
                            ? Dash
                            : "曝光 " + Number(item.ExposureTimeMs) + " ms / 增益 " + Number(item.Gain) + " / 扫描 " + item.ScanCount + " / 亮度 " + item.ProjectionBrightness;
                        hdrRows.Add(new NameValue("HDR [" + (i + 1) + "]", text));
                    }
                }
            }

            content.Sections.Add(new ContentSection("如本 HDR", hdrRows));
            return content;
        }

        /// <summary>
        /// 内参的内容：一节基本信息，再按成像单元逐个给“内参矩阵”和“畸变系数”。
        /// 单目 1 个单元，双目 2 个，数量由文件里的内容决定，不在这里写死。
        /// </summary>
        /// <param name="intrinsic">内参配置。</param>
        /// <returns>内参内容。</returns>
        private static ResourceContent IntrinsicContent(CameraIntrinsicConfig intrinsic)
        {
            // 1、保留原有内容小节，并附加不包含标定数值的离线展示摘要。
            ResourceContent content = new ResourceContent { OfflineSummary = BuildIntrinsicOfflineSummary(intrinsic) };
            content.Sections.Add(new ContentSection("内参", new List<NameValue>
            {
                new NameValue("品牌", OrDash(intrinsic.Brand)),
                new NameValue("类型", CameraTypeText(intrinsic.CameraType)),
                new NameValue("成像单元数", intrinsic.Cameras == null ? "列表缺失" : intrinsic.Cameras.Count.ToString(CultureInfo.InvariantCulture))
            }));

            if (intrinsic.Cameras == null)
            {
                return content;
            }

            // 2、每个成像单元：内参矩阵 + 畸变系数。
            for (int i = 0; i < intrinsic.Cameras.Count; i++)
            {
                CameraIntrinsicUnit unit = intrinsic.Cameras[i];
                string name = unit == null || string.IsNullOrWhiteSpace(unit.Name) ? "成像单元 " + (i + 1) : unit.Name;
                if (unit == null)
                {
                    continue;
                }

                content.Sections.Add(new ContentSection(name + " · 内参矩阵", unit.Matrix));
                content.Sections.Add(new ContentSection(name + " · 畸变系数", DistortionRows(unit.Distortion)));
            }

            return content;
        }

        /// <summary>生成相机设备文件的只读配置格式摘要，不推断真实硬件能力。</summary>
        /// <param name="device">已读取的设备文件，允许为空。</param>
        /// <returns>供现有资源区域展示的文本。</returns>
        public static string BuildCameraOfflineSummary(CameraDeviceFile device)
        {
            // 1、Model 提供原始声明的格式描述；Camera.Base 统一生成离线资料文本。
            // 2、不引用厂家程序集，不根据资料摘要选择设备实现或推断运行状态。
            return OfflineCameraConfigurationText.Describe(
                device == null ? null : CameraConfigurationProfile.FromDevice(device));
        }

        /// <summary>
        /// 判断现有固定长度内参编辑控件是否能够完整呈现原列表结构。
        /// 仅检查离线展示形状，不判断标定数据有效性或设备可用性。
        /// </summary>
        /// <param name="intrinsic">已读取的内参配置，允许为空。</param>
        /// <returns>结构可以由现有固定长度控件表达时为 null，否则为只读原因。</returns>
        public static string GetIntrinsicEditorRestriction(CameraIntrinsicConfig intrinsic)
        {
            if (intrinsic == null) return "内参资源缺失，保留原始数据。";
            var inventory = OfflineIntrinsicInventory.FromConfig(intrinsic);

            // 1、未知布局不能交给默认单目编辑器，否则回读会改变列表结构。
            if (!inventory.ExpectedUnitCount.HasValue)
                return "未知成像类型，仅显示原始清单，不使用固定长度编辑器。";

            // 2、固定长度编辑器无法无损表达缺失、额外及空条目。
            if (!inventory.HasUnitList)
                return "内参列表缺失，仅显示原始清单。";
            if (inventory.DeclaredEntryCount != inventory.ExpectedUnitCount)
                return "内参条目数量与声明不一致，仅显示原始清单。";
            if (inventory.Items.Any(item => !item.HasUnit))
                return "内参存在空条目，仅显示原始清单。";

            // 3、形状可表达不代表内容通过校验，更不代表可以用于设备。
            return null;
        }

        /// <summary>生成内参清单摘要，保留全部位置及名称，不展示或推断标定数值。</summary>
        /// <param name="intrinsic">已读取的内参资源，允许为空。</param>
        /// <returns>供浏览态展示的独立文本。</returns>
        public static string BuildIntrinsicOfflineSummary(CameraIntrinsicConfig intrinsic)
        {
            if (intrinsic == null) return "内参资源缺失";
            var inventory = OfflineIntrinsicInventory.FromConfig(intrinsic);
            var lines = new List<string>
            {
                "离线内参 · " + OrDash(inventory.Brand) + " · " + OrDash(inventory.CameraType),
                "预期位置：" + (inventory.ExpectedUnitCount?.ToString(CultureInfo.InvariantCulture) ?? "未知")
                    + "；原始条目：" + (inventory.HasUnitList
                        ? inventory.DeclaredEntryCount.Value.ToString(CultureInfo.InvariantCulture) : "列表缺失")
            };

            // 1、按照原始索引列出每一行；不根据 Name 调整左右位置。
            foreach (var item in inventory.Items)
            {
                string slot;
                switch (item.DisplaySlot)
                {
                    case IntrinsicDisplaySlot.Main: slot = "主显示位置"; break;
                    case IntrinsicDisplaySlot.Left: slot = "左侧显示位置"; break;
                    case IntrinsicDisplaySlot.Right: slot = "右侧显示位置"; break;
                    default: slot = inventory.ExpectedUnitCount.HasValue ? "额外条目" : "未分配位置"; break;
                }
                // 2、区分位置缺失、空条目和名称缺失，不生成默认单元。
                string description = !item.HasListEntry ? "位置缺失"
                    : !item.HasUnit ? "空条目" : "存在 · " + OrDash(item.Name);
                lines.Add("[" + item.Index.ToString(CultureInfo.InvariantCulture) + "] " + slot + "：" + description);
            }
            lines.Add("显示位置不代表物理身份；条目存在不代表标定有效。");
            return string.Join(Environment.NewLine, lines);
        }

        /// <summary>
        /// 畸变系数五行。没写的系数显示“未填写”，和真的等于 0 区分开。
        /// </summary>
        /// <param name="d">畸变系数。</param>
        /// <returns>名称值行。</returns>
        private static List<NameValue> DistortionRows(CameraDistortion d)
        {
            // 1、整段未填时只给一行提示。
            if (d == null)
            {
                return new List<NameValue> { new NameValue("畸变系数", "未填写") };
            }

            // 2、逐项输出，可空系数用“未填写”。
            return new List<NameValue>
            {
                new NameValue("K1（径向）", Coefficient(d.K1)),
                new NameValue("K2（径向）", Coefficient(d.K2)),
                new NameValue("K3（径向）", Coefficient(d.K3)),
                new NameValue("P1（切向）", Coefficient(d.P1)),
                new NameValue("P2（切向）", Coefficient(d.P2))
            };
        }

        /// <summary>
        /// 外参的内容：旋转矩阵 3×3，平移向量按列排成 3×1，两部分一起显示。
        /// </summary>
        /// <param name="extrinsic">外参配置。</param>
        /// <returns>外参内容。</returns>
        private static ResourceContent ExtrinsicContent(CameraExtrinsicConfig extrinsic)
        {
            // 1、同时填 Extrinsic 视图数据与小节，供矩阵控件与表格共用。
            var content = new ResourceContent
            {
                Extrinsic = new ExtrinsicViewData
                {
                    RotationMatrix = extrinsic.RotationMatrix,
                    TranslationVector = extrinsic.TranslationVector
                }
            };
            content.Sections.Add(new ContentSection("旋转矩阵", extrinsic.RotationMatrix));
            // 2、平移按 3×1 列向量，和界面右侧 X/Y/Z 一致。
            content.Sections.Add(new ContentSection("平移向量",
                extrinsic.TranslationVector == null ? null : Array.ConvertAll(extrinsic.TranslationVector, value => new[] { value })));
            return content;
        }

        #endregion

        #region 格式化辅助

        /// <summary>
        /// 带可选项的参数显示成“中文（英文 Key）”。当前值不在选项里时只显示英文 Key。
        /// </summary>
        /// <param name="option">带选项的命名值。</param>
        /// <returns>显示文字。</returns>
        private static string Option(NamedOption option)
        {
            // 1、空值显示占位。
            if (option == null || string.IsNullOrWhiteSpace(option.Current))
            {
                return Dash;
            }

            // 2、有中文文案则拼成“中文（Key）”。
            string text;
            if (option.Options != null && option.Options.TryGetValue(option.Current, out text))
            {
                return text + "（" + option.Current + "）";
            }

            return option.Current;
        }

        /// <summary>
        /// Kwm 曝光模式显示成“中文（英文 Key）”。
        /// </summary>
        /// <param name="mode">曝光模式。</param>
        /// <returns>显示文字。</returns>
        private static string ExposureModeText(KwmExposureMode mode)
        {
            // 1、空值显示占位。
            if (string.IsNullOrWhiteSpace(mode.Current))
            {
                return Dash;
            }

            // 2、有中文文案则拼成“中文（Key）”。
            string text;
            if (mode.Options != null && mode.Options.TryGetValue(mode.Current, out text))
            {
                return text + "（" + mode.Current + "）";
            }

            return mode.Current;
        }

        /// <summary>
        /// 畸变系数；没写显示“未填写”。
        /// </summary>
        /// <param name="value">可空系数。</param>
        /// <returns>显示文字。</returns>
        private static string Coefficient(double? value)
        {
            // 1、有值则格式化，无值提示未填写。
            return value.HasValue ? Number(value.Value) : "未填写";
        }

        /// <summary>
        /// 数值显示，不受系统区域设置影响，保证小数点永远是点。
        /// </summary>
        /// <param name="value">数值。</param>
        /// <returns>格式化字符串。</returns>
        private static string Number(double value)
        {
            // 1、用不变区域设置与统一格式。
            return value.ToString(NumberFormat, CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 布尔值显示成“是/否”。
        /// </summary>
        /// <param name="value">布尔值。</param>
        /// <returns>“是”或“否”。</returns>
        private static string YesNo(bool value)
        {
            // 1、统一中文布尔。
            return value ? "是" : "否";
        }

        /// <summary>
        /// 空字符串显示成占位。
        /// </summary>
        /// <param name="value">原始字符串。</param>
        /// <returns>非空原文或占位。</returns>
        private static string OrDash(string value)
        {
            // 1、空白一律换成 Dash。
            return string.IsNullOrWhiteSpace(value) ? Dash : value;
        }

        #endregion
    }
}
