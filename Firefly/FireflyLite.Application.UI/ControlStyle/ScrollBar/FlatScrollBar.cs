using System;
using System.ComponentModel;
using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 扁平滚动条的公共部分。深色界面专用，样式取自 WPF 的细滚动条：只有圆角滑块和两端小圆点。
    /// 具体控件是 <see cref="VerticalScrollBar"/> 和 <see cref="HorizontalScrollBar"/>，各自有设计页面，都能从工具箱拖到窗体上。
    /// 数值语义与系统 <see cref="ScrollBar"/> 一致（Minimum、Maximum、Value、SmallChange、LargeChange，
    /// 能滚到的最大值是 Maximum - LargeChange + 1），所以可以直接替换系统滚动条；
    /// 与系统滚动条不同的是：Value 超出范围时收紧到范围内而不是抛异常，设计器里属性的赋值顺序因此不会影响结果。
    /// 绘制和鼠标处理都在内部的 <see cref="ScrollBarSurface"/> 子控件里，本类只负责把属性和事件转出来。
    /// </summary>
    [DefaultEvent("ValueChanged")]
    [DefaultProperty("Value")]
    [DesignerCategory("UserControl")]
    [ToolboxItem(false)]
    public partial class FlatScrollBar : UserControl, ISupportInitialize
    {
        /// <summary>
        /// 直接打开本类的设计页面时，创建并显示一根纵向滚动条。
        /// 派生类有自己的设计器文件，基类构造不重复创建，避免一根控件里出现两根滚动条。
        /// </summary>
        public FlatScrollBar()
        {
            if (GetType() == typeof(FlatScrollBar))
            {
                InitializeComponent();
                AttachSurface();
            }
        }

        /// <summary>
        /// 内部负责绘制和交互的子控件。派生类用自己设计器文件里的那一个。
        /// </summary>
        protected virtual ScrollBarSurface Surface
        {
            get
            {
                return surface;
            }
        }

        /// <summary>
        /// 当前值变化时触发，无论是用户滚动还是代码赋值。
        /// </summary>
        [Category("Action")]
        [Description("当前值发生变化时触发。")]
        public event EventHandler ValueChanged;

        /// <summary>
        /// 把子控件的事件接到本控件上。具体控件在 InitializeComponent 之后调用一次。
        /// </summary>
        protected void AttachSurface()
        {
            // 设计器保存时可能丢掉子控件的挂接，这里保证绘制层铺满并挂在控件上。
            Surface.Dock = DockStyle.Fill;
            if (!Controls.Contains(Surface))
            {
                Controls.Add(Surface);
            }

            Surface.ValueChanged += (sender, args) => OnValueChanged(args);
            Surface.Scroll += (sender, args) => OnScroll(args);
        }

        /// <summary>
        /// 滚动方向。由具体控件决定，不能修改。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public ScrollOrientation Orientation
        {
            get
            {
                return Surface.Orientation;
            }
        }

        /// <summary>
        /// 最小值。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(0)]
        [Description("可取的最小值。")]
        public int Minimum
        {
            get
            {
                return Surface.Minimum;
            }
            set
            {
                Surface.Minimum = value;
            }
        }

        /// <summary>
        /// 最大值。用户实际能滚到的最大 Value 是 Maximum - LargeChange + 1。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(100)]
        [Description("范围上限。能滚到的最大值是 Maximum - LargeChange + 1。")]
        public int Maximum
        {
            get
            {
                return Surface.Maximum;
            }
            set
            {
                Surface.Maximum = value;
            }
        }

        /// <summary>
        /// 点两端圆点或滚轮一格滚动的量。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(1)]
        [Description("点两端圆点滚动一次的量。")]
        public int SmallChange
        {
            get
            {
                return Surface.SmallChange;
            }
            set
            {
                Surface.SmallChange = value;
            }
        }

        /// <summary>
        /// 点滑块前后空白翻页的量，同时决定滑块长度。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(10)]
        [Description("翻页滚动的量，也决定滑块占轨道的比例。")]
        public int LargeChange
        {
            get
            {
                return Surface.LargeChange;
            }
            set
            {
                Surface.LargeChange = value;
            }
        }

        /// <summary>
        /// 当前值。超出范围时收紧到范围内，不抛异常。
        /// </summary>
        [Category("Behavior")]
        [DefaultValue(0)]
        [Bindable(true)]
        [Description("当前值。")]
        public int Value
        {
            get
            {
                return Surface.Value;
            }
            set
            {
                Surface.Value = value;
            }
        }

        /// <summary>
        /// 当前能滚到的最大值：Maximum - LargeChange + 1，不会小于 Minimum。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public int MaximumValue
        {
            get
            {
                return Surface.MaximumValue;
            }
        }

        /// <summary>
        /// 滑块和两端圆点平时的颜色。
        /// </summary>
        [Category("Appearance")]
        [Description("滑块和两端圆点的颜色。")]
        public Color ThumbColor
        {
            get
            {
                return Surface.ThumbColor;
            }
            set
            {
                Surface.ThumbColor = value;
            }
        }

        private bool ShouldSerializeThumbColor()
        {
            return Surface.ThumbColor != ScrollBarSurface.DefaultThumbColor;
        }

        private void ResetThumbColor()
        {
            Surface.ThumbColor = ScrollBarSurface.DefaultThumbColor;
        }

        /// <summary>
        /// 鼠标悬停或拖动时滑块和圆点的颜色。
        /// </summary>
        [Category("Appearance")]
        [Description("鼠标悬停或拖动时滑块和圆点的颜色。")]
        public Color ThumbHoverColor
        {
            get
            {
                return Surface.ThumbHoverColor;
            }
            set
            {
                Surface.ThumbHoverColor = value;
            }
        }

        private bool ShouldSerializeThumbHoverColor()
        {
            return Surface.ThumbHoverColor != ScrollBarSurface.DefaultThumbHoverColor;
        }

        private void ResetThumbHoverColor()
        {
            Surface.ThumbHoverColor = ScrollBarSurface.DefaultThumbHoverColor;
        }

        /// <summary>
        /// 滑块粗细，96 DPI 下的像素。控件比它厚时滑块在中间。
        /// </summary>
        [Category("Appearance")]
        [DefaultValue(ScrollBarSurface.DefaultThumbThickness)]
        [Description("滑块粗细（96 DPI 下的像素）。")]
        public int ThumbThickness
        {
            get
            {
                return Surface.ThumbThickness;
            }
            set
            {
                Surface.ThumbThickness = value;
            }
        }

        /// <summary>
        /// 开始批量赋值。设计器生成的窗体代码会在设置本控件属性前后调用，
        /// 这样 Value、Maximum、LargeChange 的赋值顺序不影响最终结果。
        /// </summary>
        public void BeginInit()
        {
            Surface.BeginInit();
        }

        /// <summary>
        /// 批量赋值结束，按最终范围收紧当前值。
        /// </summary>
        public void EndInit()
        {
            Surface.EndInit();
        }

        protected virtual void OnValueChanged(EventArgs e)
        {
            EventHandler handler = ValueChanged;
            if (handler != null)
            {
                handler(this, e);
            }
        }
    }
}
