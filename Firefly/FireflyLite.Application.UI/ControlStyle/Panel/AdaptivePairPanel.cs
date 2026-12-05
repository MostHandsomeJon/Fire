using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 两组控件的自适应排布：宽度够时左右排，不够时上下排。
    /// 判断依据是本面板自己的实际宽度与「第一组首选宽度 + 间距 + 第二组所需宽度」的比较，不依赖分辨率或某个固定窗口宽度。
    /// 切换只改两组控件在本面板里的单元格位置，不重建控件、不改父级，
    /// 所以输入值、选中状态和键盘焦点都不受影响，也不会触发任何变化事件。
    /// 使用时把两组控件作为子控件放进来，再设置 <see cref="FirstControl"/> 和 <see cref="SecondControl"/>。
    /// </summary>
    public class AdaptivePairPanel : TableLayoutPanel
    {
        /// <summary>
        /// 左右排时在前（上下排时在上）的那一组。
        /// </summary>
        private Control _first;

        /// <summary>
        /// 左右排时在后（上下排时在下）的那一组。
        /// </summary>
        private Control _second;

        /// <summary>
        /// 两组之间的间距，96 DPI 下的像素。
        /// </summary>
        private int _gap = 12;

        /// <summary>
        /// 第二组左右排时需要的宽度，96 DPI 下的像素。为 0 时取第二组的首选宽度。
        /// </summary>
        private int _secondMinWidth;

        /// <summary>
        /// 当前是否左右排。尚未排布过时为 null。
        /// </summary>
        private bool? _sideBySide;

        /// <summary>
        /// 正在切换排布。切换会触发尺寸变化，用它挡住重入。
        /// </summary>
        private bool _arranging;

        /// <summary>
        /// 第一组：左右排时在左，上下排时在上。必须是本面板的子控件。
        /// </summary>
        [Category("自适应排布")]
        [DefaultValue(null)]
        public Control FirstControl
        {
            get
            {
                return _first;
            }
            set
            {
                _first = value;
                Rearrange();
            }
        }

        /// <summary>
        /// 第二组：左右排时在右，上下排时在下。必须是本面板的子控件。
        /// </summary>
        [Category("自适应排布")]
        [DefaultValue(null)]
        public Control SecondControl
        {
            get
            {
                return _second;
            }
            set
            {
                _second = value;
                Rearrange();
            }
        }

        /// <summary>
        /// 左右排时两组之间的间距，96 DPI 下的像素，实际使用时按当前 DPI 换算。
        /// </summary>
        [Category("自适应排布")]
        [DefaultValue(12)]
        public int Gap
        {
            get
            {
                return _gap;
            }
            set
            {
                _gap = Math.Max(0, value);
                Rearrange();
            }
        }

        /// <summary>
        /// 第二组左右排时需要的宽度，96 DPI 下的像素。按「标签列 + 能完整显示数值的输入框」估算，保证输入框不被挤得看不全。为 0 时取第二组的首选宽度。
        /// </summary>
        [Category("自适应排布")]
        [DefaultValue(0)]
        public int SecondMinWidth
        {
            get
            {
                return _secondMinWidth;
            }
            set
            {
                _secondMinWidth = Math.Max(0, value);
                Rearrange();
            }
        }

        /// <summary>
        /// 当前是否左右排。尚未排布过时按左右排处理。
        /// </summary>
        [Browsable(false)]
        public bool IsSideBySide
        {
            get
            {
                return _sideBySide ?? true;
            }
        }

        /// <summary>
        /// 左右排所需的宽度：第一组 + 间距 + 第二组。
        /// </summary>
        [Browsable(false)]
        public int RequiredSideBySideWidth
        {
            get
            {
                if (_first == null || _second == null)
                {
                    return 0;
                }

                int first = _first.GetPreferredSize(Size.Empty).Width + _first.Margin.Horizontal;
                // 第二组里有输入框，首选宽度往往比实际够用的宽度大得多；设置了 SecondMinWidth 就以它为准，否则取首选宽度。
                int second = _secondMinWidth > 0
                    ? ToDeviceUnits(_secondMinWidth)
                    : _second.GetPreferredSize(Size.Empty).Width + _second.Margin.Horizontal;
                return first + ToDeviceUnits(_gap) + second;
            }
        }

        /// <summary>
        /// 尺寸变化（拖宽、拖窄、父级出现滚动条）后重新判断。
        /// </summary>
        protected override void OnClientSizeChanged(EventArgs e)
        {
            base.OnClientSizeChanged(e);
            Rearrange();
        }

        /// <summary>
        /// 字体变化会改变两组的首选宽度，需要重新判断。
        /// </summary>
        protected override void OnFontChanged(EventArgs e)
        {
            base.OnFontChanged(e);
            Rearrange();
        }

        /// <summary>
        /// 句柄创建后，尺寸和字体已经确定，再判断一次。
        /// </summary>
        protected override void OnHandleCreated(EventArgs e)
        {
            base.OnHandleCreated(e);
            Rearrange();
        }

        /// <summary>
        /// 按 96 DPI 的像素数换算成当前 DPI 下的像素数。
        /// </summary>
        private int ToDeviceUnits(int logicalPixels)
        {
            return logicalPixels * DeviceDpi / 96;
        }

        /// <summary>
        /// 是否处在设计器里。设计器里不改单元格位置，避免把运行时的排布写进设计文件。
        /// </summary>
        private bool InDesigner()
        {
            return DesignMode || System.ComponentModel.LicenseManager.UsageMode == LicenseUsageMode.Designtime;
        }

        /// <summary>
        /// 按当前宽度判断左右排还是上下排，只有结果变化时才真正调整。
        /// </summary>
        private void Rearrange()
        {
            // 1、两组没配好、正在切换、在设计器里、或还没有宽度时不处理。
            if (_arranging || _first == null || _second == null || InDesigner())
            {
                return;
            }

            if (_first.Parent != this || _second.Parent != this || ClientSize.Width <= 0)
            {
                return;
            }

            // 2、宽度够容纳两组并排就左右排，否则上下排。
            bool wide = ClientSize.Width >= RequiredSideBySideWidth;
            if (_sideBySide.HasValue && _sideBySide.Value == wide)
            {
                return;
            }

            Apply(wide);
        }

        /// <summary>
        /// 切换排布。两组控件始终是同一批实例，只改它们的行列和行列样式。
        /// </summary>
        private void Apply(bool wide)
        {
            _arranging = true;
            SuspendLayout();
            try
            {
                // 1、先放大成 2×2，保证两组控件无论怎么摆都有位置。
                ColumnCount = 2;
                RowCount = 2;

                // 2、摆位置：左右排放同一行，上下排放同一列。
                SetCellPosition(_first, new TableLayoutPanelCellPosition(0, 0));
                SetCellPosition(_second, wide ? new TableLayoutPanelCellPosition(1, 0) : new TableLayoutPanelCellPosition(0, 1));

                // 3、收回行列数并重设行列样式。左右排时第一组按内容占位、第二组拿剩余宽度。
                ColumnStyles.Clear();
                RowStyles.Clear();
                if (wide)
                {
                    ColumnCount = 2;
                    RowCount = 1;
                    ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
                    ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                    RowStyles.Add(new RowStyle(SizeType.AutoSize));
                }
                else
                {
                    ColumnCount = 1;
                    RowCount = 2;
                    ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100F));
                    RowStyles.Add(new RowStyle(SizeType.AutoSize));
                    RowStyles.Add(new RowStyle(SizeType.AutoSize));
                }

                _sideBySide = wide;
            }
            finally
            {
                ResumeLayout(true);
                _arranging = false;
            }
        }
    }
}
