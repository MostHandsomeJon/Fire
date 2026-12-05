using System;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings.Views
{
    /// <summary>
    /// 导入资源的界面。布局在设计器里编辑，见 <c>DeviceEditView.Designer.cs</c>。
    /// 每个页签上面是路径和导入按钮，下面是预览区。窗口只负责填数据和响应按钮。
    /// </summary>
    public partial class DeviceEditView : UserControl
    {
        #region 事件

        /// <summary>
        /// 用户点了保存。
        /// </summary>
        public event EventHandler SaveClicked;

        /// <summary>
        /// 用户点了取消。
        /// </summary>
        public event EventHandler CancelClicked;

        /// <summary>
        /// 用户点了某个页签的导入按钮。参数是资源种类：Device、Capture、Intrinsic、Extrinsic、Correction。
        /// </summary>
        public event EventHandler<string> ImportClicked;

        #endregion

        #region 构造

        /// <summary>
        /// 创建设计器布局，并接上按钮。
        /// </summary>
        public DeviceEditView()
        {
            // 1、先摆设计器里的控件。
            InitializeComponent();

            // 2、保存和取消只向外抛事件，这里不写文件。
            _save.Click += (sender, e) => SaveClicked?.Invoke(this, EventArgs.Empty);
            _cancel.Click += (sender, e) => CancelClicked?.Invoke(this, EventArgs.Empty);

            // 3、五个导入按钮用资源种类区分，窗口按这个种类去选文件。
            _deviceImport.Click += (sender, e) => ImportClicked?.Invoke(this, "Device");
            _captureImport.Click += (sender, e) => ImportClicked?.Invoke(this, "Capture");
            _intrinsicImport.Click += (sender, e) => ImportClicked?.Invoke(this, "Intrinsic");
            _extrinsicImport.Click += (sender, e) => ImportClicked?.Invoke(this, "Extrinsic");
            _correctionImport.Click += (sender, e) => ImportClicked?.Invoke(this, "Correction");
        }

        #endregion

        #region 页签与路径

        /// <summary>
        /// 相机显示采集、内参、外参。振镜显示校正文件。
        /// </summary>
        /// <param name="camera">是否是相机。</param>
        public void ShowSlots(bool camera)
        {
            // 1、Parent 设成 null 就是从页签上拿掉，设回 _tabs 再挂上。设计器里五个页签都在。
            _tabCapture.Parent = camera ? _tabs : null;
            _tabIntrinsic.Parent = camera ? _tabs : null;
            _tabExtrinsic.Parent = camera ? _tabs : null;
            _tabCorrection.Parent = camera ? null : _tabs;
        }

        /// <summary>
        /// 显示某个资源当前的相对路径。
        /// </summary>
        /// <param name="slot">资源种类。</param>
        /// <param name="relativePath">相对路径。空则显示尚未导入。</param>
        public void SetPath(string slot, string relativePath)
        {
            // 1、空路径不留白框，改成一句占位，避免看起来像导入失败。
            PathBox(slot).Text = string.IsNullOrWhiteSpace(relativePath) ? "尚未导入" : relativePath;
        }

        /// <summary>
        /// 某个页签的预览区。调用方往里面放预览控件。
        /// </summary>
        /// <param name="slot">资源种类。</param>
        /// <returns>预览面板。</returns>
        public Panel Preview(string slot)
        {
            // 1、对不上已知种类时回到设备文件页，避免预览放错页签。
            switch (slot)
            {
                case "Capture":
                    return _capturePreview;
                case "Intrinsic":
                    return _intrinsicPreview;
                case "Extrinsic":
                    return _extrinsicPreview;
                case "Correction":
                    return _correctionPreview;
                default:
                    return _devicePreview;
            }
        }

        /// <summary>
        /// 按资源种类取路径框。
        /// </summary>
        private RoundedTextBox PathBox(string slot)
        {
            // 1、和预览区同一套种类。未知种类同样落到设备文件的路径框。
            switch (slot)
            {
                case "Capture":
                    return _capturePath;
                case "Intrinsic":
                    return _intrinsicPath;
                case "Extrinsic":
                    return _extrinsicPath;
                case "Correction":
                    return _correctionPath;
                default:
                    return _devicePath;
            }
        }

        #endregion
    }
}
