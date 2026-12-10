using System;
using System.ComponentModel;
using System.Globalization;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>统一图片离线属性编辑器；资源由宿主提供，不读取文件、不生成图像。</summary>
    [ToolboxItem(true)]
    public partial class ImagePropertiesControl : UserControl
    {
        #region 字段与属性

        /// <summary>只负责显示说明的悬停提示，由本面板组件容器独占管理。</summary>
        private ToolTip _feedbackTip;

        /// <summary>最近一次正式加载的专属属性基线。</summary>
        private ImageObject _baseline;

        /// <summary>尚未提交的资源引用。</summary>
        private ImageAssetReference _asset;

        /// <summary>请求宿主选择已登记的资源引用。</summary>
        public event EventHandler AssetRequested;

        /// <summary>资源引用草稿发生切换，供绑定器失效旧请求。</summary>
        public event EventHandler AssetDraftChanged;

        /// <summary>当前暂存资源是否不同于正式引用。</summary>
        [Browsable(false)]
        public bool HasAssetDraft => _baseline != null && !ImagePropertyData.SameAsset(_baseline.Asset, _asset);

        /// <summary>供资源宿主保护当前草稿使用的不可变引用。</summary>
        [Browsable(false)]
        public ImageAssetReference DraftAsset => _asset;

        /// <summary>请求提交全部图片专属属性。</summary>
        public event EventHandler ApplyRequested;

        #endregion

        #region 构造函数

        /// <summary>初始化设计器布局及界面事件。</summary>
        public ImagePropertiesControl()
        {
            InitializeComponent();

            // 在连接原有编辑事件前初始化纯显示反馈，使初始状态和后续提示一致。
            InitializeDisplayFeedback();
            _mode.FormattingEnabled = true;
            _mode.Items.AddRange(Enum.GetValues(typeof(RasterPreviewMode)).Cast<object>().ToArray());
            _mode.Format += (sender, args) =>
            {
                if (args.ListItem is RasterPreviewMode mode)
                    args.Value = new[] { "彩色", "灰度", "二值", "半调" }[(int)mode];
            };
            _mode.SelectedIndexChanged += (sender, args) => UpdateModes();
            _allLayers.CheckedChanged += (sender, args) => UpdateModes();
            _select.Click += (sender, args) => AssetRequested?.Invoke(this, EventArgs.Empty);
            _clear.Click += (sender, args) =>
            {
                if (_baseline != null) TryStageAsset(_baseline, null, out var error);
            };
            _apply.Click += (sender, args) => ApplyRequested?.Invoke(this, EventArgs.Empty);
            UpdateModes();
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
                foreach(var layout in new[]{_resourceLayout,_rasterLayout,_vectorLayout})
                    ObjectPropertiesPanel.CompactPropertyRows(layout);
                // 资源选择和清除同一行，复用原按钮与事件，不触发资源变更。
                _resourceLayout.SuspendLayout();
                try
                {
                    _resourceLayout.SetColumnSpan(_select,1);
                    _resourceLayout.SetColumnSpan(_clear,1);
                    _resourceLayout.SetCellPosition(_clear,new TableLayoutPanelCellPosition(1,2));
                    _resourceLayout.RowStyles[3].Height=0;
                }
                finally{_resourceLayout.ResumeLayout(true);}
                // 2、保留原状态反馈及应用操作行，不重建页签或重新加载对象。
                Height=430;
            }
            finally{ResumeLayout(true);}
        }

        /// <summary>装入正式对象，丢弃上一次专属草稿。</summary>
        /// <param name="item">当前图片原稿。</param>
        public void LoadObject(ImageObject item)
        {
            if (item == null) throw new ArgumentNullException(nameof(item));
            _baseline = (ImageObject)item.CloneForEdit();
            LoadDraft(item);
        }

        /// <summary>暂存宿主提供的资源引用，尚不修改集合。</summary>
        /// <param name="item">当前会话原稿。</param>
        /// <param name="asset">新引用；空表示清除。</param>
        /// <param name="error">失败原因。</param>
        /// <returns>暂存成功时为 true。</returns>
        public bool TryStageAsset(ImageObject item, ImageAssetReference asset, out string error)
        {
            // 1、先完整接收现有输入。非法草稿不能被无声清除。
            if (!TryBuild(item, out var draft, out error)) return false;
            // 2、沿用模型的跨类别及内容版本切换规则，绝不创建虚假资源。
            if (asset == null) draft.ClearAsset();
            else draft.ReplaceAsset(asset);
            LoadDraft(draft);
            AssetDraftChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }

        /// <summary>构造同身份候选；只读资源信息不由用户文本反向解析。</summary>
        /// <param name="item">当前会话原稿。</param>
        /// <param name="candidate">成功时返回独立候选。</param>
        /// <param name="error">失败原因。</param>
        /// <returns>全部配置有效时为 true。</returns>
        public bool TryBuild(ImageObject item, out ImageObject candidate, out string error)
        {
            candidate = null;
            error = null;
            try
            {
                if (_baseline == null || item == null || item.Id != _baseline.Id ||
                    !ImagePropertyData.Equivalent(_baseline, item))
                    throw new ArgumentException("图片属性基线已变化，请重新加载。");
                RasterImageSettings raster = null;
                VectorImageSettings vector = null;
                if (_asset?.Kind == ImageSourceKind.Raster)
                {
                    if (!(_mode.SelectedItem is RasterPreviewMode mode))
                        throw new ArgumentException("请选择像素显示模式。");
                    if (!int.TryParse(_threshold.Text, NumberStyles.Integer, CultureInfo.CurrentCulture, out int threshold))
                        throw new ArgumentException("二值阈值必须为整数。");
                    raster = new RasterImageSettings(mode, _invert.Checked,
                        Number(_brightness), Number(_contrast), threshold);
                }
                else if (_asset?.Kind == ImageSourceKind.Vector)
                {
                    if (!_layers.EndEdit()) throw new ArgumentException("请完成图层单元格输入。");
                    var names = _layers.Rows.Cast<DataGridViewRow>().Where(row => !row.IsNewRow)
                        .Take(1025).Select(row => Convert.ToString(row.Cells[0].Value)).ToArray();
                    vector = new VectorImageSettings(_preserve.Checked, _allLayers.Checked, names);
                }
                candidate = ImagePropertyData.Build(item, _asset, Number(_opacity), raster, vector);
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

        /// <summary>初始化固定说明与底部状态的完整文字提示。</summary>
        private void InitializeDisplayFeedback()
        {
            // 1、整个属性面板共用一个提示组件，随独占组件容器释放。
            //    不创建图片对象、位图资源或新的共享字体。
            if (components == null) components = new Container();
            _feedbackTip = new ToolTip(components);

            // 2、固定说明保留完整原文；仅增加窄面板下的可读性和辅助访问。
            //    不改变标签文字、输入参数、页签所属关系或显示模式。
            var captions = new[] { _resourceCaption, _hint, _layerHint,
                _label_opacity, _label_mode, _label_brightness, _label_contrast,
                _label_threshold };
            foreach (var caption in captions)
            {
                caption.AutoEllipsis = true;
                caption.AccessibleName = caption.Text;
                _feedbackTip.SetToolTip(caption, caption.Text);
            }

            // 3、底部反馈随已有状态文字变化自动同步；不判断实际预览是否成功。
            _status.TextChanged += OnDisplayFeedbackChanged;
            OnDisplayFeedbackChanged(this, EventArgs.Empty);

            // 4、资源说明变化时同步完整文字提示和辅助访问说明。
            //    此处仅更新展示信息，不读取文件或改变对象草稿。
            _resource.TextChanged += OnResourceDisplayChanged;
            OnResourceDisplayChanged(this, EventArgs.Empty);
        }

        /// <summary>同步底部状态的完整显示原文，空状态清除上一条提示。</summary>
        /// <param name="sender">触发状态变化的控件。</param>
        /// <param name="e">文本变化事件参数。</param>
        private void OnDisplayFeedbackChanged(object sender, EventArgs e)
        {
            // 1、释放期间不再操作提示资源，防止关闭面板后继续更新。
            if (_feedbackTip == null || IsDisposed || Disposing) return;

            // 2、仅复制已有状态原文；不检查文件、不推断预览结果、不修改草稿。
            _feedbackTip.SetToolTip(_status, _status.Text);
            _status.AccessibleDescription = _status.Text;
        }

        /// <summary>同步只读图片资源说明的完整显示内容。</summary>
        /// <param name="sender">触发文本变化的控件。</param>
        /// <param name="e">文本变化事件参数。</param>
        private void OnResourceDisplayChanged(object sender, EventArgs e)
        {
            // 1、释放期间不再访问提示组件。
            if (_feedbackTip == null || IsDisposed || Disposing)
            {
                return;
            }

            // 2、同步现有文本，不推断文件状态或修改对象数据。
            string description = _resource.Text ?? string.Empty;
            _feedbackTip.SetToolTip(_resource, description);
            _resource.AccessibleDescription = description;

            // 3、新的资源说明从首行开始阅读，避免继承上一条长文本的滚动位置。
            //    不强制创建窗口句柄，不改变当前焦点或任何业务数据。
            if (_resource.IsHandleCreated)
            {
                _resource.Select(0, 0);
                _resource.ScrollToCaret();
            }
        }

        /// <summary>解除动态显示监听并清除提示引用，实际组件释放由容器负责。</summary>
        private void DetachDisplayFeedback()
        {
            // 1、未初始化或重复释放时直接结束。
            if (_feedbackTip == null)
            {
                return;
            }

            // 2、先解除事件，再清除引用，防止释放期间出现提示回调。
            _status.TextChanged -= OnDisplayFeedbackChanged;
            _resource.TextChanged -= OnResourceDisplayChanged;
            _feedbackTip = null;
        }

        /// <summary>加载候选专属数据，不更新正式对象基线。</summary>
        private void LoadDraft(ImageObject item)
        {
            _asset = item.Asset;
            // 1、资源区只展示引用自身的元数据，不将声明格式或宽高比当作文件校验结果。
            _resource.Text = _asset == null ? "尚未选择资源" :
                "文件名：" + _asset.FileName + Environment.NewLine +
                "声明格式：" + _asset.Format + " / " + (_asset.Kind == ImageSourceKind.Raster ? "像素" : "矢量") + Environment.NewLine +
                "资源 ID：" + _asset.ResourceId + Environment.NewLine +
                "内容版本：" + _asset.ContentVersion + Environment.NewLine +
                "原始宽高比（非显示尺寸）：" + (_asset.NativeAspectRatio.HasValue ? Format(_asset.NativeAspectRatio.Value) : "未知") +
                Environment.NewLine + "仅为资源引用信息，不代表文件已读取或预览成功。";
            _opacity.Text = Format(item.Display.Opacity);
            var r = item.Raster ?? new RasterImageSettings();
            _mode.SelectedItem = r.Mode;
            _invert.Checked = r.InvertColors;
            _brightness.Text = Format(r.Brightness);
            _contrast.Text = Format(r.Contrast);
            _threshold.Text = r.Threshold.ToString(CultureInfo.CurrentCulture);
            var v = item.Vector ?? new VectorImageSettings();
            _preserve.Checked = v.PreserveSourceColors;
            _allLayers.Checked = v.ShowAllLayers;
            _layers.CancelEdit();
            _layers.Rows.Clear();
            foreach (string name in v.SelectedLayers) _layers.Rows.Add(name);
            _status.Text = string.Empty;
            UpdateModes();
        }

        /// <summary>按资源类别控制专属页及字段的适用性。</summary>
        private void UpdateModes()
        {
            bool raster = _asset?.Kind == ImageSourceKind.Raster;
            bool vector = _asset?.Kind == ImageSourceKind.Vector;
            if (raster && !_tabs.TabPages.Contains(_rasterTab)) _tabs.TabPages.Add(_rasterTab);
            if (!raster) _tabs.TabPages.Remove(_rasterTab);
            if (vector && !_tabs.TabPages.Contains(_vectorTab)) _tabs.TabPages.Add(_vectorTab);
            if (!vector) _tabs.TabPages.Remove(_vectorTab);
            _threshold.Enabled = raster && _mode.SelectedItem is RasterPreviewMode mode && mode == RasterPreviewMode.Binary;
            _layers.Enabled = vector && !_allLayers.Checked;
            _clear.Enabled = _asset != null;
        }

        /// <summary>有限数字输入，不截断原稿精度。</summary>
        private static double Number(TextBox box)
        {
            if (!double.TryParse(box.Text, NumberStyles.Float, CultureInfo.CurrentCulture, out double value) ||
                double.IsNaN(value) || double.IsInfinity(value))
                throw new ArgumentException(box.AccessibleName + "必须为有限数字。");
            return value;
        }

        /// <summary>双精度往返表示。</summary>
        private static string Format(double value) => value.ToString("R", CultureInfo.CurrentCulture);

        #endregion
    }
}
