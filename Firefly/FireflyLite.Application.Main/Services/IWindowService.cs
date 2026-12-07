namespace FireflyLite.Application.Main.Services
{
    /// <summary>
    /// 主界面需要弹出的子窗口。Presenter 只依赖本接口，
    /// 具体窗体类型（工程编辑、系统设置）在 Shell 里才引用，Main 不需要知道。
    /// </summary>
    public interface IWindowService
    {
        /// <summary>
        /// 打开工程编辑窗。已打开时只切到前台。
        /// </summary>
        /// <param name="session">宿主拥有的真实离线工程会话。</param>
        /// <param name="closed">窗口完成释放后的通知；重复激活不重复订阅。</param>
        /// <param name="saved">正式归档保存后的通知；可为空。</param>
        void ShowProjectEditor(FireflyLite.Model.Project.ProjectSession session, System.Action closed, System.Action saved = null);

        /// <summary>
        /// 请求关闭工程编辑窗；必须保留用户取消关闭的结果。
        /// </summary>
        /// <returns>无窗口或窗口已关闭为 true；仍有活动编辑窗口为 false。</returns>
        bool CloseProjectEditor();

        /// <summary>
        /// 打开系统设置窗。已打开时只切到前台。
        /// </summary>
        void ShowSettings(System.Xml.Linq.XElement parameters, System.Action<System.Xml.Linq.XElement> save);
        void CloseSettings();
    }
}
