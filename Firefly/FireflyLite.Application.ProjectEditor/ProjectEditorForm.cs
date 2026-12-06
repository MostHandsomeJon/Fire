using System;
using System.Linq;
using System.ComponentModel;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Model.Objects;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Application.ProjectEditor
{
    /// <summary>
    /// 非模态离线工程编辑窗，承载对象列表、二维参考视图及统一属性栏。
    /// 本会话只管理临时原稿，不读取或保存工程文件，不连接设备。
    /// </summary>
    public sealed partial class ProjectEditorForm : Form
    {
        #region 字段与属性

        /// <summary>本窗口独占的临时对象集合。</summary>
        private readonly ObjectCollection _collection = new ObjectCollection();

        /// <summary>窗口独占原始图片资源；后续导入流程复用此仓库。</summary>
        private readonly ImageAssetStore _imageAssets = new ImageAssetStore();

        // 只追踪尚未应用的新导入资源；已提交的版本保留供后续撤销重做。
        private ImageAssetReference _stagedImageAsset;

        /// <summary>统一对象列表及属性协调器。</summary>
        private ObjectListCoordinator _objects;

        /// <summary>二维参考画布选择联动。</summary>
        private CanvasSelectionCoordinator _canvasBridge;

        /// <summary>用户确认策略，默认显示当前窗体所属确认对话框。</summary>
        private readonly Func<string, bool> _confirm;

        /// <summary>当前窗口生命周期内的离线视觉示例草稿。</summary>
        private readonly VisionWorkflow _visionDraft = new VisionWorkflow { Name = "离线视觉草稿" };

        /// <summary>原有离线示例算子注册器。</summary>
        private OperatorRegistry _visionRegistry;

        /// <summary>同一窗口只允许一份视觉示例编辑子窗。</summary>
        private VisionEditorForm _visionForm;

        /// <summary>已打开视觉示例时保守视为可能存在未保存配置。</summary>
        private bool _visionOpened;

        /// <summary>已解除运行时事件连接。</summary>
        private bool _released;

        /// <summary>存在正式原稿修改、未应用输入或可能修改过的视觉示例。</summary>
        [Browsable(false)]
        public bool HasUnsavedWork => _collection.Revision != 0 ||
            (_objects != null && _objects.Properties.HasPendingEdits) ||
            (drawingCanvas!=null&&drawingCanvas.HasPendingCanvasEdit) || _visionOpened;

        #endregion

        #region 构造函数

        /// <summary>创建默认工程编辑窗，供设计器和现有窗口服务调用。</summary>
        public ProjectEditorForm() : this(null)
        {
        }

        /// <summary>创建离线工程编辑窗并允许宿主提供确认策略。</summary>
        /// <param name="confirm">确认回调，空值使用默认对话框。</param>
        public ProjectEditorForm(Func<string, bool> confirm)
        {
            // 1、设计器仅建立静态布局。
            InitializeComponent();
            Font = FireflyTheme.UiFont;
            _confirm = confirm ?? new Func<string, bool>(ConfirmWithDialog);
            if (LicenseManager.UsageMode == LicenseUsageMode.Designtime) return;

            // 2、三个区域共享同一集合，属性绑定器仅由列表协调器创建。
            drawingCanvas.UseImageAssets(_imageAssets);
            _objects = new ObjectListCoordinator(_collection, objectList, propertiesPanel);
            try { _canvasBridge = new CanvasSelectionCoordinator(drawingCanvas, _objects); }
            catch { _objects.Dispose(); throw; }

            // 3、宿主负责确认和状态反馈，不重复实现列表及属性修改逻辑。
            _objects.RemoveRequested += OnRemoveRequested;
            _objects.SelectionChanged += OnSelectionChanged;
            _objects.ViewRefreshed += OnViewRefreshed;
            drawingCanvas.EditDraftChanged += OnCanvasDraftChanged;
            _objects.EditRejected += OnEditRejected;
            _objects.Properties.EditRejected += OnEditRejected;
            _objects.Properties.ImageAssetRequested += OnImageAssetRequested;
            _objects.Properties.ImageAssetDraftChanged += OnImageAssetDraftChanged;
            visionButton.Click += OnOpenVision;
            discardButton.Click += OnDiscardDraft;
            closeButton.Click += OnCloseRequested;
            UpdateStatus(null);
        }

        #endregion

        #region 窗口生命周期

        /// <summary>正常关闭时保护临时原稿；系统关机及直接释放不承诺保存。</summary>
        /// <param name="e">窗体关闭事件。</param>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (e.Cancel || _released || !HasUnsavedWork ||
                e.CloseReason == CloseReason.WindowsShutDown ||
                e.CloseReason == CloseReason.TaskManagerClosing) return;

            // 当前没有保存服务，确认文字明确说明放弃范围，不伪造保存成功。
            if (!_confirm("当前窗口存在未保存的离线工程内容或未应用属性、画布草稿。关闭后，本窗口的对象及视觉示例草稿将丢失。确定关闭吗？"))
            {
                e.Cancel = true;
                UpdateStatus("已取消关闭，保留当前编辑内容。");
            }
        }

        /// <summary>解除本窗拥有的协调器和事件，允许重复释放。</summary>
        private void ReleaseEditor()
        {
            if (_released) return;
            _released = true;
            if (_objects != null)
            {
                _objects.RemoveRequested -= OnRemoveRequested;
                _objects.SelectionChanged -= OnSelectionChanged;
                _objects.ViewRefreshed -= OnViewRefreshed;
                drawingCanvas.EditDraftChanged -= OnCanvasDraftChanged;
                _objects.EditRejected -= OnEditRejected;
                _objects.Properties.EditRejected -= OnEditRejected;
                _objects.Properties.ImageAssetRequested -= OnImageAssetRequested;
                _objects.Properties.ImageAssetDraftChanged -= OnImageAssetDraftChanged;
            }
            _canvasBridge?.Dispose();
            _objects?.Dispose();
            _stagedImageAsset = null;
            _imageAssets.Dispose();
            if (_visionForm != null && !_visionForm.IsDisposed) _visionForm.Dispose();
            _visionForm = null;
        }

        #endregion

        #region 私有方法

        /// <summary>仅选择本地离线图片；登记并验证后暂存，应用才改变正式对象。</summary>
        private void OnImageAssetRequested(object sender,ImageAssetRequestEventArgs request)
        {
            if(_released||IsDisposed||_objects==null)return;
            using(var dialog=new OpenFileDialog())
            {
                dialog.Title="选择图片资源";
                dialog.Filter="支持的离线图片|*.png;*.jpg;*.jpeg;*.bmp;*.tif;*.tiff;*.gif;*.tga;*.svg;*.dxf;*.plt|全部文件|*.*";
                dialog.CheckFileExists=true;
                dialog.Multiselect=false;
                dialog.RestoreDirectory=true;
                if(dialog.ShowDialog(this)!=DialogResult.OK)return;
                var status=new ImageAssetImporter(_imageAssets).ImportFile(dialog.FileName,out var asset);
                if(status!=ImagePreviewStatus.Ready)
                {
                    UpdateStatus(ImagePreviewService.Describe(status));
                    return;
                }
                StageImportedImage(request,asset);
            }
        }

        private bool StageImportedImage(ImageAssetRequestEventArgs request,ImageAssetReference asset)
        {
            if(!_objects.Properties.TryStageImageAsset(request,asset))
            {
                _imageAssets.Remove(asset);
                UpdateStatus(_objects.Properties.LastError);
                return false;
            }
            _stagedImageAsset=asset;
            UpdateStatus("图片已暂存，请应用图片属性后更新正式画布。");
            return true;
        }

        private void OnImageAssetDraftChanged(object sender,EventArgs e)
        {
            if(_released||_objects==null||_stagedImageAsset==null)return;
            // 正式集合已引用：保留整个资源版本，不再按未提交资源清理。
            foreach(var item in _collection.GetSnapshot())
                if(item is ImageObject image&&SameAsset(image.Asset,_stagedImageAsset))
                {
                    _stagedImageAsset=null;
                    return;
                }
            if(SameAsset(_objects.Properties.CurrentImageAsset,_stagedImageAsset))return;
            _imageAssets.Remove(_stagedImageAsset);
            _stagedImageAsset=null;
        }

        private static bool SameAsset(ImageAssetReference a,ImageAssetReference b)=>
            a!=null&&b!=null&&a.ResourceId==b.ResourceId&&a.ContentVersion==b.ContentVersion;

        /// <summary>删除正式选中对象前由宿主确认当前版本。</summary>
        private void OnRemoveRequested(object sender, ObjectListRemoveEventArgs e)
        {
            if (!_confirm("确定删除当前选中的对象吗？删除后可通过撤销恢复对象。"))
            {
                UpdateStatus("已取消删除。");
                return;
            }
            if (!_objects.TryRemove(e.Version, true)) UpdateStatus(_objects.LastError);
        }

        /// <summary>显式放弃当前属性草稿，不删除已提交的正式对象。</summary>
        private void OnDiscardDraft(object sender, EventArgs e)
        {
            if (!_objects.Properties.HasPendingEdits&&!drawingCanvas.HasPendingCanvasEdit)
            {
                UpdateStatus("当前没有未应用属性或画布草稿。");
                return;
            }
            if (!_confirm("确定放弃当前未应用的属性输入和画布草稿吗？已提交的对象原稿将保留。")) return;
            drawingCanvas.DiscardCanvasEdit();
            if (_objects.TrySelect(_objects.SelectedId, true)) UpdateStatus("已恢复当前对象的正式属性。");
            else UpdateStatus(_objects.LastError);
        }

        /// <summary>正常关闭入口，经过窗体关闭确认。</summary>
        private void OnCloseRequested(object sender, EventArgs e) => Close();

        /// <summary>保持原有非模态离线视觉示例入口，不连接设备或真实数据。</summary>
        private void OnOpenVision(object sender, EventArgs e)
        {
            if (_visionForm != null && !_visionForm.IsDisposed)
            {
                if (_visionForm.WindowState == FormWindowState.Minimized)
                    _visionForm.WindowState = FormWindowState.Normal;
                _visionForm.Activate();
                return;
            }

            if (_visionRegistry == null) _visionRegistry = OfflineVisionCatalog.Create();
            _visionForm = new VisionEditorForm(_visionDraft, _visionRegistry);
            _visionForm.Show(this);
            _visionOpened = true;
            UpdateStatus("离线视觉示例配置仅保留在当前窗口会话。");
        }

        /// <summary>默认确认策略，不自行提交或保存数据。</summary>
        private bool ConfirmWithDialog(string message) =>
            MessageBox.Show(this, message, "工程编辑", MessageBoxButtons.YesNo,
                MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) == DialogResult.Yes;

        /// <summary>正式选择变化时同步底栏。</summary>
        private void OnSelectionChanged(object sender, ObjectListSelectionEventArgs e) => UpdateStatus(null);

        /// <summary>正式快照变化时更新对象数量及未保存状态。</summary>
        private void OnViewRefreshed(object sender,EventArgs e)
        {
            if(_released||_objects==null)return;
            // 正式集合、两条历史栈和当前暂存资源都必须保留。
            _imageAssets.PruneUnreferenced(_collection.GetReferencedImageAssets()
                .Concat(new[]{_stagedImageAsset,_objects.Properties.CurrentImageAsset}));
            UpdateStatus(null);
        }
        private void OnCanvasDraftChanged(object sender,EventArgs e) => UpdateStatus(null);

        /// <summary>统一拒绝原因；用户可继续在原属性页修正输入。</summary>
        private void OnEditRejected(object sender, EventArgs e)
        {
            UpdateStatus(ReferenceEquals(sender, _objects.Properties) ?
                _objects.Properties.LastError : _objects.LastError);
        }

        /// <summary>底栏只显示会话状态，不暗示已经保存工程。</summary>
        private void UpdateStatus(string message)
        {
            if (_released || IsDisposed) return;
            sessionStatus.Text = "对象：" + _collection.Count +
                "  |  正式修订：" + _collection.Revision +
                "  |  撤销：" + _collection.UndoCount + " / 重做：" + _collection.RedoCount +
                "  |  " + (HasUnsavedWork ? "存在未保存内容" : "临时空工程");
            actionStatus.Text = string.IsNullOrEmpty(message)
                ? "离线参考编辑；工程保存尚未接入。"
                : message;
        }

        #endregion
    }
}
