using System;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 将统一离线图形集合接入已有属性栏。仅处理名称、显示、位置及受支持的尺寸，
    /// 不接入其他页签或实际设备。必须独占属性栏，不与旧 PointPropertiesBinder 同时使用。
    /// 在 UI 线程调用；切换对象明确丢弃未提交草稿。
    /// </summary>
    public sealed class ObjectPropertyBinder : IDisposable
    {
        #region 字段与属性

        /// <summary>已有属性栏。</summary>
        private readonly ObjectPropertiesPanel _panel;

        /// <summary>当前离线对象集合。</summary>
        private readonly ObjectCollection _collection;

        /// <summary>当前一次性编辑会话。</summary>
        private ObjectEditSession _session;

        /// <summary>当前位置读数对应的定位点。</summary>
        private AnchorPoint _anchor;

        /// <summary>装入控件期间屏蔽事件。</summary>
        private bool _loading;

        /// <summary>是否已经解除事件。</summary>
        private bool _disposed;

        /// <summary>绑定时显示的位置尺寸值，比较时避免三位小数反写原稿精度。</summary>
        private double _x, _y, _z, _w, _h;

        /// <summary>当前选中对象编号；没有选中时为空。</summary>
        public Guid? ObjectId => _session == null ? (Guid?)null : _session.ObjectId;

        /// <summary>最近一次拒绝原因，成功提交或重新绑定时清空。</summary>
        public string LastError { get; private set; }

        /// <summary>正式集合提交成功后通知宿主。</summary>
        public event EventHandler ObjectChanged;

        /// <summary>编辑拒绝时通知宿主显示 LastError，不弹出阻塞窗口。</summary>
        public event EventHandler EditRejected;

        /// <summary>通知宿主选择工程资源，携带发起时的独立对象版本。</summary>
        public event EventHandler<ImageAssetRequestEventArgs> ImageAssetRequested;

        #endregion

        #region 构造函数

        /// <summary>连接已有控件与离线集合，初始无选中对象。</summary>
        /// <param name="panel">属性面板。</param>
        /// <param name="collection">对象集合。</param>
        public ObjectPropertyBinder(ObjectPropertiesPanel panel, ObjectCollection collection)
        {
            _panel = panel ?? throw new ArgumentNullException(nameof(panel));
            _collection = collection ?? throw new ArgumentNullException(nameof(collection));
            _panel.ConfigureOfflineBasicEditing(true);
            _panel.BasicApplyRequested += OnBasicApply;
            _panel.BasicCancelRequested += OnBasicCancel;
            _panel.PositionPanel.ApplyRequested += OnPositionApply;
            _panel.PositionPanel.CancelRequested += OnPositionCancel;
            _panel.PositionPanel.AnchorChanged += OnAnchorChanged;
            _panel.RectangleCornersPanel.ApplyRequested += OnCornersApply;
            _panel.ArcPanel.ApplyRequested += OnArcApply;
            _panel.PrimitiveDetailsPanel.ApplyRequested += OnPrimitiveApply;
            _panel.TextPanel.ApplyRequested += OnTextApply;
            _panel.BarcodePanel.ApplyRequested += OnBarcodeApply;
            _panel.ImagePanel.ApplyRequested += OnImageApply;
            _panel.ImagePanel.AssetRequested += OnImageAssetRequested;
            _panel.SpecificCancelRequested += OnSpecificCancel;
            Bind(null);
        }

        #endregion

        #region 公共方法

        /// <summary>重新选择对象，明确丢弃原对象尚未应用的面板输入。</summary>
        /// <param name="id">待选择对象，空值表示取消选择。</param>
        public void Bind(Guid? id)
        {
            if (_disposed)
            {
                throw new ObjectDisposedException(nameof(ObjectPropertyBinder));
            }

            // 1、先建立候选会话及读数，非法或超出显示范围时不替换当前绑定。
            ObjectEditSession candidate = id.HasValue ? _collection.BeginEdit(id.Value) : null;
            if (candidate != null)
            {
                ValidateDisplay(ObjectPlacementAdapter.Read(candidate.Draft), AnchorPoint.BottomLeft);
            }

            // 2、加载过程中屏蔽控件反馈，复用现有公共面板。
            _loading = true;
            try
            {
                _session = candidate;
                LastError = null;
                _anchor = AnchorPoint.BottomLeft;
                _panel.Profile = candidate == null ? null : ObjectPropertyProfiles.ForOffline(candidate.Draft);
                _panel.ObjectName = candidate == null ? string.Empty : candidate.Draft.Name;
                _panel.ShowObject = candidate != null && candidate.Draft.Visible;
                _panel.ParticipateInSimulation = false;
                LoadSpecific(true);
                if (candidate == null)
                {
                    _panel.PositionPanel.HasSelection = false;
                }
                else
                {
                    LoadPosition(false);
                }
            }
            finally
            {
                _loading = false;
            }
        }

        /// <summary>接收宿主提供的资源引用，仅暂存草稿，不提交正式对象。</summary>
        /// <param name="expected">资源选择发起时的版本凭据。</param>
        /// <param name="asset">已登记的资源引用；空表示清除引用。</param>
        /// <returns>当前对象和版本均匹配且草稿有效时为 true。</returns>
        public bool TryStageImageAsset(ObjectVersionStamp expected, ImageAssetReference asset)
        {
            if (!CanEdit() || !(_session.Draft is ImageObject image)) return false;
            if (!ReferenceEquals(expected, _session.BaseVersion))
            {
                Reject("资源选择已过期，请重新选择当前对象的资源。");
                return false;
            }
            if (!_panel.ImagePanel.TryStageAsset(image, asset, out var error))
            {
                Reject(error);
                return false;
            }
            LastError = null;
            return true;
        }

        /// <summary>解除绑定器自己的事件连接，不销毁面板或集合。</summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _panel.BasicApplyRequested -= OnBasicApply;
            _panel.BasicCancelRequested -= OnBasicCancel;
            _panel.PositionPanel.ApplyRequested -= OnPositionApply;
            _panel.PositionPanel.CancelRequested -= OnPositionCancel;
            _panel.PositionPanel.AnchorChanged -= OnAnchorChanged;
            _panel.RectangleCornersPanel.ApplyRequested -= OnCornersApply;
            _panel.ArcPanel.ApplyRequested -= OnArcApply;
            _panel.PrimitiveDetailsPanel.ApplyRequested -= OnPrimitiveApply;
            _panel.TextPanel.ApplyRequested -= OnTextApply;
            _panel.BarcodePanel.ApplyRequested -= OnBarcodeApply;
            _panel.ImagePanel.ApplyRequested -= OnImageApply;
            _panel.ImagePanel.AssetRequested -= OnImageAssetRequested;
            _panel.SpecificCancelRequested -= OnSpecificCancel;
            Bind(null);
            _panel.ConfigureOfflineBasicEditing(false);
            _panel.PositionPanel.ConfigureOfflineEditing(true, true);
            _disposed = true;
        }

        #endregion

        #region 私有方法

        /// <summary>装入当前对象的专属属性；普通提交不主动覆盖其他页草稿。</summary>
        /// <param name="resetLink">切换对象时重置圆角联动编辑状态。</param>
        private void LoadSpecific(bool resetLink = false)
        {
            var item = _session?.Draft;
            _panel.ConfigureSpecificEditing(item is RectangleObject,
                item is CircleObject || item is EllipseObject, PrimitiveDetailData.Supports(item), item is TextObject, item is BarcodeObject, item is ImageObject);
            if (PrimitiveDetailData.Supports(item)) _panel.PrimitiveDetailsPanel.LoadObject(item);
            switch (item)
            {
                case ImageObject image:
                    _panel.ImagePanel.LoadObject(image);
                    break;
                case BarcodeObject barcode:
                    _panel.BarcodePanel.LoadObject(barcode);
                    break;
                case TextObject text:
                    _panel.TextPanel.LoadObject(text);
                    break;
                case RectangleObject r:
                    if (resetLink) _panel.RectangleCornersPanel.LinkCorners = false;
                    _panel.RectangleCornersPanel.SetCorners((decimal)r.TopLeftRoundness,
                        (decimal)r.TopRightRoundness, (decimal)r.BottomLeftRoundness,
                        (decimal)r.BottomRightRoundness);
                    break;
                case CircleObject c:
                    _panel.ArcPanel.LoadAngles(false, 0, c.StartAngle, 360);
                    break;
                case EllipseObject ellipse:
                    _panel.ArcPanel.LoadAngles(true, ellipse.RotationAngle, ellipse.StartAngle, ellipse.SweepAngle);
                    break;
            }
        }

        /// <summary>按旧圆角控件两位小数口径保留未修改角的原始精度。</summary>
        /// <param name="original">原稿值。</param>
        /// <param name="input">控件输入。</param>
        /// <returns>实际候选值。</returns>
        private static double CornerValue(double original, decimal input)
        {
            return Math.Round((decimal)original, 2, MidpointRounding.AwayFromZero) == input
                ? original : (double)input;
        }

        /// <summary>提交矩形圆角，明确 UI 与模型的左右下角参数顺序差异。</summary>
        private void OnCornersApply(object sender, RectangleCornersEventArgs e)
        {
            if (!CanEdit() || !(_session.Draft is RectangleObject r)) return;
            try
            {
                var copy = (RectangleObject)r.CloneForEdit();
                copy.SetRoundness(CornerValue(r.TopLeftRoundness, e.TopLeft),
                    CornerValue(r.TopRightRoundness, e.TopRight),
                    CornerValue(r.BottomRightRoundness, e.BottomRight),
                    CornerValue(r.BottomLeftRoundness, e.BottomLeft));
                if (copy.TopLeftRoundness == r.TopLeftRoundness &&
                    copy.TopRightRoundness == r.TopRightRoundness &&
                    copy.BottomLeftRoundness == r.BottomLeftRoundness &&
                    copy.BottomRightRoundness == r.BottomRightRoundness)
                {
                    LoadSpecific();
                    LastError = null;
                    return;
                }

                if (!Commit(copy)) return;
                LoadSpecific();
            }
            catch (ArgumentException ex)
            {
                Reject(ex.Message);
                return;
            }

            ObjectChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>提交圆或椭圆角度；边界语义改变前先处理公共位置尺寸草稿。</summary>
        private void OnArcApply(object sender, ArcPropertiesEventArgs e)
        {
            if (!CanEdit()) return;
            try
            {
                IGeometryObject candidate;
                bool reloadPosition = false;
                AnchorPoint newAnchor = _anchor;
                if (_session.Draft is CircleObject circle)
                {
                    var copy = (CircleObject)circle.CloneForEdit();
                    copy.SetStartAngle(e.Start);
                    if (copy.StartAngle == circle.StartAngle)
                    {
                        LoadSpecific();
                        LastError = null;
                        return;
                    }
                    candidate = copy;
                }
                else if (_session.Draft is EllipseObject ellipse)
                {
                    var copy = (EllipseObject)ellipse.CloneForEdit();
                    copy.SetArc(e.Rotation, e.Start, e.Sweep);
                    if (copy.RotationAngle == ellipse.RotationAngle &&
                        copy.StartAngle == ellipse.StartAngle && copy.SweepAngle == ellipse.SweepAngle)
                    {
                        LoadSpecific();
                        LastError = null;
                        return;
                    }

                    var before = ObjectPlacementAdapter.Read(ellipse);
                    var after = ObjectPlacementAdapter.Read(copy);
                    reloadPosition = before.BoundsKind != after.BoundsKind;
                    if (reloadPosition && _panel.PositionPanel.HasPending)
                    {
                        Reject("椭圆边界定义将改变，请先应用或取消位置尺寸草稿。");
                        return;
                    }

                    if (reloadPosition)
                    {
                        newAnchor = after.HasAnchors ? _anchor : AnchorPoint.BottomLeft;
                        ValidateDisplay(after, newAnchor);
                    }
                    candidate = copy;
                }
                else
                {
                    return;
                }

                if (!Commit(candidate)) return;
                if (reloadPosition)
                {
                    _anchor = newAnchor;
                    LoadPosition(true);
                }
                LoadSpecific();
            }
            catch (ArgumentException ex)
            {
                Reject(ex.Message);
                return;
            }

            ObjectChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>提交图元专属原稿；与公共位置尺寸草稿互斥，避免旧绝对坐标覆盖新位置。</summary>
        private void OnPrimitiveApply(object sender, EventArgs e)
        {
            if (!CanEdit() || !PrimitiveDetailData.Supports(_session.Draft)) return;
            try
            {
                if (!_panel.PrimitiveDetailsPanel.TryRead(out var mode, out var rows))
                {
                    Reject("请完成当前表格输入。");
                    return;
                }
                var candidate = PrimitiveDetailData.Build(_session.Draft, mode, rows);
                if (PrimitiveDetailData.Equivalent(_session.Draft, candidate))
                {
                    LoadSpecific();
                    LastError = null;
                    return;
                }
                if (_panel.PositionPanel.HasPendingValues)
                {
                    Reject("请先取消位置尺寸草稿，再应用专属属性。");
                    return;
                }
                var state = ObjectPlacementAdapter.Read(candidate);
                var anchor = state.HasAnchors ? _anchor : AnchorPoint.BottomLeft;
                ValidateDisplay(state, anchor);
                if (!Commit(candidate)) return;
                _anchor = anchor;
                LoadPosition(false);
                LoadSpecific();
            }
            catch (ArgumentException ex)
            {
                Reject(ex.Message);
                return;
            }
            ObjectChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>整体提交文字专属属性，保留公共位置及基本信息未提交输入。</summary>
        private void OnTextApply(object sender, EventArgs e)
        {
            if (!CanEdit() || !(_session.Draft is TextObject text)) return;
            if (!_panel.TextPanel.TryBuild(text, out var candidate, out var error))
            {
                Reject(error);
                return;
            }
            if (TextPropertyData.Equivalent(text, candidate))
            {
                LoadSpecific();
                LastError = null;
                return;
            }
            if (!Commit(candidate)) return;
            LoadSpecific();
            ObjectChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>提交条码专属配置，保持其他页面的未提交草稿。</summary>
        private void OnBarcodeApply(object sender, EventArgs e)
        {
            if (!CanEdit() || !(_session.Draft is BarcodeObject barcode)) return;
            if (!_panel.BarcodePanel.TryBuild(barcode, out var candidate, out var error))
            {
                Reject(error);
                return;
            }
            if (BarcodePropertyData.Equivalent(barcode, candidate))
            {
                LoadSpecific();
                LastError = null;
                return;
            }
            if (!Commit(candidate)) return;
            LoadSpecific();
            ObjectChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>转交资源选择请求；没有宿主时明确提示，不虚构文件导入结果。</summary>
        private void OnImageAssetRequested(object sender, EventArgs e)
        {
            if (!CanEdit() || !(_session.Draft is ImageObject)) return;
            if (ImageAssetRequested == null)
            {
                Reject("工程资源选择服务尚未接入。");
                return;
            }
            ImageAssetRequested.Invoke(this, new ImageAssetRequestEventArgs(_session.BaseVersion));
        }

        /// <summary>应用图片专属配置，当前公共位置及尺寸保持不变。</summary>
        private void OnImageApply(object sender, EventArgs e)
        {
            if (!CanEdit() || !(_session.Draft is ImageObject image)) return;
            if (!_panel.ImagePanel.TryBuild(image, out var candidate, out var error))
            {
                Reject(error);
                return;
            }
            if (ImagePropertyData.Equivalent(image, candidate))
            {
                LoadSpecific();
                LastError = null;
                return;
            }
            if (!Commit(candidate)) return;
            LoadSpecific();
            ObjectChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>取消专属属性输入；旧版本则统一重新绑定。</summary>
        private void OnSpecificCancel(object sender, EventArgs e)
        {
            if (_loading || _session == null) return;
            if (!ReloadIfStale()) return;
            LoadSpecific();
            LastError = null;
        }

        /// <summary>将当前会话的离线位置读数装入已有控件。</summary>
        /// <param name="keep">是否保留当前页面的比例锁定状态。</param>
        private void LoadPosition(bool keep)
        {
            var state = ObjectPlacementAdapter.Read(_session.Draft);
            ValidateDisplay(state, _anchor);
            var p = _panel.PositionPanel;
            bool ratio = keep ? p.KeepAspectRatio :
                (_session.Draft is ImageObject image && image.Display.LockAspectRatio);
            bool loading = _loading;
            _loading = true;
            try
            {
                p.ConfigureOfflineEditing(state.CanResize, state.HasAnchors, _session.Draft is ImageObject);
                var point = state.GetAnchor((int)_anchor);
                p.LoadValues(point.X, point.Y, state.Z, state.Width ?? double.NaN,
                    state.Height ?? double.NaN, 0, _anchor, ratio, state.AspectForced, true, false);
                _x = p.X;
                _y = p.Y;
                _z = p.Z;
                _w = p.SizeX;
                _h = p.SizeY;
            }
            finally
            {
                _loading = loading;
            }
        }

        /// <summary>避免现有三位小数输入框静默裁剪超范围数据。</summary>
        /// <param name="state">原稿属性快照。</param>
        /// <param name="anchor">参考点。</param>
        private static void ValidateDisplay(PlacementSnapshot state, AnchorPoint anchor)
        {
            state.GetAnchor((int)anchor);
            if (state.Width > 100000 || state.Height > 100000 ||
                (state.CanResize && (state.Width < 0.001 || state.Height < 0.001)))
            {
                throw new ArgumentOutOfRangeException(nameof(state), "对象尺寸超出当前公共面板显示范围。");
            }
        }

        /// <summary>检查当前会话是否仍可提交，拒绝外部修改导致的旧草稿。</summary>
        /// <returns>当前会话有效时为 true。</returns>
        private bool CanEdit()
        {
            if (_loading || _disposed || _session == null)
            {
                return false;
            }

            if (!_collection.IsCurrent(_session.BaseVersion))
            {
                Reject("对象已变更或删除，请取消草稿并重新选择对象。");
                return false;
            }

            return true;
        }

        /// <summary>记录并通知拒绝原因。</summary>
        /// <param name="message">可显示的错误文本。</param>
        private void Reject(string message)
        {
            LastError = message;
            EditRejected?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>提交独立候选，成功后开始同对象的新会话。</summary>
        /// <param name="candidate">独立候选对象。</param>
        /// <returns>成功时为 true。</returns>
        private bool Commit(IGeometryObject candidate)
        {
            _session.ReplaceDraft(candidate);
            if (!_collection.TryApply(_session))
            {
                Reject("对象编辑版本冲突，请重新选择对象。");
                return false;
            }

            _session = _collection.BeginEdit(candidate.Id);
            LastError = null;
            return true;
        }

        /// <summary>基本信息应用；保留另一页的未提交位置输入。</summary>
        private void OnBasicApply(object sender, EventArgs e)
        {
            if (!CanEdit()) return;
            try
            {
                var candidate = _session.Draft.CloneForEdit();
                candidate.Rename(_panel.ObjectName);
                candidate.SetVisible(_panel.ShowObject);
                if (candidate.Name == _session.Draft.Name && candidate.Visible == _session.Draft.Visible)
                {
                    _panel.ObjectName = candidate.Name;
                    LastError = null;
                    return;
                }

                if (!Commit(candidate)) return;
                _panel.ObjectName = _session.Draft.Name;
                _panel.ShowObject = _session.Draft.Visible;
            }
            catch (ArgumentException ex)
            {
                Reject(ex.Message);
                return;
            }

            ObjectChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>取消基本信息草稿；旧版本时重新读取对象并清除全部旧草稿。</summary>
        private void OnBasicCancel(object sender, EventArgs e)
        {
            if (_loading || _session == null) return;
            if (!ReloadIfStale()) return;
            _panel.ObjectName = _session.Draft.Name;
            _panel.ShowObject = _session.Draft.Visible;
            LastError = null;
        }

        /// <summary>应用位置尺寸输入；保留基本信息页尚未应用的输入。</summary>
        private void OnPositionApply(object sender, EventArgs e)
        {
            if (!CanEdit()) return;
            try
            {
                var p = _panel.PositionPanel;
                var state = ObjectPlacementAdapter.Read(_session.Draft);
                var anchor = state.GetAnchor((int)_anchor);
                var candidate = _session.Draft.CloneForEdit();
                bool resized = state.CanResize && (p.SizeX != _w || p.SizeY != _h);
                bool moved = p.X != _x || p.Y != _y || p.Z != _z;
                bool ratioChanged = _session.Draft is ImageObject image &&
                    image.Display.LockAspectRatio != p.KeepAspectRatio;
                if (!resized && !moved && !ratioChanged)
                {
                    p.AcceptChanges();
                    LastError = null;
                    return;
                }

                if (PrimitiveDetailData.Supports(_session.Draft) && _panel.PrimitiveDetailsPanel.HasPending)
                {
                    Reject("请先应用或取消专属属性表，再修改公共位置尺寸。");
                    return;
                }

                // 1、仅使用用户实际改变的数值；未改变的轴保留原稿精度。
                if (resized)
                {
                    double width = p.SizeX != _w ? p.SizeX : state.Width.Value;
                    double height = p.SizeY != _h ? p.SizeY : state.Height.Value;
                    if (state.AspectForced)
                    {
                        width = height = p.SizeX != _w ? p.SizeX : p.SizeY;
                    }

                    candidate = ObjectPlacementAdapter.Resize(candidate, (int)_anchor, width, height);
                }

                if (moved)
                {
                    var target = new PlanarPoint(p.X != _x ? p.X : anchor.X,
                        p.Y != _y ? p.Y : anchor.Y);
                    candidate = ObjectPlacementAdapter.MoveTo(candidate, (int)_anchor, target,
                        p.Z != _z ? p.Z : state.Z);
                }

                if (candidate is ImageObject imageCandidate)
                {
                    var display = imageCandidate.Display;
                    imageCandidate.SetDisplay(new ImageDisplaySettings(display.Width, display.Height,
                        p.KeepAspectRatio, display.Opacity));
                }

                // 2、提交前检查候选显示范围；失败不改正式集合。
                ValidateDisplay(ObjectPlacementAdapter.Read(candidate), _anchor);
                if (!Commit(candidate)) return;
                LoadPosition(true);
                if (PrimitiveDetailData.Supports(_session.Draft)) LoadSpecific();
            }
            catch (ArgumentException ex)
            {
                Reject(ex.Message);
                return;
            }
            catch (NotSupportedException ex)
            {
                Reject(ex.Message);
                return;
            }

            ObjectChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>切换九宫格仅改变读数；存在数值草稿时要求先应用或取消。</summary>
        private void OnAnchorChanged(object sender, EventArgs e)
        {
            if (_loading || _session == null) return;
            var p = _panel.PositionPanel;
            if (p.HasPendingValues || !_collection.IsCurrent(_session.BaseVersion))
            {
                p.SelectedAnchor = _anchor;
                Reject("请先应用或取消当前数值草稿；对象已变更时需重新选择。");
                return;
            }

            try
            {
                ValidateDisplay(ObjectPlacementAdapter.Read(_session.Draft), p.SelectedAnchor);
                _anchor = p.SelectedAnchor;
                LoadPosition(true);
                LastError = null;
            }
            catch (ArgumentException ex)
            {
                p.SelectedAnchor = _anchor;
                Reject(ex.Message);
            }
        }

        /// <summary>取消位置尺寸输入，不提交集合变化。</summary>
        private void OnPositionCancel(object sender, EventArgs e)
        {
            if (_loading || _session == null) return;
            if (!ReloadIfStale()) return;
            LoadPosition(!(_session.Draft is ImageObject));
            LastError = null;
        }

        /// <summary>旧会话取消时，刷新到现存对象或清除选中；正常会话保持另一页输入。</summary>
        /// <returns>原会话仍有效时为 true。</returns>
        private bool ReloadIfStale()
        {
            if (_collection.IsCurrent(_session.BaseVersion)) return true;
            Guid id = _session.ObjectId;
            try
            {
                Bind(_collection.TryGetVersion(id, out var stamp) ? (Guid?)id : null);
            }
            catch (ArgumentException ex)
            {
                Bind(null);
                Reject(ex.Message);
            }

            return false;
        }

        #endregion
    }
}
