using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Model.Devices;

namespace FireflyLite.Application.Settings.DeviceSettings
{
    /// <summary>
    /// KWM 采集参数控件。展示引擎模式、增益曝光、深度范围，以及单次 / 重复 / HDR 三种曝光模式。
    /// </summary>
    public partial class KwmCaptureControl : UserControl
    {
        #region 字段/常量

        /// <summary>
        /// 曝光模式页签选中时的底色。
        /// </summary>
        private static readonly Color TabSelected = Color.FromArgb(58, 74, 112);

        /// <summary>
        /// 曝光模式页签未选中时的底色。
        /// </summary>
        private static readonly Color TabNormal = Color.FromArgb(54, 58, 90);

        /// <summary>
        /// 曝光模式页签选中时的边框色。
        /// </summary>
        private static readonly Color TabBorderSelected = Color.FromArgb(120, 140, 180);

        /// <summary>
        /// 曝光模式页签未选中时的边框色。
        /// </summary>
        private static readonly Color TabBorderNormal = Color.FromArgb(102, 105, 129);

        /// <summary>
        /// 最近一次绑定进来的采集配置，收集时用来保留 Key、Brand、选项字典等只读字段。
        /// </summary>
        private KwmCaptureConfig _source;

        /// <summary>
        /// 当前选中的曝光模式：Single / Repeat / Hdr。
        /// </summary>
        private string _exposureMode = "Single";

        #endregion

        #region 构造

