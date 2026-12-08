using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>统一离线条码属性栏。只编辑配置与人工示例，不生成可扫码图形。</summary>
    [ToolboxItem(true)]
    public partial class BarcodePropertiesControl : UserControl
    {
        #region 字段与属性

        /// <summary>固定说明与动态显示反馈的悬停提示，由本控件组件容器统一拥有及释放。</summary>
        private ToolTip _captionTip;

        private BarcodeObject _baseline;
        private string _loadedContent;
        private string _loadedCustom;
        private bool _loading;
        private static readonly string[] SourceCaptions =
            { "固定文本", "序列号", "日期", "时间", "网络", "串口", "文件", "人工输入", "数据库" };

        /// <summary>请求整体提交条码专属属性。</summary>
        public event EventHandler ApplyRequested;

        #endregion

        #region 构造函数

        /// <summary>创建固定设计器布局并连接编辑事件。</summary>
        public BarcodePropertiesControl()
        {
            InitializeComponent();

            // 先完善固定标签的纯显示配置；不改变下拉项、选择状态或原有编辑事件。
            InitializeCaptionFeedback();
            InitializeStatusFeedback();
            Choices(_symbology, typeof(BarcodeSymbology));
            Choices(_qrCorrection, typeof(QrErrorCorrection));
            Choices(_qrMode, typeof(QrEncodingMode), new[] { "自动", "数字", "字母数字", "字节", "日文汉字" });
            Choices(_fontKind, typeof(TextFontKind), new[] { "TrueType", "单线字型", "点阵字型", "SHX" });
            FontResourceField.Attach(_fontKind, _family, _bold, _italic, _fontCheck, _fontStatus);
            Choices(_spacingMode, typeof(TextSpacingMode), new[] { "字体默认", "额外间隔", "固定前进距离" });
            Choices(_alignment, typeof(TextAlignment), new[] { "左对齐", "居中", "右对齐" });
            Choices(_arrangement, typeof(TextArrangement), new[] { "水平", "垂直" });
            _sourceKind.Items.AddRange(SourceCaptions.Cast<object>().ToArray());
            _symbology.SelectedIndexChanged += OnSymbologyChanged;
            _quietEnabled.CheckedChanged += (sender, args) => UpdateModes();
            _customEnabled.CheckedChanged += (sender, args) => UpdateModes();
            _spacingMode.SelectedIndexChanged += (sender, args) => UpdateModes();
            _previewButton.Click += (sender, args) =>
            {
                if (TryBuild(_baseline, out var candidate, out var error))
                {
                    _sample.Text = candidate.GetPreviewContent();
                    var request = new BarcodePreviewRequest(candidate);
                    _status.Text = "人工内容预览；" + BarcodePreviewService.Describe(BarcodePreviewService.CreateScreenPreview().Check(request));
                }
            };
            _apply.Click += (sender, args) => ApplyRequested?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        /// <summary>统一固定属性说明的完整文字提示和公共显示颜色。</summary>
        private void InitializeCaptionFeedback()
        {
            // 1、提示对象属于当前属性面板，交由已有组件容器管理。
            //    不创建共享字体、独立窗口或每个标签各自的提示资源。
            if (components == null) components = new Container();
            _captionTip = new ToolTip(components);

            // 2、只枚举设计器的固定说明标签，不读取任何输入值或对象数据。
            //    保留原始文字、单位、页签归属和现有布局。
            var captions = new[]
            {
                _contentCaption, _sampleCaption,
                _label_symbology, _label_code39Gap, _label_qrCorrection,
                _label_qrMode, _label_qrVersion, _label_qrMask,
                _label_rows, _label_columns, _label_pdfCorrection,
                _label_module, _label_barHeight, _label_fixedWidth,
                _label_fixedHeight, _label_left, _label_right,
                _label_top, _label_bottom, _label_fontKind,
                _label_family, _label_height, _label_width,
                _label_space, _label_slant, _label_spacingMode,
                _label_spacing, _label_lineSpacing, _label_alignment,
                _label_arrangement, _label_offsetX, _label_offsetY,
                _label_humanWidth, _label_humanHeight, _label_custom
            };

            // 3、窄面板内允许省略显示；辅助访问和悬停提示保留完整原文。
            //    所有固定说明统一使用公共次要文字色，避免额外的局部主题。
            foreach (var caption in captions)
            {
                caption.AutoEllipsis = true;
                caption.ForeColor = FireflyTheme.MutedText;
                caption.AccessibleName = caption.Text;
                _captionTip.SetToolTip(caption, caption.Text);
            }

            // 4、固定说明无需订阅 TextChanged；组件容器关闭时统一清理提示。
        }

        /// <summary>连接已有状态标签的完整显示反馈，不改变实际状态判断。</summary>
        private void InitializeStatusFeedback()
        {
            // 1、复用固定说明已创建的提示组件，不增加第二个 ToolTip。
            //    两个标签均为只读显示信息，文本变化仅影响提示及辅助访问。
            _status.TextChanged += OnStatusFeedbackChanged;
            _fontStatus.TextChanged += OnStatusFeedbackChanged;

            // 2、同步初始状态，保证首次显示和后续变化使用相同反馈入口。
            OnStatusFeedbackChanged(this, EventArgs.Empty);
        }

        /// <summary>同步状态标签的完整文本，清空时不保留上一条提示。</summary>
        /// <param name="sender">触发文本变化的控件。</param>
        /// <param name="e">文本变化事件参数。</param>
        private void OnStatusFeedbackChanged(object sender, EventArgs e)
        {
            // 1、宿主释放期间不再访问提示组件，避免回调操作已关闭资源。
            if (_captionTip == null || IsDisposed || Disposing) return;

            // 2、只复制当前显示原文，不读取对象数据或执行检查。
            //    直接传入空字符串即可同步清除历史提示。
            _captionTip.SetToolTip(_status, _status.Text);
            _status.AccessibleDescription = _status.Text;
            _captionTip.SetToolTip(_fontStatus, _fontStatus.Text);
            _fontStatus.AccessibleDescription = _fontStatus.Text;
        }

        /// <summary>解除本控件增加的动态状态提示事件。</summary>
        private void DetachStatusFeedback()
        {
            // 1、未初始化或重复释放时不需要再次解绑。
            if (_captionTip == null) return;

            // 2、先解除监听，后续由组件容器释放提示对象。
            _status.TextChanged -= OnStatusFeedbackChanged;
            _fontStatus.TextChanged -= OnStatusFeedbackChanged;
        }

        #region 公共方法

        /// <summary>连续侧栏紧凑显示已启用；与输入草稿及对象身份无关。</summary>
        private bool _compactLayout;

        /// <summary>仅调整既有属性页的标准行间距，保留原有字段、长文本和表格滚动。</summary>
        public void UseCompactLayout()
        {
            if(_compactLayout||IsDisposed||Disposing)return;
            _compactLayout=true;
            SuspendLayout();
            try
            {
                // 1、标准输入行统一压缩两像素；长内容、提示及表格保持原尺寸。
                foreach(var layout in new[]{_contentLayout,_encodingLayout,_appearanceLayout,_humanLayout,_variableLayout})
                    ObjectPropertiesPanel.CompactPropertyRows(layout);
                // 码制行的显示高度也采用同一紧凑规则，切换时不会恢复旧间距。
                UpdateModes();
                // 2、保留原状态反馈及应用操作行，不重建页签或重新加载对象。
                Height=430;
            }
            finally{ResumeLayout(true);}
        }


        /// <summary>装入完整原稿并恢复当前码制的有效参数。</summary>
        /// <param name="item">当前条码对象。</param>
        public void LoadObject(BarcodeObject item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            _loading = true;
            try
            {
                // 1、保留原始文本与界面回显基线，避免换行规范化损失。
                _baseline = (BarcodeObject)item.CloneForEdit();
                _content.Text = item.Content;
                _loadedContent = _content.Text;
                _symbology.SelectedItem = item.Symbology;
                LoadEncoding(item.Encoding);

                // 2、外观参数独立于码制，空白可选值不转换成零。
                var a = item.Appearance;
                _module.Text = Format(a.Size.ModuleSize);
                _barHeight.Text = Format(a.Size.LinearBarHeight);
                _fixedWidth.Text = Format(a.Size.FixedWidth);
                _fixedHeight.Text = Format(a.Size.FixedHeight);
                _quietEnabled.Checked = a.QuietZone != null;
                _left.Text = Format(a.QuietZone?.Left ?? 0);
                _right.Text = Format(a.QuietZone?.Right ?? 0);
                _top.Text = Format(a.QuietZone?.Top ?? 0);
                _bottom.Text = Format(a.QuietZone?.Bottom ?? 0);
                _invert.Checked = a.InvertPreviewColors;

                // 3、附属文字与编码原稿独立，禁用时仍保存配置。
                var h = item.HumanReadableText;
                _humanEnabled.Checked = h.Enabled;
                _fontKind.SelectedItem = h.Font.Kind;
                _family.Text = h.Font.FamilyName;
                _bold.Checked = h.Font.Bold;
                _italic.Checked = h.Font.Italic;
                _height.Text = Format(h.Layout.CharacterHeight);
                _width.Text = Format(h.Layout.CharacterWidth);
                _space.Text = Format(h.Layout.SpaceWidth);
                _slant.Text = Format(h.Layout.SlantAngle);
                _spacingMode.SelectedItem = h.Layout.SpacingMode;
                _spacing.Text = Format(h.Layout.CharacterSpacing);
                _lineSpacing.Text = Format(h.Layout.LineSpacing);
                _alignment.SelectedItem = h.Layout.Alignment;
                _arrangement.SelectedItem = h.Layout.Arrangement;
                _offsetX.Text = Format(h.OffsetX);
                _offsetY.Text = Format(h.OffsetY);
                _humanWidth.Text = Format(h.FixedWidth);
                _humanHeight.Text = Format(h.FixedHeight);
                _customEnabled.Checked = h.CustomText != null;
                _custom.Text = h.CustomText ?? string.Empty;
                _loadedCustom = _custom.Text;

                // 4、按原顺序装入变量片段，不访问任何真实来源。
                _variableEnabled.Checked = item.Variables.Enabled;
                _variables.CancelEdit();
                _variables.Rows.Clear();
                foreach (var p in item.Variables.Parts)
                    _variables.Rows.Add(SourceCaptions[(int)p.Kind], p.SourceKey, p.SampleText);
                _sample.Text = item.GetPreviewContent();
                _status.Text = string.Empty;
                _fontStatus.Text = "待检查";
            }
            finally { _loading = false; }
            UpdateModes();
        }

        /// <summary>一次校验全部属性，在当前会话原稿上生成候选。</summary>
        /// <param name="item">当前会话对象。</param>
        /// <param name="candidate">成功时返回独立候选。</param>
        /// <param name="error">失败原因。</param>
        /// <returns>编辑数据有效时为 true，不代表码制内容已验证。</returns>
        public bool TryBuild(BarcodeObject item, out BarcodeObject candidate, out string error)
        {
            candidate = null;
            error = null;
            try
            {
                if (_baseline == null || item == null || _baseline.Id != item.Id ||
                    !BarcodePropertyData.Equivalent(_baseline, item))
                    throw new ArgumentException("条码属性基线已变化，请重新加载。");
                if (!_variables.EndEdit()) throw new ArgumentException("请完成变量单元格输入。");

                var encoding = ReadEncoding();
                var size = new BarcodeSizeSettings(Number(_module), Number(_barHeight),
                    Optional(_fixedWidth), Optional(_fixedHeight));
                var quiet = _quietEnabled.Checked ? new BarcodeQuietZone(Number(_left), Number(_right),
                    Number(_top), Number(_bottom)) : null;
                var appearance = new BarcodeAppearanceSettings(size, quiet, _invert.Checked);
                var font = new FontSettings(Selected<TextFontKind>(_fontKind), _family.Text, _bold.Checked, _italic.Checked);
                var layout = new TextLayoutSettings(Number(_height), Optional(_width), Optional(_space), Number(_slant),
                    Selected<TextSpacingMode>(_spacingMode), Number(_spacing), Number(_lineSpacing),
                    Selected<TextAlignment>(_alignment), Selected<TextArrangement>(_arrangement));
                string custom = !_customEnabled.Checked ? null :
                    _custom.Text == _loadedCustom && _baseline.HumanReadableText.CustomText != null
                        ? _baseline.HumanReadableText.CustomText : _custom.Text;
                var human = new HumanReadableTextSettings(_humanEnabled.Checked, font, layout,
                    Number(_offsetX), Number(_offsetY), Optional(_humanWidth), Optional(_humanHeight), custom);
                var rows = _variables.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow)
                    .Take(VariableTextSettings.MaxParts + 1).ToArray();
                if (rows.Length > VariableTextSettings.MaxParts) throw new ArgumentException("变量片段数量超过上限。");
                var parts = rows.Select(row =>
                {
                    int kind = Array.IndexOf(SourceCaptions, Convert.ToString(row.Cells[0].Value));
                    if (kind < 0) throw new ArgumentException("请选择变量来源。");
                    return new VariableTextPart((TextSourceKind)kind,
                        Convert.ToString(row.Cells[1].Value), Convert.ToString(row.Cells[2].Value));
                }).ToArray();
                var variables = new VariableTextSettings(_variableEnabled.Checked, parts);
                string content = _content.Text == _loadedContent ? _baseline.Content : _content.Text;
                candidate = BarcodePropertyData.Build(item, content, encoding, appearance, human, variables);
                _status.Text = string.Empty;
                return true;
            }
            catch (ArgumentException ex)
            {
                error = ex.Message;
                _status.Text = error;
                return false;
            }
        }

        #endregion

        #region 私有方法

        /// <summary>码制切换只恢复目标码制默认选项，不触及其他属性草稿。</summary>
        private void OnSymbologyChanged(object sender, EventArgs e)
        {
            if (_loading || !(_symbology.SelectedItem is BarcodeSymbology kind)) return;
            LoadEncoding(BarcodeEncodingSettings.CreateDefault(kind));
            UpdateModes();
        }

        /// <summary>装入当前码制专属组，清除其他组的旧输入。</summary>
        private void LoadEncoding(BarcodeEncodingSettings e)
        {
            _code39Check.Checked = e.Linear?.Code39CheckCharacter ?? false;
            _code39Gap.Text = Format(e.Linear?.Code39InterCharacterGap);
            _qrCorrection.SelectedItem = e.Qr?.ErrorCorrection ?? QrErrorCorrection.M;
            _qrMode.SelectedItem = e.Qr?.Mode ?? QrEncodingMode.Auto;
            _qrVersion.Text = FormatInt(e.Qr?.Version);
            _qrMask.Text = FormatInt(e.Qr?.Mask);
            _rows.Text = FormatInt(e.DataMatrix?.Rows ?? e.Pdf417?.Rows);
            _columns.Text = FormatInt(e.DataMatrix?.Columns ?? e.Pdf417?.Columns);
            _pdfCorrection.Text = FormatInt(e.Pdf417?.ErrorCorrection);
            _compact.Checked = e.Pdf417?.Compact ?? false;
        }

        /// <summary>只解析适用参数组，交给模型工厂验证。</summary>
        private BarcodeEncodingSettings ReadEncoding()
        {
            var kind = Selected<BarcodeSymbology>(_symbology);
            switch (kind)
            {
                case BarcodeSymbology.Code39:
                    return BarcodeEncodingSettings.ForLinear(kind, new LinearBarcodeOptions(_code39Check.Checked, Optional(_code39Gap)));
                case BarcodeSymbology.QrCode:
                    return BarcodeEncodingSettings.ForQr(new QrBarcodeOptions(Selected<QrErrorCorrection>(_qrCorrection),
                        OptionalInt(_qrVersion), OptionalInt(_qrMask), Selected<QrEncodingMode>(_qrMode)));
                case BarcodeSymbology.DataMatrix:
                    return BarcodeEncodingSettings.ForDataMatrix(new DataMatrixBarcodeOptions(OptionalInt(_rows), OptionalInt(_columns)));
                case BarcodeSymbology.Pdf417:
                    return BarcodeEncodingSettings.ForPdf417(new Pdf417BarcodeOptions(OptionalInt(_rows),
                        OptionalInt(_columns), OptionalInt(_pdfCorrection), _compact.Checked));
                default: return BarcodeEncodingSettings.CreateDefault(kind);
            }
        }

        /// <summary>只显示对应码制的编码参数行，保留独立外观及附属文字草稿。</summary>
        private void UpdateModes()
        {
            if (_loading || !(_symbology.SelectedItem is BarcodeSymbology kind)) return;
            bool qr = kind == BarcodeSymbology.QrCode;
            bool pdf = kind == BarcodeSymbology.Pdf417;
            bool matrix = kind == BarcodeSymbology.DataMatrix;
            bool code39 = kind == BarcodeSymbology.Code39;
            bool[] visible = { true, code39, code39, qr, qr, qr, qr, matrix || pdf, matrix || pdf, pdf, pdf };
            for (int i = 1; i < visible.Length; i++)
            {
                foreach (Control c in _encodingLayout.Controls)
                    if (_encodingLayout.GetRow(c) == i) c.Visible = visible[i];
                _encodingLayout.RowStyles[i].Height = visible[i] ? (_compactLayout?30:32) : 0;
            }
            _barHeight.Enabled = BarcodeEncodingSettings.CreateDefault(kind).Family == BarcodeFamily.Linear;
            _left.Enabled = _right.Enabled = _top.Enabled = _bottom.Enabled = _quietEnabled.Checked;
            _custom.Enabled = _customEnabled.Checked;
            _spacing.Enabled = _spacingMode.SelectedItem is TextSpacingMode spacing && spacing != TextSpacingMode.FontDefault;
        }

        /// <summary>绑定枚举值及可选中文显示名称。</summary>
        private static void Choices(ComboBox box, Type type, string[] captions = null)
        {
            box.FormattingEnabled = true;
            box.Items.AddRange(Enum.GetValues(type).Cast<object>().ToArray());
            if (captions != null) box.Format += (sender, args) => args.Value = captions[Convert.ToInt32(args.ListItem)];
        }

        /// <summary>读取完整枚举选择。</summary>
        private static T Selected<T>(ComboBox box) where T : struct
        {
            if (box.SelectedItem is T value) return value;
            throw new ArgumentException("请选择完整属性类型。");
        }

        /// <summary>读取有限数字，不截断原始精度。</summary>
        private static double Number(TextBox box)
        {
            if (!double.TryParse(box.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double value) ||
                double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentException(box.AccessibleName + "必须为有限数字。");
            return value;
        }

        /// <summary>空白表示未指定。</summary>
        private static double? Optional(TextBox box) =>
            string.IsNullOrWhiteSpace(box.Text) ? (double?)null : Number(box);

        /// <summary>整数可选项不接受小数或隐式取整。</summary>
        private static int? OptionalInt(TextBox box)
        {
            if (string.IsNullOrWhiteSpace(box.Text)) return null;
            if (!int.TryParse(box.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out int value))
                throw new ArgumentException(box.AccessibleName + "必须为整数或空白。");
            return value;
        }

        /// <summary>双精度往返显示。</summary>
        private static string Format(double? value) => value.HasValue ?
            value.Value.ToString("R", CultureInfo.CurrentCulture) : string.Empty;

        /// <summary>可选整数显示。</summary>
        private static string FormatInt(int? value) => value.HasValue ?
            value.Value.ToString(CultureInfo.CurrentCulture) : string.Empty;

        #endregion
    }
}
