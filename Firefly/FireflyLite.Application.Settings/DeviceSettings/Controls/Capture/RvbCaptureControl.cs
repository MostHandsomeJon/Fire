using System;
using System.Collections.Generic;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Model.Devices;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// 如本采集参数。单目、双目共用同一份配置与同一控件，不按相机类型拆页。
    /// </summary>
    public partial class RvbCaptureControl : UserControl
    {
        #region 字段/常量

        /// <summary>
        /// 投影颜色键到中文显示名的对照。未收录的键原样显示。
        /// </summary>
        private static readonly Dictionary<string, string> ProjectionColorText =
            new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
            {
                { "Blue", "蓝色" }
            };

        /// <summary>
        /// 最近一次绑定进来的采集配置，收集时用来保留 Key、Brand 和只读选项字段。
        /// </summary>
        private RvbCaptureConfig _source;

        #endregion

        #region 构造

        /// <summary>
        /// 创建控件并加载设计器布局。
        /// </summary>
        public RvbCaptureControl()
        {
            // 1、加载设计器布局。
            InitializeComponent();
        }

        #endregion

        #region 生命周期

        /// <summary>
        /// 句柄创建后换掉系统滚动条。设计器里不换，避免保存时把内容表格的父级改掉。
        /// </summary>
        protected override void OnLoad(EventArgs e)
        {
            // 1、先走基类加载。
            base.OnLoad(e);

            // 2、运行时用扁平滚动宿主包住内容表；设计器阶段保持原样。
            if (!DesignMode)
            {
                AutoScroll = false;
                FlatScrollHost.Adopt(this, _layout);
            }
        }

        #endregion

        #region 数据绑定

        /// <summary>
        /// 把采集配置刷进界面各字段，并把 HDR 交给内嵌控件。
        /// </summary>
        /// <param name="data">如本采集配置；为空时字段显示占位符。</param>
        public void SetData(RvbCaptureConfig data)
        {
            // 1、记住来源，收集时还要拿 Key、Brand 和只读选项。
            _source = data;
            RvbCaptureParameters p = data?.CaptureParameters;

            // 2、采集模式与投影颜色只展示当前项。
            _captureMode.Items.Clear();
            _captureMode.SelectedIndex = _captureMode.Items.Add(
                FormatOption(p?.CaptureMode?.Current, p?.CaptureMode?.Options));

            _projectionColor.Items.Clear();
            _projectionColor.SelectedIndex = _projectionColor.Items.Add(
                FormatProjectionColor(p?.ProjectionColor));

            // 3、刷 2D 相关字段。
            _exposure2d.Text = NumberOrDash(p?.Exposure2dMs);
            _gain2d.Text = NumberOrDash(p?.Gain2d);
            _gamma2d.Text = NumberOrDash(p?.Gamma2d);
            _useProjector.CheckState = BoolState(p?.UseProjectorFor2d);

            // 4、刷 3D 相关字段。
            _exposure3d.Text = NumberOrDash(p?.Exposure3dMs);
            _gain3d.Text = NumberOrDash(p?.Gain3d);
            _scanCount.Text = p == null ? "—" : p.ScanCount.ToString(CultureInfo.InvariantCulture);
            _capture2dDuring3d.CheckState = BoolState(p?.Capture2dDuring3d);

            // 5、刷对比度、投影亮度、带宽。
            _contrastThreshold.Text = NumberOrDash(p?.ContrastThreshold);
            _projectionBrightness.Text = p == null
                ? "—"
                : p.ProjectionBrightness.ToString(CultureInfo.InvariantCulture);
            _bandwidth.Text = NumberOrDash(p?.BandwidthPercent);

            // 6、HDR 子配置交给内嵌控件。
            _hdr.SetData(data?.Hdr);
        }

        #endregion

        #region 编辑态

        /// <summary>
        /// 切换只读 / 可编辑。HDR 子控件一并跟着变。
        /// </summary>
        /// <param name="editable">true 可改，false 只读。</param>
        public void SetEditable(bool editable)
        {
            // 1、采集模式与投影颜色。
            EditFieldHelper.SetComboEditable(_captureMode, editable);
            EditFieldHelper.SetComboEditable(_projectionColor, editable);

            // 2、2D / 3D 与公共参数字段。
            EditFieldHelper.SetBoxEditable(_exposure2d, editable);
            EditFieldHelper.SetBoxEditable(_gain2d, editable);
            EditFieldHelper.SetBoxEditable(_gamma2d, editable);
            EditFieldHelper.SetCheckEditable(_useProjector, editable);
            EditFieldHelper.SetBoxEditable(_exposure3d, editable);
            EditFieldHelper.SetBoxEditable(_gain3d, editable);
            EditFieldHelper.SetBoxEditable(_scanCount, editable);
            EditFieldHelper.SetCheckEditable(_capture2dDuring3d, editable);
            EditFieldHelper.SetBoxEditable(_contrastThreshold, editable);
            EditFieldHelper.SetBoxEditable(_projectionBrightness, editable);
            EditFieldHelper.SetBoxEditable(_bandwidth, editable);

            // 3、HDR 子控件。
            _hdr.SetEditable(editable);
        }

        #endregion

        #region 收集

        /// <summary>
        /// 从界面收集一份新的采集配置。Key、Brand、只读选项沿用来源。
        /// </summary>
        /// <returns>当前界面上的如本采集配置。</returns>
        public RvbCaptureConfig GetData()
        {
            // 1、组装采集参数，HDR 交给子控件收集。
            return new RvbCaptureConfig
            {
                Key = _source == null ? null : _source.Key,
                Brand = _source == null ? null : _source.Brand,
                CaptureParameters = new RvbCaptureParameters
                {
                    CaptureMode = new NamedOption
                    {
                        Current = _source?.CaptureParameters?.CaptureMode?.Current,
                        Options = _source?.CaptureParameters?.CaptureMode?.Options
                    },
                    ProjectionColor = _source?.CaptureParameters?.ProjectionColor,
                    Exposure2dMs = EditFieldHelper.ParseDouble(_exposure2d.Text, "2D 曝光"),
                    Gain2d = EditFieldHelper.ParseDouble(_gain2d.Text, "2D 增益"),
                    Gamma2d = EditFieldHelper.ParseDouble(_gamma2d.Text, "2D Gamma"),
                    UseProjectorFor2d = EditFieldHelper.ParseBool(_useProjector.CheckState),
                    Exposure3dMs = EditFieldHelper.ParseDouble(_exposure3d.Text, "3D 曝光"),
                    Gain3d = EditFieldHelper.ParseDouble(_gain3d.Text, "3D 增益"),
                    ScanCount = EditFieldHelper.ParseInt(_scanCount.Text, "扫描次数"),
                    Capture2dDuring3d = EditFieldHelper.ParseBool(_capture2dDuring3d.CheckState),
                    ContrastThreshold = EditFieldHelper.ParseDouble(_contrastThreshold.Text, "对比度阈值"),
                    ProjectionBrightness = EditFieldHelper.ParseInt(_projectionBrightness.Text, "投影亮度"),
                    BandwidthPercent = EditFieldHelper.ParseDouble(_bandwidth.Text, "带宽")
                },
                Hdr = _hdr.GetData()
            };
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 可空布尔转三态勾选：true 勾选，false 未勾选，null 不确定。
        /// </summary>
        /// <param name="value">可空布尔。</param>
        /// <returns>对应的 CheckState。</returns>
        private static CheckState BoolState(bool? value)
        {
            // 1、true → 勾选。
            if (value == true)
            {
                return CheckState.Checked;
            }

            // 2、false → 未勾选。
            if (value == false)
            {
                return CheckState.Unchecked;
            }

            // 3、null → 不确定。
            return CheckState.Indeterminate;
        }

        /// <summary>
        /// 数字转显示文本；空值用破折号占位。
        /// </summary>
        /// <param name="value">可空浮点。</param>
        /// <returns>不变文化格式字符串，或 "—"。</returns>
        private static string NumberOrDash(double? value)
        {
            // 1、空值显示破折号，有值按不变文化写出。
            return value == null ? "—" : value.Value.ToString(CultureInfo.InvariantCulture);
        }

        /// <summary>
        /// 把选项键格式成显示名；没有显示名时回键，空键回破折号。
        /// </summary>
        /// <param name="current">当前选项键。</param>
        /// <param name="options">键到显示名的字典。</param>
        /// <returns>界面展示用文本。</returns>
        private static string FormatOption(string current, Dictionary<string, string> options)
        {
            // 1、没有当前键就显示占位。
            if (string.IsNullOrWhiteSpace(current))
            {
                return "—";
            }

            // 2、字典里有显示名就用显示名。
            string text;
            if (options != null && options.TryGetValue(current, out text) && !string.IsNullOrWhiteSpace(text))
            {
                return text;
            }

            // 3、否则直接回键。
            return current;
        }

        /// <summary>
        /// 投影颜色键转中文显示；未收录的键原样返回，空值回破折号。
        /// </summary>
        /// <param name="color">投影颜色键，例如 Blue。</param>
        /// <returns>界面展示用文本。</returns>
        private static string FormatProjectionColor(string color)
        {
            // 1、空值显示占位。
            if (string.IsNullOrWhiteSpace(color))
            {
                return "—";
            }

            // 2、对照表有中文就用中文。
            string text;
            if (ProjectionColorText.TryGetValue(color, out text))
            {
                return text;
            }

            // 3、否则原样回键。
            return color;
        }

        #endregion
    }
}
