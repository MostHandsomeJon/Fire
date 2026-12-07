using System;
using System.Collections.Generic;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.Main.Views;
using FireflyLite.Application.UI.ControlStyle;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>限定普通工程文档主界面区域，不启动 Shell 或连接任何设备。</summary>
    [TestClass]
    public sealed class MainProjectViewTests
    {
        /// <summary>首次进入无工程时，列表及摘要为空，编辑入口禁用。</summary>
        [TestMethod]
        public void MainProject_InitialEmptySummary()
        {
            using (var view = new MainView())
            {
                var choices = Field<DarkComboBox>(view, "darkComboBox1");
                Assert.AreEqual(0, choices.Items.Count);
                Assert.IsNull(view.SelectedProjectPath);
                Assert.IsFalse(Field<Control>(view, "_editProjectButton").Enabled);
                Assert.AreEqual("—", Field<Label>(view, "currentProjectValue").Text);
                Assert.AreEqual("0 个", Field<Label>(view, "objectCountValue").Text);
            }
        }

        /// <summary>同名工程按路径区分；程序刷新不触发用户选择意图。</summary>
        [TestMethod]
        public void MainProject_ChoicesPreservePathIdentityAndSilentRefresh()
        {
            using (var view = new MainView())
            {
                var choices = Field<DarkComboBox>(view, "darkComboBox1");
                const string first = @"C:\Examples\A.firefly";
                const string second = @"C:\Examples\B.firefly";
                var entries = new[]
                {
                    new KeyValuePair<string, string>(first, "同名工程"),
                    new KeyValuePair<string, string>(second, "同名工程")
                };
                int events = 0;
                view.SelectProjectRequested += (sender, args) => events++;
                // 1、使用不同路径模拟正式索引，不读取任何外部文件。
                view.SetProjectChoices(entries, second);
                Assert.AreEqual(2, choices.Items.Count);
                Assert.AreEqual(second, view.SelectedProjectPath);
                StringAssert.Contains(choices.Items[0].ToString(), first);
                StringAssert.Contains(choices.Items[1].ToString(), second);
                Assert.AreEqual(0, events);
                // 2、模拟控件已提交选择的回调，仅验证意图转发。
                choices.SelectedIndex = 0;
                Assert.AreEqual(0, events);
                typeof(MainView).GetMethod("OnProjectChoiceCommitted", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(view, new object[] { choices, EventArgs.Empty });
                Assert.AreEqual(1, events);
                Assert.AreEqual(first, view.SelectedProjectPath);
                // 3、模拟宿主取消切换后恢复正式选中项，不再次触发选择。
                view.SetProjectChoices(entries, second);
                Assert.AreEqual(second, view.SelectedProjectPath);
                Assert.AreEqual(1, events);
            }
        }

        /// <summary>摘要刷新只改变描述区域，不清空已有工程选择列表。</summary>
        [TestMethod]
        public void MainProject_SummaryDoesNotClearChoices()
        {
            using (var view = new MainView())
            {
                const string path = @"C:\Examples\Document.firefly";
                view.SetProjectChoices(new[] { new KeyValuePair<string, string>(path, "示例") }, path);
                view.SetProject("示例", "样品材质", "蓝色", "12 × 8 × 6 mm", 3);
                // 1、正式普通文档描述完整投影到现有标签。
                Assert.AreEqual("样品材质", Field<Label>(view, "currentProjectValue").Text);
                Assert.AreEqual("蓝色", Field<Label>(view, "modelSourceValue").Text);
                Assert.AreEqual("12 × 8 × 6 mm", Field<Label>(view, "workpieceSizeValue").Text);
                Assert.AreEqual("3 个", Field<Label>(view, "objectCountValue").Text);
                Assert.IsTrue(Field<Control>(view, "_editProjectButton").Enabled);
                // 2、摘要变化不重复登记或清空工程索引。
                Assert.AreEqual(1, Field<DarkComboBox>(view, "darkComboBox1").Items.Count);
                Assert.AreEqual(path, view.SelectedProjectPath);
                view.SetProject(null, "—", "—", "—", 0);
                Assert.IsFalse(Field<Control>(view, "_editProjectButton").Enabled);
                Assert.AreEqual(1, Field<DarkComboBox>(view, "darkComboBox1").Items.Count);
            }
        }

        /// <summary>读取真实窗体控件，确保测试失败时能定位缺失或类型错误的字段。</summary>
        private static T Field<T>(MainView view, string name) where T : class
        {
            var field = typeof(MainView).GetField(name, BindingFlags.Instance | BindingFlags.NonPublic);
            Assert.IsNotNull(field, name);
            var value = field.GetValue(view) as T;
            Assert.IsNotNull(value, name);
            return value;
        }
    }
}
