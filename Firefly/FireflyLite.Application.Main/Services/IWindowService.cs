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
        /// 新窗口构造或显示失败并抛出异常时，窗口服务须先解除本次窗口的会话借用；
        /// 已存在窗口的激活失败不改变该窗口的所有权。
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
        /// 打开独立系统设置窗口；已打开时仅激活，不接受工程文档或工程保存回调。
        /// 系统设置窗口由宿主负责生命周期，不随普通工程文件切换。
        /// </summary>
        void ShowSettings();
    }
}
