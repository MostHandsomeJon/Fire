using System;
using System.Collections.Generic;
using FireflyLite.Application.Settings.DeviceSettings.ViewModels;
using FireflyLite.Application.UI.Mvp;

namespace FireflyLite.Application.Settings.DeviceSettings.Views
{
    /// <summary>
    /// 设备设置页的视图契约。Presenter 只依赖这个接口。
    /// </summary>
    public interface IDeviceSettingsView : IView
    {
        event EventHandler RefreshRequested;
        event EventHandler EditRequested;
        event EventHandler SaveRequested;
        event EventHandler CancelRequested;
        event EventHandler AddCameraRequested;
        event EventHandler AddGalvoRequested;
        event EventHandler DeleteRequested;
        event EventHandler<ItemEventArgs> DeviceSelected;
        /// <summary>用户请求切换资源；此时旧页签和内容仍保持原状，可以取消切换。</summary>
        event EventHandler<ResourceChangingEventArgs> ResourceChanging;

        /// <summary>资源页签身份已切换，通知界面协调者显示目标内容。</summary>
        event EventHandler<ItemEventArgs> ResourceSelected;
        event EventHandler<IssueEventArgs> IssueActivated;

        /// <summary>
        /// 编辑态下用户要更换当前资源文件；<see cref="ItemEventArgs.Id"/> 是 slot。
        /// </summary>
        event EventHandler<ItemEventArgs> ResourceFileBrowseRequested;

        /// <summary>
        /// 编辑态下字段有改动（用于刷新保存按钮）。
        /// </summary>
        event EventHandler DraftChanged;

        void ShowDevices(IList<DeviceListItem> items, string selectedId);
        void ShowSource(string text, string fullPath);
        void ShowDevice(DeviceDetail detail, string resourceId);
        void ShowNoDevice(string message);
        void ShowResourceContent(ResourceContent content);
        void ShowIssues(IList<IssueRow> issues);
        void ShowLoadFailed(string message);

        /// <summary>
        /// 切换编辑态工具条与控件可编辑性。
        /// </summary>
        void SetEditMode(bool editing, bool canSave);

        /// <summary>
        /// 按是否有未保存改动启用或置灰保存按钮（按钮始终显示）。
        /// </summary>
        void SetCanSave(bool canSave);

        /// <summary>
        /// 收集当前可见资源页的模型。slot 为 Device/Capture/…；无内容时返回 false。
        /// </summary>
        bool TryCollectActiveResource(out string slot, out object model);

        /// <summary>
        /// 当前资源页签 Id（Device/Capture/…）。
        /// </summary>
        string ActiveResourceSlot { get; }

        /// <summary>
        /// 当前选中设备列表项 Id；装配总览时为特殊 Id。
        /// </summary>
        string SelectedDeviceId { get; }

        /// <summary>
        /// 配置完整路径。
        /// </summary>
        string SourcePath { get; }

        /// <summary>
        /// 头上的 Key / 路径（编辑态）。
        /// </summary>
        string HeaderKey { get; }
        string HeaderPath { get; }

        void SetHeaderPath(string path);

        /// <summary>
        /// 更新资源头 Key（导入后跟文件内 Key 对齐）。
        /// </summary>
        void SetHeaderKey(string key);

        /// <summary>
        /// 用草稿内容刷新当前页（不触发 ResourceSelected）。
        /// </summary>
        void ShowResourceContentFromDraft(ResourceContent content);

        void ShowValidationError(string resourceTab, string field, string message);

        /// <summary>
        /// 弹出添加设备对话框。成功返回 true。
        /// </summary>
        bool ShowAddDeviceDialog(bool camera);

        /// <summary>
        /// 确认删除。
        /// </summary>
        bool ConfirmDelete(string deviceKey);

        /// <summary>
        /// 让用户选择资源文件；取消返回 null。
        /// </summary>
        string BrowseResourceFile(string slot);
    }

    /// <summary>资源导航切换前的可取消事件；标识只用于当前页面，不表示设备状态。</summary>
    public sealed class ResourceChangingEventArgs : System.ComponentModel.CancelEventArgs
    {
        /// <summary>切换前的页签标识，未选中时为空。</summary>
        public string PreviousId { get; }

        /// <summary>用户请求的目标页签标识。</summary>
        public string NextId { get; }

        /// <summary>保存导航请求的原始身份，不改变当前选中状态。</summary>
        /// <param name="previousId">切换前的标识。</param>
        /// <param name="nextId">目标标识。</param>
        public ResourceChangingEventArgs(string previousId, string nextId)
        {
            PreviousId = previousId;
            NextId = nextId;
        }
    }

    public sealed class ItemEventArgs : EventArgs
    {
        public ItemEventArgs(string id)
        {
            Id = id;
        }

        public string Id { get; private set; }
    }

    public sealed class IssueEventArgs : EventArgs
    {
        public IssueEventArgs(string deviceId, string resourceId)
        {
            DeviceId = deviceId;
            ResourceId = resourceId;
        }

        public string DeviceId { get; private set; }
        public string ResourceId { get; private set; }
    }
}
