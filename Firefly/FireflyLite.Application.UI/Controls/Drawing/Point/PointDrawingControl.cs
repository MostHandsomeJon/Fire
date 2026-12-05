using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    public partial class PointDrawingControl : UserControl
    {
        public PointDrawingControl()
        {
            InitializeComponent();
            add.Click += AddClicked;
            finish.Click += (s, e) => FinishRequested?.Invoke(this, EventArgs.Empty);
        }

        public event EventHandler<DrawingCoordinateEventArgs> CoordinateRequested;
        public event EventHandler FinishRequested;

        public void SetCoordinates(decimal x, decimal y) => coordinates.SetCoordinates(x, y);

        private void AddClicked(object sender, EventArgs e)
        {
            if (coordinates.TryRead(out var point))
                CoordinateRequested?.Invoke(this, point);
        }
    }
}

