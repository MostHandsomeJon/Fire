using System;
using System.ComponentModel;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>可复用离线图元表格编辑器；只维护界面输入草稿，提交由绑定器完成。</summary>
    [ToolboxItem(true)]
    public partial class PrimitiveDetailsControl : UserControl
    {
        #region 字段与属性

        private bool _loading;
        private PrimitiveDetailMode _baselineMode;
        private string[][] _baseline = new string[0][];

        /// <summary>合法表格输入的应用请求。</summary>
        public event EventHandler ApplyRequested;

        /// <summary>模式切换、表格变化及尚未结束的单元格编辑均视为草稿。</summary>
        [Browsable(false)]
        public bool HasPending => _mode.SelectedItem is PrimitiveDetailMode mode &&
            (_grid.IsCurrentCellInEditMode || mode != _baselineMode ||
             !PrimitiveDetailData.EqualRows(_baseline, ReadRows()));

        #endregion

        #region 构造函数

        /// <summary>构造设计器布局并连接编辑事件。</summary>
        public PrimitiveDetailsControl()
        {
            InitializeComponent();
            _mode.FormattingEnabled = true;
            _mode.Format += (sender, args) =>
            {
                if (args.ListItem is PrimitiveDetailMode mode)
                    args.Value = Caption(mode);
            };
            _mode.SelectedIndexChanged += OnModeChanged;
            _apply.Click += (sender, args) => ApplyRequested?.Invoke(this, EventArgs.Empty);
        }

        #endregion

        #region 公共方法

        /// <summary>连续侧栏的紧凑布局开关，不影响独立控件默认外观。</summary>
        private bool _compactLayout;

        /// <summary>复用表格、模式选择和说明，缩短固定行并为长列表保留内部滚动。</summary>
        public void UseCompactLayout()
        {
            if(_compactLayout||IsDisposed||Disposing)return;
            _compactLayout=true;
            _layout.SuspendLayout();
            try
            {
                // 1、保留全部列定义及横纵滚动策略，不强制挤压八列曲线控制点。
                _layout.Padding=new Padding(4);
                _layout.RowStyles[0].Height=30;
                _layout.RowStyles[1].Height=42;
                _layout.RowStyles[3].Height=34;
                _grid.Margin=new Padding(3,2,3,2);
                // 2、固定上限由内部表格滚动承担；单行与多行仍使用同一编辑器。
                Height=270;
            }
            finally{_layout.ResumeLayout(true);}
        }

        /// <summary>加载原稿；不发布提交事件。</summary>
        public void LoadObject(IGeometryObject item)
        {
            _loading = true;
            try
            {
                _mode.Items.Clear();
                foreach (var mode in PrimitiveDetailData.Modes(item)) _mode.Items.Add(mode);
                _baselineMode = PrimitiveDetailData.ModeOf(item);
                _mode.SelectedItem = _baselineMode;
                _mode.Enabled = _mode.Items.Count > 1;
                _baseline = PrimitiveDetailData.Read(item);
                ConfigureGrid(_baselineMode, _baseline);
                _hint.Text = Hint(_baselineMode);
            }
            finally { _loading = false; }
        }

        /// <summary>读取完整表格输入并结束正在编辑的单元格。</summary>
        public bool TryRead(out PrimitiveDetailMode mode, out string[][] rows)
        {
            mode = default(PrimitiveDetailMode);
            rows = null;
            if (!(_mode.SelectedItem is PrimitiveDetailMode selected) || !_grid.EndEdit()) return false;
            mode = selected;
            rows = ReadRows();
            return true;
        }

        #endregion

        #region 私有方法

        /// <summary>动态表格列属于数据呈现，不在运行时重建外层窗体布局。</summary>
        private void ConfigureGrid(PrimitiveDetailMode mode, string[][] values)
        {
            _grid.CancelEdit();
            _grid.AllowUserToAddRows = false;
            _grid.Rows.Clear();
            _grid.Columns.Clear();
            bool multiple = mode == PrimitiveDetailMode.Curve || mode == PrimitiveDetailMode.Vertices;
            _grid.AllowUserToAddRows = multiple;
            _grid.AllowUserToDeleteRows = multiple;
            foreach (string name in PrimitiveDetailData.Columns(mode))
                _grid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = name, SortMode = DataGridViewColumnSortMode.NotSortable });
            foreach (var row in values) _grid.Rows.Add(row.Cast<object>().ToArray());
            if (!multiple && values.Length == 0) _grid.Rows.Add();
        }

        /// <summary>读取非占位行，保持原有顺序。</summary>
        private string[][] ReadRows() => _grid.Rows.Cast<DataGridViewRow>().Where(r => !r.IsNewRow)
            .Select(r => r.Cells.Cast<DataGridViewCell>().Select(c => Convert.ToString(c.Value) ?? string.Empty).ToArray()).ToArray();

        /// <summary>显式切换模式；多边形不自动转换，螺旋形状切换保留圈数。</summary>
        private void OnModeChanged(object sender, EventArgs e)
        {
            if (_loading || !(_mode.SelectedItem is PrimitiveDetailMode mode)) return;
            string[][] rows = (mode == PrimitiveDetailMode.Circular || mode == PrimitiveDetailMode.Rectangular)
                ? ReadRows() : new string[0][];
            ConfigureGrid(mode, rows);
            _hint.Text = Hint(mode);
        }

        /// <summary>显示中文模式名称，枚举值仍用于内部逻辑。</summary>
        private static string Caption(PrimitiveDetailMode mode)
        {
            switch (mode)
            {
                case PrimitiveDetailMode.Line: return "直线端点";
                case PrimitiveDetailMode.Curve: return "贝塞尔曲线段";
                case PrimitiveDetailMode.Vertices: return "自定义顶点";
                case PrimitiveDetailMode.Regular: return "规则多边形";
                case PrimitiveDetailMode.Circular: return "圆形螺旋";
                case PrimitiveDetailMode.Rectangular: return "矩形螺旋";
                default: return mode.ToString();
            }
        }

        /// <summary>根据模式提供中文输入提示。</summary>
        private static string Hint(PrimitiveDetailMode mode)
        {
            switch (mode)
            {
                case PrimitiveDetailMode.Line: return "直线：一行起点和终点，坐标单位 mm。";
                case PrimitiveDetailMode.Curve: return "每行一段三次贝塞尔控制点；相邻端点必须一致。";
                case PrimitiveDetailMode.Vertices: return "自定义顶点：至少三行，不重复首点；切换模式不自动转换。";
                case PrimitiveDetailMode.Regular: return "规则参数：0=外接圆，1=内切圆；切换模式须重新填写。";
                default: return "外观圈数 (0,1000]；圆形要求当前显示框等宽高。";
            }
        }

        #endregion
    }
}
