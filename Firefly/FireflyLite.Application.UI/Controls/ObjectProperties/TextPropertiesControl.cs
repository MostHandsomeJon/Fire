using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>离线文字属性输入控件；负责装入、校验、示例显示及提交请求。</summary>
    [ToolboxItem(true)]
    public partial class TextPropertiesControl : UserControl
    {
        #region 字段与属性

        /// <summary>由组件容器拥有的字体及文字反馈提示；仅用于完整显示，不参与属性数据。</summary>
        private ToolTip _fontFeedbackTip;

        private TextObject _baseline;
        private string _loadedContent;
        private bool _loading;
        private static readonly string[] SourceCaptions =
            { "固定文本", "序列号", "日期", "时间", "网络", "串口", "文件", "人工输入", "数据库" };

        /// <summary>请求提交全部文字专属属性。</summary>
        public event EventHandler ApplyRequested;

        #endregion

        #region 构造函数

        /// <summary>创建固定设计器布局，配置下拉显示与交互。</summary>
        public TextPropertiesControl()
        {
            InitializeComponent();

            // 先连接纯显示反馈，再装入已有下拉项和字体检查事件。
            // 后续状态文本无论来自输入变化、显式检查还是加载，均走同一显示入口。
            InitializeFontFeedback();
            Choices(_fontKind, typeof(TextFontKind), new[] { "TrueType", "单线字型", "点阵字型", "SHX" });
            FontResourceField.Attach(_fontKind, _family, _bold, _italic, _fontCheck, _fontStatus);
            Choices(_spacingMode, typeof(TextSpacingMode), new[] { "字体默认", "额外间隔", "固定前进距离" });
            Choices(_alignment, typeof(TextAlignment), new[] { "左对齐", "居中", "右对齐" });
            Choices(_arrangement, typeof(TextArrangement), new[] { "水平", "垂直" });
            _shapeKind.FormattingEnabled = true;
            _shapeKind.Format += (sender, args) =>
            {
                if (args.ListItem is TextShapeKind kind)
                    args.Value = kind == TextShapeKind.Plain ? "普通文字" :
                        kind == TextShapeKind.Arc ? "圆弧文字" : "沿参考曲线（预留）";
            };
            _sourceKind.Items.AddRange(SourceCaptions.Cast<object>().ToArray());
            _shapeKind.SelectedIndexChanged += (sender, args) => UpdateModes();
            _spacingMode.SelectedIndexChanged += (sender, args) => UpdateModes();
            _previewButton.Click += (sender, args) => ShowSample();
            _apply.Click += (sender, args) => ApplyRequested?.Invoke(this, EventArgs.Empty);
        }

        #endregion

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
                foreach(var layout in new[]{_contentLayout,_fontLayout,_shapeLayout,_variableLayout})
                    ObjectPropertiesPanel.CompactPropertyRows(layout);
                // 2、保留原状态反馈及应用操作行，不重建页签或重新加载对象。
                Height=414;
            }
            finally{ResumeLayout(true);}
        }

        /// <summary>装入文字原稿，保存精度并恢复全部专属输入。</summary>
        /// <param name="item">当前文字对象。</param>
        public void LoadObject(TextObject item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            _loading = true;
            try
            {
                // 1、保存原稿及实际输入框显示文本，避免换行规范化反写原始内容。
                _baseline = (TextObject)item.CloneForEdit();
                _content.Text = item.Content;
                _loadedContent = _content.Text;
                _fontKind.SelectedItem = item.Font.Kind;
                _family.Text = item.Font.FamilyName;
                _bold.Checked = item.Font.Bold;
                _italic.Checked = item.Font.Italic;
                var l = item.Layout;
                _height.Text = Format(l.CharacterHeight);
                _width.Text = Format(l.CharacterWidth);
                _space.Text = Format(l.SpaceWidth);
                _slant.Text = Format(l.SlantAngle);
                _spacingMode.SelectedItem = l.SpacingMode;
                _spacing.Text = Format(l.CharacterSpacing);
                _lineSpacing.Text = Format(l.LineSpacing);
                _alignment.SelectedItem = l.Alignment;
                _arrangement.SelectedItem = l.Arrangement;
                _fixedLength.Text = Format(l.FixedTextLength);

                // 2、参考曲线模式仅允许保留既有配置，不能在本页创建未经验证的引用。
                _shapeKind.Items.Clear();
                _shapeKind.Items.Add(TextShapeKind.Plain);
                _shapeKind.Items.Add(TextShapeKind.Arc);
                if (item.Shape.Kind == TextShapeKind.AlongCurve) _shapeKind.Items.Add(TextShapeKind.AlongCurve);
                _shapeKind.SelectedItem = item.Shape.Kind;
                var arc = item.Shape.Arc;
                _diameter.Text = Format(arc == null ? 20 : arc.Diameter);
                _referenceAngle.Text = Format(arc == null ? 0 : arc.ReferenceAngle);
                _angleLimit.Text = Format(arc?.AngleLimit);
                _reverse.Checked = arc != null && arc.ReverseOrder;
                _flip.Checked = arc != null && arc.FlipVertical;
                _curveHint.Text = item.Shape.Curve == null ? string.Empty :
                    "已有参考对象：" + item.Shape.Curve.ReferenceObjectId + "（仅保留配置）";

                // 3、变量来源仅保存逻辑键和人工示例，始终保留禁用状态下的片段。
                _variableEnabled.Checked = item.Variables.Enabled;
                _variables.CancelEdit();
                _variables.Rows.Clear();
                foreach (var part in item.Variables.Parts)
                    _variables.Rows.Add(SourceCaptions[(int)part.Kind], part.SourceKey, part.SampleText);
                _sample.Text = item.GetPreviewText();
                _status.Text = string.Empty;
                _fontStatus.Text = "待检查";
            }
            finally { _loading = false; }
            UpdateModes();
        }

        /// <summary>验证所有属性后从当前会话构造候选，位置和身份保持不变。</summary>
        /// <param name="item">当前正式会话的文字原稿。</param>
        /// <param name="candidate">成功时返回独立候选。</param>
        /// <param name="error">失败原因。</param>
        /// <returns>全部输入合法时为 true。</returns>
        public bool TryBuild(TextObject item, out TextObject candidate, out string error)
        {
            candidate = null;
            error = null;
            try
            {
                if (_baseline == null || item == null || _baseline.Id != item.Id ||
                    !TextPropertyData.Equivalent(_baseline, item))
                    throw new ArgumentException("文字属性基线已变化，请重新加载。");
                if (!_variables.EndEdit()) throw new ArgumentException("请完成当前变量单元格输入。");
                var font = new FontSettings(Selected<TextFontKind>(_fontKind), _family.Text, _bold.Checked, _italic.Checked);
                var layout = new TextLayoutSettings(Number(_height, "字符高度"), Optional(_width, "字符宽度"),
                    Optional(_space, "空格宽度"), Number(_slant, "字符倾斜角"),
                    Selected<TextSpacingMode>(_spacingMode), Number(_spacing, "字符间距"),
                    Number(_lineSpacing, "行间距"), Selected<TextAlignment>(_alignment),
                    Selected<TextArrangement>(_arrangement), Optional(_fixedLength, "固定长度"));

                TextShapeSettings shape;
                switch (Selected<TextShapeKind>(_shapeKind))
                {
                    case TextShapeKind.Plain: shape = TextShapeSettings.Plain(); break;
                    case TextShapeKind.Arc:
                        shape = TextShapeSettings.ForArc(new ArcTextSettings(Number(_diameter, "参考圆直径"),
                            Number(_referenceAngle, "基准角"), Optional(_angleLimit, "角度限制"),
                            _reverse.Checked, _flip.Checked));
                        break;
                    case TextShapeKind.AlongCurve:
                        shape = item.Shape.Kind == TextShapeKind.AlongCurve ? item.Shape :
                            throw new ArgumentException("参考曲线选择尚未接入。");
                        break;
                    default: throw new ArgumentException("造型类型无效。");
                }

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
                candidate = TextPropertyData.Build(item, content, font, layout, shape, variables);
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

        /// <summary>初始化字体名称、检查状态及底部文字反馈的完整显示提示。</summary>
        private void InitializeFontFeedback()
        {
            // 1、复用 WinForms 组件容器管理提示资源，不创建独立窗口或共享字体。
            //    系统悬停提示由 Windows 绘制，属性栏正文仍使用原有公共主题。
            if (components == null) components = new Container();
            _fontFeedbackTip = new ToolTip(components);
            _fontStatus.AccessibleName = "字体检查状态";
            _family.AccessibleName = "字体名称";

            // 2、监听三个显示字段的文本变化，不介入字体检查、示例计算或原稿数据。
            //    初次创建时同步一次，使默认状态也具有完整辅助说明。
            _fontStatus.TextChanged += OnFontFeedbackChanged;
            _family.TextChanged += OnFontFeedbackChanged;
            _status.TextChanged += OnFontFeedbackChanged;
            OnFontFeedbackChanged(this, EventArgs.Empty);

            // 3、固定说明文字共用同一个提示组件，不新增事件或独立资源。
            InitializeCaptionFeedback();
        }

        /// <summary>为窄面板中的固定说明标签提供完整文字提示。</summary>
        private void InitializeCaptionFeedback()
        {
            // 1、仅选择当前设计器中的固定说明标签。
            //    不读取输入内容，不触发属性变更或示例刷新。
            var captions = new[] { _contentCaption, _sampleCaption,
                _label_fontKind, _label_family, _label_height, _label_width,
                _label_space, _label_slant, _label_spacingMode, _label_spacing,
                _label_lineSpacing, _label_alignment, _label_arrangement,
                _label_fixedLength, _label_shapeKind, _label_diameter,
                _label_referenceAngle, _label_angleLimit };

            // 2、限制标题在现有布局单元格内显示；完整说明通过悬停及辅助访问读取。
            //    不改变标签原始文字、所在页签、对应输入框或公共主题颜色。
            foreach (var caption in captions)
            {
                caption.AutoEllipsis = true;
                caption.AccessibleName = caption.Text;
                _fontFeedbackTip.SetToolTip(caption, caption.Text);
            }

            // 3、固定说明无需监听 TextChanged；提示统一由既有组件容器释放。
        }

        /// <summary>同步字体及底部反馈的完整提示；不改变输入或状态原文。</summary>
        /// <param name="sender">触发显示文字变化的控件。</param>
        /// <param name="e">文本变化事件参数。</param>
        private void OnFontFeedbackChanged(object sender, EventArgs e)
        {
            // 1、释放阶段不再写入提示组件，避免控件关闭后继续访问资源。
            if (_fontFeedbackTip == null || IsDisposed || Disposing) return;

            // 2、直接使用当前显示文字，不重新判断字体是否可用。
            //    新的检查结果或“待检查”状态覆盖旧提示，避免残留过期信息。
            _fontFeedbackTip.SetToolTip(_fontStatus, _fontStatus.Text);
            _fontFeedbackTip.SetToolTip(_family, _family.Text);
            _fontStatus.AccessibleDescription = _fontStatus.Text;

            // 3、底部反馈同样保留完整原文；空状态直接清除旧提示。
            //    不根据显示文本推断业务结果，也不复制多行原稿到悬停提示。
            _fontFeedbackTip.SetToolTip(_status, _status.Text);
            _status.AccessibleDescription = _status.Text;
        }

        /// <summary>解除本控件拥有的显示提示事件，提示对象由组件容器统一释放。</summary>
        private void DetachFontFeedback()
        {
            // 1、未初始化或重复释放时直接返回。
            if (_fontFeedbackTip == null) return;

            // 2、先解绑显示事件，再清除引用；后续组件释放由设计器 Dispose 处理。
            _fontStatus.TextChanged -= OnFontFeedbackChanged;
            _family.TextChanged -= OnFontFeedbackChanged;
            _status.TextChanged -= OnFontFeedbackChanged;
            _fontFeedbackTip = null;
        }

        /// <summary>刷新字段适用状态，禁用不生效的输入而不清除草稿。</summary>
        private void UpdateModes()
        {
            if (_loading) return;
            bool arc = _shapeKind.SelectedItem is TextShapeKind shape && shape == TextShapeKind.Arc;
            _diameter.Enabled = _referenceAngle.Enabled = _angleLimit.Enabled = _reverse.Enabled = _flip.Enabled = arc;
            _spacing.Enabled = _spacingMode.SelectedItem is TextSpacingMode mode && mode != TextSpacingMode.FontDefault;
        }

        /// <summary>只显示人工示例拼接，不加载字体、不读取外部来源。</summary>
        private void ShowSample()
        {
            if (TryBuild(_baseline, out var candidate, out var error))
            {
                _sample.Text = candidate.GetPreviewText();
                string issue = TextScreenPreview.GetConfigurationIssue(candidate);
                _status.Text = issue == null ? "人工示例已更新；实际显示仍需本机字体及视图检查。" :
                    "人工示例已更新；屏幕预览：" + issue;
            }
        }

        /// <summary>为已有稳定枚举设置中文显示，不绑定显示文本作为业务值。</summary>
        private static void Choices(ComboBox box, Type type, string[] captions)
        {
            box.FormattingEnabled = true;
            box.Items.AddRange(Enum.GetValues(type).Cast<object>().ToArray());
            box.Format += (sender, args) => args.Value = captions[Convert.ToInt32(args.ListItem)];
        }

        /// <summary>取得已选枚举。</summary>
        private static T Selected<T>(ComboBox box) where T : struct
        {
            if (box.SelectedItem is T value) return value;
            throw new ArgumentException("请选择完整的文字属性类型。");
        }

        /// <summary>读取有限数字，不截断小数。</summary>
        private static double Number(TextBox box, string name)
        {
            if (!double.TryParse(box.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double value) ||
                double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentException(name + "必须为有限数字。");
            return value;
        }

        /// <summary>空白表示可选参数未设置。</summary>
        private static double? Optional(TextBox box, string name) =>
            string.IsNullOrWhiteSpace(box.Text) ? (double?)null : Number(box, name);

        /// <summary>保留原稿双精度往返表示。</summary>
        private static string Format(double? value) => value.HasValue
            ? value.Value.ToString("R", CultureInfo.CurrentCulture) : string.Empty;

        #endregion
    }
}
