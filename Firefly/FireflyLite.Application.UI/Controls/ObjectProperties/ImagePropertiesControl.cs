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

        /// <summary>加载候选专属数据，不更新正式对象基线。</summary>
        private void LoadDraft(ImageObject item)
        {
            _asset = item.Asset;
            _resource.Text = _asset == null ? "尚未选择资源" :
                _asset.FileName + Environment.NewLine +
                "格式：" + _asset.Format + " / " + (_asset.Kind == ImageSourceKind.Raster ? "像素" : "矢量") + Environment.NewLine +
                "资源 ID：" + _asset.ResourceId + Environment.NewLine +
                "内容版本：" + _asset.ContentVersion + Environment.NewLine +
                "原始宽高比：" + (_asset.NativeAspectRatio.HasValue ? Format(_asset.NativeAspectRatio.Value) : "未知") +
                Environment.NewLine + "资源引用；显示结果以画布反馈为准";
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
