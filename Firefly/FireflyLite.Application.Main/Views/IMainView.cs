using System;
using System.Collections.Generic;
using FireflyLite.Application.UI.Mvp;

namespace FireflyLite.Application.Main.Views
{
    /// <summary>
    /// 主界面视图契约。Presenter 只依赖这个接口，不碰具体控件。
    /// 事件：用户想做什么（统一用「XxxRequested」，表达意图而不是点了哪个按钮）。
    /// 方法和属性：Presenter 往界面写动态内容，或让界面弹出选择框。
    /// </summary>
    public interface IMainView : IView
    {
        #region 工程

        /// <summary>
        /// 用户要新建工程。
        /// </summary>
        event EventHandler NewProjectRequested;

        /// <summary>
        /// 用户要打开已有工程。
        /// </summary>
        event EventHandler OpenProjectRequested;

        /// <summary>用户在已登记工程列表中提交选择。</summary>
        event EventHandler SelectProjectRequested;

        /// <summary>用户选中的完整文件路径；空值表示无选择。</summary>
        string SelectedProjectPath { get; }

        /// <summary>显示当前软件会话中已成功加载或保存的工程，按完整路径恢复正式选中项。</summary>
        /// <param name="projects">完整路径及工程显示名称的独立列表。</param>
        /// <param name="currentPath">正式工程完整路径，允许为空。</param>
        void SetProjectChoices(IReadOnlyList<KeyValuePair<string, string>> projects, string currentPath);

        /// <summary>
        /// 用户要保存当前工程。
        /// </summary>
        event EventHandler SaveProjectRequested;

        /// <summary>
        /// 用户要编辑当前工程。
        /// </summary>
        event EventHandler EditProjectRequested;

        /// <summary>
        /// 用户要打开对象设置。
        /// </summary>
        event EventHandler ObjectSettingsRequested;

        /// <summary>
        /// 弹出「新建工程」保存框，让用户选路径。
        /// </summary>
        /// <returns>选中的完整路径；用户取消返回 null。</returns>
        string ChooseNewProjectPath();

        /// <summary>
        /// 弹出「打开工程」选择框。
        /// </summary>
        /// <returns>选中的完整路径；用户取消返回 null。</returns>
        string ChooseOpenProjectPath();

        /// <summary>
        /// 刷新工程摘要。name 为 null 表示当前没有工程，界面回到空状态。
        /// </summary>
        /// <param name="name">工程名，不含扩展名。</param>
        /// <param name="material">工件材质。</param>
        /// <param name="color">工件颜色。</param>
        /// <param name="size">工件尺寸。</param>
        /// <param name="count">设计对象数量。</param>
        void SetProject(string name, string material, string color, string size, int count);

        /// <summary>更新普通工程状态及入口可用性，不改变正式摘要或选择路径。</summary>
        /// <param name="message">Presenter 生成的完整状态说明。</param>
        /// <param name="isBusy">当前是否正在处理普通工程切换或新建事务。</param>
        /// <param name="hasNewCandidate">是否存在首次保存前的独立新建会话。</param>
        void SetProjectStatus(string message, bool isBusy, bool hasNewCandidate);

        #endregion

        #region 系统与设备

        /// <summary>
        /// 用户要打开系统设置。
        /// </summary>
        event EventHandler SettingsRequested;

        /// <summary>
        /// 用户要连接设备。
        /// </summary>
        event EventHandler ConnectRequested;

        /// <summary>
        /// 用户要示教。
        /// </summary>
        event EventHandler TeachRequested;

        /// <summary>
        /// 用户要开始打标。
        /// </summary>
        event EventHandler StartMarkRequested;

        /// <summary>
        /// 用户要停止打标。
        /// </summary>
        event EventHandler StopMarkRequested;

        /// <summary>
        /// 用户要取消当前选中对象。
        /// </summary>
        event EventHandler CancelSelectionRequested;

        #endregion

        #region 动态文字

        /// <summary>
        /// 右上连接状态文字。会随运行变化，由 Presenter 赋值；对应 Label 不要设 Name。
        /// </summary>
        string ConnectionStatus { set; }

        /// <summary>
        /// 当前工件说明。会随运行变化，由 Presenter 赋值；对应 Label 不要设 Name。
        /// </summary>
        string WorkpieceInfo { set; }

        /// <summary>
        /// 底栏日志。会随运行变化，由 Presenter 赋值；对应 Label 不要设 Name。
        /// </summary>
        string LogText { set; }

        #endregion
    }
}