        /// <summary>
        /// 创建控件，挂上曝光模式页签点击，并默认显示单次曝光。
        /// </summary>
        public KwmCaptureControl()
        {
            // 1、加载设计器布局。
            InitializeComponent();

            // 2、三个页签点到对应曝光面板。
            _modeSingle.Click += (sender, e) => ShowExposureMode("Single");
            _modeRepeat.Click += (sender, e) => ShowExposureMode("Repeat");
            _modeHdr.Click += (sender, e) => ShowExposureMode("Hdr");

            // 3、初始落在单次曝光。
            ShowExposureMode("Single");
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
        /// 把采集配置刷进界面各字段，并按配置切换曝光模式面板。
        /// </summary>
        /// <param name="data">KWM 采集配置；为空时字段显示占位符。</param>
        public void SetData(KwmCaptureConfig data)
        {
            // 1、记住来源，收集时还要拿 Key、Brand 和选项字典。
            _source = data;

            // 2、引擎模式只展示当前项，选项字典仍留在来源里。
            _engineMode.Items.Clear();
            string engine = FormatOption(data?.EngineMode?.Current, data?.EngineMode?.Options);
            _engineMode.SelectedIndex = _engineMode.Items.Add(engine);

            // 3、刷公共采集字段。
            _gain.Text = NumberOrDash(data?.Gain);
            _exposureTime.Text = data == null ? "—" : data.ExposureTimeUs.ToString(CultureInfo.InvariantCulture);
            _ledCurrent.Text = data == null ? "—" : data.LedCurrent.ToString(CultureInfo.InvariantCulture);
            _confidence.Text = NumberOrDash(data?.Confidence);
            _smoothLevel.Text = data == null ? "—" : data.SmoothLevel.ToString(CultureInfo.InvariantCulture);
            _applyBeforeCapture.CheckState = BoolState(data?.ApplyParametersBeforeCapture);

            // 4、刷深度范围与过曝提示。
            _depthMin.Text = NumberOrDash(data?.DepthMinMm);
            _depthMax.Text = NumberOrDash(data?.DepthMaxMm);
            _showOverexposure.CheckState = BoolState(data?.ShowOverexposure);

            // 5、刷重复次数，并把 HDR 子配置交给内嵌控件。
            _repeatCount.Text = data?.ExposureMode?.Repeat == null
                ? "—"
                : data.ExposureMode.Repeat.Count.ToString(CultureInfo.InvariantCulture);
            _hdr.SetData(data?.ExposureMode?.Hdr);

            // 6、按当前曝光模式切面板；空值按单次处理。
            string mode = data?.ExposureMode?.Current;
            if (string.IsNullOrWhiteSpace(mode))
            {
                mode = "Single";
            }

            ShowExposureMode(mode);
        }

        #endregion

        #region 编辑态

        /// <summary>
        /// 切换只读 / 可编辑。页签按钮与 HDR 子控件一并跟着变。
        /// </summary>
        /// <param name="editable">true 可改，false 只读。</param>
        public void SetEditable(bool editable)
        {
            // 1、公共采集字段。
            EditFieldHelper.SetComboEditable(_engineMode, editable);
            EditFieldHelper.SetBoxEditable(_gain, editable);
            EditFieldHelper.SetBoxEditable(_exposureTime, editable);
            EditFieldHelper.SetBoxEditable(_ledCurrent, editable);
            EditFieldHelper.SetBoxEditable(_confidence, editable);
            EditFieldHelper.SetBoxEditable(_smoothLevel, editable);
            EditFieldHelper.SetCheckEditable(_applyBeforeCapture, editable);
            EditFieldHelper.SetBoxEditable(_depthMin, editable);
            EditFieldHelper.SetBoxEditable(_depthMax, editable);
            EditFieldHelper.SetCheckEditable(_showOverexposure, editable);

            // 2、重复次数与曝光模式页签。
            EditFieldHelper.SetBoxEditable(_repeatCount, editable);
            _modeSingle.Enabled = editable;
            _modeRepeat.Enabled = editable;
            _modeHdr.Enabled = editable;

            // 3、HDR 子控件。
            _hdr.SetEditable(editable);
        }

        #endregion

        #region 收集

        /// <summary>
        /// 从界面收集一份新的采集配置。Key、Brand、选项字典沿用来源。
        /// </summary>
        /// <returns>当前界面上的 KWM 采集配置。</returns>
        public KwmCaptureConfig GetData()
        {
            // 1、组装公共字段与曝光模式，HDR 交给子控件收集。
            KwmCaptureConfig data = new KwmCaptureConfig
            {
                Key = _source == null ? null : _source.Key,
                Brand = _source == null ? null : _source.Brand,
                ApplyParametersBeforeCapture = EditFieldHelper.ParseBool(_applyBeforeCapture.CheckState),
                EngineMode = new NamedOption
                {
                    Current = _source?.EngineMode?.Current,
                    Options = _source?.EngineMode?.Options
                },
                Gain = EditFieldHelper.ParseDouble(_gain.Text, "增益"),
                ExposureTimeUs = EditFieldHelper.ParseInt(_exposureTime.Text, "曝光时间"),
                LedCurrent = EditFieldHelper.ParseInt(_ledCurrent.Text, "投影亮度"),
                Confidence = EditFieldHelper.ParseDouble(_confidence.Text, "置信度"),
                SmoothLevel = EditFieldHelper.ParseInt(_smoothLevel.Text, "平滑等级"),
                DepthMinMm = EditFieldHelper.ParseDouble(_depthMin.Text, "深度下限"),
                DepthMaxMm = EditFieldHelper.ParseDouble(_depthMax.Text, "深度上限"),
                ShowOverexposure = EditFieldHelper.ParseBool(_showOverexposure.CheckState),
                ExposureMode = new KwmExposureMode
                {
                    Current = _exposureMode,
                    Options = _source?.ExposureMode?.Options,
                    Repeat = new KwmRepeatExposure
                    {
                        Count = EditFieldHelper.ParseInt(_repeatCount.Text, "重复次数")
                    },
                    Hdr = _hdr.GetData()
                }
            };
            return data;
        }

        #endregion

        #region 辅助方法

        /// <summary>
        /// 按曝光模式显示对应面板，并刷新页签高亮。
        /// </summary>
        /// <param name="mode">Single / Repeat / Hdr；空值按 Single。</param>
        private void ShowExposureMode(string mode)
        {
            // 1、记下当前模式，并判断三个面板谁该显示。
            string current = mode ?? "Single";
            _exposureMode = current;
            bool single = string.Equals(current, "Single", StringComparison.OrdinalIgnoreCase);
            bool repeat = string.Equals(current, "Repeat", StringComparison.OrdinalIgnoreCase);
            bool hdr = string.Equals(current, "Hdr", StringComparison.OrdinalIgnoreCase)
                || string.Equals(current, "HDR", StringComparison.OrdinalIgnoreCase);

            // 2、显隐与置顶对应面板。
            _singlePanel.Visible = single;
            _repeatPanel.Visible = repeat;
            _hdrPanel.Visible = hdr;

            if (single)
            {
                _singlePanel.BringToFront();
            }
            else if (repeat)
            {
                _repeatPanel.BringToFront();
            }
            else
            {
                _hdrPanel.BringToFront();
            }

            // 3、页签高亮跟随选中态。
            StyleTab(_modeSingle, single);
            StyleTab(_modeRepeat, repeat);
            StyleTab(_modeHdr, hdr);

            // 4、触发布局，避免面板切换后高度不对。
            _modeHost.PerformLayout();
            _exposureLayout.PerformLayout();
        }

        /// <summary>
        /// 按选中态刷页签底色和边框色。
        /// </summary>
        /// <param name="button">页签按钮。</param>
        /// <param name="selected">是否为当前模式。</param>
        private static void StyleTab(Button button, bool selected)
        {
            // 1、选中用高亮色，未选中用常态色。
            button.BackColor = selected ? TabSelected : TabNormal;
            button.FlatAppearance.BorderColor = selected ? TabBorderSelected : TabBorderNormal;
        }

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
        /// 把选项键格式成“显示名（键）”；没有显示名时只回键，空键回破折号。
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

            // 2、字典里有中文显示名时拼成“显示名（键）”。
            string text;
            if (options != null && options.TryGetValue(current, out text) && !string.IsNullOrWhiteSpace(text))
            {
                return text + "（" + current + "）";
            }

            // 3、否则直接回键。
            return current;
        }

        #endregion
    }
}
