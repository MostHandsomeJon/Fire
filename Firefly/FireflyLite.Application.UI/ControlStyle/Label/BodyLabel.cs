using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 正文标签。
    /// </summary>
    public class BodyLabel : Label
    {
        #region 构造方法

        /// <summary>应用公共正文主题，默认按文字内容自动调整尺寸。</summary>
        public BodyLabel()
        {
            Font = FireflyTheme.UiFont;
            ForeColor = FireflyTheme.Text;
            AutoSize = true;
            BackColor = Color.Transparent;
        }

        #endregion
    }
}
