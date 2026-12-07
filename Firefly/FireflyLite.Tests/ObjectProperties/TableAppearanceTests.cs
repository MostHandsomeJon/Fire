using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.Theming;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>正式公共列表、表格样式与业务原生交互的离线契约。</summary>
    [TestClass]
    public sealed class TableAppearanceTests
    {
        /// <summary>列表状态优先级固定，禁用不修改选择身份。</summary>
        [TestMethod]
        public void List_ThemeStatesAndNativeContract()
        {
            using (var list = new ListProbe())
            {
                Assert.IsInstanceOfType(list, typeof(ListView));
                Assert.IsTrue(list.OwnerDraw);
                Assert.AreEqual(View.Details, list.View);
                Assert.IsTrue(list.FullRowSelect);
                Assert.IsFalse(list.HideSelection);
                Assert.AreEqual(FireflyTheme.ContentBack, list.BackgroundFor(0, false, false));
                Assert.AreEqual(FireflyTheme.GridRowAlt, list.BackgroundFor(1, false, false));
                Assert.AreEqual(FireflyTheme.ListHoverBack, list.BackgroundFor(1, false, true));
                Assert.AreEqual(FireflyTheme.SelectionBack, list.BackgroundFor(1, true, true));
                list.Enabled = false;
                Assert.AreEqual(FireflyTheme.ListDisabledBack, list.BackgroundFor(1, true, true));
            }
        }

        /// <summary>直接对真实公共表头绘制，核验深色像素与原生列身份。</summary>
        [TestMethod]
        public void List_HeaderPaintUsesSharedTheme()
        {
            using (var list = new ListProbe { HeaderStyle = ColumnHeaderStyle.Nonclickable })
            using (var bitmap = new Bitmap(160, 30))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                var header = list.Columns.Add("名称", 160);
                graphics.Clear(Color.White);
                list.RenderHeader(graphics, header, new Rectangle(0, 0, 160, 30));
                Assert.AreEqual(FireflyTheme.GridHeaderBack.ToArgb(), bitmap.GetPixel(5, 5).ToArgb());
                Assert.AreEqual("名称", list.Columns[0].Text);
            }
        }

        /// <summary>复用公共主题不会覆盖原表格的编辑、增删及选择配置。</summary>
        [TestMethod]
        public void Grid_ThemePreservesEditAndSelectionBehavior()
        {
            using (var grid = new DataGridView())
            {
                grid.AllowUserToAddRows = true;
                grid.AllowUserToDeleteRows = false;
                grid.SelectionMode = DataGridViewSelectionMode.CellSelect;
                grid.MultiSelect = true;
                grid.ReadOnly = false;
                grid.AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.None;
                grid.Columns.Add("name", "名称");
                grid.Rows.Add("原值");
                DataTableGrid.ApplyTheme(grid, true);
                DataTableGrid.ApplyTheme(grid, true);
                Assert.IsTrue(grid.AllowUserToAddRows);
                Assert.IsFalse(grid.AllowUserToDeleteRows);
                Assert.IsTrue(grid.MultiSelect);
                Assert.IsFalse(grid.ReadOnly);
                Assert.AreEqual(DataGridViewSelectionMode.CellSelect, grid.SelectionMode);
                Assert.AreEqual(DataGridViewAutoSizeColumnsMode.None, grid.AutoSizeColumnsMode);
                Assert.AreEqual("原值", grid.Rows[0].Cells[0].Value);
                Assert.AreEqual(FireflyTheme.GridHeaderBack, grid.ColumnHeadersDefaultCellStyle.BackColor);
                Assert.AreEqual(FireflyTheme.SelectionBack, grid.RowHeadersDefaultCellStyle.SelectionBackColor);
                Assert.AreEqual(FireflyTheme.GridRowAlt, grid.AlternatingRowsDefaultCellStyle.BackColor);
            }
        }

        /// <summary>正式对象属性页的四张表均使用公共配色，保持原生编辑类型和各自增删规则。</summary>
        [TestMethod]
        public void PropertyTables_UseSharedThemeWithoutChangingRowRules()
        {
            using (var panel = new ObjectPropertiesPanel())
            {
                var primitive = Table(panel.PrimitiveDetailsPanel, "_grid");
                Assert.IsFalse(primitive.AllowUserToAddRows);
                Assert.IsFalse(primitive.AllowUserToDeleteRows);
                foreach (var grid in new[] { Table(panel.TextPanel, "_variables"),
                    Table(panel.BarcodePanel, "_variables"), Table(panel.ImagePanel, "_layers") })
                {
                    Assert.IsTrue(grid.AllowUserToAddRows);
                    Assert.IsTrue(grid.AllowUserToDeleteRows);
                    Assert.AreEqual(FireflyTheme.GridHeaderBack, grid.ColumnHeadersDefaultCellStyle.BackColor);
                    Assert.AreEqual(FireflyTheme.SelectionText, grid.AlternatingRowsDefaultCellStyle.SelectionForeColor);
                }
            }
        }

        /// <summary>读取实际业务表格，不构造替代控件。</summary>
        private static DataGridView Table(object owner, string name)
        {
            var field = owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name);
            return (DataGridView)field.GetValue(owner);
        }

        /// <summary>开放受保护的绘制和状态方法供真实控件离线测试。</summary>
        private sealed class ListProbe : DetailListView
        {
            public Color BackgroundFor(int index, bool selected, bool hovered)
            {
                return ResolveRowBackground(index, selected, hovered);
            }
            public void RenderHeader(Graphics graphics, ColumnHeader header, Rectangle bounds)
            {
                OnDrawColumnHeader(new DrawListViewColumnHeaderEventArgs(graphics, bounds, 0, header,
                    ListViewItemStates.Default, ForeColor, BackColor, Font));
            }
        }
    }
}
