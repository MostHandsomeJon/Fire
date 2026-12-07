using System;
using System.ComponentModel;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>公共搜索输入框，仅发布输入变化，不持有集合或执行筛选。</summary>
    [ToolboxItem(true)]
    public partial class SearchBox : UserControl
    {
        /// <summary>初始化设计器布局及原生文字变化事件。</summary>
        public SearchBox()
        {
            InitializeComponent();
            _input.TextChanged += OnQueryChanged;
            _clear.Click += (sender, args) => { Query = string.Empty; _input.Focus(); };
            _input.KeyDown += OnInputKeyDown;
            UpdateClearButton();
        }

        /// <summary>搜索条件原文；不擅自截断或改写用户输入。</summary>
        [Category("Firefly 搜索")]
        [DefaultValue("")]
        public string Query
        {
            get { return _input.Text; }
            set { _input.Text = value ?? string.Empty; }
        }

        /// <summary>搜索提示标签，作为可见说明而不是实际查询值。</summary>
        [Category("Firefly 搜索")]
        [DefaultValue("搜索")]
        public string Caption
        {
            get { return _caption.Text; }
            set { _caption.Text = value ?? string.Empty; _input.AccessibleName = _caption.Text; }
        }

        /// <summary>真实查询值变化时通知宿主；重复赋值沿用原生 TextChanged 语义。</summary>
        public event EventHandler QueryChanged;

        /// <summary>先更新清除状态，再发布输入变化。</summary>
        private void OnQueryChanged(object sender, EventArgs e)
        {
            UpdateClearButton();
            QueryChanged?.Invoke(this, EventArgs.Empty);
        }

        /// <summary>Escape 仅在搜索框中清除非空查询，不拦截其他编辑器的按键。</summary>
        private void OnInputKeyDown(object sender, KeyEventArgs e)
        {
            if (e.KeyCode != Keys.Escape || Query.Length == 0) return;
            Query = string.Empty;
            e.Handled = true;
            e.SuppressKeyPress = true;
        }

        /// <summary>无查询时禁止无意义清除；不改变输入框的焦点。</summary>
        private void UpdateClearButton()
        {
            _clear.Enabled = Query.Length != 0;
        }
    }
}
