namespace FireflyLite.Application.UI.Language
{
    /// <summary>
    /// 界面文案的键名。这里只保存键，中文和英文写在 Languages 目录的 .lang 文件里。
    /// 固定按钮、标题的 Name 与键一致时，切换语言会替换它们的 Text。
    /// 状态、路径、失败原因会随运行变化，只能用 Get 或 Format 现取，不要把这些键设成控件 Name。
    /// 带 {0} 的键要用 Format 填入参数。
    /// </summary>
    public static class TextKey
    {
        #region 壳层标题

        /// <summary>
        /// 主窗口标题。壳层用 Get 取词后设到标题栏。
        /// </summary>
        public const string AppTitle = "App.Title";

        /// <summary>
        /// 振镜页在导航和标题栏中的名称。页对象保存这个键，显示前再翻译。
        /// </summary>
        public const string GalvoPage = "Galvo.Page";

        /// <summary>
        /// 主界面页标识。单页时标题栏仍只显示产品名。
        /// </summary>
        public const string MainPage = "Main.Page";

        /// <summary>
        /// 主界面「3D 预览」页签。赋给 TabPage.Name。
        /// </summary>
        public const string Preview3D = "Main.Preview3D";

        /// <summary>
        /// 主界面「2D 对象」页签。赋给 TabPage.Name。
        /// </summary>
        public const string Preview2D = "Main.Preview2D";

        /// <summary>
        /// 画布占位说明。赋给占位 Label.Name。
        /// </summary>
        public const string CanvasPlaceholder = "Main.CanvasPlaceholder";

        /// <summary>
        /// 软件运行状态：待机。动态文案，用 Get 取词后设到 lblRunStatus，不要把 Label.Name 设成该键。
        /// </summary>
        public const string RunStatusIdle = "Shell.RunStatus.Idle";

        /// <summary>
        /// 软件运行状态：运行中。
        /// </summary>
        public const string RunStatusRunning = "Shell.RunStatus.Running";

        /// <summary>
        /// 软件运行状态：故障。
        /// </summary>
        public const string RunStatusError = "Shell.RunStatus.Error";

        #endregion

        #region 振镜页固定控件

        // 下面这些键会赋给控件 Name。语言刷新只替换 Name 对得上的控件。

        /// <summary>
        /// 标刻按钮。
        /// </summary>
        public const string Mark = "Galvo.Mark";

        /// <summary>
        /// 停止按钮。
        /// </summary>
        public const string Stop = "Galvo.Stop";

        /// <summary>
        /// 模板路径前面的固定标题。
        /// </summary>
        public const string Template = "Galvo.Template";

        /// <summary>
        /// 加载模板按钮。
        /// </summary>
        public const string LoadTemplate = "Galvo.LoadTemplate";

        /// <summary>
        /// 状态前面的固定标题，例如「状态:」。后面的状态句子不属于这个键。
        /// </summary>
        public const string Status = "Galvo.Status";

        #endregion

        #region 振镜页动态文案

        // 下面这些键只在代码里取词。对应标签的 Name 必须留空，否则切换语言会把刚写上的状态盖掉。

        /// <summary>
        /// 振镜页打开后、尚未标刻时的状态。
        /// </summary>
        public const string Ready = "Galvo.Ready";

        /// <summary>
        /// 设备已连接。用于连接状态句子中的 {0}，也用作空闲时的状态。
        /// </summary>
        public const string Connected = "Galvo.Connected";

        /// <summary>
        /// 设备未连接。用于连接状态句子中的 {0}，也用作未连接时的状态。
        /// </summary>
        public const string Disconnected = "Galvo.Disconnected";

        /// <summary>
        /// 底部连接状态，带占位符 {0}。用 Format 填入已连接或未连接。
        /// </summary>
        public const string ConnectionState = "Galvo.ConnectionState";

        /// <summary>
        /// 底部模板路径，带占位符 {0}。用 Format 填入当前路径。
        /// </summary>
        public const string TemplatePath = "Galvo.TemplatePath";

        /// <summary>
        /// 正在标刻时的状态。
        /// </summary>
        public const string Marking = "Galvo.Marking";

        /// <summary>
        /// 标刻已经开始。同时用作忙碌遮罩上的文字。
        /// </summary>
        public const string MarkStarted = "Galvo.MarkStarted";

        /// <summary>
        /// 标刻失败，带占位符 {0}。用 Format 填入失败原因。
        /// </summary>
        public const string MarkFailed = "Galvo.MarkFailed";

        /// <summary>
        /// 标刻已停止。
        /// </summary>
        public const string Stopped = "Galvo.Stopped";

        /// <summary>
        /// 停止失败，带占位符 {0}。用 Format 填入失败原因。
        /// </summary>
        public const string StopFailed = "Galvo.StopFailed";

        /// <summary>
        /// 用户没有填写模板路径时的提示。
        /// </summary>
        public const string EnterTemplatePath = "Galvo.EnterTemplatePath";

        /// <summary>
        /// 正在加载模板。同时用作忙碌遮罩上的文字。
        /// </summary>
        public const string LoadingTemplate = "Galvo.LoadingTemplate";

        /// <summary>
        /// 模板加载成功。
        /// </summary>
        public const string TemplateLoaded = "Galvo.TemplateLoaded";

        /// <summary>
        /// 模板加载失败，带占位符 {0}。用 Format 填入失败原因。
        /// </summary>
        public const string TemplateLoadFailed = "Galvo.TemplateLoadFailed";

        #endregion

        #region 关闭保护

        /// <summary>
        /// 正在标刻时用户关闭主窗口。壳层用 Get 取出后弹出警告，并取消关闭。
        /// </summary>
        public const string CannotCloseWhileMarking = "Shell.CannotCloseWhileMarking";

        #endregion

        #region 对话框

        // 确定、取消会赋给按钮 Name。标题在弹出前用 Get 取出。

        /// <summary>
        /// 对话框的确定按钮。
        /// </summary>
        public const string Ok = "Dialog.Ok";

        /// <summary>
        /// 对话框的取消按钮。仅确认框显示。
        /// </summary>
        public const string Cancel = "Dialog.Cancel";

        /// <summary>
        /// 提示框标题。
        /// </summary>
        public const string Info = "Dialog.Info";

        /// <summary>
        /// 警告框标题。
        /// </summary>
        public const string Warning = "Dialog.Warning";

        /// <summary>
        /// 错误框标题。
        /// </summary>
        public const string Error = "Dialog.Error";

        /// <summary>
        /// 确认框标题。
        /// </summary>
        public const string Confirm = "Dialog.Confirm";

        #endregion
    }
}
