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
        /// <param name="projectName">当前工程名，用于窗口标题。</param>
        void ShowProjectEditor(string projectName);

        /// <summary>
        /// 关闭工程编辑窗。没打开时什么都不做。切换工程前调用，避免窗口还显示旧数据。
        /// </summary>
        void CloseProjectEditor();

        /// <summary>
        /// 打开系统设置窗。已打开时只切到前台。
        /// </summary>
        void ShowSettings(System.Xml.Linq.XElement parameters, System.Action<System.Xml.Linq.XElement> save);
        void CloseSettings();
    }
}
