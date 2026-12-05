using System;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;

namespace FireflyLite.Shell.Views
{
    public partial class TestForm : Form
    {
        // 模拟一个被选中的对象。这里保存的是「已应用」的值；面板上的修改要点「应用」后才写入。
        // 「保持比例」只是面板的编辑状态，不属于对象数据，所以这里不保存它。
        private double _objX;
        private double _objY;
        private double _objZ;
        private double _objSizeX;
        private double _objSizeY;
        private double _objSizeZ;
        private AnchorPoint _objAnchor;

        public TestForm()
        {
            InitializeComponent();

            if (!DesignMode)
            {
                WirePositionPanel();
            }
        }

        /// <summary>
        /// 接上位置与尺寸面板的动作，并装入一个示例对象（宽 100、高 50 毫米，平面）。
        /// 宽高联动、宽高比文字和「恢复比例」都由面板自己处理，这里只管提交。
        /// </summary>
        private void WirePositionPanel()
        {
            PositionAndDimensionsControl panel = positionAndDimensionsControl1;

            panel.ApplyRequested += OnPositionApply;

            _objX = 0;
            _objY = 0;
            _objZ = 0;
            _objSizeX = 100;
            _objSizeY = 50;
            _objSizeZ = 0;
            _objAnchor = AnchorPoint.BottomLeft;

            LoadPositionPanel();
        }

        /// <summary>
        /// 把已应用的对象值装入面板。平面对象没有 Z 向厚度。
        /// </summary>
        private void LoadPositionPanel()
        {
            PositionAndDimensionsControl panel = positionAndDimensionsControl1;

            panel.LoadValues(
                _objX, _objY, _objZ,
                _objSizeX, _objSizeY, _objSizeZ,
                _objAnchor,
                false,   // 默认不保持比例
                false,   // 不强制等宽高
                true,    // Z 坐标可编辑
                false);  // 平面，没有 Z 向尺寸
        }

        /// <summary>
        /// 点「应用」：把面板上的六个数值和定位点写入对象，再告诉面板提交成功。
        /// 提交后面板里的宽高比成为新的「原始比例」，恢复比例以它为准。
        /// </summary>
        private void OnPositionApply(object sender, EventArgs e)
        {
            PositionAndDimensionsControl panel = positionAndDimensionsControl1;

            _objX = panel.X;
            _objY = panel.Y;
            _objZ = panel.Z;
            _objSizeX = panel.SizeX;
            _objSizeY = panel.SizeY;
            _objSizeZ = panel.SizeZ;
            _objAnchor = panel.SelectedAnchor;

            panel.AcceptChanges();
        }
    }
}
