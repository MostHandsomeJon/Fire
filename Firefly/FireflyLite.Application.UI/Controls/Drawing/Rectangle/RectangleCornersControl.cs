using System;
using System.ComponentModel;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 矩形圆角面板。编辑矩形四个角的圆角程度（百分比，0 到 100）。
    /// 四个输入框按角的位置排列，中间的示意图实时显示当前圆角。
    /// 勾选「全部边角圆形」后，改动任一个角，其余三个角增加相同的量（超出 0 到 100 时夹到边界）。
    /// 修改后必须点「应用」才会发出 <see cref="ApplyRequested"/>，面板本身不改矩形。
    /// 程序写入（<see cref="SetCorners"/>）不触发任何事件。
    /// </summary>
    [DefaultEvent("ApplyRequested")]
    public partial class RectangleCornersControl : UserControl
    {
        /// <summary>
        /// 四个输入框，顺序固定为：左上、右上、左下、右下。
        /// </summary>
        private readonly DarkNumericUpDown[] corners;

        /// <summary>
        /// 每个输入框上一次接受的值，用来算用户这次改了多少。
        /// </summary>
        private readonly decimal[] previous = new decimal[4];

        /// <summary>
        /// 正在由代码批量写入。这段时间内输入框的变化不当成用户编辑。
        /// </summary>
        private bool updating;

        /// <summary>
        /// 联动的基准：用户开始改某个角之前，四个角各自的值。
        /// 联动结果总是「基准 + 这个角相对基准的改动量」，不按每次按键累加，
        /// 这样中途被夹到 0 或 100 的值，退格后还能回到原来的位置。
        /// </summary>
        private readonly decimal[] linkBase = new decimal[4];

        /// <summary>
        /// 当前联动基准对应的编辑来源，-1 表示还没有开始编辑。
        /// </summary>
        private int linkSource = -1;

        /// <summary>
        /// 创建面板。控件由设计器生成，这里补齐范围、联动和事件。
        /// </summary>
        public RectangleCornersControl()
        {
            // 1、设计器已经摆好全部控件。
            InitializeComponent();
            corners = new[] { topLeft, topRight, bottomLeft, bottomRight };

            // 2、范围固定 0 到 100，步进 1。
            foreach (DarkNumericUpDown corner in corners)
            {
                corner.Minimum = 0m;
                corner.Maximum = 100m;
                corner.Increment = 1m;
                corner.ValueChanged += CornerChanged;
                corner.ValidityChanged += OnValidityChanged;
                corner.Enter += CornerEntered;
            }

            // 3、应用按钮。
            apply.Click += ApplyClicked;
            RefreshPreview();
        }

        /// <summary>连续属性区紧凑显示已初始化；不影响圆角输入基线。</summary>
        private bool _compactLayout;

        /// <summary>压缩圆角编辑器间距，保留四角对应位置、实时示意图和联动控件。</summary>
        public void UseCompactLayout()
        {
            if(_compactLayout||IsDisposed||Disposing)return;
            _compactLayout=true;
            layout.SuspendLayout();
            try
            {
                // 1、保留示意图 72×72 和四个原数值控件，减少行间距而非缩小预览。
                layout.Padding=new Padding(6,4,6,4);
                title.Margin=new Padding(3,1,3,1);
                foreach(var corner in corners)
                {
                    corner.Margin=new Padding(3,1,3,1);
                    corner.Height=28;
                }
                preview.Margin=new Padding(3,2,3,2);
                linkCorners.Margin=new Padding(3,2,3,2);
                apply.Margin=new Padding(3,2,3,2);
                status.Margin=new Padding(3,2,3,2);
                // 2、保留错误说明空间及原生滚动，禁止将校验反馈截在操作区之外。
                Height=242;
            }
            finally{layout.ResumeLayout(true);}
        }

        /// <summary>
        /// 用户点了「应用」，且四个输入框的文字都合法。参数里是四个角的圆角程度。
        /// </summary>
        [Category("行为")]
        [Description("用户点了应用时触发。")]
        public event EventHandler<RectangleCornersEventArgs> ApplyRequested;

        /// <summary>
        /// 是否勾选了「全部边角圆形」。
        /// </summary>
        [Category("行为")]
        [DefaultValue(false)]
        [Description("勾选后，改动任一个角，其余三个角增加相同的量。")]
        public bool LinkCorners
        {
            get { return linkCorners.Checked; }
            set { linkCorners.Checked = value; }
        }

        /// <summary>
        /// 写入四个角的圆角程度。每个值必须在 0 到 100 之间，否则抛出异常。
        /// 写入后丢弃输入框里未提交的文字，不触发 <see cref="ApplyRequested"/>。
        /// </summary>
        public void SetCorners(decimal topLeft, decimal topRight, decimal bottomLeft, decimal bottomRight)
        {
            // 1、参数检查。
            decimal[] values = { topLeft, topRight, bottomLeft, bottomRight };
            string[] names = { "topLeft", "topRight", "bottomLeft", "bottomRight" };
            for (int i = 0; i < values.Length; i++)
            {
                if (values[i] < 0m || values[i] > 100m)
                {
                    throw new ArgumentOutOfRangeException(names[i], "圆角程度必须在 0 到 100 之间。");
                }
            }

            // 2、写入输入框，同时重置「上一次的值」和联动基准。
            linkSource = -1;
            bool previousUpdating = updating;
            updating = true;
            try
            {
                for (int i = 0; i < corners.Length; i++)
                {
                    corners[i].Value = values[i];
                    corners[i].DiscardInvalidText();
                    previous[i] = corners[i].Value;
                }
            }
            finally
            {
                updating = previousUpdating;
            }

            // 3、刷新示意图和提示。
            RefreshPreview();
            RefreshStatus();
        }

        /// <summary>
        /// 用户进入某个输入框：之后的改动按新的基准计算联动。
        /// </summary>
        private void CornerEntered(object sender, EventArgs e)
        {
            linkSource = -1;
        }

        /// <summary>
        /// 用户把某个角改成了另一个有效值。
        /// </summary>
        private void CornerChanged(object sender, EventArgs e)
        {
            // 1、代码写入时不当成用户编辑。
            if (updating)
            {
                return;
            }

            // 2、换了编辑来源（或刚进入输入框）时，以改动前的值作为联动基准。
            int index = Array.IndexOf(corners, (DarkNumericUpDown)sender);
            if (index != linkSource)
            {
                linkSource = index;
                Array.Copy(previous, linkBase, previous.Length);
            }

            // 3、联动：其余三个角 = 基准 + 这个角的改动量，夹在 0 到 100。
            decimal value = corners[index].Value;
            if (linkCorners.Checked)
            {
                decimal delta = value - linkBase[index];
                bool previousUpdating = updating;
                updating = true;
                try
                {
                    for (int i = 0; i < corners.Length; i++)
                    {
                        if (i != index)
                        {
                            corners[i].Value = Math.Max(0m, Math.Min(100m, linkBase[i] + delta));
                        }
                    }
                }
                finally
                {
                    updating = previousUpdating;
                }
            }

            // 4、记下各框当前的值，刷新示意图。
            for (int i = 0; i < corners.Length; i++)
            {
                previous[i] = corners[i].Value;
            }

            RefreshPreview();
        }
        /// <summary>
        /// 输入框文字合法性变化：刷新提示。
        /// </summary>
        private void OnValidityChanged(object sender, EventArgs e)
        {
            if (!updating)
            {
                RefreshStatus();
            }
        }

        /// <summary>
        /// 点「应用」：先把四个输入框里的文字都收成数值，再发出事件。
        /// 联动在输入时已经生效，这里只确认文字合法，不再改数值。
        /// </summary>
        private void ApplyClicked(object sender, EventArgs e)
        {
            // 1、逐个收取。有一个收不下就停在那个框，不发事件。
            DarkNumericUpDown firstInvalid = null;
            foreach (DarkNumericUpDown corner in corners)
            {
                if (!corner.TryAccept() && firstInvalid == null)
                {
                    firstInvalid = corner;
                }
            }

            if (firstInvalid != null)
            {
                RefreshStatus();
                firstInvalid.Focus();
                return;
            }

            // 2、刷新后发出事件。
            linkSource = -1;
            RefreshPreview();
            RefreshStatus();
            EventHandler<RectangleCornersEventArgs> handler = ApplyRequested;
            if (handler != null)
            {
                handler(this, new RectangleCornersEventArgs(
                    topLeft.Value, topRight.Value, bottomLeft.Value, bottomRight.Value));
            }
        }
        /// <summary>
        /// 按当前接受的值刷新示意图。
        /// </summary>
        private void RefreshPreview()
        {
            preview.SetCorners(topLeft.Value, topRight.Value, bottomLeft.Value, bottomRight.Value);
        }

        /// <summary>
        /// 有输入框的文字不是合法数字时显示提示，否则隐藏。
        /// </summary>
        private void RefreshStatus()
        {
            bool invalid = false;
            foreach (DarkNumericUpDown corner in corners)
            {
                if (corner.HasInvalidText)
                {
                    invalid = true;
                    break;
                }
            }

            status.Text = invalid ? "有输入框的文字不是合法数字。" : string.Empty;
            status.Visible = invalid;
        }
    }

    /// <summary>
    /// 点「应用」时的四个圆角程度。
    /// </summary>
    public sealed class RectangleCornersEventArgs : EventArgs
    {
        public RectangleCornersEventArgs(decimal topLeft, decimal topRight, decimal bottomLeft, decimal bottomRight)
        {
            TopLeft = topLeft;
            TopRight = topRight;
            BottomLeft = bottomLeft;
            BottomRight = bottomRight;
        }

        public decimal TopLeft { get; }
        public decimal TopRight { get; }
        public decimal BottomLeft { get; }
        public decimal BottomRight { get; }
    }
}
