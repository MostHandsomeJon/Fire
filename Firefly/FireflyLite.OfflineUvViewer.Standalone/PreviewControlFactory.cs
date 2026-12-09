using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>独立固定示例窗口的主题控件工厂，仅负责普通界面样式，不持有窗口或事件状态。</summary>
    internal static class PreviewControlFactory
    {
        #region 公共控件创建

        /// <summary>创建统一的次级操作按钮，窗口负责绑定事件及释放。</summary>
        /// <param name="text">按钮文字与辅助功能名称。</param>
        /// <returns>应用公共主题的独立按钮。</returns>
        internal static Button MakeButton(string text)
        {
            // 先应用公共字体，再恢复按钮专用文字色；Apply 会覆盖 ForeColor。
            var button = new Button { Text = text, AutoSize = true, FlatStyle = FlatStyle.Flat,
                BackColor = FireflyTheme.SecondaryButtonBack,
                UseVisualStyleBackColor = false, AccessibleName = text };
            FireflyTheme.Apply(button);
            button.ForeColor = FireflyTheme.ActionButtonText;
            button.FlatAppearance.BorderColor = FireflyTheme.SecondaryButtonBorder;
            button.FlatAppearance.MouseOverBackColor = FireflyTheme.SecondaryButtonHover;
            button.FlatAppearance.MouseDownBackColor = FireflyTheme.SecondaryButtonPressed;
            return button;
        }

        /// <summary>创建使用公共主题的显示选项，初始状态由窗口提供。</summary>
        /// <param name="text">选项文字与辅助功能名称。</param>
        /// <param name="initial">初始选中状态。</param>
        /// <returns>独立复选框。</returns>
        internal static CheckBox MakeOption(string text, bool initial)
        {
            var option = new CheckBox { Text = text, AutoSize = true, Checked = initial,
                AccessibleName = text };
            FireflyTheme.Apply(option);
            return option;
        }

        /// <summary>创建分区说明或状态标签。</summary>
        /// <param name="text">初始显示文字。</param>
        /// <returns>独立的主题标签。</returns>
        internal static Label MakeLabel(string text)
        {
            var label = new Label { Dock = DockStyle.Fill, AutoSize = true,
                Padding = new Padding(8), Text = text };
            FireflyTheme.Apply(label);
            label.ForeColor = FireflyTheme.MutedText;
            return label;
        }

        #endregion
    }
}
