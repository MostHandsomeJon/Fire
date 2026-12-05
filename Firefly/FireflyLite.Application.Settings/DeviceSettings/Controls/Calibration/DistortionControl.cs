using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Model.Devices;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// 畸变系数控件。编辑径向 K1/K2/K3 与切向 P1/P2。
    /// </summary>
    public partial class DistortionControl : UserControl
    {
        #region 构造

        /// <summary>
        /// 创建畸变系数控件。
        /// </summary>
        public DistortionControl()
        {
            // 1、先摆设计器里的控件。
            InitializeComponent();

            // 2、关掉自带滚动，外层滚动托管。
            AutoScroll = false;
        }

        #endregion

        #region 数据绑定

        /// <summary>
        /// 灌入畸变系数；缺值显示破折号。
        /// </summary>
        public void SetData(CameraDistortion data)
        {
            // 1、径向三项。
            _k1.Text = Format(data?.K1);
            _k2.Text = Format(data?.K2);
            _k3.Text = Format(data?.K3);

            // 2、切向两项。
            _p1.Text = Format(data?.P1);
            _p2.Text = Format(data?.P2);
        }

        #endregion

        #region 编辑态

        /// <summary>
        /// 切换只读 / 可编辑。五个畸变格子一并处理。
        /// </summary>
        public void SetEditable(bool editable)
        {
            // 1、径向与切向全部跟随。
            EditFieldHelper.SetBoxEditable(_k1, editable);
            EditFieldHelper.SetBoxEditable(_k2, editable);
            EditFieldHelper.SetBoxEditable(_k3, editable);
            EditFieldHelper.SetBoxEditable(_p1, editable);
            EditFieldHelper.SetBoxEditable(_p2, editable);
        }

        #endregion

        #region 收集

        /// <summary>
        /// 从界面收集畸变系数；空格解析为 null。
        /// </summary>
        public CameraDistortion GetData()
        {
            // 1、按字段名解析可空 double 并组装。
            return new CameraDistortion
            {
                K1 = EditFieldHelper.ParseNullableDouble(_k1.Text, "K1"),
                K2 = EditFieldHelper.ParseNullableDouble(_k2.Text, "K2"),
                K3 = EditFieldHelper.ParseNullableDouble(_k3.Text, "K3"),
                P1 = EditFieldHelper.ParseNullableDouble(_p1.Text, "P1"),
                P2 = EditFieldHelper.ParseNullableDouble(_p2.Text, "P2")
            };
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 格式化可空 double；null 返回破折号。
        /// </summary>
        private static string Format(double? value)
        {
            // 1、null 写破折号，否则用不变区域文化写出。
            return value == null ? "—" : value.Value.ToString("G10", CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
