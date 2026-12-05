using System;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// 振镜校正文件路径预览与原位编辑控件。
    /// </summary>
    public partial class GalvoCorrectionControl : UserControl
    {
        #region 构造

        /// <summary>
        /// 创建设计器布局。
        /// </summary>
        public GalvoCorrectionControl()
        {
            // 1、先摆设计器里的控件。
            InitializeComponent();
        }

        #endregion

        #region 生命周期/加载

        /// <summary>
        /// 句柄创建后换掉系统滚动条。设计器里不换，避免保存时把内容表格的父级改掉。
        /// </summary>
        protected override void OnLoad(EventArgs e)
        {
            // 1、先走基类加载。
            base.OnLoad(e);

            // 2、运行时才换成扁平滚动宿主；设计器模式保持原样。
            if (!DesignMode)
            {
                AutoScroll = false;
                FlatScrollHost.Adopt(this, _layout);
            }
        }

        #endregion

        #region 数据绑定

        /// <summary>
        /// 把校正文件路径填到界面。空路径显示破折号。
        /// </summary>
        /// <param name="data">校正文件路径。</param>
        public void SetData(string data)
        {
            // 1、有路径显示原文，否则显示占位。
            _correctionPath.Text = Convert.ToString(data, CultureInfo.InvariantCulture) is string path && path.Length > 0
                ? path
                : "—";
        }

        #endregion

        #region 编辑态

        /// <summary>
        /// 切换只读 / 可编辑。
        /// </summary>
        /// <param name="editable">true 可编辑，false 只读。</param>
        public void SetEditable(bool editable)
        {
            // 1、路径框按 editable 切换只读。
            EditFieldHelper.SetBoxEditable(_correctionPath, editable);
        }

        #endregion

        #region 收集

        /// <summary>
        /// 从界面收集校正文件路径。破折号与空白视为空。
        /// </summary>
        /// <returns>路径；空则 null。</returns>
        public string GetPath()
        {
            // 1、走共用空值规则。
            return EditFieldHelper.TextOrNull(_correctionPath.Text);
        }

        #endregion
    }
}
