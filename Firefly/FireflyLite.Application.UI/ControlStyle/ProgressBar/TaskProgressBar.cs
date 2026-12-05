using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.UI.ControlStyle
{
    /// <summary>
    /// 任务进度条。系统视觉样式开启时，填充色可能仍被系统主题覆盖。
    /// </summary>
    public class TaskProgressBar : ProgressBar
    {
        public TaskProgressBar()
        {
            Style = ProgressBarStyle.Continuous;
            ForeColor = FireflyTheme.ProgressFill;
            BackColor = FireflyTheme.ProgressTrack;
            Height = 18;
        }
    }
}
