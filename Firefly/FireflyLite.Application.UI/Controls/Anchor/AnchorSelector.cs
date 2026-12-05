using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 九宫格定位点。三行三列各放一格，只负责选出 <see cref="AnchorPoint"/>，不移动对象。
    /// 第 0 行是上边，第 2 行是下边，从左到右。枚举值等于「行 × 3 + 列」，与 <see cref="AnchorPoint"/> 的声明顺序一致。
    /// 切换定位点后，位置读数如何重算由属性组的 Presenter 处理，本控件不改对象坐标。
    /// </summary>
    [DefaultEvent("AnchorChanged")]
    [DefaultProperty("SelectedAnchor")]
    [ToolboxItem(true)]
    public partial class AnchorSelector : UserControl
    {
        /// <summary>
        /// 选中格的底色。与设计器里左下格的高亮蓝相同，避免设计页和运行时各画一套颜色。
        /// </summary>
        private static readonly Color SelectedFill = Color.FromArgb(36, 110, 150);

        /// <summary>
        /// 未选中格的底色，深于控件外框，用来把九格从背景里分开。
        /// </summary>
        private static readonly Color IdleFill = Color.FromArgb(34, 35, 55);

        /// <summary>
        /// 鼠标停在未选中格上时的底色。
        /// </summary>
        private static readonly Color HoverFill = Color.FromArgb(48, 52, 78);

        /// <summary>
        /// 选中格中心的圆点。用白色，比未选中的灰点更大。
        /// </summary>
        private static readonly Color SelectedDot = Color.White;

        /// <summary>
        /// 未选中格中心的圆点。灰一点，只标出格子中心，不抢选中格。
        /// </summary>
        private static readonly Color IdleDot = Color.FromArgb(170, 178, 198);

        /// <summary>
        /// 九格按枚举顺序排好。下标 0 是左上，下标 6 是左下。
        /// </summary>
        private readonly Panel[] _cells;

        /// <summary>
        /// 鼠标悬停的格子下标。-1 表示没有悬停。
        /// </summary>
        private int _hoverIndex = -1;

        /// <summary>
        /// 格子上的提示。按住引用，避免被回收后提示消失。
        /// </summary>
        private ToolTip _cellTips;

        /// <summary>
        /// 创建九宫格。格子和圆点由设计器生成，这里只补上枚举标记并刷一次选中态。
        /// </summary>
        public AnchorSelector()
        {
            // 1、设计器已经把九格和圆点摆好，这里只接上交互。
            InitializeComponent();

            // 2、按 AnchorPoint 的数值排数组：0 左上，2 右上，6 左下，8 右下。下标可以直接转成枚举。
            _cells = new[]
            {
                _topLeft, _topCenter, _topRight,
                _middleLeft, _middleCenter, _middleRight,
                _bottomLeft, _bottomCenter, _bottomRight
            };

            // 3、给每一格记下定位点，并接上悬停和提示。圆点没有标记，进入圆点时也算进入这一格。
            _cellTips = new ToolTip();
            for (int i = 0; i < _cells.Length; i++)
            {
                _cells[i].Tag = (AnchorPoint)i;
                _cells[i].MouseEnter += OnCellMouseEnter;
                _cells[i].MouseLeave += OnCellMouseLeave;
                string caption = AnchorPoints.GetCaption((AnchorPoint)i);
                _cellTips.SetToolTip(_cells[i], caption);
                foreach (Control child in _cells[i].Controls)
                {
                    child.MouseEnter += OnCellMouseEnter;
                    _cellTips.SetToolTip(child, caption);
                }
            }

            // 4、按默认左下刷一次颜色和圆点大小，设计器里的初始外观与运行时一致。
            ApplySelection();
        }

        /// <summary>
        /// 当前定位点。默认左下，对应标刻里常见的基准角。
        /// </summary>
        private AnchorPoint _anchor = AnchorPoint.BottomLeft;

        /// <summary>
        /// 当前定位点。赋值相同则不刷新、不发事件。
        /// </summary>
        [Category("数据")]
        [DefaultValue(AnchorPoint.BottomLeft)]
        public AnchorPoint SelectedAnchor
        {
            get
            {
                // 1、返回九宫格当前选中的格子。默认是左下。
                return _anchor;
            }
            set
            {
                // 1、值没变就不再刷新，也不重复发事件。
                if (_anchor == value)
                {
                    return;
                }

                // 2、先记下新定位点，再改九格的底色和圆点。
                _anchor = value;
                ApplySelection();

                // 3、通知外面：定位点已换。对象坐标由 Presenter 重算，这里只发出事件。
                if (AnchorChanged != null)
                {
                    AnchorChanged(this, EventArgs.Empty);
                }
            }
        }

        /// <summary>
        /// 用户点选或用方向键改了定位点。代码设置相同值时不触发。
        /// </summary>
        [Category("行为")]
        public event EventHandler AnchorChanged;

        /// <summary>
        /// 用户每次选点都会发出，即使点的是已选中的那一格。调用方可据此重新同步坐标。
        /// </summary>
        [Category("行为")]
        public event EventHandler AnchorPicked;

        /// <summary>
        /// 是否高亮当前定位点。为 false 时九格都不高亮，但 <see cref="SelectedAnchor"/> 仍然保留。
        /// 用来表达「当前坐标已经不在所选点上」。
        /// </summary>
        private bool _showSelection = true;

        /// <summary>
        /// 是否高亮当前定位点。用户再次选点时会自动重新打开。
        /// </summary>
        [Category("外观")]
        [DefaultValue(true)]
        public bool ShowSelection
        {
            get
            {
                // 1、返回当前是否高亮。
                return _showSelection;
            }
            set
            {
                // 1、值没变就不刷新。
                if (_showSelection == value)
                {
                    return;
                }

                // 2、记下新值，再重画九格。
                _showSelection = value;
                ApplySelection();
            }
        }

        /// <summary>
        /// 统一的选点入口：点格子、点圆点、方向键都从这里走。
        /// </summary>
        private void PickAnchor(AnchorPoint anchor)
        {
            // 1、选点就表示要高亮，先把高亮打开。
            ShowSelection = true;

            // 2、写定位点。值没变时 SelectedAnchor 不发 AnchorChanged。
            SelectedAnchor = anchor;

            // 3、每次选点都发 AnchorPicked，让外面按当前坐标重新同步。
            if (AnchorPicked != null)
            {
                AnchorPicked(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 点某一格，或点格里的圆点。圆点自己没有标记，所以沿父级找到带定位点的那一格。
        /// </summary>
        private void OnCellClick(object sender, EventArgs e)
        {
            // 1、控件禁用时忽略点击，避免改掉当前定位点。
            if (!Enabled)
            {
                return;
            }

            // 2、点在圆点上时，圆点没有定位点标记，沿父级找到那一格。
            Control source = sender as Control;
            while (source != null && !(source.Tag is AnchorPoint))
            {
                source = source.Parent;
            }

            // 3、点在九格外面时没有可识别的格子，直接结束。
            if (source == null)
            {
                return;
            }

            // 4、把焦点留在九宫格上，方向键才能接着移动，而不是停在某一格里。
            Focus();

            // 5、走统一选点入口。点的是已选中格时，定位点不变，但仍会发 AnchorPicked。
            PickAnchor((AnchorPoint)source.Tag);
        }

        /// <summary>
        /// 方向键在九宫格内移动，不交给父级滚动。格子获得焦点时也能走到这里。
        /// </summary>
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            // 1、四个方向键留给九宫格，父级滚动条收不到这些键。
            if (keyData == Keys.Left || keyData == Keys.Right || keyData == Keys.Up || keyData == Keys.Down)
            {
                MoveSelection(keyData);
                return true;
            }

            // 2、其余按键仍交给基类，Tab 和空格不受影响。
            return base.ProcessCmdKey(ref msg, keyData);
        }

        /// <summary>
        /// 禁用时取消高亮，启用后再画回当前定位点。
        /// </summary>
        protected override void OnEnabledChanged(EventArgs e)
        {
            // 1、禁用或重新启用时先清掉悬停，避免禁用后还留着提亮的格子。
            _hoverIndex = -1;

            // 2、禁用时九格都不高亮，启用后再画回当前定位点。
            ApplySelection();

            // 3、再交给基类，让外部的 EnabledChanged 能收到。
            base.OnEnabledChanged(e);
        }

        /// <summary>
        /// 鼠标进入某一格，轻微提亮。圆点上的进入也算这一格。
        /// </summary>
        private void OnCellMouseEnter(object sender, EventArgs e)
        {
            // 1、停在圆点上时，圆点没有定位点标记，沿父级找到那一格。
            Control source = sender as Control;
            while (source != null && !(source.Tag is AnchorPoint))
            {
                source = source.Parent;
            }

            // 2、找不到格子就结束。
            if (source == null)
            {
                return;
            }

            // 3、记下悬停下标并刷新。未选中的这一格会提亮。
            _hoverIndex = (int)(AnchorPoint)source.Tag;
            ApplySelection();
        }

        /// <summary>
        /// 鼠标离开格子后取消悬停。移到格子里的圆点上时不算离开。
        /// </summary>
        private void OnCellMouseLeave(object sender, EventArgs e)
        {
            // 1、只处理格子本身。
            Panel cell = sender as Panel;

            // 2、鼠标还在格子里，例如移到圆点上，不算离开。
            if (cell != null && cell.ClientRectangle.Contains(cell.PointToClient(MousePosition)))
            {
                return;
            }

            // 3、真正离开后取消悬停，并刷回原来的底色。
            _hoverIndex = -1;
            ApplySelection();
        }

        /// <summary>
        /// 格子变大后把圆点放回正中。设计器排版和运行时拉大控件都会走到这里。
        /// </summary>
        private void OnCellResize(object sender, EventArgs e)
        {
            // 1、只处理格子本身。圆点还没放进去时不计算位置。
            Panel cell = sender as Panel;
            if (cell == null || cell.Controls.Count == 0)
            {
                return;
            }

            // 2、圆点是格子的第一个子控件。按当前宽高重新居中，格子被拉大后圆点仍在正中。
            Control dot = cell.Controls[0];
            dot.Left = Math.Max(0, (cell.ClientSize.Width - dot.Width) / 2);
            dot.Top = Math.Max(0, (cell.ClientSize.Height - dot.Height) / 2);
        }

        /// <summary>
        /// 方向键移动选中格。到边缘后停住，不绕到对面。
        /// 行号从枚举值整除 3 得到，0 是上边，2 是下边。
        /// </summary>
        private void MoveSelection(Keys key)
        {
            // 1、枚举值从左到右、从上到下。列是余数，行是整除，0 行在上边。
            int col = (int)_anchor % 3;
            int row = (int)_anchor / 3;

            // 2、一次只动一行或一列。到 0 或 2 就停住，不绕到对面。
            if (key == Keys.Left)
            {
                col = Math.Max(0, col - 1);
            }
            else if (key == Keys.Right)
            {
                col = Math.Min(2, col + 1);
            }
            else if (key == Keys.Up)
            {
                row = Math.Max(0, row - 1);
            }
            else if (key == Keys.Down)
            {
                row = Math.Min(2, row + 1);
            }

            // 3、行 × 3 + 列还原成定位点，走统一选点入口。
            PickAnchor((AnchorPoint)(row * 3 + col));
        }

        /// <summary>
        /// 按当前定位点刷新九格。选中格用高亮底色和 5 像素白点，其余格用底色和 3 像素灰点。
        /// 改完尺寸后立刻居中，避免等下一次 Resize 才把圆点摆正。
        /// </summary>
        private void ApplySelection()
        {
            // 1、构造函数还没把九格排好时直接返回。
            if (_cells == null)
            {
                return;
            }

            for (int i = 0; i < _cells.Length; i++)
            {
                // 2、禁用或取消高亮时没有任何选中格。启用且要求高亮时，只有当前定位点算选中。
                bool selected = false;
                if (Enabled && _showSelection)
                {
                    if ((AnchorPoint)i == _anchor)
                    {
                        selected = true;
                    }
                }

                // 3、鼠标停在未选中格上时提亮。选中格保持高亮，不再叠一层悬停色。
                bool hover = false;
                if (Enabled && !selected)
                {
                    if (_hoverIndex == i)
                    {
                        hover = true;
                    }
                }

                Panel cell = _cells[i];
                if (selected)
                {
                    cell.BackColor = SelectedFill;
                }
                else if (hover)
                {
                    cell.BackColor = HoverFill;
                }
                else
                {
                    cell.BackColor = IdleFill;
                }

                if (cell.Controls.Count == 0)
                {
                    continue;
                }

                // 4、选中格用 5 像素白点，其余格用 3 像素灰点，改完尺寸马上居中。
                Control dot = cell.Controls[0];
                int size = 3;
                Color dotColor = IdleDot;
                if (selected)
                {
                    size = 5;
                    dotColor = SelectedDot;
                }

                dot.BackColor = dotColor;
                dot.Size = new Size(size, size);
                dot.Left = Math.Max(0, (cell.ClientSize.Width - size) / 2);
                dot.Top = Math.Max(0, (cell.ClientSize.Height - size) / 2);
            }
        }
    }
}
