using System;
using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    public partial class DrawingCoordinateControl : UserControl
    {
        public DrawingCoordinateControl() { InitializeComponent(); }

        public void SetCoordinates(decimal x, decimal y)
        {
            this.x.Value = x;
            this.y.Value = y;
        }

        public bool TryRead(out DrawingCoordinateEventArgs coordinates)
        {
            coordinates = null;
            if (!x.TryAccept()) { x.Focus(); return false; }
            if (!y.TryAccept()) { y.Focus(); return false; }
            coordinates = new DrawingCoordinateEventArgs(x.Value, y.Value);
            return true;
        }
    }

    public sealed class DrawingCoordinateEventArgs : EventArgs
    {
        public DrawingCoordinateEventArgs(decimal x, decimal y) { X = x; Y = y; }
        public decimal X { get; }
        public decimal Y { get; }
    }
}

