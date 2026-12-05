using System;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Model.Devices;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// 相机设备文件预览与原位编辑控件。展示 Key、名称、品牌、类型、网络与超时等字段。
    /// </summary>
    public partial class CameraDeviceControl : UserControl
    {
        #region 构造

        /// <summary>
        /// 创建设计器布局。
        /// </summary>
        public CameraDeviceControl()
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
        /// 把相机设备文件填到界面。空数据时显示占位符。
        /// </summary>
        /// <param name="data">相机设备文件。可为 null。</param>
        public void SetData(CameraDeviceFile data)
        {
            // 1、基本标识与连接信息。
            _key.Text = TextOrDash(data?.Key);
            _deviceName.Text = TextOrDash(data?.Name);
            _brand.Text = TextOrDash(data?.Brand);
            _cameraType.Text = CameraTypeText(data?.CameraType);
            _ipAddress.Text = TextOrDash(data?.IpAddress);

            // 2、端口与超时：无数据用占位，有数据按不变区域文化写成数字文本。
            _port.Text = data?.Port == null ? "未配置" : data.Port.Value.ToString(CultureInfo.InvariantCulture);
            _connectTimeout.Text = data == null ? "—" : data.ConnectTimeoutMs.ToString(CultureInfo.InvariantCulture);
            _receiveTimeout.Text = data == null ? "—" : data.ReceiveTimeoutMs.ToString(CultureInfo.InvariantCulture);

            // 3、启用状态：无数据用中间态，否则勾选或取消勾选。
            _enabled.CheckState = data == null
                ? CheckState.Indeterminate
                : (data.Enabled ? CheckState.Checked : CheckState.Unchecked);
        }

        #endregion

        #region 编辑态

        /// <summary>
        /// 切换只读 / 可编辑。
        /// </summary>
        /// <param name="editable">true 可编辑，false 只读。</param>
        public void SetEditable(bool editable)
        {
            // 1、文本框按 editable 切换只读。
            EditFieldHelper.SetBoxEditable(_key, editable);
            EditFieldHelper.SetBoxEditable(_deviceName, editable);
            EditFieldHelper.SetBoxEditable(_brand, editable);
            EditFieldHelper.SetBoxEditable(_cameraType, editable);
            EditFieldHelper.SetBoxEditable(_ipAddress, editable);
            EditFieldHelper.SetBoxEditable(_port, editable);
            EditFieldHelper.SetBoxEditable(_connectTimeout, editable);
            EditFieldHelper.SetBoxEditable(_receiveTimeout, editable);

            // 2、启用复选框单独切换可用状态。
            EditFieldHelper.SetCheckEditable(_enabled, editable);
        }

        #endregion

        #region 收集

        /// <summary>
        /// 从界面收集设备文件字段。
        /// </summary>
        /// <returns>当前界面上的相机设备文件。</returns>
        public CameraDeviceFile GetData()
        {
            // 1、按各控件当前文本/勾选状态组装对象。
            return new CameraDeviceFile
            {
                Key = EditFieldHelper.TextOrEmpty(_key.Text),
                Name = EditFieldHelper.TextOrNull(_deviceName.Text),
                Brand = EditFieldHelper.TextOrNull(_brand.Text),
                CameraType = EditFieldHelper.CameraTypeFromDisplay(_cameraType.Text),
                IpAddress = EditFieldHelper.TextOrNull(_ipAddress.Text),
                Port = EditFieldHelper.ParseNullableInt(_port.Text, "端口"),
                ConnectTimeoutMs = EditFieldHelper.ParseInt(_connectTimeout.Text, "连接超时"),
                ReceiveTimeoutMs = EditFieldHelper.ParseInt(_receiveTimeout.Text, "接收超时"),
                Enabled = EditFieldHelper.ParseBool(_enabled.CheckState)
            };
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 空或空白字符串显示为破折号。
        /// </summary>
        /// <param name="value">原始字符串。</param>
        /// <returns>有内容则原样，否则 "—"。</returns>
        private static string TextOrDash(string value)
        {
            // 1、能转成非空字符串就用原文，否则用占位。
            return Convert.ToString(value, CultureInfo.InvariantCulture) is string text && text.Length > 0
                ? text
                : "—";
        }

        /// <summary>
        /// 相机类型显示文案：Mono / Stereo 转成中英对照，其它走占位规则。
        /// </summary>
        /// <param name="cameraType">配置里的相机类型。</param>
        /// <returns>界面显示文本。</returns>
        private static string CameraTypeText(string cameraType)
        {
            // 1、单目。
            if (string.Equals(cameraType, "Mono", StringComparison.OrdinalIgnoreCase))
            {
                return "单目 Mono";
            }

            // 2、双目。
            if (string.Equals(cameraType, "Stereo", StringComparison.OrdinalIgnoreCase))
            {
                return "双目 Stereo";
            }

            // 3、未知类型按普通文本或破折号处理。
            return TextOrDash(cameraType);
        }

        #endregion
    }
}
