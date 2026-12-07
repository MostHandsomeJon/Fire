using System;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 把一个 <see cref="PointObject"/> 接到对象属性栏上。
    /// 绑定时：按点的能力组装面板（位置与尺寸、填充、投影），位置与尺寸面板里的尺寸固定 0 且不可编辑，
    /// 并把点的位置、填充、投影配置分别装入对应面板。
    /// 用户操作时：位置点「应用」后一次写回点；填充和投影在每次编辑后写回点（它们没有应用按钮）。
    /// 属性栏和各面板仍是各自独立的控件，这里只是把它们和点对象接起来，不含绘制和选择逻辑。
    /// </summary>
    public sealed class PointPropertiesBinder : IDisposable
    {
        private readonly ObjectPropertiesPanel _panel;
        private PointObject _point;
        private bool _disposed;

        /// <summary>
        /// 创建绑定器并接上属性栏里各面板的事件。
        /// </summary>
        public PointPropertiesBinder(ObjectPropertiesPanel panel)
        {
            if (panel == null)
            {
                throw new ArgumentNullException("panel");
            }

            _panel = panel;
            _panel.AcquireBinding(this);
            _panel.Disposed += OnPanelDisposed;
            _panel.PositionPanel.ApplyRequested += OnPositionApply;
            _panel.HatchPanel.SettingsChanged += OnHatchChanged;
            _panel.ProjectionPanel.SettingsChanged += OnProjectionChanged;
        }

        /// <summary>
        /// 当前绑定的点。没有绑定时为 null。
        /// </summary>
        public PointObject Point
        {
            get { return _point; }
        }

        /// <summary>
        /// 用户修改并写回了点（位置已应用，或填充 / 投影配置有变化）。
        /// </summary>
        public event EventHandler PointChanged;

        /// <summary>
        /// 绑定一个点。传 null 表示没有选中点：三个面板都隐藏。
        /// 切换时面板上未应用的位置草稿被丢弃。
        /// </summary>
        public void Bind(PointObject point)
        {
            if (_disposed) throw new ObjectDisposedException(nameof(PointPropertiesBinder));
            // 1、先清掉旧绑定，避免装入过程中的事件写到旧点上。
            _point = null;

            // 2、没有点：不显示任何面板，位置与尺寸回到破折号。
            if (point == null)
            {
                _panel.Profile = null;
                _panel.PositionPanel.HasSelection = false;
                return;
            }

            // 3、按点的能力组装面板；这一步让位置与尺寸面板知道点没有尺寸。
            _panel.Profile = ObjectPropertyProfiles.Point;

            // 4、位置装进面板。点没有尺寸、没有厚度，定位点对点没有意义，固定左下。
            _panel.PositionPanel.LoadValues(
                point.X, point.Y, point.Z,
                PointObject.Size, PointObject.Size, PointObject.Size,
                AnchorPoint.BottomLeft,
                false,   // 不保持比例（点不显示这一项）
                false,   // 不强制等宽高
                true,    // Z 坐标可编辑
                false);  // 没有 Z 向尺寸

            // 5、填充和投影配置各装进自己的面板。点没有背景来源，候选列表为空。
            _panel.HatchPanel.LoadSettings(point.Hatch, null);
            _panel.ProjectionPanel.LoadSettings(point.Projection);

            // 6、最后才记下当前点，装入过程不会被当成用户修改。
            _point = point;
        }

        /// <summary>
        /// 解除事件连接。
        /// </summary>
        public void Dispose()
        {
            if (_disposed)
            {
                return;
            }

            _disposed = true;
            _point = null;
            _panel.Disposed -= OnPanelDisposed;
            _panel.PositionPanel.ApplyRequested -= OnPositionApply;
            _panel.HatchPanel.SettingsChanged -= OnHatchChanged;
            _panel.ProjectionPanel.SettingsChanged -= OnProjectionChanged;
            _panel.ReleaseBinding(this);
        }

        /// <summary>面板销毁时释放事件连接。</summary>
        private void OnPanelDisposed(object sender, EventArgs e) => Dispose();

        /// <summary>
        /// 点了「应用」：把面板里的位置写入点，再告诉面板提交成功。
        /// 点拒绝这组位置（越界）时什么都不做，面板保持待提交，用户可以继续改或取消。
        /// </summary>
        private void OnPositionApply(object sender, EventArgs e)
        {
            if (_point == null)
            {
                return;
            }

            try
            {
                _point.SetPosition(_panel.PositionPanel.X, _panel.PositionPanel.Y, _panel.PositionPanel.Z);
            }
            catch (ArgumentOutOfRangeException)
            {
                return;
            }

            _panel.PositionPanel.AcceptChanges();
            RaisePointChanged();
        }

        /// <summary>
        /// 填充面板被用户编辑：输入合法时整体写回点。输入框里还有不合法的文字时先不写，等改对了再写。
        /// </summary>
        private void OnHatchChanged(object sender, EventArgs e)
        {
            if (_point == null || _panel.HatchPanel.HasInvalidInput)
            {
                return;
            }

            _point.ReplaceHatch(_panel.HatchPanel.BuildSettings());
            RaisePointChanged();
        }

        /// <summary>
        /// 投影面板被用户编辑：输入合法时整体写回点。
        /// </summary>
        private void OnProjectionChanged(object sender, EventArgs e)
        {
            if (_point == null || _panel.ProjectionPanel.HasInvalidInput)
            {
                return;
            }

            _point.ReplaceProjection(_panel.ProjectionPanel.BuildSettings());
            RaisePointChanged();
        }

        private void RaisePointChanged()
        {
            if (PointChanged != null)
            {
                PointChanged(this, EventArgs.Empty);
            }
        }
    }
}
