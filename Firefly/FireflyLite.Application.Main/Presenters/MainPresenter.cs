using System;
using System.IO;
using System.Linq;
using System.Xml.Linq;
using FireflyLite.Application.Main.Services;
using FireflyLite.Application.Main.Views;
using FireflyLite.Application.UI.Mvp;

namespace FireflyLite.Application.Main.Presenters
{
    /// <summary>
    /// 主界面 Presenter。响应视图的「意图事件」，协调工程的新建、打开、保存，
    /// 并通过 <see cref="IWindowService"/> 打开编辑窗和设置窗。
    /// 注意：.firefly 的读写目前暂时写在这里，下一步会抽到 IProjectService。
    /// </summary>
    public class MainPresenter : Presenter<IMainView>
    {
        /// <summary>
        /// 弹子窗口的服务。具体窗体由 Shell 提供。
        /// </summary>
        private readonly IWindowService _windows;

        /// <summary>
        /// 当前工程的 XML。根节点必须是 FireflyProject；没有打开工程时为 null。
        /// </summary>
        private XDocument _project; 

        /// <summary>
        /// 当前工程文件的完整路径。保存时写回这个文件。
        /// </summary>
        private string _file;

        /// <summary>工程切换事务是否正在执行；确认回调重入时拒绝重复切换。</summary>
        private bool _switchingProject;

        /// <summary>
        /// 视图和窗口服务由容器注入。
        /// </summary>
        public MainPresenter(IMainView view, IWindowService windows) : base(view)
        {
            if (windows == null)
            {
                throw new ArgumentNullException(nameof(windows));
            }

            _windows = windows;
        }

        /// <summary>
        /// 订阅视图事件。Shell 嵌入页面前调用一次。
        /// </summary>
        public override void Start()
        {
            View.NewProjectRequested += OnNewProject;
            View.OpenProjectRequested += OnOpenProject;
            View.SaveProjectRequested += OnSaveProject;
            View.EditProjectRequested += OnEditProject;
            View.SettingsRequested += OnSettings;
        }

        /// <summary>新建：关闭确认通过后才允许写入目标文件并切换。</summary>
        private void OnNewProject(object sender, EventArgs e)
        {
            ExecuteProjectSwitch(true);
        }

        /// <summary>打开：先读取独立候选，关闭确认通过后再切换。</summary>
        private void OnOpenProject(object sender, EventArgs e)
        {
            ExecuteProjectSwitch(false);
        }

        /// <summary>统一协调普通离线工程的新建、打开及取消，避免重复进入切换事务。</summary>
        /// <param name="create">true 表示新建；false 表示打开已有工程。</param>
        private void ExecuteProjectSwitch(bool create)
        {
            // 1、文件选择及关闭确认都可能进入消息循环，整个事务只允许执行一次。
            if (_switchingProject) return;
            _switchingProject = true;
            try
            {
                string path = create ? View.ChooseNewProjectPath() : View.ChooseOpenProjectPath();
                if (path == null) return;

                // 2、先构建或验证独立候选；无效文件不能导致旧窗口被关闭。
                var next = create
                    ? new XDocument(new XElement("FireflyProject", new XElement("Objects")))
                    : XDocument.Load(path);
                if (next.Root == null || next.Root.Name != "FireflyProject")
                    throw new InvalidDataException("无法识别此工程文件。");

                // 3、必须得到实际关闭结果。取消时不写文件、不切换数据、不刷新摘要。
                if (!_windows.CloseProjectEditor())
                {
                    View.LogText = "已取消工程切换，保留当前工程。";
                    return;
                }

                // 4、新建文件在确认之后才写入；写入失败时仍保留原正式工程。
                if (create) WriteProject(next, path);
                Switch(next, path);
                View.LogText = (create ? "已新建工程 " : "已打开工程 ") + Path.GetFileName(path);
                if (create) _windows.ShowProjectEditor(Path.GetFileNameWithoutExtension(path));
            }
            catch (Exception ex)
            {
                View.LogText = ex.Message;
            }
            finally
            {
                // 5、取消、异常或成功均释放事务标记，允许用户再次操作。
                _switchingProject = false;
            }
        }

        /// <summary>
        /// 保存：把当前工程写回原文件。还没有工程时忽略。
        /// </summary>
        private void OnSaveProject(object sender, EventArgs e)
        {
            // 切换确认期间禁止保存旧数据，防止重入改变正式文件。
            if (_switchingProject || _project == null)
            {
                return;
            }

            try
            {
                WriteProject(_project, _file);
                View.LogText = "已保存工程 " + Path.GetFileName(_file);
            }
            catch (Exception ex)
            {
                View.LogText = ex.Message;
            }
        }

        /// <summary>
        /// 编辑：有当前工程才打开编辑窗。
        /// </summary>
        private void OnEditProject(object sender, EventArgs e)
        {
            // 切换事务拥有编辑窗口的生命周期，期间不再接受重复编辑请求。
            if (_switchingProject || _project == null)
            {
                return;
            }

            _windows.ShowProjectEditor(Path.GetFileNameWithoutExtension(_file));
        }

        /// <summary>
        /// 系统设置：直接交给窗口服务。
        /// </summary>
        private void OnSettings(object sender, EventArgs e)
        {
            var parameters = _project?.Root.Element("RvbustCamera");
            _windows.ShowSettings(parameters == null ? null : new XElement(parameters),
                _project == null ? null : (Action<XElement>)SaveCameraParameters);
        }

        /// <summary>
        /// 换成新的当前工程：先关旧编辑窗，再记状态并刷新界面摘要。
        /// </summary>
        private void SaveCameraParameters(XElement parameters)
        {
            var next = new XDocument(_project);
            next.Root.SetElementValue("RvbustCamera", null);
            next.Root.Add(new XElement(parameters));
            WriteProject(next, _file);
            _project = next;
            View.LogText = "已保存相机参数到工程 " + Path.GetFileName(_file);
        }

        /// <summary>关闭确认及候选准备完成后，切换正式工程并刷新摘要。</summary>
        /// <param name="next">已验证的候选工程。</param>
        /// <param name="path">候选工程的文件路径。</param>
        private void Switch(XDocument next, string path)
        {
            // 此处不再重复请求关闭，避免第二次确认或取消结果被忽略。
            _windows.CloseSettings();
            _file = path;
            _project = next;

            XElement root = next.Root;
            XElement objects = root.Element("Objects");
            View.SetProject(
                Path.GetFileNameWithoutExtension(path),
                (string)root.Attribute("material") ?? "—",
                (string)root.Attribute("color") ?? "—",
                (string)root.Attribute("size") ?? "—",
                objects == null ? 0 : objects.Elements().Count());
        }

        /// <summary>
        /// 先写入临时文件，再替换正式文件。中途失败不会留下半份工程。
        /// </summary>
        private static void WriteProject(XDocument data, string path)
        {
            string temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                data.Save(temporary);
                if (File.Exists(path))
                {
                    File.Replace(temporary, path, null);
                }
                else
                {
                    File.Move(temporary, path);
                }
            }
            finally
            {
                if (File.Exists(temporary))
                {
                    File.Delete(temporary);
                }
            }
        }
    }
}
