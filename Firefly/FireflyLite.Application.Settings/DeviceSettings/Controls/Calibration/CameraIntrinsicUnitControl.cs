using System;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Model.Devices;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// 单个成像单元内参控件。编辑单元名、内参矩阵与畸变系数。
    /// </summary>
    public partial class CameraIntrinsicUnitControl : UserControl
    {
        #region 构造

        /// <summary>
        /// 创建成像单元内参控件。
        /// </summary>
        public CameraIntrinsicUnitControl()
        {
            // 1、先摆设计器里的控件。
            InitializeComponent();

            // 2、关掉自带滚动，外层滚动托管。
            AutoScroll = false;
        }

        #endregion

        #region 数据绑定

        /// <summary>
        /// 灌入成像单元数据：名称、内参矩阵、畸变。
        /// </summary>
        public void SetData(CameraIntrinsicUnit data)
        {
            // 1、单元名；缺数据写提示，空名写破折号。
            _unitName.Text = data == null
                ? "成像单元数据缺失"
                : (Convert.ToString(data?.Name, CultureInfo.InvariantCulture) is string name && name.Length > 0 ? name : "—");

            // 2、内参矩阵九格回显。
            double[][] matrix = data == null ? null : data.Matrix;
            SetCell(_k00, matrix, 0, 0);
            SetCell(_k01, matrix, 0, 1);
            SetCell(_k02, matrix, 0, 2);
            SetCell(_k10, matrix, 1, 0);
            SetCell(_k11, matrix, 1, 1);
            SetCell(_k12, matrix, 1, 2);
            SetCell(_k20, matrix, 2, 0);
            SetCell(_k21, matrix, 2, 1);
            SetCell(_k22, matrix, 2, 2);

            // 3、畸变子控件一并回显。
            _distortion.SetData(data?.Distortion);
        }

        #endregion

        #region 编辑态

        /// <summary>
        /// 切换只读 / 可编辑。名称、矩阵与畸变一并处理。
        /// </summary>
        public void SetEditable(bool editable)
        {
            // 1、单元名与内参矩阵九格。
            EditFieldHelper.SetBoxEditable(_unitName, editable);
            EditFieldHelper.SetBoxEditable(_k00, editable);
            EditFieldHelper.SetBoxEditable(_k01, editable);
            EditFieldHelper.SetBoxEditable(_k02, editable);
            EditFieldHelper.SetBoxEditable(_k10, editable);
            EditFieldHelper.SetBoxEditable(_k11, editable);
            EditFieldHelper.SetBoxEditable(_k12, editable);
            EditFieldHelper.SetBoxEditable(_k20, editable);
            EditFieldHelper.SetBoxEditable(_k21, editable);
            EditFieldHelper.SetBoxEditable(_k22, editable);

            // 2、畸变子控件跟随。
            _distortion.SetEditable(editable);
        }

        #endregion

        #region 收集

        /// <summary>
        /// 从界面收集成像单元（名称、矩阵、畸变）。
        /// </summary>
        public CameraIntrinsicUnit GetData()
        {
            // 1、组装单元对象并读出畸变。
            return new CameraIntrinsicUnit
            {
                Name = EditFieldHelper.TextOrNull(_unitName.Text),
                Matrix = new[]
                {
                    new[] { Read(_k00, "K00"), Read(_k01, "K01"), Read(_k02, "K02") },
                    new[] { Read(_k10, "K10"), Read(_k11, "K11"), Read(_k12, "K12") },
                    new[] { Read(_k20, "K20"), Read(_k21, "K21"), Read(_k22, "K22") }
                },
                Distortion = _distortion.GetData()
            };
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 把输入框文字解析为 double；字段名用于报错提示。
        /// </summary>
        private static double Read(RoundedTextBox box, string field)
        {
            // 1、交给统一解析。
            return EditFieldHelper.ParseDouble(box.Text, field);
        }

        /// <summary>
        /// 把矩阵指定行列写到输入框；缺值显示破折号。
        /// </summary>
        private static void SetCell(RoundedTextBox box, double[][] matrix, int row, int column)
        {
            // 1、判断行列是否都有值。
            bool has = matrix != null
                && row < matrix.Length
                && matrix[row] != null
                && column < matrix[row].Length;

            // 2、有值用不变区域文化格式化，否则写破折号。
            box.Text = has
                ? matrix[row][column].ToString("G10", CultureInfo.InvariantCulture)
                : "—";
        }

        #endregion
    }
}
