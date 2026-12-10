using System.Drawing;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.Settings.Operators.Views
{
    /// <summary>
    /// 2D 和 3D 共用的只读算子页面外观。仅承载资料和显示控件，
    /// 不构造、解释、保存或执行工业视觉配置。
    /// </summary>
    internal sealed class OperatorOverviewPage : UserControl
    {
        #region 构造方法

        /// <summary>建立独立页面，复用调用方已创建的普通显示分栏。</summary>
        /// <param name="dimension">页面标题（2D 或 3D）。</param>
        /// <param name="split">独立的只读资料及显示分栏，由当前页面拥有。</param>
        /// <param name="document">原有资料浏览控件，保留其独立状态。</param>
        internal OperatorOverviewPage(string dimension, SplitContainer split, Control document)
        {
            Name = "operatorPage" + dimension;
            Dock = DockStyle.Fill;
            BackColor = FireflyTheme.ContentBack;
            Font = FireflyTheme.UiFont;

            // 1、顶部统一提供状态及文件管理入口。没有写入服务时明确禁用。
            var layout = new TableLayoutPanel
            {
                Name = "operatorLayout", Dock = DockStyle.Fill, ColumnCount = 1,
                RowCount = 3, Padding = new Padding(6), BackColor = FireflyTheme.ContentBack
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var header = new FlowLayoutPanel
            {
                Name = "operatorFileBar", Dock = DockStyle.Fill, AutoSize = true,
                AutoSizeMode = AutoSizeMode.GrowAndShrink, WrapContents = true
            };
            header.Controls.Add(new BodyLabel { Text = dimension + " 算子", Margin = new Padding(4, 8, 12, 4) });
            var browse = new SecondaryButton { Name = "browseDocuments", Text = "浏览 JSON", AutoSize = true };
            header.Controls.Add(browse);
            header.Controls.Add(CreateUnavailableButton("saveOperator", "保存"));
            header.Controls.Add(CreateUnavailableButton("saveOperatorAs", "另存为"));
            // 每个页面拥有自己的显示开关，2D 和 3D 不共享布局状态。
            var viewOnly = new CheckBox
            {
                Name = "viewOnly", Text = "仅显示预览", AccessibleName = "仅显示普通预览",
                AutoSize = true, Font = FireflyTheme.UiFont, ForeColor = FireflyTheme.Text,
                Margin = new Padding(8, 8, 4, 4)
            };
            header.Controls.Add(viewOnly);

            // 2、列表与属性只是独立的空状态布局；资料页仍可使用原有浏览工具。
            // 不把任意 JSON 内容推断成可执行算子，也不显示伪造的算子或参数。
            var tabs = new PageTabControl
            {
                Name = "operatorDetailTabs", Dock = DockStyle.Fill, ItemSize = new Size(92, 28)
            };
            var overview = new TabPage("算子概览") { Name = "operatorOverview" };
            var documents = new TabPage("资料浏览") { Name = "operatorDocuments" };
            overview.Controls.Add(CreateOverview());
            split.Panel1.Controls.Remove(document);
            documents.Controls.Add(document);
            tabs.TabPages.Add(overview);
            tabs.TabPages.Add(documents);
            split.Panel1.Controls.Add(tabs);
            // 仅折叠左侧资料栏，不移除或重建已有控件。
            viewOnly.CheckedChanged += (sender, args) => split.Panel1Collapsed = viewOnly.Checked;
            browse.Click += (sender, args) =>
            {
                // 浏览资料时恢复分栏，避免切换到一个不可见的页签。
                viewOnly.Checked = false;
                tabs.SelectedTab = documents;
            };

            // 3、页面状态不与资料浏览结果混淆，显示控件由各自的父容器释放。
            var status = new MutedLabel
            {
                Name = "operatorPageStatus", Dock = DockStyle.Fill, UseMnemonic = false,
                Text = "视觉服务未接入；算子资料仅供浏览，保存与执行不可用。"
            };
            layout.Controls.Add(header, 0, 0);
            layout.Controls.Add(split, 0, 1);
            layout.Controls.Add(status, 0, 2);
            Controls.Add(layout);
        }

        #endregion

        #region 只读布局

        /// <summary>创建无数据时的列表及属性展示布局。</summary>
        /// <returns>由概览页拥有的布局容器。</returns>
        private static Control CreateOverview()
        {
            var layout = new TableLayoutPanel
            {
                Name = "operatorOverviewLayout", Dock = DockStyle.Fill, ColumnCount = 1,
                RowCount = 5, Padding = new Padding(6), BackColor = FireflyTheme.ContentBack
            };
            layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 45));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 55));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));

            // 列标题仅用于呈现页面结构；不创建可编辑单元格或算子记录。
            layout.Controls.Add(new BodyLabel { Text = "算子列表", Font = FireflyTheme.SectionTitleFont }, 0, 0);
            layout.Controls.Add(CreateEmptySection("operatorList", "序号 / 名称 / 使能", "暂无算子资料"), 0, 1);
            layout.Controls.Add(new BodyLabel { Text = "当前算子属性", Font = FireflyTheme.SectionTitleFont }, 0, 2);
            layout.Controls.Add(CreateEmptySection("operatorProperties", "参数名称 / 类型 / 数值", "未选择算子"), 0, 3);
            layout.Controls.Add(CreateUnavailableButton("applyOperator", "应用当前算子"), 0, 4);
            return layout;
        }

        /// <summary>创建带标题及明确空状态的只读显示分组。</summary>
        /// <param name="name">分组唯一名称。</param>
        /// <param name="heading">列名称说明。</param>
        /// <param name="message">空状态提示。</param>
        /// <returns>只包含普通标签的分组。</returns>
        private static Control CreateEmptySection(string name, string heading, string message)
        {
            var section = new TableLayoutPanel
            {
                Name = name, Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 2,
                BackColor = FireflyTheme.ReferenceCanvasBack, Padding = new Padding(6)
            };
            section.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
            section.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            section.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            section.Controls.Add(new MutedLabel { Text = heading, UseMnemonic = false }, 0, 0);
            section.Controls.Add(new MutedLabel
            {
                Text = message, Dock = DockStyle.Fill, AutoSize = false,
                TextAlign = ContentAlignment.MiddleCenter, UseMnemonic = false
            }, 0, 1);
            return section;
        }

        /// <summary>构建明确不可用的页面入口，不注册操作事件。</summary>
        /// <param name="name">控件唯一名称。</param>
        /// <param name="caption">可见文字。</param>
        /// <returns>禁用的公共按钮。</returns>
        private static SecondaryButton CreateUnavailableButton(string name, string caption)
        {
            return new SecondaryButton
            {
                Name = name, Text = caption, AccessibleName = caption + "（未接入）",
                AutoSize = true, Enabled = false
            };
        }

        #endregion
    }
}
