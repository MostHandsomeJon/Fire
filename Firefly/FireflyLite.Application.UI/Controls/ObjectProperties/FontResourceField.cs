using System;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>文字及附属可读文字共用的字体名称候选与显式资源检查。</summary>
    internal static class FontResourceField
    {
        /// <summary>连接已有输入控件；不修改正式原稿或自动替换字体名。</summary>
        /// <param name="kind">字体类别。</param>
        /// <param name="family">可手动输入的名称。</param>
        /// <param name="bold">粗体请求。</param>
        /// <param name="italic">斜体请求。</param>
        /// <param name="check">显式检查按钮。</param>
        /// <param name="status">仅显示检查状态的标签。</param>
        internal static void Attach(ComboBox kind, TextBox family, CheckBox bold, CheckBox italic,
            Button check, Label status)
        {
            // 1、输入变化只使检查结果过期，不触发应用或资源加载。
            EventHandler reset = (sender, args) => status.Text = "待检查";
            family.TextChanged += reset;
            bold.CheckedChanged += reset;
            italic.CheckedChanged += reset;
            kind.SelectedIndexChanged += (sender, args) =>
            {
                family.AutoCompleteMode = AutoCompleteMode.None;
                family.AutoCompleteSource = AutoCompleteSource.None;
                family.AutoCompleteCustomSource = new AutoCompleteStringCollection();
                status.Text = "待检查";
            };

            // 2、用户进入名称输入框时查询本机候选；名称仍可自由输入。
            family.Enter += (sender, args) =>
            {
                if (!(kind.SelectedItem is TextFontKind selected) || selected != TextFontKind.TrueType) return;
                // WinForms 自动完成依赖 STA；其他宿主仍允许手动输入和显式检查。
                if (Thread.CurrentThread.GetApartmentState() != ApartmentState.STA)
                {
                    status.Text = "当前线程不支持字体候选，请手动输入";
                    return;
                }
                var names = FontResourceManager.ListFamilies(selected, out var reason);
                var source = new AutoCompleteStringCollection();
                source.AddRange(names.ToArray());
                family.AutoCompleteCustomSource = source;
                family.AutoCompleteSource = AutoCompleteSource.CustomSource;
                family.AutoCompleteMode = names.Count > 0 ? AutoCompleteMode.Suggest : AutoCompleteMode.None;
                if (reason != null) status.Text = reason;
            };

            // 3、显式检查不等于提交；缺失字体配置仍可保留以供迁移。
            check.Click += (sender, args) =>
            {
                if (!(kind.SelectedItem is TextFontKind selected) || string.IsNullOrWhiteSpace(family.Text))
                {
                    status.Text = "请选择类别并输入名称";
                    return;
                }
                var settings = new FontSettings(selected, family.Text, bold.Checked, italic.Checked);
                status.Text = FontResourceManager.Describe(FontResourceManager.Check(settings));
            };
        }
    }
}
