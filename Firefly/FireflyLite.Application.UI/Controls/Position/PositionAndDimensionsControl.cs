using System;
using System.ComponentModel;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 位置与尺寸面板。只负责输入和显示，不决定修改落到哪个对象。
    /// 可单独拖进空白窗体。九宫格、「保持比例」和宽高比显示由本控件维护：
    /// 勾选「保持比例」后改宽或高，另一边按勾选时的比例自动联动；「恢复比例」按上次提交的比例重算。
    /// 「保持比例」只属于面板的编辑状态，不算对象修改，不会点亮应用，也不随取消回退。
    /// </summary>
    [DefaultEvent("ApplyRequested")]
    [ToolboxItem(true)]
    public partial class PositionAndDimensionsControl : UserControl
    {
        /// <summary>
        /// 正在由外部赋值。这段时间不把输入框的变化再报出去。
        /// </summary>
        private bool _showing;

        /// <summary>额外的离线尺寸编辑能力；默认保持原控件行为。</summary>
        private bool _sizeEditable = true;

        /// <summary>额外的九宫格编辑能力；默认保持原控件行为。</summary>
        private bool _anchorsEditable = true;

        /// <summary>图片等明确要求保存比例锁的对象才启用此模式。</summary>
        private bool _persistRatio;

        /// <summary>上次正式装入的比例锁状态。</summary>
        private bool _baseKeepRatio;

        /// <summary>位置或尺寸数值存在草稿；单独切换定位点不计入。</summary>
        [Browsable(false)]
        public bool HasPendingValues => _hasSelection &&
            (!Near(_baseX, Read(_x)) || !Near(_baseY, Read(_y)) || !Near(_baseZ, Read(_z)) ||
             !Near(_baseSizeX, Read(_width)) || !Near(_baseSizeY, Read(_height)) ||
             !Near(_baseSizeZ, Read(_depth)) || (_persistRatio && _baseKeepRatio != KeepAspectRatio) || HasInvalidInput());

        /// <summary>设置离线公共属性能力；随后由 LoadValues 装入对应原稿。</summary>
        /// <param name="canResize">宽高可编辑时为 true。</param>
        /// <param name="hasAnchors">九宫格可选择时为 true。</param>
        /// <param name="persistRatio">比例锁作为正式对象属性时为 true。</param>
        public void ConfigureOfflineEditing(bool canResize, bool hasAnchors, bool persistRatio = false)
        {
            bool showing = _showing;
            _showing = true;
            try
            {
                // 只读宽高允许为零，例如水平或垂直直线的边界。
                _sizeEditable = canResize;
                _anchorsEditable = hasAnchors;
                _persistRatio = persistRatio;
                _width.Minimum = _height.Minimum = _hasSize && canResize ? 0.001m : 0m;
                ApplyBoundState();
            }
            finally
            {
                _showing = showing;
            }
        }

        /// <summary>
        /// 创建面板。控件由设计器排好，这里只标出每个输入框属于哪一根轴。
        /// </summary>
        public PositionAndDimensionsControl()
        {
            // 1、设计器已经摆好位置、尺寸、保持比例和九宫格。
            InitializeComponent();

            // 2、输入框用轴标记区分，事件里才能知道改的是 X、Y 还是 Z。
            _x.Tag = DimensionAxis.X;
            _y.Tag = DimensionAxis.Y;
            _z.Tag = DimensionAxis.Z;
            _width.Tag = DimensionAxis.X;
            _height.Tag = DimensionAxis.Y;
            _depth.Tag = DimensionAxis.Z;

            // 3、还没有选中对象，六个框显示破折号，保持比例、九宫格和按钮先不可用。
            ApplyBoundState();
            CenterSide();
            _side.Resize += OnSideResize;
        }

        /// <summary>连续属性区是否已启用紧凑布局；仅改变显示，不改变编辑基线。</summary>
        private bool _compactLayout;

        /// <summary>为普通二维编辑侧栏一次性压缩间距，保留原有输入控件、轴列及定位点。</summary>
        public void UseCompactLayout()
        {
            if(_compactLayout||IsDisposed||Disposing)return;
            _compactLayout=true;
            SuspendLayout();
            _table.SuspendLayout();
            try
            {
                // 1、压缩标题及行间留白，输入框仍保留 28 像素高度；不缩小可点击区域。
                Padding=new Padding(8,6,8,6);
                int[] rows={26,22,30,30,30,30,4,34};
                for(int i=0;i<rows.Length;i++)_table.RowStyles[i].Height=rows[i];
                foreach(var input in new[]{_x,_y,_z})
                    input.Margin=new Padding(3,0,6,2);
                foreach(var input in new[]{_width,_height,_depth})
                    input.Margin=new Padding(0,0,6,2);
                foreach(var label in new[]{_xLabel,_yLabel,_zLabel})
                    label.Margin=new Padding(0,0,0,2);
                // 2、九宫格保持原 72×72 尺寸；整体向上移，确保名称仍在四行合并区内。
                _anchor.Top=12;
                CenterSide();
                _keepRatio.Margin=new Padding(0,2,0,0);
                _ratioLabel.Margin=new Padding(0,2,0,0);
                _resetButton.Margin=new Padding(0,2,0,2);
                _separator.Margin=new Padding(0,1,0,1);
                // 3、保持操作按钮尺寸，重新计算内容高度及最小宽度，不影响草稿。
                _applyButton.Top=_cancelButton.Top=3;
                MinimumSize=new System.Drawing.Size(340,RequiredHeight());
                Height=RequiredHeight();
            }
            finally
            {
                _table.ResumeLayout(true);
                ResumeLayout(true);
            }
        }

        /// <summary>连续侧栏由公共分区提供标题和单位，移除重复标题行但保留原输入及操作区。</summary>
        internal void UseExternalSectionTitle()
        {
            if(!_compactLayout||_table.RowStyles[0].Height==0)return;
            SuspendLayout();
            _table.SuspendLayout();
            try
            {
                // 只折叠重复标题，不改变 XYZ 行索引、输入框、定位点或原稿基线。
                _titleBar.Visible=false;
                _table.RowStyles[0].Height=0;
                MinimumSize=new System.Drawing.Size(MinimumSize.Width,RequiredHeight());
                Height=RequiredHeight();
            }
            finally
            {
                _table.ResumeLayout(true);
                ResumeLayout(true);
            }
        }

        /// <summary>
        /// 内容需要的最小高度：各行固定高度之和加上上下边距。
        /// 窗体按字体缩放时，会把本控件的 Size 和 MinimumSize 缩小，而表格里的行高是固定像素，
        /// 不会跟着缩，结果最后一行（应用、取消）超出控件被裁掉。所以高度以内容为准。
        /// </summary>
        private int RequiredHeight()
        {
            if (_table == null)
            {
                return 0;
            }

            int required = Padding.Vertical;
            foreach (RowStyle style in _table.RowStyles)
            {
                if (style.SizeType == SizeType.Absolute)
                {
                    required += (int)Math.Ceiling(style.Height);
                }
            }

            return required;
        }

        /// <summary>
        /// 任何方式设置尺寸（设计器、窗体缩放、代码）都不允许矮于内容，避免底部按钮被裁掉。
        /// </summary>
        protected override void SetBoundsCore(int x, int y, int width, int height, BoundsSpecified specified)
        {
            int required = RequiredHeight();
            if (height < required)
            {
                height = required;
            }

            base.SetBoundsCore(x, y, width, height, specified);
        }

        /// <summary>
        /// 相对上次提交，用户是否改过位置、尺寸或定位点。
        /// </summary>
        private bool _dirty;

        /// <summary>
        /// 已选中对象，并且位置、尺寸或定位点与上次提交不同。
        /// 切换对象前可以先看这个值，决定要不要先应用或取消。
        /// </summary>
        [Browsable(false)]
        public bool HasPending
        {
            get
            {
                // 1、没有对象时不算待提交。
                if (!_hasSelection)
                {
                    return false;
                }

                // 2、数值或定位点离开了上次提交，就算待提交。
                if (_dirty)
                {
                    return true;
                }

                // 3、某个框里的文字还不是数字，也算待提交。这时取消可用，应用不可用。
                return HasInvalidInput();
            }
        }

        /// <summary>
        /// 是否已经有选中对象。没有对象时六个输入框显示破折号。
        /// </summary>
        private bool _hasSelection;

        /// <summary>
        /// 是否已选中对象。为 false 时显示破折号并禁用输入；为 true 后再写入实际毫米数。
        /// </summary>
        [Category("行为")]
        [DefaultValue(false)]
        public bool HasSelection
        {
            get
            {
                // 1、返回是否已经有选中对象。为 false 时六个框显示破折号，九宫格没有高亮。
                return _hasSelection;
            }
            set
            {
                // 1、选中状态没变，不必重刷破折号和按钮。
                if (_hasSelection == value)
                {
                    return;
                }

                // 2、记下新状态，并清掉上一份对象留下的未提交标记。
                _hasSelection = value;
                _dirty = false;

                // 3、没有对象时六个框显示破折号，九宫格去掉高亮。有对象时先保持破折号，等外面写入真实尺寸。
                ApplyBoundState();

                // 4、刚选中时，把当前显示记成基线。之后用户再改，应用和取消才会亮。
                if (_hasSelection)
                {
                    CaptureBaseline();
                }

                // 5、按有没有未提交修改，决定应用和取消能不能点。
                UpdateActions();
            }
        }

        /// <summary>
        /// 上次提交的定位点 X，单位毫米。取消时位置 X 回到这个数。
        /// </summary>
        private double _baseX;

        /// <summary>
        /// 定位点 X，单位毫米。
        /// </summary>
        [Category("数据")]
        public double X
        {
            get
            {
                // 1、读位置 X 输入框里已经收下的毫米数。界面显示破折号时，这里仍是记住的数值。
                return Read(_x);
            }
            set
            {
                // 1、写入位置 X。外部赋值不报成用户编辑，用户正在这个框里打字时不覆盖。
                // 2、当前没有未提交修改时，这个数记成基线，应用和取消保持禁用。
                Write(_x, value);
            }
        }

        /// <summary>
        /// 上次提交的定位点 Y，单位毫米。Y 向上。取消时位置 Y 回到这个数。
        /// </summary>
        private double _baseY;

        /// <summary>
        /// 定位点 Y，单位毫米。Y 向上。
        /// </summary>
        [Category("数据")]
        public double Y
        {
            get
            {
                // 1、读位置 Y 输入框里已经收下的毫米数。Y 向上。界面显示破折号时，这里仍是记住的数值。
                return Read(_y);
            }
            set
            {
                // 1、写入位置 Y。外部赋值不报成用户编辑，用户正在这个框里打字时不覆盖。
                // 2、当前没有未提交修改时，这个数记成基线，应用和取消保持禁用。
                Write(_y, value);
            }
        }

        /// <summary>
        /// 上次提交的 Z 坐标，单位毫米。取消时位置 Z 回到这个数。
        /// </summary>
        private double _baseZ;

        /// <summary>
        /// Z 坐标，单位毫米。
        /// </summary>
        [Category("数据")]
        public double Z
        {
            get
            {
                // 1、读位置 Z 输入框里已经收下的毫米数。只读时界面仍显示这个数，不是破折号。
                return Read(_z);
            }
            set
            {
                // 1、写入位置 Z。外部赋值不报成用户编辑，用户正在这个框里打字时不覆盖。
                // 2、当前没有未提交修改时，这个数记成基线。能不能编辑由 PositionZEnabled 决定。
                Write(_z, value);
            }
        }

        /// <summary>
        /// 上次提交的原稿宽度，单位毫米。取消时尺寸 X 回到这个数。
        /// </summary>
        private double _baseSizeX;

        /// <summary>
        /// 原稿宽度，单位毫米。
        /// </summary>
        [Category("数据")]
        public double SizeX
        {
            get
            {
                // 1、读原稿宽度。界面显示破折号时，这里仍是记住的毫米数，不会把下限 0.001 当成宽度。
                return Read(_width);
            }
            set
            {
                // 1、写入原稿宽度。外部赋值不报成用户编辑，用户正在这个框里打字时不覆盖。
                // 2、当前没有未提交修改时，这个数记成基线，应用和取消保持禁用。
                Write(_width, value);
            }
        }

        /// <summary>
        /// 上次提交的原稿高度，单位毫米。取消时尺寸 Y 回到这个数。
        /// </summary>
        private double _baseSizeY;

        /// <summary>
        /// 原稿高度，单位毫米。
        /// </summary>
        [Category("数据")]
        public double SizeY
        {
            get
            {
                // 1、读原稿高度。界面显示破折号时，这里仍是记住的毫米数，不会把下限 0.001 当成高度。
                return Read(_height);
            }
            set
            {
                // 1、写入原稿高度。外部赋值不报成用户编辑，用户正在这个框里打字时不覆盖。
                // 2、当前没有未提交修改时，这个数记成基线，应用和取消保持禁用。
                Write(_height, value);
            }
        }

        /// <summary>
        /// 上次提交的 Z 向尺寸，单位毫米。平面对象可以为 0。取消时尺寸 Z 回到这个数。
        /// </summary>
        private double _baseSizeZ;

        /// <summary>
        /// 原稿 Z 向尺寸，单位毫米。平面对象可以为 0。
        /// </summary>
        [Category("数据")]
        public double SizeZ
        {
            get
            {
                // 1、读尺寸 Z 输入框里已经收下的毫米数。界面显示破折号时，这里仍是记住的数值。
                return Read(_depth);
            }
            set
            {
                // 1、写入尺寸 Z。外部赋值不报成用户编辑，用户正在这个框里打字时不覆盖。
                // 2、平面对象关掉 Z 向尺寸时，数值记下来，界面继续显示破折号。
                Write(_depth, value);
            }
        }

        /// <summary>
        /// Z 坐标是否允许编辑。没有对象时先记下，选中后再生效。
        /// </summary>
        private bool _positionZEnabled = true;

        /// <summary>
        /// Z 坐标能否编辑。平面对象可以关掉。
        /// </summary>
        [Category("行为")]
        [DefaultValue(true)]
        public bool PositionZEnabled
        {
            get
            {
                // 1、返回位置 Z 能否编辑。这个开关可以先记下，等有选中对象再生效。
                return _positionZEnabled;
            }
            set
            {
                // 1、先记下开关。没有选中对象时只保存，不改输入框。
                _positionZEnabled = value;

                // 2、已选中时，关掉则位置 Z 只读，打开则可编辑。数值仍显示，不改成破折号。
                if (_hasSelection)
                {
                    _z.ReadOnly = !value;
                }
            }
        }

        /// <summary>
        /// Z 向尺寸是否允许编辑。平面对象为 false，尺寸 Z 显示破折号。
        /// </summary>
        private bool _depthEnabled = true;

        /// <summary>
        /// Z 向尺寸能否编辑。平面对象显示破折号，不能改。
        /// </summary>
        [Category("行为")]
        [DefaultValue(true)]
        public bool DepthEnabled
        {
            get
            {
                // 1、返回尺寸 Z 能否编辑。平面对象为 false。
                return _depthEnabled;
            }
            set
            {
                // 1、先记下对象有没有 Z 向尺寸。
                _depthEnabled = value;

                // 2、没有对象，或对象有尺寸但没有厚度时，尺寸 Z 显示破折号，不能改。
                // 对象完全没有尺寸（点）时三个尺寸都显示 0.000，不显示破折号。
                if (!_hasSelection || (_hasSize && !value))
                {
                    _depth.Blank = true;
                    return;
                }

                // 3、对象有厚度时，把记住的毫米数显示出来。
                _depth.Blank = false;
            }
        }

        /// <summary>
        /// 对象是否有尺寸。
        /// </summary>
        private bool _hasSize = true;

        /// <summary>
        /// 对象是否有尺寸。点这类没有尺寸的对象设为 false：
        /// 宽、高、Z 向尺寸固定显示 0.000 且不能编辑，「保持比例」、宽高比和「恢复比例」都不显示。
        /// 面板自己不认识对象类型，由外面按对象能力赋值。
        /// 从 false 改回 true 后，请再调用 <see cref="LoadValues"/> 装入对象的真实尺寸。
        /// </summary>
        [Category("行为")]
        [DefaultValue(true)]
        public bool HasSize
        {
            get
            {
                // 1、返回当前对象是否有尺寸。
                return _hasSize;
            }
            set
            {
                // 1、状态没变就不用重刷。
                if (_hasSize == value)
                {
                    return;
                }

                // 2、没有尺寸的对象，宽高也允许是 0；有尺寸时仍不允许小于 0.001。
                _hasSize = value;
                _width.Minimum = value && _sizeEditable ? 0.001m : 0m;
                _height.Minimum = value && _sizeEditable ? 0.001m : 0m;
                _width.ReadOnly = !value;
                _height.ReadOnly = !value;
                _depth.ReadOnly = !value;

                // 3、没有尺寸：三个尺寸清零，并记成基线，不让这次切换点亮应用。
                //    比例联动状态一并清掉。
                if (!value)
                {
                    LockedAspectRatio = double.NaN;
                    ShowZeroSize();
                    StoreBaseline(_width, 0);
                    StoreBaseline(_height, 0);
                    StoreBaseline(_depth, 0);
                }

                // 4、保持比例相关控件的显示、深度的破折号和按钮状态跟着刷新。
                ApplyBoundState();
                RefreshDirty();
            }
        }

        /// <summary>
        /// 对象没有尺寸时，把宽、高、Z 向尺寸显示成 0.000。代码赋值，不当成用户编辑。
        /// </summary>
        private void ShowZeroSize()
        {
            _width.Value = 0m;
            _height.Value = 0m;
            _depth.Value = 0m;
        }

        /// <summary>
        /// 是不是三个尺寸输入框之一。
        /// </summary>
        private bool IsSizeBox(DarkNumericUpDown box)
        {
            return box == _width || box == _height || box == _depth;
        }

        /// <summary>
        /// 用户自己勾选的「保持比例」。对象强制等宽高时不改它，取消强制后复选框回到这个状态。
        /// </summary>
        private bool _userKeepRatio;

        /// <summary>
        /// 对象是否强制等宽高。
        /// </summary>
        private bool _aspectForced;

        /// <summary>
        /// 最后一次由用户改动的尺寸轴（宽为 X，高为 Y）。恢复比例时这一边保持不变，另一边按比例重算。
        /// </summary>
        private DimensionAxis _lastEditedAxis = DimensionAxis.X;

        /// <summary>
        /// 「保持比例」联动用的宽高比（宽 / 高）。勾选那一刻记下当时的比例，恢复比例时更新。
        /// 还没有可用比例时为 NaN。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double LockedAspectRatio { get; private set; } = double.NaN;

        /// <summary>
        /// 当前宽高比（宽 / 高），由输入框里的宽和高算出，不单独保存。
        /// 没有选中对象，或宽、高不是正数时为 NaN。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double CurrentAspectRatio
        {
            get
            {
                // 1、没有对象时没有比例；否则按当前输入框里的宽和高算。
                if (!_hasSelection)
                {
                    return double.NaN;
                }

                return RatioOf(Read(_width), Read(_height));
            }
        }

        /// <summary>
        /// 上次提交（原始）的宽高比。恢复比例回到它。没有选中对象，或宽、高不是正数时为 NaN。
        /// </summary>
        [Browsable(false)]
        [DesignerSerializationVisibility(DesignerSerializationVisibility.Hidden)]
        public double OriginalAspectRatio
        {
            get
            {
                if (!_hasSelection)
                {
                    return double.NaN;
                }

                return RatioOf(_baseSizeX, _baseSizeY);
            }
        }

        /// <summary>
        /// 是否保持宽高比。勾选后改宽或高，另一边按勾选时的比例联动。默认不勾选。
        /// 圆和方形二维码由 <see cref="AspectForced"/> 强制等宽高，此时始终为 true，不能取消。
        /// 这只是面板的编辑状态：切换它不会点亮应用，也不随取消回退。
        /// </summary>
        [Category("数据")]
        [DefaultValue(false)]
        public bool KeepAspectRatio
        {
            get
            {
                // 1、没有尺寸的对象谈不上比例，始终为 false。
                if (!_hasSize || !_sizeEditable)
                {
                    return false;
                }

                // 2、强制等宽高时始终为 true，即使用户没有自己勾选。
                return _aspectForced || _userKeepRatio;
            }
            set
            {
                // 1、记下用户自己的选择。强制等宽高时界面不变，取消强制后才显示这个选择。
                _userKeepRatio = value;

                // 2、外部赋值不当成用户点击，不发事件。勾选时同样记下当时的比例。
                ApplyKeepRatioAppearance();
                if (value && !_aspectForced)
                {
                    LockedAspectRatio = CurrentAspectRatio;
                }
            }
        }

        /// <summary>
        /// 对象是否强制等宽高。为 true 时「保持比例」勾上并禁用，宽高始终相等。
        /// </summary>
        [Category("数据")]
        [DefaultValue(false)]
        public bool AspectForced
        {
            get
            {
                // 1、返回对象是否强制等宽高。
                return _aspectForced;
            }
            set
            {
                // 1、强制等宽高由对象决定，不发出用户事件。
                _aspectForced = value;
                ApplyKeepRatioAppearance();
            }
        }

        /// <summary>
        /// 上次提交的定位点。取消时九宫格回到这一格，默认是左下。
        /// </summary>
        private AnchorPoint _baseAnchor = AnchorPoint.BottomLeft;

        /// <summary>
        /// 当前定位点。赋值只改九宫格和旁边的名称，不移动对象。
        /// </summary>
        [Category("数据")]
        [DefaultValue(AnchorPoint.BottomLeft)]
        public AnchorPoint SelectedAnchor
        {
            get
            {
                // 1、读九宫格当前选中的格子。这里只是读数，不表示对象已经移动。
                return _anchor.SelectedAnchor;
            }
            set
            {
                // 1、外部指定定位点时，只改九宫格，不发出用户换点事件，也不移动对象。
                _showing = true;
                try
                {
                    _anchor.SelectedAnchor = value;

                    // 2、已选中对象时，格子旁边的名称跟着改。没有对象时名称保持破折号。
                    if (_hasSelection)
                    {
                        _anchorCaption.Text = AnchorPoints.GetCaption(value);
                    }
                }
                finally
                {
                    _showing = false;
                }

                // 3、当前没有未提交修改时，这一格记成基线，避免一赋值就把应用按钮点亮。
                if (!_dirty)
                {
                    _baseAnchor = _anchor.SelectedAnchor;
                    // 定位点变化不重置已提交的比例锁基线。
                }

                // 4、再按显示值和基线，决定应用和取消能不能点。
                RefreshDirty();
            }
        }

        /// <summary>
        /// 用户改了某一轴的位置。这是输入过程，不是已经提交。
        /// </summary>
        [Category("行为")]
        public event EventHandler<DimensionEditEventArgs> PositionChanged;

        /// <summary>
        /// 用户改了某一轴的尺寸。
        /// </summary>
        [Category("行为")]
        public event EventHandler<DimensionEditEventArgs> DimensionsChanged;

        /// <summary>
        /// 用户换了定位点。
        /// </summary>
        [Category("行为")]
        public event EventHandler AnchorChanged;

        /// <summary>
        /// 用户勾选或取消了「保持比例」。
        /// </summary>
        [Category("行为")]
        public event EventHandler KeepAspectRatioChanged;

        /// <summary>
        /// 用户点了「恢复比例」。面板已经按上次提交的宽高比重算完：最后改动的那一边不变，另一边跟着变。
        /// 这个事件只是通知，外面不用再算。
        /// </summary>
        [Category("行为")]
        public event EventHandler ResetRequested;

        /// <summary>
        /// 用户请求提交整组位置与尺寸。此时六个框都是合法数字，且与上次提交不同。
        /// 本控件无法知道对象是否真的被修改，所以不会自己清除待提交状态：
        /// 修改成功后外面调用 <see cref="AcceptChanges"/>，应用和取消才重新禁用；
        /// 修改被拒绝时什么都不做，用户可以继续编辑或点取消。
        /// </summary>
        [Category("行为")]
        public event EventHandler ApplyRequested;

        /// <summary>
        /// 用户放弃未提交的修改。
        /// </summary>
        [Category("行为")]
        public event EventHandler CancelRequested;

        /// <summary>
        /// 宽、高都是正数时的宽高比；否则为 NaN。
        /// </summary>
        private static double RatioOf(double width, double height)
        {
            if (double.IsNaN(width) || double.IsNaN(height) || width <= 0 || height <= 0)
            {
                return double.NaN;
            }

            return width / height;
        }

        /// <summary>
        /// 按当前宽高刷新「宽高比」文字。没有对象或比例无效时显示破折号。
        /// </summary>
        private void UpdateRatioLabel()
        {
            double ratio = CurrentAspectRatio;
            if (double.IsNaN(ratio) || double.IsInfinity(ratio))
            {
                _ratioLabel.Text = "宽高比：—";
                return;
            }

            _ratioLabel.Text = "宽高比：" + ratio.ToString("0.0000");
        }

        /// <summary>
        /// 把「保持比例」复选框画成当前状态：强制等宽高时勾上并禁用，否则显示用户自己的选择。
        /// 只改显示，不当成用户点击。
        /// </summary>
        private void ApplyKeepRatioAppearance()
        {
            bool showing = _showing;
            _showing = true;
            try
            {
                _keepRatio.Checked = _hasSize && _sizeEditable && (_aspectForced || _userKeepRatio);
                _keepRatio.Enabled = _hasSelection && !_aspectForced && _hasSize && _sizeEditable;

                // 没有尺寸的对象（点）不显示保持比例、宽高比和恢复比例。
                _keepRatio.Visible = _hasSize && _sizeEditable;
                _ratioLabel.Visible = _hasSize && _sizeEditable;
                _resetButton.Visible = _hasSize && _sizeEditable;
            }
            finally
            {
                _showing = showing;
            }
        }

        /// <summary>
        /// 按是否选中对象切换破折号和按钮。
        /// </summary>
        private void ApplyBoundState()
        {
            // 1、没有对象时，保持比例和九宫格不能点。九宫格禁用后不画选中格。
            ApplyKeepRatioAppearance();
            _anchor.Enabled = _hasSelection && _anchorsEditable;
            _resetButton.Enabled = _hasSelection && _sizeEditable;
            _width.ReadOnly = !_hasSize || !_sizeEditable;
            _height.ReadOnly = !_hasSize || !_sizeEditable;

            // 2、没有对象时六个框显示破折号。选中后保持破折号，等外部写入真实尺寸再显示数字，避免把下限 0.001 当成尺寸。
            if (!_hasSelection)
            {
                _x.Blank = true;
                _y.Blank = true;
                _z.Blank = true;
                _width.Blank = true;
                _height.Blank = true;
                _depth.Blank = true;
                UpdateRatioLabel();
                _anchorCaption.Text = "—";
                UpdateActions();
                return;
            }

            _z.ReadOnly = !_positionZEnabled;
            if (!_hasSize)
            {
                // 没有尺寸的对象：三个尺寸固定 0.000，不显示破折号。
                ShowZeroSize();
            }
            else if (!_depthEnabled)
            {
                _depth.Blank = true;
            }

            _anchorCaption.Text = AnchorPoints.GetCaption(_anchor.SelectedAnchor);
            UpdateRatioLabel();
            UpdateActions();
        }

        /// <summary>
        /// 位置输入框变化。外部正在赋值时不向外报。
        /// </summary>
        private void OnPositionValueChanged(object sender, EventArgs e)
        {
            if (_showing)
            {
                return;
            }

            RefreshDirty();
            RaiseAxis(sender, PositionChanged);
        }

        /// <summary>
        /// 尺寸输入框变化。
        /// </summary>
        private void OnSizeValueChanged(object sender, EventArgs e)
        {
            if (_showing)
            {
                return;
            }

            // 1、记下最后改的是宽还是高。深度不参与比例。
            DarkNumericUpDown box = (DarkNumericUpDown)sender;
            DimensionAxis axis = (DimensionAxis)box.Tag;
            if (box == _width || box == _height)
            {
                _lastEditedAxis = axis;
            }

            // 2、保持比例时，另一边按记下的比例跟着变。
            FollowAspectRatio(box);

            RefreshDirty();
            RaiseAxis(sender, DimensionsChanged);
        }

        /// <summary>
        /// 保持比例时，宽或高被用户改动后，把另一边按比例算出来写上。
        /// </summary>
        private void FollowAspectRatio(DarkNumericUpDown edited)
        {
            // 1、没勾选保持比例，或改的不是宽、高，两边互不影响。
            if (!KeepAspectRatio || (edited != _width && edited != _height))
            {
                return;
            }

            // 2、强制等宽高时比例就是 1；否则用勾选时记下的比例。比例无效时不联动。
            double ratio = _aspectForced ? 1.0 : LockedAspectRatio;
            if (double.IsNaN(ratio) || double.IsInfinity(ratio) || ratio <= 0)
            {
                return;
            }

            // 3、改宽则高 = 宽 / 比例；改高则宽 = 高 × 比例。
            if (edited == _width)
            {
                WriteLinked(_height, Read(_width) / ratio);
                return;
            }

            WriteLinked(_width, Read(_height) * ratio);
        }

        /// <summary>
        /// 把联动算出的数写进另一边。这是面板自己算的，不当成用户编辑，也不单独向外报。
        /// </summary>
        private void WriteLinked(DarkNumericUpDown box, double value)
        {
            bool showing = _showing;
            _showing = true;
            try
            {
                SetBox(box, value);
            }
            finally
            {
                _showing = showing;
            }
        }

        /// <summary>
        /// 某个输入框的文字从合法变成非法，或恢复成数字。
        /// </summary>
        private void OnValidityChanged(object sender, EventArgs e)
        {
            UpdateActions();
        }

        /// <summary>
        /// 从输入框读出轴和数值，交给对应事件。
        /// </summary>
        private void RaiseAxis(object sender, EventHandler<DimensionEditEventArgs> handler)
        {
            // 1、外部赋值或没有订阅者时，不把显示过程当成用户编辑。
            if (_showing || handler == null)
            {
                return;
            }

            DarkNumericUpDown box = (DarkNumericUpDown)sender;
            handler(this, new DimensionEditEventArgs((DimensionAxis)box.Tag, (double)box.Value));
        }

        /// <summary>
        /// 九宫格换了定位点。名称跟着变，再通知外面。
        /// </summary>
        private void OnAnchorChanged(object sender, EventArgs e)
        {
            _anchorCaption.Text = AnchorPoints.GetCaption(_anchor.SelectedAnchor);
            if (_showing)
            {
                return;
            }

            RefreshDirty();
            if (AnchorChanged != null)
            {
                AnchorChanged(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 用户点了「保持比例」。强制等宽高时复选框是禁用的，点不到。
        /// 它不算对象修改，所以不刷新应用和取消。
        /// </summary>
        private void OnKeepRatioChanged(object sender, EventArgs e)
        {
            if (_showing)
            {
                return;
            }

            // 1、记下用户自己的选择；勾选的那一刻记下当前宽高比，之后改宽或高都按它联动。
            _userKeepRatio = _keepRatio.Checked;
            if (_userKeepRatio)
            {
                LockedAspectRatio = CurrentAspectRatio;
            }

            if (_persistRatio) RefreshDirty();

            if (KeepAspectRatioChanged != null)
            {
                KeepAspectRatioChanged(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 恢复比例按钮。把宽高比恢复成上次提交的比例，再通知外面。
        /// </summary>
        private void OnResetClick(object sender, EventArgs e)
        {
            RestoreAspectRatio();
            if (ResetRequested != null)
            {
                ResetRequested(this, EventArgs.Empty);
            }

            RefreshDirty();
        }

        /// <summary>
        /// 按上次提交的宽高比重算：最后改动的那一边不变，另一边跟着变。没改过时固定宽、重算高。
        /// </summary>
        private void RestoreAspectRatio()
        {
            // 1、目标是上次提交的宽高比。宽或高不是正数时没有比例可恢复。
            double ratio = OriginalAspectRatio;
            if (double.IsNaN(ratio) || double.IsInfinity(ratio) || ratio <= 0)
            {
                return;
            }

            // 2、最后改的是高：固定高，重算宽；其余情况固定宽，重算高。
            if (_lastEditedAxis == DimensionAxis.Y)
            {
                WriteLinked(_width, Read(_height) * ratio);
            }
            else
            {
                WriteLinked(_height, Read(_width) / ratio);
            }

            // 3、保持比例开着时，联动用的比例也回到这个值，后面继续按它联动。
            if (_userKeepRatio)
            {
                LockedAspectRatio = ratio;
            }
        }

        /// <summary>
        /// 输入框按 Enter。先收下六个框里的文字，再提交整组。
        /// </summary>
        private void OnCommitRequested(object sender, EventArgs e)
        {
            RequestApply();
        }

        /// <summary>
        /// 应用按钮。
        /// </summary>
        private void OnApplyClick(object sender, EventArgs e)
        {
            RequestApply();
        }

        /// <summary>
        /// 取消按钮。
        /// </summary>
        private void OnCancelClick(object sender, EventArgs e)
        {
            // 1、先把六个框和定位点画回上次提交的值。保持比例只是编辑状态，不跟着回退。
            _showing = true;
            try
            {
                _x.Value = ToBox(_baseX);
                _y.Value = ToBox(_baseY);
                _z.Value = ToBox(_baseZ);
                _width.Value = ToBox(_baseSizeX);
                _height.Value = ToBox(_baseSizeY);
                if (_depthEnabled)
                {
                    _depth.Value = ToBox(_baseSizeZ);
                }
                else
                {
                    _depth.Blank = true;
                }

                if (_persistRatio) KeepAspectRatio = _baseKeepRatio;
                _anchor.SelectedAnchor = _baseAnchor;
                _anchorCaption.Text = AnchorPoints.GetCaption(_baseAnchor);
            }
            finally
            {
                _showing = false;
            }

            // 2、恢复后没有未提交修改，应用和取消重新禁用，宽高比文字回到上次提交的比例。
            _dirty = false;
            UpdateRatioLabel();
            UpdateActions();
            if (CancelRequested != null)
            {
                CancelRequested(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 对象修改成功后由外面调用。当前显示值成为新的基线，应用和取消重新禁用。
        /// 没有选中对象时不做任何事。
        /// </summary>
        public void AcceptChanges()
        {
            // 1、没有对象就没有基线可更新。
            if (!_hasSelection)
            {
                return;
            }

            // 2、当前显示值记成上次提交的值，清掉待提交标记。
            CaptureBaseline();
            _dirty = false;

            // 3、应用和取消回到禁用。
            UpdateActions();
        }

        /// <summary>
        /// 六个输入框都收下合法数字后，才发出提交请求。请求之后仍保持待提交，等外面确认。
        /// </summary>
        private void RequestApply()
        {
            // 1、没有对象就不提交。
            if (!_hasSelection)
            {
                return;
            }

            // 2、有一个框里的文字不合法，就停在那个框，不提交。
            if (!Flush(_x) || !Flush(_y) || !Flush(_z) || !Flush(_width) || !Flush(_height) || !Flush(_depth))
            {
                UpdateActions();
                return;
            }

            // 3、和上次提交相同时没有可提交的内容。
            if (!IsDirty())
            {
                return;
            }

            // 4、发出请求。基线由 AcceptChanges 在对象修改成功后更新。
            if (ApplyRequested != null)
            {
                ApplyRequested(this, EventArgs.Empty);
            }
        }

        /// <summary>
        /// 把输入框里的文字收成数值。收不进去时把焦点留在这个框。
        /// </summary>
        private static bool Flush(DarkNumericUpDown box)
        {
            if (box.TryAccept())
            {
                return true;
            }

            box.Focus();
            return false;
        }

        /// <summary>
        /// 读输入框。单位是毫米。
        /// </summary>
        private static double Read(DarkNumericUpDown box)
        {
            return (double)box.Value;
        }

        /// <summary>
        /// 写输入框。用户正在这个框里打字时不覆盖。切换对象请用 <see cref="LoadValues"/>。
        /// </summary>
        private void Write(DarkNumericUpDown box, double value)
        {
            // 1、标记为外部赋值，避免 Value 变化又触发编辑事件。
            bool wrote = false;
            _showing = true;
            try
            {
                if (box.ContainsFocus)
                {
                    return;
                }

                wrote = SetBox(box, value);
            }
            finally
            {
                _showing = false;

                // 2、没有未提交修改时，把框里收成三位小数后的值记成基线，和 IsDirty 的比较口径一致。
                if (wrote && !_dirty)
                {
                    StoreBaseline(box, Read(box));
                }

                RefreshDirty();
            }
        }

        /// <summary>
        /// 把毫米数放进输入框。模型给出无效数字时显示破折号，不静默换成 0。
        /// 平面对象的尺寸 Z 只记住数值，界面继续显示破折号。返回是否写入了有效数值。
        /// </summary>
        private bool SetBox(DarkNumericUpDown box, double value)
        {
            // 1、没有尺寸的对象，不管外面给什么数（包括无效数），尺寸都固定是 0。
            if (!_hasSize && IsSizeBox(box))
            {
                box.Value = 0m;
                return true;
            }

            // 2、NaN 和无穷大不是尺寸，输入框显示破折号，让人看出这一项没有有效数据。
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                box.Blank = true;
                return false;
            }

            // 3、写入收成三位小数后的数值，同时去掉破折号。
            box.Value = ToBox(value);

            // 4、对象没有 Z 向尺寸时，数值记下来，界面回到破折号。
            if (box == _depth && !_depthEnabled)
            {
                box.Blank = true;
            }

            return true;
        }

        /// <summary>
        /// 绑定一个对象的完整数据。切换对象时用它，而不是逐项赋值：
        /// 输入框有焦点也会被覆盖，未提交的草稿被丢弃，当前值成为新的基线，应用和取消回到禁用。
        /// 这里只填显示，不发出任何编辑事件。
        /// </summary>
        /// <param name="x">定位点 X，毫米。</param>
        /// <param name="y">定位点 Y，毫米。Y 向上。</param>
        /// <param name="z">Z 坐标，毫米。</param>
        /// <param name="sizeX">原稿宽度，毫米。</param>
        /// <param name="sizeY">原稿高度，毫米。</param>
        /// <param name="sizeZ">Z 向尺寸，毫米。</param>
        /// <param name="anchor">当前定位点。</param>
        /// <param name="keepAspectRatio">「保持比例」是否勾选。它只是面板编辑状态，不属于对象数据，切换对象时通常传 false。</param>
        /// <param name="aspectForced">对象是否强制等宽高。强制时「保持比例」勾上并禁用。</param>
        /// <param name="positionZEnabled">Z 坐标是否允许编辑。</param>
        /// <param name="depthEnabled">对象是否有 Z 向尺寸。</param>
        public void LoadValues(
            double x,
            double y,
            double z,
            double sizeX,
            double sizeY,
            double sizeZ,
            AnchorPoint anchor,
            bool keepAspectRatio,
            bool aspectForced,
            bool positionZEnabled,
            bool depthEnabled)
        {
            _showing = true;
            try
            {
                // 1、先记下对象能力，再标成有对象。
                _positionZEnabled = positionZEnabled;
                _depthEnabled = depthEnabled;
                _hasSelection = true;

                // 2、保持比例：用户的选择和对象的强制等宽高分开记。
                // 这样从圆切到矩形时，不会带着强制的勾选；新对象从头开始编辑，最后改的边回到宽。
                _userKeepRatio = keepAspectRatio;
                _aspectForced = aspectForced;
                _lastEditedAxis = DimensionAxis.X;

                // 3、定位点。
                _anchor.SelectedAnchor = anchor;

                // 4、六个数值，不管焦点在哪个框都覆盖。
                SetBox(_x, x);
                SetBox(_y, y);
                SetBox(_z, z);
                SetBox(_width, sizeX);
                SetBox(_height, sizeY);
                SetBox(_depth, sizeZ);

                // 勾选了保持比例时，联动用的比例取新对象当前的宽高比。
                LockedAspectRatio = _userKeepRatio ? CurrentAspectRatio : double.NaN;

                // 5、按对象能力刷新可用状态和定位点名称。
                ApplyBoundState();
            }
            finally
            {
                _showing = false;
            }

            // 6、当前值成为新的基线，草稿清空，应用和取消回到禁用。
            _dirty = false;
            CaptureBaseline();
            UpdateActions();
        }

        /// <summary>
        /// 九宫格和它的名称在右侧栏里水平居中。栏变宽时重新摆。
        /// </summary>
        private void OnSideResize(object sender, EventArgs e)
        {
            CenterSide();
        }

        /// <summary>
        /// 九宫格在栏内居中，名称放在它下面。
        /// </summary>
        private void CenterSide()
        {
            int width = _side.ClientSize.Width;
            _anchor.Left = Math.Max(0, (width - _anchor.Width) / 2);
            _anchorCaption.Left = 0;
            _anchorCaption.Width = width;
            _anchorCaption.Top = _anchor.Bottom + 2;
        }

        /// <summary>
        /// 把当前显示记成上次提交的值。
        /// </summary>
        private void CaptureBaseline()
        {
            _baseX = Read(_x);
            _baseY = Read(_y);
            _baseZ = Read(_z);
            _baseSizeX = Read(_width);
            _baseSizeY = Read(_height);
            _baseSizeZ = Read(_depth);
            _baseAnchor = _anchor.SelectedAnchor;
            // 图片比例锁属于正式属性，必须与尺寸一起建立基线。
            // 否则加载锁定比例的原稿后会被误判为未应用输入，阻止历史操作。
            _baseKeepRatio = KeepAspectRatio;
        }

        /// <summary>
        /// 外部写入某一轴且当前没有未提交修改时，这一轴的基线跟着更新。
        /// </summary>
        private void StoreBaseline(DarkNumericUpDown box, double value)
        {
            if (box == _x)
            {
                _baseX = value;
                return;
            }

            if (box == _y)
            {
                _baseY = value;
                return;
            }

            if (box == _z)
            {
                _baseZ = value;
                return;
            }

            if (box == _width)
            {
                _baseSizeX = value;
                return;
            }

            if (box == _height)
            {
                _baseSizeY = value;
                return;
            }

            _baseSizeZ = value;
        }

        /// <summary>
        /// 按当前显示和基线重算有没有未提交修改，再刷按钮。
        /// </summary>
        private void RefreshDirty()
        {
            if (_showing)
            {
                return;
            }

            _dirty = IsDirty();
            UpdateRatioLabel();
            UpdateActions();
        }

        /// <summary>
        /// 显示值是否已经离开上次提交的值。
        /// </summary>
        private bool IsDirty()
        {
            if (!_hasSelection)
            {
                return false;
            }

            if (!Near(_baseX, Read(_x)) || !Near(_baseY, Read(_y)) || !Near(_baseZ, Read(_z)))
            {
                return true;
            }

            if (!Near(_baseSizeX, Read(_width)) || !Near(_baseSizeY, Read(_height)) || !Near(_baseSizeZ, Read(_depth)))
            {
                return true;
            }

            return _baseAnchor != _anchor.SelectedAnchor || (_persistRatio && _baseKeepRatio != KeepAspectRatio);
        }

        /// <summary>
        /// 两个毫米数在 0.00005 以内视为相同。
        /// </summary>
        private static bool Near(double left, double right)
        {
            return Math.Abs(left - right) <= 0.00005;
        }

        /// <summary>
        /// 六个框里是否有还不能解析的文字。
        /// </summary>
        private bool HasInvalidInput()
        {
            if (_x.HasInvalidText || _y.HasInvalidText || _z.HasInvalidText)
            {
                return true;
            }

            if (_width.HasInvalidText || _height.HasInvalidText)
            {
                return true;
            }

            return _depth.HasInvalidText;
        }

        /// <summary>
        /// 按选中、已修改、输入无效三件事决定应用和取消能不能点。
        /// </summary>
        private void UpdateActions()
        {
            bool invalid = HasInvalidInput();
            _applyButton.Enabled = _hasSelection && _dirty && !invalid;
            _cancelButton.Enabled = _hasSelection && (_dirty || invalid);
        }

        /// <summary>
        /// 毫米数收成三位小数。调用前已排除 NaN 和无穷大。
        /// </summary>
        private static decimal ToBox(double value)
        {
            double rounded = Math.Round(value, 3, MidpointRounding.AwayFromZero);
            if (rounded > (double)decimal.MaxValue)
            {
                return decimal.MaxValue;
            }

            if (rounded < (double)decimal.MinValue)
            {
                return decimal.MinValue;
            }

            return (decimal)rounded;
        }
    }

    /// <summary>
    /// 位置或尺寸上的一根轴。
    /// </summary>
    public enum DimensionAxis
    {
        /// <summary>
        /// X，向右。
        /// </summary>
        X = 0,

        /// <summary>
        /// Y，向上。
        /// </summary>
        Y = 1,

        /// <summary>
        /// Z。
        /// </summary>
        Z = 2
    }

    /// <summary>
    /// 用户改了某一轴的位置或尺寸。
    /// </summary>
    public sealed class DimensionEditEventArgs : EventArgs
    {
        /// <summary>
        /// 记录被改的轴和毫米数。
        /// </summary>
        public DimensionEditEventArgs(DimensionAxis axis, double millimeters)
        {
            Axis = axis;
            Millimeters = millimeters;
        }

        /// <summary>
        /// 被改的轴。
        /// </summary>
        public DimensionAxis Axis { get; private set; }

        /// <summary>
        /// 这一轴上的毫米数。
        /// </summary>
        public double Millimeters { get; private set; }
    }
}
