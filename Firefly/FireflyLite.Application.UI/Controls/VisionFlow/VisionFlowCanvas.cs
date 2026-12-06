using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;
using FireflyLite.Vision.Workflow;

namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    /// <summary>
    /// 自绘视觉流程画布，负责节点命中、临时拖动、视口变换及执行线显示。
    /// 所有正式节点及连接修改通过 WorkflowEditor 提交，不实现视觉算法。
    /// </summary>
    public sealed partial class VisionFlowCanvas : Control
    {
        #region 字段与属性

        /// <summary>节点在逻辑画布中的固定宽度。</summary>
        private const float NodeWidth = 172f;

        /// <summary>节点在逻辑画布中的固定高度。</summary>
        private const float NodeHeight = 56f;

        /// <summary>当前编辑的流程文档，仅在 UI 线程读取和修改。</summary>
        private VisionWorkflow workflow;

        /// <summary>用于核对拖入类型是否已注册的注册器。</summary>
        private OperatorRegistry registry;

        /// <summary>统一编辑服务，负责正式数据变更。</summary>
        private WorkflowEditor editor;

        /// <summary>逻辑坐标到客户区像素的缩放倍率。</summary>
        private float zoom = 1f;

        /// <summary>逻辑原点在客户区的位置。</summary>
        private PointF offset = new PointF(24f, 24f);

        /// <summary>选中的稳定节点 ID；Guid.Empty 表示没有选中节点。</summary>
        private Guid selectedId;

        /// <summary>正在预览拖动的节点 ID。</summary>
        private Guid movingId;

        /// <summary>本次鼠标按下时的客户区位置，用于计算平移增量。</summary>
        private Point mouseStart;

        /// <summary>本次节点拖动开始时的逻辑坐标。</summary>
        private PointF nodeStart;

        /// <summary>本次拖动的临时逻辑位置，不写入流程文档。</summary>
        private PointF movePreview;

        /// <summary>本次中键平移开始时的视口偏移。</summary>
        private PointF panStart;

        /// <summary>是否处于中键平移手势。</summary>
        private bool panning;

        /// <summary>待连接的执行来源节点；非空时点击目标节点完成连接。</summary>
        private Guid connectionSource;

        /// <summary>当前选中的节点 ID。</summary>
        public Guid SelectedNodeId { get { return selectedId; } }

        /// <summary>当前画布缩放倍率。</summary>
        public float Zoom { get { return zoom; } }

        /// <summary>正式文档发生修改后通知宿主刷新属性及状态。</summary>
        public event EventHandler WorkflowChanged;

        /// <summary>当前选中节点发生变化时通知宿主。</summary>
        public event EventHandler SelectionChanged;

        /// <summary>双击实际节点时通知宿主打开参数配置，不处理空白区域双击。</summary>
        public event EventHandler NodeEditRequested;

        /// <summary>交互提示或校验错误的显示通知；画布不自行弹窗。</summary>
        public event EventHandler<VisionCanvasMessageEventArgs> MessageChanged;

        #endregion

        #region 构造函数

        /// <summary>创建支持双缓冲及键盘焦点的深色画布。</summary>
        public VisionFlowCanvas()
        {
            // 1、双缓冲防止节点移动时闪烁，ResizeRedraw 保证窗口缩放后重绘。
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint |
                ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw |
                ControlStyles.Selectable, true);
            // 2、静态外观由设计器维护；动态节点及连线仍使用 GDI+ 绘制。
            InitializeComponent();
            Font = FireflyTheme.UiFont;
        }

        #endregion

        #region 公共方法

        /// <summary>绑定已经通过编辑态检查的流程与注册器，并重置交互状态。</summary>
        /// <param name="document">待编辑流程。</param>
        /// <param name="definitions">当前工程注册器。</param>
        /// <exception cref="ArgumentNullException">文档或注册器为空。</exception>
        /// <exception cref="InvalidOperationException">流程结构不合法。</exception>
        public void BindWorkflow(VisionWorkflow document, OperatorRegistry definitions)
        {
            if (document == null) throw new ArgumentNullException(nameof(document));
            if (definitions == null) throw new ArgumentNullException(nameof(definitions));

            // 1、绑定前先检查完整结构，避免画布渲染时遇到悬空引用。
            var errors = new WorkflowValidator(definitions).Validate(document, false);
            if (errors.Count != 0)
            {
                throw new InvalidOperationException(string.Join(Environment.NewLine, errors));
            }

            // 2、取消旧手势并替换会话，不能将上一工程的选中 ID 带到新工程。
            CancelGesture();
            workflow = document;
            registry = definitions;
            editor = new WorkflowEditor(definitions);
            selectedId = Guid.Empty;
            zoom = 1f;
            offset = new PointF(24f, 24f);
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>开始连接模式，下一次左键点击其他节点时尝试建立执行关系。</summary>
        public void BeginConnection()
        {
            if (selectedId == Guid.Empty)
            {
                Report("请先选中执行来源节点。", true);
                return;
            }

            connectionSource = selectedId;
            Report("请选择执行目标节点，Esc 取消。", false);
            Invalidate();
        }

        /// <summary>删除选中节点；依赖校验失败时保留原文档。</summary>
        public void DeleteSelected()
        {
            if (editor == null || selectedId == Guid.Empty) return;

            CommitEdit(delegate
            {
                editor.RemoveNode(workflow, selectedId);
                SelectNode(Guid.Empty);
                connectionSource = Guid.Empty;
            });
        }

        /// <summary>复制选中节点到稍偏移的位置，不复制执行线和数据绑定。</summary>
        public void CopySelected()
        {
            if (editor == null || selectedId == Guid.Empty) return;

            CommitEdit(delegate
            {
                VisionOperatorNode source = workflow.Nodes.Single(n => n.Id == selectedId);
                VisionOperatorNode copy = editor.CopyNode(workflow, source.Id, source.X + 28, source.Y + 28);
                SelectNode(copy.Id);
            });
        }

        /// <summary>删除指定执行线；若存在数据依赖，编辑器会拒绝并保留原关系。</summary>
        /// <param name="source">来源节点 ID。</param>
        /// <param name="target">目标节点 ID。</param>
        public void Disconnect(Guid source, Guid target)
        {
            if (editor == null) return;
            CommitEdit(delegate { editor.Disconnect(workflow, source, target); });
        }

        /// <summary>复位视口，不改变节点的逻辑坐标。</summary>
        public void ResetViewport()
        {
            zoom = 1f;
            offset = new PointF(24f, 24f);
            Invalidate();
        }

        #endregion

        #region 绘制与交互

        /// <summary>先绘制执行线，再绘制节点，确保节点覆盖连接线端点。</summary>
        /// <param name="e">当前绘制上下文。</param>
        protected override void OnPaint(PaintEventArgs e)
        {
            base.OnPaint(e);
            Graphics graphics = e.Graphics;
            graphics.SmoothingMode = SmoothingMode.AntiAlias;

            // 1、统一按客户区坐标绘制背景，避免平移缩放时网格与节点脱节。
            DrawGrid(graphics);
            if (workflow == null) return;

            // 2、连接线使用与节点一致的临时位置，拖动中端点同步更新。
            using (Pen pen = new Pen(FireflyTheme.MutedText, 1.6f))
            using (AdjustableArrowCap arrow = new AdjustableArrowCap(4f, 5f))
            {
                pen.CustomEndCap = arrow;
                foreach (VisionExecutionConnection edge in workflow.ExecutionConnections)
                {
                    VisionOperatorNode source = workflow.Nodes.FirstOrDefault(n => n.Id == edge.SourceNodeId);
                    VisionOperatorNode target = workflow.Nodes.FirstOrDefault(n => n.Id == edge.TargetNodeId);
                    if (source == null || target == null) continue;
                    RectangleF a = GetBounds(source);
                    RectangleF b = GetBounds(target);
                    float middle = (a.Bottom + b.Top) / 2f;
                    graphics.DrawLines(pen, new[]
                    {
                        new PointF(a.Left + a.Width / 2f, a.Bottom),
                        new PointF(a.Left + a.Width / 2f, middle),
                        new PointF(b.Left + b.Width / 2f, middle),
                        new PointF(b.Left + b.Width / 2f, b.Top)
                    });
                }
            }

            // 3、最后绘制节点和选中状态，连线模式下单独突出来源节点。
            foreach (VisionOperatorNode node in workflow.Nodes)
            {
                DrawNode(graphics, node);
            }
        }

        /// <summary>接收专用拖放格式，并在进入画布时检查算子类型。</summary>
        /// <param name="drgevent">拖放事件数据。</param>
        protected override void OnDragEnter(DragEventArgs drgevent)
        {
            base.OnDragEnter(drgevent);
            SetDropEffect(drgevent);
        }

        /// <summary>拖动经过画布时持续刷新允许的拖放效果。</summary>
        /// <param name="drgevent">拖放事件数据。</param>
        protected override void OnDragOver(DragEventArgs drgevent)
        {
            base.OnDragOver(drgevent);
            SetDropEffect(drgevent);
        }

        /// <summary>释放拖放时仅创建一次节点，以逻辑坐标保存位置。</summary>
        /// <param name="drgevent">包含屏幕位置和算子类型的事件数据。</param>
        protected override void OnDragDrop(DragEventArgs drgevent)
        {
            base.OnDragDrop(drgevent);
            SetDropEffect(drgevent);
            if (drgevent.Effect != DragDropEffects.Copy) return;

            // 1、系统事件提供屏幕坐标，先转换为画布客户区，再逆变换为逻辑坐标。
            string typeId = (string)drgevent.Data.GetData(OperatorToolboxControl.DragFormat, false);
            PointF point = ToLogical(PointToClient(new Point(drgevent.X, drgevent.Y)));

            // 2、正式创建只发生在 Drop 中，工具箱和 DragOver 均不修改文档。
            CommitEdit(delegate
            {
                VisionOperatorNode node = editor.AddNode(workflow, typeId, point.X, point.Y);
                SelectNode(node.Id);
            });
            Focus();
        }

        /// <summary>启动节点选择、移动或中键平移；连接模式优先于普通拖动。</summary>
        /// <param name="e">鼠标位置和按键。</param>
        protected override void OnMouseDown(MouseEventArgs e)
        {
            base.OnMouseDown(e);
            Focus();
            mouseStart = e.Location;

            // 1、中键仅改变视口，不改变选中节点或流程。
            if (e.Button == MouseButtons.Middle)
            {
                panStart = offset;
                panning = true;
                Capture = true;
                return;
            }
            if (e.Button != MouseButtons.Left || workflow == null) return;

            // 2、反向查找节点，以最后绘制的节点优先处理重叠区域。
            VisionOperatorNode node = workflow.Nodes.LastOrDefault(n => GetBounds(n).Contains(e.Location));
            if (connectionSource != Guid.Empty)
            {
                if (node == null) return;
                Guid source = connectionSource;
                connectionSource = Guid.Empty;
                CommitEdit(delegate { editor.Connect(workflow, source, node.Id); });
                Invalidate();
                return;
            }

            // 3、记录初始位置，拖动过程只更新预览坐标。
            SelectNode(node == null ? Guid.Empty : node.Id);
            if (node == null) return;
            movingId = node.Id;
            nodeStart = new PointF((float)node.X, (float)node.Y);
            movePreview = nodeStart;
            Capture = true;
        }

        /// <summary>
        /// 处理节点双击。连接模式不打开编辑窗，普通双击取消临时移动后发出编辑请求。
        /// </summary>
        /// <param name="e">双击位置与鼠标按键。</param>
        protected override void OnMouseDoubleClick(MouseEventArgs e)
        {
            base.OnMouseDoubleClick(e);
            if (e.Button != MouseButtons.Left || workflow == null || connectionSource != Guid.Empty || panning)
            {
                return;
            }

            // 1、按绘制顺序命中实际节点，禁止在空白区域编辑先前选中的节点。
            VisionOperatorNode node = workflow.Nodes.LastOrDefault(n => GetBounds(n).Contains(e.Location));
            if (node == null)
            {
                return;
            }

            // 2、取消第二次按下产生的临时移动，再交给宿主处理参数窗。
            CancelGesture();
            SelectNode(node.Id);
            NodeEditRequested?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>更新平移或临时节点位置，不调用文档编辑服务。</summary>
        /// <param name="e">当前鼠标坐标。</param>
        protected override void OnMouseMove(MouseEventArgs e)
        {
            base.OnMouseMove(e);
            if (panning)
            {
                offset = new PointF(panStart.X + e.X - mouseStart.X, panStart.Y + e.Y - mouseStart.Y);
                Invalidate();
            }
            else if (movingId != Guid.Empty)
            {
                movePreview = new PointF(nodeStart.X + (e.X - mouseStart.X) / zoom,
                    nodeStart.Y + (e.Y - mouseStart.Y) / zoom);
                Invalidate();
            }
        }

        /// <summary>结束手势，移动节点时仅提交一次最终逻辑位置。</summary>
        /// <param name="e">鼠标释放事件。</param>
        protected override void OnMouseUp(MouseEventArgs e)
        {
            base.OnMouseUp(e);
            if (panning && e.Button == MouseButtons.Middle)
            {
                panning = false;
                Capture = false;
            }
            else if (movingId != Guid.Empty && e.Button == MouseButtons.Left)
            {
                Guid id = movingId;
                PointF final = new PointF(nodeStart.X + (e.X - mouseStart.X) / zoom,
                    nodeStart.Y + (e.Y - mouseStart.Y) / zoom);
                movingId = Guid.Empty;
                Capture = false;

                // 点击而没有实际移动时，不产生无意义的文档变更通知。
                if (final != nodeStart)
                {
                    CommitEdit(delegate { editor.MoveNode(workflow, id, final.X, final.Y); });
                }
                Invalidate();
            }
        }

        /// <summary>捕获意外丢失时清除临时移动，避免未完成的手势污染文档。</summary>
        /// <param name="e">捕获状态变化事件。</param>
        protected override void OnMouseCaptureChanged(EventArgs e)
        {
            base.OnMouseCaptureChanged(e);
            if (!Capture)
            {
                movingId = Guid.Empty;
                panning = false;
                Invalidate();
            }
        }

        /// <summary>以鼠标位置为锚点缩放画布，限制倍率为 0.4 至 2.5。</summary>
        /// <param name="e">滚轮位置和增量。</param>
        protected override void OnMouseWheel(MouseEventArgs e)
        {
            base.OnMouseWheel(e);
            if (movingId != Guid.Empty || panning) return;
            PointF anchor = ToLogical(e.Location);
            float next = Math.Max(0.4f, Math.Min(2.5f, zoom * (float)Math.Pow(1.15, e.Delta / 120.0)));
            zoom = next;

            // 缩放前后锚点保持同一客户区位置，不让目标节点随滚轮跳动。
            offset = new PointF(e.X - anchor.X * zoom, e.Y - anchor.Y * zoom);
            Invalidate();
        }

        /// <summary>将 Delete 和 Escape 作为画布输入键，防止被宿主截获。</summary>
        /// <param name="keyData">组合按键。</param>
        /// <returns>画布是否需要处理该输入键。</returns>
        protected override bool IsInputKey(Keys keyData)
        {
            Keys key = keyData & Keys.KeyCode;
            return key == Keys.Delete || key == Keys.Escape || base.IsInputKey(keyData);
        }

        /// <summary>处理删除和取消操作；取消不会提交临时节点坐标。</summary>
        /// <param name="e">键盘事件数据。</param>
        protected override void OnKeyDown(KeyEventArgs e)
        {
            base.OnKeyDown(e);
            if (e.KeyCode == Keys.Escape)
            {
                CancelGesture();
                Report("已取消当前操作。", false);
                e.Handled = true;
            }
            else if (e.KeyCode == Keys.Delete && movingId == Guid.Empty && !panning)
            {
                DeleteSelected();
                e.Handled = true;
            }
        }

        #endregion

        #region 私有方法

        /// <summary>将客户区位置转换为与缩放和平移无关的逻辑坐标。</summary>
        /// <param name="point">客户区位置。</param>
        /// <returns>逻辑坐标。</returns>
        private PointF ToLogical(PointF point)
        {
            return new PointF((point.X - offset.X) / zoom, (point.Y - offset.Y) / zoom);
        }

        /// <summary>取得节点当前的客户区矩形，拖动节点优先使用临时位置。</summary>
        /// <param name="node">待绘制或命中的节点。</param>
        /// <returns>客户区矩形。</returns>
        private RectangleF GetBounds(VisionOperatorNode node)
        {
            PointF position = node.Id == movingId ? movePreview : new PointF((float)node.X, (float)node.Y);
            return new RectangleF(position.X * zoom + offset.X, position.Y * zoom + offset.Y,
                NodeWidth * zoom, NodeHeight * zoom);
        }

        /// <summary>绘制随视口移动的逻辑网格，绘制范围仅限可见客户区。</summary>
        /// <param name="graphics">绘图对象，由系统管理。</param>
        private void DrawGrid(Graphics graphics)
        {
            float step = 24f * zoom;
            using (Pen pen = new Pen(FireflyTheme.Border, 0.6f))
            {
                for (float x = offset.X % step; x < ClientSize.Width; x += step)
                    graphics.DrawLine(pen, x, 0f, x, ClientSize.Height);
                for (float y = offset.Y % step; y < ClientSize.Height; y += step)
                    graphics.DrawLine(pen, 0f, y, ClientSize.Width, y);
            }
        }

        /// <summary>绘制节点标题、类型键、启用状态和执行连接端点。</summary>
        /// <param name="graphics">绘图对象。</param>
        /// <param name="node">节点实例。</param>
        private void DrawNode(Graphics graphics, VisionOperatorNode node)
        {
            RectangleF bounds = GetBounds(node);
            if (!bounds.IntersectsWith(ClientRectangle)) return;

            Color fill = node.Id == selectedId ? FireflyTheme.SelectionBack : FireflyTheme.GridHeaderBack;
            if (!node.IsEnabled) fill = FireflyTheme.ContentBack;
            Color border = node.Id == connectionSource ? Color.Gold : FireflyTheme.Border;

            // 每次绘制临时创建的 GDI 资源均在本次调用中释放，不释放共享主题字体。
            using (Brush brush = new SolidBrush(fill))
            using (Pen pen = new Pen(border, node.Id == connectionSource ? 2f : 1f))
            using (Brush text = new SolidBrush(ForeColor))
            using (StringFormat format = new StringFormat { Trimming = StringTrimming.EllipsisCharacter, FormatFlags = StringFormatFlags.NoWrap })
            {
                graphics.FillRectangle(brush, bounds);
                graphics.DrawRectangle(pen, bounds.X, bounds.Y, bounds.Width, bounds.Height);
                RectangleF title = new RectangleF(bounds.X + 6f, bounds.Y + 4f, Math.Max(1f, bounds.Width - 12f), bounds.Height / 2f);
                RectangleF type = new RectangleF(title.X, bounds.Y + bounds.Height / 2f, title.Width, Math.Max(1f, bounds.Height / 2f - 2f));
                graphics.DrawString(node.Name ?? node.OperatorTypeId, Font, text, title, format);
                graphics.DrawString(node.IsEnabled ? node.OperatorTypeId : "已禁用", Font, text, type, format);
                graphics.FillEllipse(text, bounds.X + bounds.Width / 2f - 3f, bounds.Top - 3f, 6f, 6f);
                graphics.FillEllipse(text, bounds.X + bounds.Width / 2f - 3f, bounds.Bottom - 3f, 6f, 6f);
            }
        }

        /// <summary>仅接受已经注册的专用算子类型，不接受任意文本拖放。</summary>
        /// <param name="e">拖放事件。</param>
        private void SetDropEffect(DragEventArgs e)
        {
            e.Effect = DragDropEffects.None;
            if (registry == null || e.Data == null ||
                !e.Data.GetDataPresent(OperatorToolboxControl.DragFormat, false) ||
                (e.AllowedEffect & DragDropEffects.Copy) == 0) return;
            string typeId = e.Data.GetData(OperatorToolboxControl.DragFormat, false) as string;
            OperatorDefinition definition;
            if (registry.TryGet(typeId, out definition))
            {
                e.Effect = DragDropEffects.Copy;
            }
        }

        /// <summary>修改选中 ID，并通知宿主刷新当前节点详情。</summary>
        /// <param name="id">新选中节点 ID。</param>
        private void SelectNode(Guid id)
        {
            if (selectedId == id) return;
            selectedId = id;
            Invalidate();
            SelectionChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>取消未完成的节点移动、平移及执行连接选择。</summary>
        private void CancelGesture()
        {
            movingId = Guid.Empty;
            panning = false;
            connectionSource = Guid.Empty;
            Capture = false;
            Invalidate();
        }

        /// <summary>调用统一编辑服务，转换可预期的校验错误，成功后通知文档变更。</summary>
        /// <param name="action">单次 UI 编辑操作。</param>
        private void CommitEdit(Action action)
        {
            // 1、底层服务负责事务校验与回滚；失败时不发送成功的文档通知。
            try
            {
                action();
            }
            catch (ArgumentException ex)
            {
                Report(ex.Message, true);
                Invalidate();
                return;
            }
            catch (InvalidOperationException ex)
            {
                Report(ex.Message, true);
                Invalidate();
                return;
            }

            // 2、成功后重新绘制并通知宿主，属性面板与保存状态由宿主刷新。
            Invalidate();
            WorkflowChanged?.Invoke(this, EventArgs.Empty);
            Report("流程已修改。", false);
        }

        /// <summary>向宿主报告交互状态或校验错误。</summary>
        /// <param name="message">说明文字。</param>
        /// <param name="isError">是否为错误。</param>
        private void Report(string message, bool isError)
        {
            MessageChanged?.Invoke(this, new VisionCanvasMessageEventArgs(message, isError));
        }

        #endregion
    }

    /// <summary>画布交互消息，用于宿主状态栏显示，不依赖弹窗。</summary>
    public sealed class VisionCanvasMessageEventArgs : EventArgs
    {
        #region 字段与属性

        /// <summary>消息内容。</summary>
        public string Message { get; }

        /// <summary>是否为校验或交互错误。</summary>
        public bool IsError { get; }

        #endregion

        #region 构造函数

        /// <summary>创建画布消息。</summary>
        /// <param name="message">消息内容。</param>
        /// <param name="isError">错误标记。</param>
        public VisionCanvasMessageEventArgs(string message, bool isError)
        {
            Message = message;
            IsError = isError;
        }

        #endregion
    }
}
