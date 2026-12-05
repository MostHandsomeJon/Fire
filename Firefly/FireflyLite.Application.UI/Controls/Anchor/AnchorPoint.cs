namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 对象定位点。九宫格从左到右、从上到下排列。
    /// 位置读数是这个点的世界坐标，不是固定的对象中心。
    /// </summary>
    public enum AnchorPoint
    {
        /// <summary>
        /// 左上。
        /// </summary>
        TopLeft = 0,

        /// <summary>
        /// 中上。
        /// </summary>
        TopCenter = 1,

        /// <summary>
        /// 右上。
        /// </summary>
        TopRight = 2,

        /// <summary>
        /// 左中。
        /// </summary>
        MiddleLeft = 3,

        /// <summary>
        /// 中心。
        /// </summary>
        MiddleCenter = 4,

        /// <summary>
        /// 右中。
        /// </summary>
        MiddleRight = 5,

        /// <summary>
        /// 左下。
        /// </summary>
        BottomLeft = 6,

        /// <summary>
        /// 中下。
        /// </summary>
        BottomCenter = 7,

        /// <summary>
        /// 右下。
        /// </summary>
        BottomRight = 8
    }

    /// <summary>
    /// 定位点的界面名称。
    /// </summary>
    public static class AnchorPoints
    {
        /// <summary>
        /// 返回九宫格上显示的短名称，例如「左下」「中心」。
        /// </summary>
        /// <param name="anchor">定位点。</param>
        public static string GetCaption(AnchorPoint anchor)
        {
            switch (anchor)
            {
                case AnchorPoint.TopLeft:
                    return "左上";
                case AnchorPoint.TopCenter:
                    return "中上";
                case AnchorPoint.TopRight:
                    return "右上";
                case AnchorPoint.MiddleLeft:
                    return "左中";
                case AnchorPoint.MiddleCenter:
                    return "中心";
                case AnchorPoint.MiddleRight:
                    return "右中";
                case AnchorPoint.BottomLeft:
                    return "左下";
                case AnchorPoint.BottomCenter:
                    return "中下";
                case AnchorPoint.BottomRight:
                    return "右下";
                default:
                    return string.Empty;
            }
        }
    }
}
