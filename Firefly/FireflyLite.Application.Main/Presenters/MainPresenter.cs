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

        /// <summary>
        /// 新建：选路径，写出空工程，关掉旧编辑窗，并直接打开编辑窗。
        /// </summary>
        private void OnNewProject(object sender, EventArgs e)
        {
            string path = View.ChooseNewProjectPath();
            if (path == null)
            {
                return;
            }

            try
            {
                var next = new XDocument(new XElement("FireflyProject", new XElement("Objects")));
                WriteProject(next, path);
                Switch(next, path);
                View.LogText = "已新建工程 " + Path.GetFileName(path);
                OnEditProject(this, EventArgs.Empty);
            }
            catch (Exception ex)
            {
                View.LogText = ex.Message;
            }
        }

        /// <summary>
        /// 打开：选路径，读取并校验，换成当前工程。
        /// </summary>
        private void OnOpenProject(object sender, EventArgs e)
        {
            string path = View.ChooseOpenProjectPath();
            if (path == null)
            {
                return;
            }

            try
            {
                var next = XDocument.Load(path);
                if (next.Root == null || next.Root.Name != "FireflyProject")
                {
                    throw new InvalidDataException("无法识别此工程文件。");
                }

                Switch(next, path);
                View.LogText = "已打开工程 " + Path.GetFileName(path);
            }
            catch (Exception ex)
            {
                View.LogText = ex.Message;
            }
        }

        /// <summary>
        /// 保存：把当前工程写回原文件。还没有工程时忽略。
        /// </summary>
        private void OnSaveProject(object sender, EventArgs e)
        {
            if (_project == null)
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
            if (_project == null)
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

        private void Switch(XDocument next, string path)
        {
            _windows.CloseProjectEditor();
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
