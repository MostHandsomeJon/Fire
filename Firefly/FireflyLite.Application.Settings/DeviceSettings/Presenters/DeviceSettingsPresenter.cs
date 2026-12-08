using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Application.Settings.DeviceSettings.Services;
using FireflyLite.Application.Settings.DeviceSettings.ViewModels;
using FireflyLite.Application.Settings.DeviceSettings.Views;
using FireflyLite.Application.UI.Mvp;
using FireflyLite.Business.Devices;
using FireflyLite.Core.Configuration;
using FireflyLite.Model.Devices;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Application.Settings.DeviceSettings.Presenters
{
    /// <summary>
    /// 设备设置 Presenter：浏览装配、选中设备/资源，以及原位编辑状态机。
    /// 界面事件经这里转发到装配服务与编辑会话；不直接改文件。
    /// </summary>
    public sealed class DeviceSettingsPresenter : Presenter<IDeviceSettingsView>
    {
        #region 字段

        /// <summary>
        /// 装配服务：读 DeviceConfig.json、解析相机/振镜。
        /// </summary>
        private readonly IDeviceAssemblyService _service;

        /// <summary>
        /// 当前已加载的装配结果。加载失败时为 null。
        /// </summary>
        private DeviceAssembly _assembly;

        /// <summary>
        /// 当前选中的列表行标识，如 C0、G1，或装配概览 <see cref="AssemblyViewData.NavigationId"/>。
        /// </summary>
        private string _selectedId;

        /// <summary>
        /// 当前选中的资源 slot，如 Device、Capture、Intrinsic、Extrinsic、Correction。
        /// </summary>
        private string _selectedResourceId;

        /// <summary>
        /// 当前选中设备的详情视图模型。选中装配概览时为 null。
        /// </summary>
        private DeviceDetail _detail;

        /// <summary>
        /// 原位编辑会话。非 null 表示正在编辑；浏览模式下为 null。
        /// </summary>
        private DeviceEditSession _edit;

        #endregion

        #region 构造

        /// <summary>
        /// 创建 Presenter，并注入装配服务。
        /// </summary>
        /// <param name="view">设备设置视图。</param>
        /// <param name="service">装配服务；不可为 null。</param>
        public DeviceSettingsPresenter(IDeviceSettingsView view, IDeviceAssemblyService service) : base(view)
        {
            // 1、装配服务必须注入，否则无法读配置。
            if (service == null)
            {
                throw new ArgumentNullException(nameof(service));
            }

            _service = service;
        }

        #endregion

        #region 启动与刷新

        /// <summary>
        /// 订阅视图事件、显示配置路径，并首次加载装配。
        /// </summary>
        public override void Start()
        {
            // 1、绑定浏览、编辑、增删与草稿变更事件。
            View.RefreshRequested += OnRefreshRequested;
            View.DeviceSelected += OnDeviceSelected;
            View.ResourceChanging += OnResourceChanging;
            View.ResourceSelected += OnResourceSelected;
            View.IssueActivated += OnIssueActivated;
            View.EditRequested += OnEditRequested;
            View.SaveRequested += OnSaveRequested;
            View.CancelRequested += OnCancelRequested;
            View.AddCameraRequested += (s, e) => OnAddRequested(true);
            View.AddGalvoRequested += (s, e) => OnAddRequested(false);
            View.DeleteRequested += OnDeleteRequested;
            View.ResourceFileBrowseRequested += OnResourceFileBrowseRequested;
            View.DraftChanged += (s, e) => RefreshCanSave();

            // 2、先进入浏览模式；装配读取放到下一消息，让设置窗先完成一帧绘制，避免卡白。
            View.ShowSource(ShortPath(_service.ConfigFilePath), _service.ConfigFilePath);
            View.SetEditMode(false, false);
            Control host = View as Control;
            if (host != null)
            {
                host.BeginInvoke(new Action(Reload));
            }
            else
            {
                Reload();
            }
        }

        /// <summary>
        /// 重新加载装配，刷新设备列表、问题表与当前选中详情。
        /// </summary>
        public void Reload()
        {
            // 1、读装配；配置异常时清空状态并提示。
            DeviceAssembly assembly;
            try
            {
                assembly = _service.Load();
            }
            catch (ConfigurationException ex)
            {
                _assembly = null;
                _detail = null;
                _selectedId = AssemblyViewData.NavigationId;
                _selectedResourceId = null;
                View.ShowLoadFailed(ex.Message);
                return;
            }

            // 2、先保留旧清单中的选中身份，再替换装配结果。
            // 行索引只在一次装配内有效，不能用于跨刷新猜测重复设备。
            DeviceListItem previous = _assembly == null || string.IsNullOrEmpty(_selectedId)
                ? null
                : DeviceSettingsViewModelBuilder.BuildDeviceList(_assembly)
                    .FirstOrDefault(item => item.Id == _selectedId);
            _assembly = assembly;
            List<DeviceListItem> items = DeviceSettingsViewModelBuilder.BuildDeviceList(assembly);
            View.ShowIssues(DeviceSettingsViewModelBuilder.BuildIssues(assembly));
            _selectedId = DeviceSettingsViewModelBuilder.ResolveReloadSelection(items, _selectedId, previous);
            if (_selectedId == AssemblyViewData.NavigationId)
            {
                // 身份无法恢复时回到概览，不保留其他设备的资源页签。
                _selectedResourceId = null;
            }

            // 3、刷新列表并显示当前选中内容。
            View.ShowDevices(items, _selectedId);
            ShowSelectedDevice();
        }

        #endregion

        #region 事件处理

        /// <summary>
        /// 用户请求刷新：编辑中忽略，否则重新加载。
        /// </summary>
        private void OnRefreshRequested(object sender, EventArgs e)
        {
            // 1、编辑中不允许刷新，避免冲掉未保存草稿。
            if (_edit != null)
            {
                return;
            }

            Reload();
        }

        /// <summary>
        /// 用户选中设备列表行：切换详情显示。
        /// </summary>
        private void OnDeviceSelected(object sender, ItemEventArgs e)
        {
            // 1、编辑中、未加载或重复选中时不处理。
            if (_edit != null || _assembly == null || e.Id == _selectedId)
            {
                return;
            }

            _selectedId = e.Id;
            ShowSelectedDevice();
        }

        /// <summary>切换资源之前检查旧页草稿；失败时保留原页面身份。</summary>
        /// <param name="sender">发出通知的视图。</param>
        /// <param name="e">包含旧、新页签标识及取消状态的导航请求。</param>
        private void OnResourceChanging(object sender, ResourceChangingEventArgs e)
        {
            if (_edit == null || e.Cancel) return;

            // 1、仅在旧页签身份一致时继续原有离线草稿处理。
            if (!string.Equals(e.PreviousId, View.ActiveResourceSlot, StringComparison.Ordinal)
                || !string.Equals(e.PreviousId, _selectedResourceId, StringComparison.Ordinal))
            {
                e.Cancel = true;
                return;
            }

            // 2、旧资源检查失败时取消导航，不显示另一个资源，不丢弃原页面。
            try
            {
                FlushActiveToDraft();
            }
            catch (Exception ex)
            {
                e.Cancel = true;
                View.ShowValidationError(e.PreviousId, null, ex.Message);
            }
        }

        /// <summary>资源页签已切换；只协调目标内容展示，不再次收集旧页。</summary>
        /// <param name="sender">发出通知的视图。</param>
        /// <param name="e">已经选中的目标资源标识。</param>
        private void OnResourceSelected(object sender, ItemEventArgs e)
        {
            // 1、旧页的处理已在切换前完成；此处只展示目标资源。
            if (_edit != null)
            {
                _selectedResourceId = e.Id;
                ShowDraftResource(e.Id);
                RefreshCanSave();
                return;
            }

            // 2、浏览中：只切换显示。
            _selectedResourceId = e.Id;
            ShowResource(e.Id);
        }

        /// <summary>
        /// 用户双击/激活装配问题行：跳到对应设备与资源。
        /// </summary>
        private void OnIssueActivated(object sender, IssueEventArgs e)
        {
            // 1、编辑中或缺少目标设备时忽略。
            if (_edit != null || _assembly == null || string.IsNullOrEmpty(e.DeviceId))
            {
                return;
            }

            // 2、确认列表里仍有该设备，再跳转并刷新详情。
            List<DeviceListItem> items = DeviceSettingsViewModelBuilder.BuildDeviceList(_assembly);
            if (items.All(i => i.Id != e.DeviceId))
            {
                return;
            }

            _selectedId = e.DeviceId;
            _selectedResourceId = e.ResourceId;
            View.ShowDevices(items, _selectedId);
            ShowSelectedDevice();
        }

        /// <summary>
        /// 用户请求进入原位编辑：打开编辑会话并显示草稿。
        /// </summary>
        private void OnEditRequested(object sender, EventArgs e)
        {
            // 1、已在编辑或未加载时忽略。
            if (_edit != null || _assembly == null)
            {
                return;
            }

            // 2、必须选中具体相机或振镜，不能编辑装配概览。
            DeviceListItem item = CurrentDeviceItem();
            int index;
            if (item == null || item.Id == AssemblyViewData.NavigationId || !TryParseIndex(item.Id, out index))
            {
                View.ShowValidationError(null, null, "请先选择相机或振镜。");
                return;
            }

            // 3、创建会话、载入已有资源，进入编辑模式。
            try
            {
                _edit = new DeviceEditSession(View.SourcePath, item.Kind == DeviceKind.Camera, index, item.Key);
                _edit.LoadExistingResources();
                View.SetEditMode(true, false);
                ShowDraftResource(View.ActiveResourceSlot ?? _selectedResourceId);
                RefreshCanSave();
            }
            catch (Exception ex)
            {
                _edit = null;
                View.ShowValidationError(null, null, ex.Message);
            }
        }

        /// <summary>
        /// 用户请求保存：校验并写回装配，然后退出编辑并刷新。
        /// </summary>
        private void OnSaveRequested(object sender, EventArgs e)
        {
            // 1、非编辑态忽略。
            if (_edit == null)
            {
                return;
            }

            // 2、刷草稿、对齐 Key、校验后保存；失败则停在编辑态并提示。
            try
            {
                FlushActiveToDraft();
                ApplyHeaderKeyToActiveSlot();
                _edit.ValidateKeys();
                _edit.Save(false);
                _edit = null;
                View.SetEditMode(false, false);
                Reload();
            }
            catch (Exception ex)
            {
                string slot = View.ActiveResourceSlot;
                View.ShowValidationError(slot, null, ex.Message);
                RefreshCanSave();
            }
        }

        /// <summary>
        /// 用户取消编辑：丢弃会话并回到浏览。
        /// </summary>
        private void OnCancelRequested(object sender, EventArgs e)
        {
            // 1、非编辑态忽略。
            if (_edit == null)
            {
                return;
            }

            // 2、丢弃草稿会话，退出编辑并重新加载磁盘内容。
            _edit = null;
            View.SetEditMode(false, false);
            Reload();
        }

        /// <summary>
        /// 用户请求新增相机或振镜：弹出添加对话框，成功后刷新。
        /// </summary>
        /// <param name="camera">true 添加相机，false 添加振镜。</param>
        private void OnAddRequested(bool camera)
        {
            // 1、编辑中不允许新增。
            if (_edit != null)
            {
                return;
            }

            // 2、对话框确认后刷新列表。
            if (View.ShowAddDeviceDialog(camera))
            {
                Reload();
            }
        }

        /// <summary>
        /// 用户请求删除当前设备：确认后从装配移除并刷新。
        /// </summary>
        private void OnDeleteRequested(object sender, EventArgs e)
        {
            // 1、编辑中不允许删除。
            if (_edit != null)
            {
                return;
            }

            // 2、必须选中具体设备。
            DeviceListItem item = CurrentDeviceItem();
            int index;
            if (item == null || item.Id == AssemblyViewData.NavigationId || !TryParseIndex(item.Id, out index))
            {
                View.ShowValidationError(null, null, "请先选择相机或振镜。");
                return;
            }

            // 3、确认后用会话以 delete 模式写回，并回到装配概览。
            if (!View.ConfirmDelete(item.Key))
            {
                return;
            }

            try
            {
                var session = new DeviceEditSession(View.SourcePath, item.Kind == DeviceKind.Camera, index, item.Key);
                session.Save(true);
                _selectedId = AssemblyViewData.NavigationId;
                Reload();
            }
            catch (Exception ex)
            {
                View.ShowValidationError(null, null, ex.Message);
            }
        }

        /// <summary>
        /// 用户在资源抬头点「浏览」更换当前 slot 的文件。
        /// 路径链路：对话框绝对路径 → Session.Import（Config 内直接引用 / 外则复制到 Config\Imported）
        /// → 装配只留相对路径 → ShowDraftResource 刷新内容，抬头 Key 用文件内 Key，路径显示相对路径。
        /// </summary>
        private void OnResourceFileBrowseRequested(object sender, ItemEventArgs e)
        {
            // 1、非编辑态或缺少 slot（Device/Capture/…）时忽略。
            if (_edit == null || string.IsNullOrEmpty(e.Id))
            {
                return;
            }

            // 2、弹出选文件；取消则返回。此处 path 仍是本机绝对路径。
            string path = View.BrowseResourceFile(e.Id);
            if (string.IsNullOrEmpty(path))
            {
                return;
            }

            // 3、先把当前页字段刷进草稿，再 Import：外部文件会变成 Imported/… 相对路径。
            try
            {
                FlushActiveToDraft();
                _edit.Import(e.Id, path);
                ShowDraftResource(e.Id);
                RefreshCanSave();
            }
            catch (Exception ex)
            {
                View.ShowValidationError(e.Id, "路径", ex.Message);
            }
        }

        #endregion

        #region 草稿/编辑

        /// <summary>
        /// 把界面当前资源页的控件值写回编辑会话草稿。
        /// </summary>
        private void FlushActiveToDraft()
        {
            // 1、无会话则跳过。
            if (_edit == null)
            {
                return;
            }

            // 2、收集不到活动资源或模型为空则跳过。
            string slot;
            object model;
            if (!View.TryCollectActiveResource(out slot, out model) || model == null)
            {
                return;
            }

            // 3、校正文件无 JSON 草稿，不写回。
            if (string.Equals(slot, "Correction", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // 4、序列化模型，必要时用标题栏 Key 覆盖资源 Key。
            JObject json = JObject.FromObject(model);
            string headerKey = View.HeaderKey;
            if (!string.IsNullOrWhiteSpace(headerKey) && json["Key"] != null)
            {
                json["Key"] = headerKey;
            }

            _edit.ApplyResourceJson(slot, json);
        }

        /// <summary>
        /// 保存前把标题栏 Key 同步到当前活动 slot 的草稿。
        /// </summary>
        private void ApplyHeaderKeyToActiveSlot()
        {
            // 1、无会话则跳过。
            if (_edit == null)
            {
                return;
            }

            // 2、无活动 slot 或校正文件则跳过。
            string slot = View.ActiveResourceSlot;
            if (string.IsNullOrEmpty(slot) || string.Equals(slot, "Correction", StringComparison.OrdinalIgnoreCase))
            {
                return;
            }

            // 3、有草稿且标题栏 Key 非空时写回。
            JObject json = _edit.GetResourceJson(slot);
            if (json == null)
            {
                return;
            }

            string headerKey = View.HeaderKey;
            if (!string.IsNullOrWhiteSpace(headerKey))
            {
                json["Key"] = headerKey;
                _edit.ApplyResourceJson(slot, json);
            }
        }

        /// <summary>
        /// 按草稿显示指定资源 slot 的内容（编辑模式）。
        /// </summary>
        /// <param name="slot">资源种类，如 Device、Capture。</param>
        private void ShowDraftResource(string slot)
        {
            // 1、无会话或 slot 为空则跳过。
            if (_edit == null || string.IsNullOrEmpty(slot))
            {
                return;
            }

            // 2、校正文件无业务 Key，只显示相对路径。
            _selectedResourceId = slot;
            if (string.Equals(slot, "Correction", StringComparison.OrdinalIgnoreCase))
            {
                string relative = _edit.Reference("Correction");
                View.ShowResourceContentFromDraft(new ResourceContent { Data = relative });
                View.SetHeaderKey(null);
                View.SetHeaderPath(relative);
                return;
            }

            // 3、无草稿 JSON 时提示未配置。
            JObject json = _edit.GetResourceJson(slot);
            if (json == null)
            {
                View.ShowResourceContentFromDraft(new ResourceContent { Message = "未配置该资源。" });
                return;
            }

            // 4、按 slot 反序列化；抬头 Key/路径跟草稿与装配引用对齐（导入后用文件内 Key）。
            ResourceContent content = BuildContentFromJson(slot, json, _edit.Camera);
            View.ShowResourceContentFromDraft(content);
            string fileKey = (string)json["Key"];
            if (!string.IsNullOrWhiteSpace(fileKey))
            {
                View.SetHeaderKey(fileKey);
            }

            View.SetHeaderPath(_edit.Reference(slot));
        }

        /// <summary>
        /// 把草稿 JSON 转成界面可绑定的 <see cref="ResourceContent"/>。
        /// </summary>
        /// <param name="slot">资源种类。</param>
        /// <param name="json">草稿 JSON。</param>
        /// <param name="camera">true 按相机设备文件解析，false 按振镜。</param>
        /// <returns>资源内容视图模型。</returns>
        private static ResourceContent BuildContentFromJson(string slot, JObject json, bool camera)
        {
            // 1、按 slot 反序列化为对应业务类型。
            switch (slot)
            {
                case "Device":
                    return new ResourceContent
                    {
                        Data = camera
                            ? (object)json.ToObject<CameraDeviceFile>()
                            : json.ToObject<GalvoDeviceFile>()
                    };
                case "Capture":
                    if (string.Equals((string)json["Brand"], "KWM", StringComparison.OrdinalIgnoreCase)
                        || json["ExposureTimeUs"] != null)
                    {
                        return new ResourceContent { Data = json.ToObject<KwmCaptureConfig>() };
                    }

                    return new ResourceContent { Data = json.ToObject<RvbCaptureConfig>() };
                case "Intrinsic":
                    return new ResourceContent { Data = json.ToObject<CameraIntrinsicConfig>() };
                case "Extrinsic":
                    CameraExtrinsicConfig extrinsic = json.ToObject<CameraExtrinsicConfig>();
                    return new ResourceContent
                    {
                        Extrinsic = new ExtrinsicViewData
                        {
                            RotationMatrix = extrinsic.RotationMatrix,
                            TranslationVector = extrinsic.TranslationVector
                        },
                        Data = extrinsic
                    };
                default:
                    return new ResourceContent { Message = "无法显示该资源。" };
            }
        }

        /// <summary>
        /// 根据草稿是否有未保存改动，刷新“保存”按钮可用状态。
        /// </summary>
        private void RefreshCanSave()
        {
            // 1、非编辑态禁用保存。
            if (_edit == null)
            {
                View.SetCanSave(false);
                return;
            }

            // 2、刷草稿；若当前页尚未加载草稿（InvalidDataException），仍允许点保存以便提示。
            try
            {
                FlushActiveToDraft();
            }
            catch (InvalidDataException)
            {
                View.SetCanSave(true);
                return;
            }

            View.SetCanSave(_edit.IsDirty());
        }

        #endregion

        #region 显示

        /// <summary>
        /// 按当前选中行显示装配概览或设备详情。
        /// </summary>
        private void ShowSelectedDevice()
        {
            // 1、装配概览：汇总路径与相机/振镜引用表。
            if (_selectedId == AssemblyViewData.NavigationId)
            {
                _detail = null;
                var overview = new AssemblyViewData
                {
                    ConfigPath = ShortPath(_service.ConfigFilePath),
                    PlyPath = string.IsNullOrWhiteSpace(_assembly.PlyPath) ? "—" : _assembly.PlyPath,
                    StlPath = string.IsNullOrWhiteSpace(_assembly.StlPath) ? "—" : _assembly.StlPath,
                    Summary = DeviceSettingsViewModelBuilder.BuildAssemblyOverview(_assembly)
                };
                foreach (CameraAssembly camera in _assembly.Cameras)
                {
                    CameraAssemblyConfig reference = camera.Reference;
                    string name = camera.Device != null && !string.IsNullOrWhiteSpace(camera.Device.Name)
                        ? camera.Device.Name
                        : camera.Key;
                    overview.CameraRows.Add(new[]
                    {
                        name,
                        reference?.Capture?.Key,
                        reference?.Intrinsic?.Key,
                        reference?.Extrinsic?.Key
                    });
                }

                foreach (GalvoAssembly galvo in _assembly.Galvos)
                {
                    string name = galvo.Device != null && !string.IsNullOrWhiteSpace(galvo.Device.Name)
                        ? galvo.Device.Name
                        : galvo.Key;
                    overview.GalvoRows.Add(new[]
                    {
                        name,
                        FileName(galvo.Reference?.ConfigPath),
                        FileName(galvo.Reference?.CorrectionPath)
                    });
                }

                View.ShowResourceContent(new ResourceContent { Data = overview });
                return;
            }

            // 2、设备详情：找不到则提示；否则选中默认资源并显示。
            _detail = DeviceSettingsViewModelBuilder.BuildDetail(_assembly, _selectedId);
            if (_detail == null)
            {
                View.ShowNoDevice("找不到设备：" + _selectedId);
                return;
            }

            if (_detail.Resources.All(r => r.Id != _selectedResourceId))
            {
                _selectedResourceId = _detail.Resources.Count == 0 ? null : _detail.Resources[0].Id;
            }

            View.ShowDevice(_detail, _selectedResourceId);
            ShowResource(_selectedResourceId);
        }

        /// <summary>
        /// 浏览模式下显示指定资源行的内容。
        /// </summary>
        /// <param name="id">资源行标识。</param>
        private void ShowResource(string id)
        {
            // 1、无详情或 id 为空则跳过。
            if (_detail == null || string.IsNullOrEmpty(id))
            {
                return;
            }

            // 2、找到行后交给视图显示。
            ResourceRow row = _detail.Resources.FirstOrDefault(r => r.Id == id);
            if (row != null)
            {
                View.ShowResourceContent(row.Content);
            }
        }

        #endregion

        #region 辅助

        /// <summary>
        /// 取当前视图选中设备对应的列表项。
        /// </summary>
        /// <returns>列表项；未选中或装配未加载时为 null。</returns>
        private DeviceListItem CurrentDeviceItem()
        {
            // 1、无装配或未选中则返回 null。
            if (_assembly == null || string.IsNullOrEmpty(View.SelectedDeviceId))
            {
                return null;
            }

            return DeviceSettingsViewModelBuilder.BuildDeviceList(_assembly)
                .FirstOrDefault(item => item.Id == View.SelectedDeviceId);
        }

        /// <summary>
        /// 解析 C0、G1 这类行标识中的下标。
        /// </summary>
        /// <param name="id">行标识。</param>
        /// <param name="index">解析出的下标；失败时为 -1。</param>
        /// <returns>解析成功为 true。</returns>
        private static bool TryParseIndex(string id, out int index)
        {
            // 1、过短或为空则失败。
            index = -1;
            if (string.IsNullOrEmpty(id) || id.Length < 2)
            {
                return false;
            }

            // 2、去掉首字符前缀后解析数字。
            return int.TryParse(id.Substring(1), out index);
        }

        /// <summary>
        /// 把完整配置路径缩短为从 Config\ 起的相对显示，或仅文件名。
        /// </summary>
        /// <param name="fullPath">完整路径。</param>
        /// <returns>缩短后的显示路径。</returns>
        private static string ShortPath(string fullPath)
        {
            // 1、空路径用默认文件名。
            if (string.IsNullOrEmpty(fullPath))
            {
                return "DeviceConfig.json";
            }

            // 2、优先截取 Config\ 之后的一段。
            string marker = "Config" + Path.DirectorySeparatorChar;
            int at = fullPath.LastIndexOf(marker, StringComparison.OrdinalIgnoreCase);
            if (at >= 0)
            {
                return fullPath.Substring(at);
            }

            return Path.GetFileName(fullPath);
        }

        /// <summary>
        /// 从路径取出文件名；空路径返回 null。
        /// </summary>
        /// <param name="path">相对或绝对路径。</param>
        /// <returns>文件名；路径为空时为 null。</returns>
        private static string FileName(string path)
        {
            // 1、空白路径视为无文件。
            if (string.IsNullOrWhiteSpace(path))
            {
                return null;
            }

            return Path.GetFileName(path.Replace('/', Path.DirectorySeparatorChar));
        }

        #endregion
    }
}
