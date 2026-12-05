using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Model.Devices;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// 双目内参控件。编辑品牌、相机类型与左/右成像单元。
    /// </summary>
    public partial class StereoIntrinsicControl : UserControl
    {
        #region 字段

        /// <summary>
        /// 内参 Key，界面不直接编辑，收集时带回。
        /// </summary>
        private string _key;

        #endregion

        #region 构造

        /// <summary>
        /// 创建双目内参控件。
        /// </summary>
        public StereoIntrinsicControl()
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

            // 2、运行时关掉自带滚动，交给 FlatScrollHost 托管布局面板。
            if (!DesignMode)
            {
                AutoScroll = false;
                FlatScrollHost.Adopt(this, _layout);
            }
        }

        #endregion

        #region 数据绑定

        /// <summary>
        /// 灌入双目内参：Key、品牌、类型与左右成像单元。
        /// </summary>
        public void SetData(CameraIntrinsicConfig data)
        {
            // 1、记下 Key，收集时原样带回。
            _key = data == null ? null : data.Key;

            // 2、品牌与相机类型回显。
            _brand.Text = OrDash(data?.Brand);
            _cameraType.Text = CameraTypeText(data?.CameraType);

            // 3、左单元取 Cameras[0]，右单元取 Cameras[1]。
            _leftUnit.SetData(data?.Cameras?.ElementAtOrDefault(0));
            _rightUnit.SetData(data?.Cameras?.ElementAtOrDefault(1));
        }

        #endregion

        #region 编辑态

        /// <summary>
        /// 切换只读 / 可编辑。品牌、类型与左右单元一并处理。
        /// </summary>
        public void SetEditable(bool editable)
        {
            // 1、品牌与相机类型。
            EditFieldHelper.SetBoxEditable(_brand, editable);
            EditFieldHelper.SetBoxEditable(_cameraType, editable);

            // 2、左右成像单元跟随。
            _leftUnit.SetEditable(editable);
            _rightUnit.SetEditable(editable);
        }

        #endregion

        #region 收集

        /// <summary>
        /// 从界面收集双目内参配置。
        /// </summary>
        public CameraIntrinsicConfig GetData()
        {
            // 1、组装配置；Cameras 为左、右两项。
            return new CameraIntrinsicConfig
            {
                Key = _key,
                Brand = EditFieldHelper.TextOrNull(_brand.Text),
                CameraType = EditFieldHelper.CameraTypeFromDisplay(_cameraType.Text),
                Cameras = new List<CameraIntrinsicUnit> { _leftUnit.GetData(), _rightUnit.GetData() }
            };
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 空或空白字符串写成破折号，否则原样返回。
        /// </summary>
        private static string OrDash(string value)
        {
            // 1、空白用破折号占位。
            return string.IsNullOrWhiteSpace(value) ? "—" : value;
        }

        /// <summary>
        /// 把相机类型码转成界面显示文案。
        /// </summary>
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

            // 3、其它原样或破折号。
            return OrDash(cameraType);
        }

        #endregion
    }
}
