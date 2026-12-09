using System;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.OfflineDataViewer.Standalone
{
    /// <summary>独立普通数据显示的程序化自检，不代替真实桌面验收。</summary>
    internal static class ViewerSelfCheck
    {
        /// <summary>检查空状态、重复载入、切换、取消选择、清空和窗口间隔离。</summary>
        internal static void Run()
        {
            using (var first = new OfflineDataViewerForm())
            using (var second = new OfflineDataViewerForm())
            {
                // 1、初始为空白只读窗口，复用公共背景。
                Require(first.BackColor == FireflyTheme.WindowBack && second.BackColor == FireflyTheme.WindowBack, "公共背景");
                Require(first.ForeColor == FireflyTheme.Text && second.ForeColor == FireflyTheme.Text, "公共前景色");
                Require(first.Body.ReadOnly, "正文只读");
                Require(first.Resources.Items.Count == 0 && first.Body.Text.Length == 0
                    && first.Details.Items.Count == 0, "初始空状态");

                // 2、重复载入不产生额外数据，详情随普通样本选择更新。
                first.LoadSamples();
                first.LoadSamples();
                Require(first.Resources.Items.Count == 2 && first.Resources.SelectedIndex == 0, "重复载入");
                Require(first.Body.Text.Contains("阅读记录") && first.Details.Items.Count == 3, "首项详情");
                first.Resources.SelectedIndex = 1;
                Require(first.Body.Text == "示例展览介绍。" && first.Details.Items[0].SubItems[1].Text == "展览简介", "选择更新");
                Require(second.Resources.Items.Count == 0, "窗口隔离");

                // 3、搜索名称、类别、正文；无匹配时不保留旧内容。
                first.Search.Text = "展览";
                Require(first.Resources.Items.Count == 1 && first.Body.Text == "示例展览介绍。", "名称搜索");
                first.Search.Text = "第二条";
                Require(first.Resources.Items.Count == 1 && first.Body.Text.Contains("阅读记录"), "正文搜索");
                first.Search.Text = "普通文本";
                Require(first.Resources.Items.Count == 2 && first.Resources.SelectedIndex == 0, "类别搜索与选择保留");
                first.Search.Text = "不存在的样本";
                Require(first.Resources.Items.Count == 0 && first.Body.Text.Length == 0 &&
                    first.Details.Items.Count == 0 && first.Status.Text.Contains("无匹配"), "搜索空状态");
                first.LoadSamples();
                Require(first.Resources.Items.Count == 0 && first.Search.Text == "不存在的样本", "重载保留搜索");
                Require(second.Search.Text.Length == 0 && second.Resources.Items.Count == 0, "搜索窗口隔离");
                first.Search.Clear();
                Require(first.Resources.Items.Count == 2 && first.Resources.SelectedIndex == 0, "重置搜索");
                first.Search.Text = "展览";
                first.ClearSamples();
                Require(first.Search.Text.Length == 0 && first.Resources.Items.Count == 0 &&
                    first.Status.Text.Contains("尚未载入"), "清空同时重置搜索");
                first.LoadSamples();

                // 4、取消选择和清空分别检查，旧文字及详情不残留。
                first.Resources.SelectedIndex = -1;
                Require(first.Body.Text.Length == 0 && first.Details.Items.Count == 0
                    && first.Status.Text.Contains("尚未选择"), "取消选择");
                first.ClearSamples();
                Require(first.Resources.Items.Count == 0 && first.Body.Text.Length == 0
                    && first.Details.Items.Count == 0 && first.Status.Text.Contains("尚未载入"), "清空");
                Require(first.Status.Text == first.Status.AccessibleDescription, "辅助访问反馈");

                // 5、释放一个窗口不影响另一个窗口继续显示。
                first.Dispose();
                second.LoadSamples();
                Require(second.Resources.Items.Count == 2 && second.Body.Text.Contains("阅读记录"), "独立生命周期");
            }
        }

        /// <summary>检查实际控件状态，不满足时返回失败。</summary>
        /// <param name="condition">预期条件。</param>
        /// <param name="name">自检项目名称。</param>
        private static void Require(bool condition, string name)
        {
            if (!condition) throw new InvalidOperationException("自检失败：" + name);
        }
    }
}
