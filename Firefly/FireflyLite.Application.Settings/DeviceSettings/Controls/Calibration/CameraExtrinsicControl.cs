using System;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Application.Settings.DeviceSettings.ViewModels;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Model.Devices;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// 相机外参控件。展示或编辑旋转矩阵与平移向量；Key 只随收集带回，界面不直接改。
    /// </summary>
    public partial class CameraExtrinsicControl : UserControl
    {
        #region 字段

        /// <summary>
        /// 外参 Key，界面不直接编辑，收集时带回。
        /// </summary>
        private string _key;

        #endregion

        #region 构造

        /// <summary>
        /// 创建外参控件。
        /// </summary>
        public CameraExtrinsicControl()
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
        /// 用视图数据灌入旋转矩阵与平移向量，并按需显示提示信息。
        /// </summary>
        public void SetData(ExtrinsicViewData data, string message)
        {
            // 1、提示信息：有文案才显示。
            _message.Text = message ?? string.Empty;
            _message.Visible = !string.IsNullOrEmpty(message);

            // 2、旋转矩阵九个格子逐一回显，缺值写破折号。
            double[][] rotation = data == null ? null : data.RotationMatrix;
            SetCell(_r00, rotation, 0, 0);
            SetCell(_r01, rotation, 0, 1);
            SetCell(_r02, rotation, 0, 2);
            SetCell(_r10, rotation, 1, 0);
            SetCell(_r11, rotation, 1, 1);
            SetCell(_r12, rotation, 1, 2);
            SetCell(_r20, rotation, 2, 0);
            SetCell(_r21, rotation, 2, 1);
            SetCell(_r22, rotation, 2, 2);

            // 3、平移向量三个分量回显。
            double[] translation = data == null ? null : data.TranslationVector;
            _tx.Text = Format(translation, 0);
            _ty.Text = Format(translation, 1);
            _tz.Text = Format(translation, 2);
        }

        /// <summary>
        /// 灌入完整外参（含 Key），用于编辑草稿回显。
        /// </summary>
        public void SetData(CameraExtrinsicConfig data, string message)
        {
            // 1、先记下 Key，收集时原样带回。
            _key = data == null ? null : data.Key;

            // 2、转成视图数据再走通用回显。
            SetData(data == null ? null : new ExtrinsicViewData
            {
                RotationMatrix = data.RotationMatrix,
                TranslationVector = data.TranslationVector
            }, message);
        }

        #endregion

        #region 编辑态

        /// <summary>
        /// 切换只读 / 可编辑。矩阵与平移格子一并处理。
        /// </summary>
        public void SetEditable(bool editable)
        {
            // 1、旋转矩阵九格。
            EditFieldHelper.SetBoxEditable(_r00, editable);
            EditFieldHelper.SetBoxEditable(_r01, editable);
            EditFieldHelper.SetBoxEditable(_r02, editable);
            EditFieldHelper.SetBoxEditable(_r10, editable);
            EditFieldHelper.SetBoxEditable(_r11, editable);
            EditFieldHelper.SetBoxEditable(_r12, editable);
            EditFieldHelper.SetBoxEditable(_r20, editable);
            EditFieldHelper.SetBoxEditable(_r21, editable);
            EditFieldHelper.SetBoxEditable(_r22, editable);

            // 2、平移向量三格。
            EditFieldHelper.SetBoxEditable(_tx, editable);
            EditFieldHelper.SetBoxEditable(_ty, editable);
            EditFieldHelper.SetBoxEditable(_tz, editable);
        }

        #endregion

        #region 收集

        /// <summary>
        /// 从界面收集外参配置（含 Key、旋转矩阵、平移向量）。
        /// </summary>
        public CameraExtrinsicConfig GetData()
        {
            // 1、按行列读出矩阵与平移，组装配置对象。
            return new CameraExtrinsicConfig
            {
                Key = _key,
                RotationMatrix = new[]
                {
                    new[] { ReadCell(_r00, "R00"), ReadCell(_r01, "R01"), ReadCell(_r02, "R02") },
                    new[] { ReadCell(_r10, "R10"), ReadCell(_r11, "R11"), ReadCell(_r12, "R12") },
                    new[] { ReadCell(_r20, "R20"), ReadCell(_r21, "R21"), ReadCell(_r22, "R22") }
                },
                TranslationVector = new[]
                {
                    ReadCell(_tx, "Tx"),
                    ReadCell(_ty, "Ty"),
                    ReadCell(_tz, "Tz")
                }
            };
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 把输入框文字解析为 double；字段名用于报错提示。
        /// </summary>
        private static double ReadCell(RoundedTextBox box, string field)
        {
            // 1、交给统一解析，空值或非法会抛带字段名的异常。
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

        /// <summary>
        /// 格式化向量分量；越界或空向量返回破折号。
        /// </summary>
        private static string Format(double[] values, int index)
        {
            // 1、空或越界直接破折号。
            if (values == null || index < 0 || index >= values.Length)
            {
                return "—";
            }

            // 2、用不变区域文化写出。
            return values[index].ToString("G10", CultureInfo.InvariantCulture);
        }

        #endregion
    }
}
