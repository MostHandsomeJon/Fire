using System;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>把参考画布接到已有对象列表协调器；不创建第二套编辑会话。</summary>
    public sealed class CanvasSelectionCoordinator : IDisposable
    {
        private readonly DrawingCanvasControl _canvas;
        private readonly ObjectListCoordinator _objects;
        private bool _disposed;
        /// <summary>同一委托用于注册和释放，避免错误解除其他连接。</summary>
        private readonly Func<bool> _draftActive;

        /// <summary>建立单一选择联动，加载当前正式快照。</summary>
        public CanvasSelectionCoordinator(DrawingCanvasControl canvas, ObjectListCoordinator objects)
        {
            _canvas = canvas ?? throw new ArgumentNullException(nameof(canvas));
            _objects = objects ?? throw new ArgumentNullException(nameof(objects));
            _draftActive=()=>_canvas.HasPendingCanvasEdit;
            _canvas.Acquire(this);
            try
            {
                // 先安装互斥保护，再读取正式快照；失败时释放已取得的连接。
                _objects.AttachCanvasDraftGuard(_draftActive);
                Reload();
            }
            catch
            {
                _objects.DetachCanvasDraftGuard(_draftActive);
                _canvas.Release(this);
                throw;
            }
            _canvas.SelectionRequested += OnRequested;
            _canvas.EditRequested += OnEditRequested;
            _canvas.CreateObjectRequested += OnCreateObject;
            _canvas.UndoRequested += OnUndo;
            _canvas.RedoRequested += OnRedo;
            _canvas.Disposed += OnDisposed;
            _objects.SelectionChanged += OnSelected;
            _objects.ViewRefreshed += OnRefreshed;
            _objects.Disposed += OnDisposed;
        }

        /// <summary>释放联动，不拥有或销毁两个宿主。</summary>
        public void Dispose()
        {
            if (_disposed) return;
            _disposed = true;
            _canvas.SelectionRequested -= OnRequested;
            _canvas.EditRequested -= OnEditRequested;
            _canvas.CreateObjectRequested -= OnCreateObject;
            _canvas.UndoRequested -= OnUndo;
            _canvas.RedoRequested -= OnRedo;
            if(!_canvas.IsDisposed)_canvas.SetHistoryAvailability(false,false);
            _canvas.Disposed -= OnDisposed;
            _objects.SelectionChanged -= OnSelected;
            _objects.ViewRefreshed -= OnRefreshed;
            _objects.Disposed -= OnDisposed;
            _objects.DetachCanvasDraftGuard(_draftActive);
            _canvas.Release(this);
        }

        private void OnRequested(object sender, ObjectListSelectionEventArgs e)
        {
            _objects.TrySelect(e.ObjectId);
            _canvas.ConfirmSelection(_objects.SelectedId);
        }

        private void OnEditRequested(object sender,CanvasEditRequest request) =>
            request.Accepted=_objects.TryApplyCanvasEdit(request);

        /// <summary>通过原对象协调器创建默认普通对象，保留草稿保护及撤销。</summary>
        private void OnCreateObject(FireflyLite.Model.Objects.GeometryObjectType type)
        {
            if (!_canvas.HasPendingCanvasEdit) _objects.TryAdd(type);
        }

        private void OnUndo(object sender,EventArgs e)
        { if(!_canvas.HasPendingCanvasEdit)_objects.TryUndo(); }
        private void OnRedo(object sender,EventArgs e)
        { if(!_canvas.HasPendingCanvasEdit)_objects.TryRedo(); }

        private void OnSelected(object sender, ObjectListSelectionEventArgs e) =>
            _canvas.ConfirmSelection(e.ObjectId);

        private void OnRefreshed(object sender, EventArgs e) => Reload();
        private void OnDisposed(object sender, EventArgs e) => Dispose();

        private void Reload()
        {
            _canvas.LoadScene(_objects.CaptureCanvasScene(),_objects.SelectedId);
            _canvas.SetHistoryAvailability(_objects.CanUndo,_objects.CanRedo);
        }
    }
}
