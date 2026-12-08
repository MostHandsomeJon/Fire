using System;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 协调同一离线对象集合、列表及属性栏。限定同一 UI 线程；
    /// 宿主通过本类修改集合，外部修改后必须显式刷新；正式历史由对象集合统一维护。
    /// </summary>
    public sealed class ObjectListCoordinator : IDisposable
    {
        #region 字段与属性

        private readonly ObjectCollection _collection;
        private readonly ObjectListControl _list;
        private readonly ObjectPropertiesPanel _panel;
        private long _displayedRevision;
        private bool _disposed;

        /// <summary>本协调器独占的对象剪贴板快照；不持有正式对象引用。</summary>
        private IGeometryObject _clipboard;

        /// <summary>当前二维画布协调器提供的草稿状态；不拥有画布生命周期。</summary>
        private Func<bool> _canvasDraftActive;

        /// <summary>注册唯一画布草稿保护，并让原属性提交使用同一判断。</summary>
        internal void AttachCanvasDraftGuard(Func<bool> active)
        {
            EnsureAlive();
            if(active==null)throw new ArgumentNullException(nameof(active));
            if(_canvasDraftActive!=null)throw new InvalidOperationException("对象协调器已有画布草稿保护。");
            _canvasDraftActive=active;
            Properties.CanvasDraftActive=active;
        }

        /// <summary>仅当前连接可以移除保护，支持先释放任一宿主。</summary>
        internal void DetachCanvasDraftGuard(Func<bool> active)
        {
            if(!ReferenceEquals(_canvasDraftActive,active))return;
            _canvasDraftActive=null;
            Properties.CanvasDraftActive=null;
        }

        /// <summary>普通列表操作不能隐式放弃画布草稿，明确取消后才允许重试。</summary>
        private bool AllowCanvasReplacement() => _canvasDraftActive?.Invoke()!=true||
            Reject("存在未确认画布草稿，请先应用或取消画布编辑。");

        /// <summary>当前列表提示是否来自属性绑定器，而非独立列表操作。</summary>
        private bool _propertyErrorActive;

        /// <summary>独占的统一属性绑定器，供宿主接入资源服务。</summary>
        public ObjectPropertyBinder Properties { get; }

        /// <summary>当前正式选中身份。</summary>
        public Guid? SelectedId => Properties.ObjectId;
        public bool CanUndo => !_disposed&&_collection.CanUndo;
        public bool CanRedo => !_disposed&&_collection.CanRedo;

        /// <summary>当前是否具备复制条件；仅查询，不改变草稿或选择。</summary>
        public bool CanCopySelection => CanUseClipboard && SelectedId.HasValue;

        /// <summary>当前是否存在可粘贴的快照；允许未选择对象时粘贴。</summary>
        public bool CanPasteClipboard => CanUseClipboard && _clipboard != null;

        /// <summary>剪贴板持有的图片引用，供窗口资源清理时保护其准确版本。</summary>
        public ImageAssetReference ClipboardImageAsset => (_clipboard as ImageObject)?.Asset;

        /// <summary>与编辑事务一致的只读状态检查，不发出拒绝事件。</summary>
        private bool CanUseClipboard => !_disposed && _displayedRevision == _collection.Revision &&
            _canvasDraftActive?.Invoke() != true && !Properties.HasPendingEdits;

        /// <summary>最近一次拒绝原因。</summary>
        public string LastError { get; private set; }

        /// <summary>正式选择改变后发出通知。</summary>
        public event EventHandler<ObjectListSelectionEventArgs> SelectionChanged;

        /// <summary>集合操作或属性提交成功后发出通知。</summary>
        public event EventHandler<ObjectListChangedEventArgs> CollectionChanged;

        /// <summary>请求被拒绝；宿主可读取 LastError。</summary>
        public event EventHandler EditRejected;

        /// <summary>正式列表快照刷新（含外部显式刷新）后通知显示消费者。</summary>
        public event EventHandler ViewRefreshed;

        /// <summary>复制成功后更新宿主按钮及资源引用；不是正式集合变更。</summary>
        public event EventHandler ClipboardChanged;

        /// <summary>协调器解除后通知显示消费者释放连接。</summary>
        public event EventHandler Disposed;

        #endregion

        #region 构造函数

        /// <summary>创建统一协调器，初始不选中对象。</summary>
        /// <param name="collection">正式对象集合。</param>
        /// <param name="list">公共对象列表。</param>
        /// <param name="panel">统一属性栏。</param>
        public ObjectListCoordinator(ObjectCollection collection, ObjectListControl list, ObjectPropertiesPanel panel)
        {
            _collection = collection ?? throw new ArgumentNullException(nameof(collection));
            _list = list ?? throw new ArgumentNullException(nameof(list));
            _panel = panel ?? throw new ArgumentNullException(nameof(panel));
            if (_list.IsDisposed) throw new ObjectDisposedException(nameof(list));
            _list.AcquireCoordinator(this);
            try { Properties = new ObjectPropertyBinder(_panel, _collection); }
            catch { _list.ReleaseCoordinator(this); throw; }
            _list.SelectionRequested += OnSelectionRequested;
            _list.ActionRequested += OnActionRequested;
            _list.Disposed += OnViewDisposed;
            _panel.Disposed += OnViewDisposed;
            Properties.ObjectEditCommitted += OnPropertyCommitted;
            Properties.EditRejected += OnPropertyRejected;
            Properties.ErrorCleared += OnPropertyErrorCleared;
            ReloadRows();
        }

        #endregion

        #region 公共方法

        /// <summary>捕获与当前列表修订号一致的参考显示快照。</summary>
        public CanvasScene CaptureCanvasScene()
        {
            EnsureAlive();
            if (_displayedRevision != _collection.Revision)
                throw new InvalidOperationException("对象列表需先刷新。");
            return CanvasScene.Capture(_collection);
        }

        /// <summary>保护草稿的统一选择入口；列表或画布均可调用。</summary>
        public bool TrySelect(Guid? id, bool discardPending = false)
        {
            EnsureAlive();
            if (!CheckRevision()) return false;
            if(!AllowCanvasReplacement())
            {
                // 原生列表先产生选择请求；拒绝时必须恢复正式身份。
                _list.ConfirmSelection(SelectedId);
                return false;
            }
            return SelectCore(id, discardPending);
        }

        /// <summary>外部变更后的明确刷新；同一对象草稿不受其他对象修改影响。</summary>
        /// <param name="discardPending">显式允许放弃过期草稿。</param>
        public bool TryRefresh(bool discardPending = false)
        {
            EnsureAlive();
            if(!AllowCanvasReplacement())return false;
            Guid? old = SelectedId;
            Guid? next = old.HasValue && _collection.TryGetVersion(old.Value, out var stamp) ? old : null;
            if (!Properties.TryBind(next, discardPending))
                return Reject(Properties.LastError, true);
            ReloadRows();
            NotifySelection(old);
            return true;
        }

        /// <summary>添加默认对象并选择新身份；有草稿时不修改集合。</summary>
        public bool TryAdd(GeometryObjectType type, bool discardPending = false)
        {
            EnsureAlive();
            if (!CheckRevision() || !AllowCanvasReplacement() || !AllowReplacement(discardPending)) return false;
            if (!ObjectFactory.SupportedTypes.Contains(type)) return Reject("不支持该对象类型。");
            var item = ObjectFactory.Create(type);
            var old = SelectedId;
            _collection.Add(item);
            FinishMutation(old, item.Id);
            return true;
        }

        /// <summary>只恢复已确认操作；不隐式丢弃属性草稿。</summary>
        public bool TryUndo() => TryReplay(false);
        public bool TryRedo() => TryReplay(true);

        private bool TryReplay(bool redo)
        {
            EnsureAlive();
            if(!CheckRevision()||!AllowCanvasReplacement()||!AllowReplacement(false))return false;
            var old=SelectedId;
            if(!(redo?_collection.TryRedo():_collection.TryUndo()))return false;
            var affected=_collection.LastChange.ObjectId;
            // 优先选中被恢复的对象；删除操作则保留仍存在的当前选择。
            Guid? desired=_collection.TryGetVersion(affected,out var stamp)?(Guid?)affected:
                (old.HasValue&&_collection.TryGetVersion(old.Value,out stamp)?old:null);
            FinishMutation(old,desired);
            return true;
        }

        /// <summary>确认普通二维画布草稿；沿用集合版本校验及属性草稿保护。</summary>
        public bool TryApplyCanvasEdit(CanvasEditRequest request)
        {
            EnsureAlive();
            if(request==null)throw new ArgumentNullException(nameof(request));
            if(!CheckRevision()||!AllowReplacement(false))return false;
            if(request.Revision!=_collection.Revision)return Reject("画布草稿已过期，请重新绘制。");
            IGeometryObject candidate;
            var old=SelectedId;
            try
            {
                if(request.Version==null)
                {
                    candidate=CanvasEditCandidate.Create(request);
                    CanvasEditCandidate.ValidatePlacement(candidate);
                    _collection.Add(candidate);
                }
                else
                {
                    if(SelectedId!=request.Version.ObjectId||!_collection.IsCurrent(request.Version))
                        return Reject("画布编辑对象或版本已变化。");
                    var edit=_collection.BeginEdit(request.Version.ObjectId);
                    if(!edit.Draft.Visible)return Reject("隐藏对象不能通过画布编辑。");
                    if(request.Tool==CanvasEditTool.Move&&request.Start.Equals(request.End))return false;
                    candidate=CanvasEditCandidate.Edit(edit.Draft,request);
                    CanvasEditCandidate.ValidatePlacement(candidate);
                    edit.ReplaceDraft(candidate);
                    if(!_collection.TryApply(edit))return Reject("画布编辑版本冲突。");
                }
            }
            catch(ArgumentException ex){return Reject(ex.Message);}
            catch(NotSupportedException ex){return Reject(ex.Message);}
            FinishMutation(old,candidate.Id);
            return true;
        }

        /// <summary>读取当前选择的几何变换能力，供顶部和右侧共用，不修改状态。</summary>
        public bool CanUseGeometricTransform(TransformKind kind)
        {
            EnsureAlive();
            if(_displayedRevision!=_collection.Revision||_canvasDraftActive?.Invoke()==true||
                Properties.HasPendingEdits||!SelectedId.HasValue)return false;
            var item=_collection.GetSnapshot().FirstOrDefault(x=>x.Id==SelectedId.Value);
            return CanvasEditCandidate.SupportsTransform(item,kind);
        }

        /// <summary>捕获当前版本原始对象的独立单对象显示场景，不暴露可修改原稿。</summary>
        public CanvasScene CaptureGeometricSource(long revision,ObjectVersionStamp version)
        {
            EnsureAlive();
            if(version==null||revision!=_collection.Revision||SelectedId!=version.ObjectId||
                !_collection.IsCurrent(version))throw new InvalidOperationException("几何变换原稿已过期。");
            return CanvasScene.CaptureSingle(_collection.BeginEdit(version.ObjectId).Draft,version,revision);
        }

        /// <summary>复用正式提交候选，返回只读单对象显示场景；失败时不保留前次候选。</summary>
        public bool TryGetGeometricPreview(GeometricTransformRequest request,out CanvasScene preview,out string error)
        {
            EnsureAlive();
            preview=null;error=null;
            try
            {
                var candidate=BuildGeometricCandidate(request,out _);
                preview=CanvasScene.CaptureSingle(candidate,request.Version,request.Revision);
                return true;
            }
            catch(ArgumentException ex){error=ex.Message;}
            catch(InvalidOperationException ex){error=ex.Message;}
            catch(NotSupportedException ex){error=ex.Message;}
            return false;
        }

        /// <summary>仅验证公共变换候选，不改集合、选择、历史或状态反馈。</summary>
        /// <param name="request">冻结的变换请求。</param>
        /// <param name="error">不可应用的原因。</param>
        /// <returns>当前请求可以生成正式候选时为 true。</returns>
        public bool CanPreviewGeometricTransform(GeometricTransformRequest request,out string error)
        {
            EnsureAlive();
            error=null;
            try
            {
                BuildGeometricCandidate(request,out _);
                return true;
            }
            catch(ArgumentException ex){error=ex.Message;}
            catch(InvalidOperationException ex){error=ex.Message;}
            catch(NotSupportedException ex){error=ex.Message;}
            return false;
        }

        /// <summary>明确应用一次公共变换，复用原对象编辑会话与撤销重做记录。</summary>
        /// <param name="request">冻结的变换请求，目标为原对象或独立副本。</param>
        /// <returns>正式集合接受本次变换时为 true。</returns>
        public bool TryApplyGeometricTransform(GeometricTransformRequest request)
        {
            EnsureAlive();
            var old=SelectedId;
            Guid targetId;
            try
            {
                // 1、正式提交重新验证所有条件并重算候选，不复用显示层可能过期的候选。
                var candidate=BuildGeometricCandidate(request,out var edit);
                edit.ReplaceDraft(candidate);
                // 2、两个目标都只提交一次。副本路径先变换草稿，再一次性插入新对象。
                if(request.Target==TransformApplyTarget.Copy)
                {
                    if(!_collection.TryApplyToCopy(edit,out targetId))return Reject("几何变换副本版本冲突。");
                }
                else
                {
                    if(!_collection.TryApply(edit))return Reject("几何变换版本冲突。");
                    targetId=candidate.Id;
                }
            }
            catch(ArgumentException ex){return Reject(ex.Message);}
            catch(InvalidOperationException ex){return Reject(ex.Message);}
            catch(NotSupportedException ex){return Reject(ex.Message);}
            // 3、成功后统一刷新列表、属性和画布；副本路径选中新身份。
            FinishMutation(old,targetId);
            return true;
        }

        /// <summary>预检与提交共同入口：保护未应用属性、修订号、选择、版本和可见性。</summary>
        private IGeometryObject BuildGeometricCandidate(GeometricTransformRequest request,out ObjectEditSession edit)
        {
            edit=null;
            if(request==null)throw new ArgumentNullException(nameof(request));
            if(_displayedRevision!=_collection.Revision||request.Revision!=_collection.Revision)
                throw new InvalidOperationException("几何变换请求已过期，请重新打开变换。");
            if(_canvasDraftActive?.Invoke()==true)
                throw new InvalidOperationException("存在未确认画布草稿，请先应用或取消画布编辑。");
            if(Properties.HasPendingEdits)
                throw new InvalidOperationException("存在未应用属性，请先处理草稿。");
            if(SelectedId!=request.Version.ObjectId||!_collection.IsCurrent(request.Version))
                throw new InvalidOperationException("几何变换对象或版本已变化。");
            edit=_collection.BeginEdit(request.Version.ObjectId);
            if(!edit.Draft.Visible)throw new InvalidOperationException("隐藏对象不能执行几何变换。");
            return CanvasEditCandidate.Edit(edit.Draft,request);
        }

        /// <summary>将当前正式选中对象的独立快照放入本窗口剪贴板。</summary>
        /// <returns>快照捕获成功为 true；拒绝时保留之前的剪贴板。</returns>
        public bool TryCopySelection()
        {
            EnsureAlive();
            // 1、只复制已确认原稿，不替用户应用或丢弃待确认属性和画布草稿。
            if (!CheckRevision() || !AllowCanvasReplacement() || !RequireSelection() || !AllowReplacement(false)) return false;
            var snapshot = _collection.GetSnapshot().FirstOrDefault(item => item.Id == SelectedId.Value);
            if (snapshot == null) return Reject("选中对象已不存在。");

            // 2、集合快照已经是独立副本；复制不写集合、不增加版本或历史。
            _clipboard = snapshot;
            _propertyErrorActive = false;
            LastError = null;
            _list.SetStatus(null);
            ClipboardChanged?.Invoke(this, EventArgs.Empty);
            return true;
        }

        /// <summary>从剪贴板创建独立身份的对象，追加到当前列表并同步选择。</summary>
        /// <returns>正式添加成功为 true；每次粘贴产生一次可撤销记录。</returns>
        public bool TryPasteClipboard()
        {
            EnsureAlive();
            // 1、粘贴不要求已有选择，但仍必须通过正式编辑事务的草稿及修订保护。
            if (!CheckRevision() || !AllowCanvasReplacement() || !AllowReplacement(false)) return false;
            if (_clipboard == null) return Reject("对象剪贴板为空。");

            // 2、从冻结的源快照生成新身份，而不是从当前选择或现存原对象复制。
            // 集合 Add 统一校验、独立复制、记录历史，后续使用原有三方通知流程。
            var old = SelectedId;
            var item = _clipboard.Duplicate();
            _collection.Add(item);
            FinishMutation(old, item.Id);
            return true;
        }

        /// <summary>复制选中对象；由集合生成新身份，保留源原稿。</summary>
        public bool TryDuplicate(bool discardPending = false)
        {
            EnsureAlive();
            if (!CheckRevision() || !AllowCanvasReplacement() || !RequireSelection() || !AllowReplacement(discardPending)) return false;
            var old = SelectedId;
            Guid id = _collection.Duplicate(old.Value);
            FinishMutation(old, id);
            return true;
        }

        /// <summary>删除正式选中对象；宿主必须明确确认删除。</summary>
        /// <param name="expected">宿主确认时的对象版本凭据。</param>
        /// <param name="confirmed">宿主已确认删除时为 true。</param>
        /// <param name="discardPending">明确允许丢弃未应用草稿。</param>
        public bool TryRemove(ObjectVersionStamp expected, bool confirmed, bool discardPending = false)
        {
            EnsureAlive();
            if (!confirmed) return false;
            if (expected == null || SelectedId != expected.ObjectId || !_collection.IsCurrent(expected))
                return Reject("待删除对象或版本已变化，请重新确认。");
            if (!CheckRevision() || !AllowCanvasReplacement() || !RequireSelection() || !AllowReplacement(discardPending)) return false;
            var old = SelectedId;
            if (!_collection.Remove(old.Value)) return Reject("对象已不存在。");
            // 删除后清除选择，不隐式选择可能无法装入的其他对象。
            FinishMutation(old, null);
            return true;
        }

        /// <summary>按最终零基索引排序；只修改列表结构，不丢弃当前属性草稿。</summary>
        public bool TryMove(int index)
        {
            EnsureAlive();
            if (!CheckRevision() || !AllowCanvasReplacement() || !RequireSelection()) return false;
            if (index < 0 || index >= _collection.Count) return Reject("目标位置超出列表范围。");
            if (!_collection.Move(SelectedId.Value, index)) return true;
            ReloadRows();
            PublishChange();
            return true;
        }

        /// <summary>切换选中对象的正式可见性，不覆盖其他属性草稿。</summary>
        public bool TryToggleVisibility()
        {
            EnsureAlive();
            if (!CheckRevision() || !AllowCanvasReplacement() || !RequireSelection() || !AllowReplacement(false)) return false;
            var edit = _collection.BeginEdit(SelectedId.Value);
            edit.Draft.SetVisible(!edit.Draft.Visible);
            if (!_collection.TryApply(edit)) return Reject("对象版本冲突。");
            FinishMutation(SelectedId, SelectedId);
            return true;
        }

        /// <summary>释放事件连接及本协调器拥有的属性绑定器，不销毁宿主控件。</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            // 剪贴板和订阅者均限定于当前窗口，不跨协调器保留。
            _clipboard = null;
            ClipboardChanged = null;
            _list.SelectionRequested -= OnSelectionRequested;
            _list.ActionRequested -= OnActionRequested;
            _list.Disposed -= OnViewDisposed;
            _panel.Disposed -= OnViewDisposed;
            Properties.ObjectEditCommitted -= OnPropertyCommitted;
            Properties.EditRejected -= OnPropertyRejected;
            Properties.ErrorCleared -= OnPropertyErrorCleared;
            // 解除委托引用，防止已经关闭的画布继续参与属性提交。
            _canvasDraftActive=null;
            Properties.CanvasDraftActive=null;
            Properties.Dispose();
            _list.ReleaseCoordinator(this);
            Disposed?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region 私有方法

        /// <summary>统一处理来自列表的选择意图。</summary>
        private void OnSelectionRequested(object sender, ObjectListSelectionEventArgs e) => TrySelect(e.ObjectId);

        /// <summary>将工具栏意图转换为集合操作；删除先通过宿主确认请求。</summary>
        private void OnActionRequested(object sender, ObjectListActionEventArgs e)
        {
            if (e.ObjectId != SelectedId) { Reject("列表选择已变化。"); return; }
            // 在删除确认等操作前拦截，避免不必要的对话框和隐式草稿丢失。
            if(!AllowCanvasReplacement())return;
            switch (e.Action)
            {
                case ObjectListAction.Add: if (e.Type.HasValue) TryAdd(e.Type.Value); break;
                case ObjectListAction.Duplicate: TryDuplicate(); break;
                case ObjectListAction.Remove:
                    if (RequireSelection() && CheckRevision() && AllowReplacement(false))
                    {
                        if (RemoveRequested == null) Reject("删除确认尚未接入宿主。");
                        else if (_collection.TryGetVersion(SelectedId.Value, out var version))
                            RemoveRequested.Invoke(this, new ObjectListRemoveEventArgs(version));
                    }
                    break;
                case ObjectListAction.ToggleVisibility: TryToggleVisibility(); break;
                case ObjectListAction.ClearSelection: TrySelect(null); break;
                default:
                    int index = Array.FindIndex(_list.GetRows().ToArray(), row => row.Id == SelectedId);
                    if (index < 0) return;
                    if (e.Action == ObjectListAction.Up) TryMove(index - 1);
                    else if (e.Action == ObjectListAction.Down) TryMove(index + 1);
                    else if (e.Action == ObjectListAction.Top) TryMove(0);
                    else if (e.Action == ObjectListAction.Bottom) TryMove(_collection.Count - 1);
                    break;
            }
        }

        /// <summary>通知宿主确认删除；无订阅者时不删除任何对象。</summary>
        public event EventHandler<ObjectListRemoveEventArgs> RemoveRequested;

        /// <summary>处理已提交的属性变更，保留当前选择并同步正式名称和可见性。</summary>
        private void OnPropertyCommitted(object sender, ObjectPropertyCommittedEventArgs e)
        {
            ReloadRows();
            CollectionChanged?.Invoke(this, new ObjectListChangedEventArgs(e.Change, SelectedId, e));
        }

        /// <summary>属性栏错误同步至列表状态，不重复发布属性栏错误。</summary>
        private void OnPropertyRejected(object sender, EventArgs e)
        {
            _propertyErrorActive = true;
            LastError = Properties.LastError;
            _list.SetStatus(LastError);
        }

        /// <summary>属性错误解除后，仅清除列表中由该属性错误产生的反馈。</summary>
        /// <param name="sender">当前属性绑定器。</param>
        /// <param name="e">错误清除通知参数。</param>
        private void OnPropertyErrorCleared(object sender, EventArgs e)
        {
            // 不清除较新的独立列表拒绝，也不刷新行、选择或集合版本。
            if (_disposed || !_propertyErrorActive) return;
            _propertyErrorActive = false;
            LastError = null;
            _list.SetStatus(null);
        }

        /// <summary>面板或列表销毁时自动解除协调。</summary>
        private void OnViewDisposed(object sender, EventArgs e) => Dispose();

        /// <summary>通过绑定器保护选择；拒绝时恢复正式选中 ID。</summary>
        private bool SelectCore(Guid? id, bool discard)
        {
            var old = SelectedId;
            if (!Properties.TryBind(id, discard))
            {
                _list.ConfirmSelection(old);
                return Reject(Properties.LastError, true);
            }
            _list.ConfirmSelection(SelectedId);
            _propertyErrorActive = false;
            LastError = null;
            _list.SetStatus(null);
            NotifySelection(old);
            return true;
        }

        /// <summary>集合已发生修改后尽力选择目标；失败时清除选择而非回滚已完成操作。</summary>
        private void FinishMutation(Guid? old, Guid? desired)
        {
            string error = null;
            if (!Properties.TryBind(desired, true))
            {
                error = Properties.LastError;
                Properties.Bind(null);
            }
            ReloadRows();
            if (error != null) Reject(error);
            var notice = new ObjectListChangedEventArgs(_collection.LastChange, SelectedId);
            NotifySelection(old);
            CollectionChanged?.Invoke(this, notice);
        }

        /// <summary>同步正式快照和版本；不使用未应用的属性输入。</summary>
        private void ReloadRows()
        {
            var rows = _collection.GetSnapshot().Select(item =>
            {
                _collection.TryGetVersion(item.Id, out var version);
                return new ObjectListRow(item, version);
            }).ToArray();
            _list.LoadRows(rows, SelectedId);
            _displayedRevision = _collection.Revision;
            _propertyErrorActive = false;
            LastError = null;
            _list.SetStatus(null);
            ViewRefreshed?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>当前列表是否仍对应集合修订号。</summary>
        private bool CheckRevision() => _displayedRevision == _collection.Revision ||
            Reject("对象集合已在外部修改，请先刷新列表。");

        /// <summary>检查选中对象是否存在。</summary>
        private bool RequireSelection() => SelectedId.HasValue ||
            Reject("请先选择对象。");

        /// <summary>会替换当前编辑会话的操作必须先处理草稿。</summary>
        private bool AllowReplacement(bool discard) => discard || !Properties.HasPendingEdits ||
            Reject("存在未应用属性，请先应用、取消或明确放弃草稿。");

        /// <summary>记录非阻塞拒绝原因，并区分属性与列表提示的归属。</summary>
        /// <param name="message">拒绝原因。</param>
        /// <param name="propertyError">是否来自当前属性绑定器的拒绝。</param>
        /// <returns>始终返回 false，表示请求未被接受。</returns>
        private bool Reject(string message, bool propertyError = false)
        {
            _propertyErrorActive = propertyError;
            LastError = message;
            _list.SetStatus(message);
            EditRejected?.Invoke(this, EventArgs.Empty);
            return false;
        }

        /// <summary>仅真实选择变化才通知宿主。</summary>
        private void NotifySelection(Guid? old)
        {
            if (old != SelectedId) SelectionChanged?.Invoke(this, new ObjectListSelectionEventArgs(SelectedId));
        }

        /// <summary>发布一次正式集合操作记录。</summary>
        private void PublishChange() =>
            CollectionChanged?.Invoke(this, new ObjectListChangedEventArgs(_collection.LastChange, SelectedId));

        /// <summary>禁止使用已释放协调器。</summary>
        private void EnsureAlive()
        {
            if (_disposed) throw new ObjectDisposedException(nameof(ObjectListCoordinator));
        }

        #endregion
    }
}
