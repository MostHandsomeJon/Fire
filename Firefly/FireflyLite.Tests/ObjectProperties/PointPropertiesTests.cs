using System;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Hatch;
using FireflyLite.Model.Objects;
using FireflyLite.Model.Projection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>
    /// 点对象：模型（位置、填充、投影、没有尺寸）和它在对象属性栏上的绑定。
    /// </summary>
    [TestClass]
    public class PointPropertiesTests
    {
        private static T Field<T>(object owner, string name)
        {
            FieldInfo field = owner.GetType().GetField(name, BindingFlags.NonPublic | BindingFlags.Instance);
            Assert.IsNotNull(field, name);
            return (T)field.GetValue(owner);
        }

        private static Form ShowOffscreen(Control content)
        {
            Form form = new Form();
            form.StartPosition = FormStartPosition.Manual;
            form.Location = new Point(-5000, 0);
            form.ClientSize = new Size(400, 900);
            content.Dock = DockStyle.Fill;
            form.Controls.Add(content);
            form.Show();
            return form;
        }

        /// <summary>
        /// 模拟用户在位置输入框里打字：直接改内部文本框，走和键盘输入一样的路径。
        /// </summary>
        private static void Type(PositionAndDimensionsControl panel, string boxName, string text)
        {
            DarkNumericUpDown box = Field<DarkNumericUpDown>(panel, boxName);
            Field<TextBox>(box, "_text").Text = text;
        }

        private static void ClickApply(PositionAndDimensionsControl panel)
        {
            Button apply = Field<Button>(panel, "_applyButton");
            Assert.IsTrue(apply.Enabled, "应用应已点亮");
            apply.PerformClick();
        }

        // ---------- 模型 ----------

        [TestMethod]
        public void NewPoint_IsAtOriginWithDisabledHatchAndProjection()
        {
            PointObject point = new PointObject();

            Assert.AreEqual(0, point.X);
            Assert.AreEqual(0, point.Y);
            Assert.AreEqual(0, point.Z);
            Assert.AreEqual(0, PointObject.Size);
            Assert.IsFalse(point.Hatch.Enabled);
            Assert.IsFalse(point.Projection.Enabled);
            Assert.AreNotEqual(Guid.Empty, point.Id);
        }

        [TestMethod]
        public void SetPosition_RejectsInvalidAndKeepsOldValues()
        {
            PointObject point = new PointObject(1, 2, 3);

            foreach (double bad in new[] { double.NaN, double.PositiveInfinity, 100001, -100001 })
            {
                try
                {
                    point.SetPosition(9, 9, bad);
                    Assert.Fail("应拒绝 " + bad);
                }
                catch (ArgumentOutOfRangeException)
                {
                }
            }

            // 整体拒绝，不能只改了一半。
            Assert.AreEqual(1, point.X);
            Assert.AreEqual(2, point.Y);
            Assert.AreEqual(3, point.Z);

            point.SetPosition(-100000, 100000, 0);
            Assert.AreEqual(-100000, point.X);
            Assert.AreEqual(100000, point.Y);
        }

        [TestMethod]
        public void HatchAndProjection_AreCopies()
        {
            PointObject point = new PointObject();

            HatchSettings hatch = point.Hatch;
            hatch.Enabled = true;
            Assert.IsFalse(point.Hatch.Enabled, "改读出来的副本不应影响点");

            hatch.Enabled = true;
            point.ReplaceHatch(hatch);
            hatch.Enabled = false;
            Assert.IsTrue(point.Hatch.Enabled, "替换时应复制传入的对象");

            ProjectionSettings projection = new ProjectionSettings { Enabled = true };
            point.ReplaceProjection(projection);
            projection.Enabled = false;
            Assert.IsTrue(point.Projection.Enabled);

            try
            {
                point.ReplaceHatch(null);
                Assert.Fail();
            }
            catch (ArgumentNullException)
            {
            }

            try
            {
                point.ReplaceProjection(null);
                Assert.Fail();
            }
            catch (ArgumentNullException)
            {
            }
        }

        [TestMethod]
        public void Clone_IsIndependentAndKeepsId()
        {
            PointObject point = new PointObject(1, 2, 3);
            HatchSettings hatch = point.Hatch;
            hatch.Enabled = true;
            point.ReplaceHatch(hatch);

            PointObject copy = point.Clone();
            copy.SetPosition(8, 8, 8);
            copy.ReplaceHatch(new HatchSettings());

            Assert.AreEqual(point.Id, copy.Id);
            Assert.AreEqual(1, point.X);
            Assert.IsTrue(point.Hatch.Enabled);
            Assert.IsFalse(copy.Hatch.Enabled);
        }

        // ---------- 绑定到属性栏 ----------

        [TestMethod]
        public void Bind_AssemblesPanelsAndLoadsPosition()
        {
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel))
            using (PointPropertiesBinder binder = new PointPropertiesBinder(panel))
            {
                binder.Bind(new PointObject(-20, 10, 19.9393));

                PositionAndDimensionsControl position = panel.PositionPanel;
                Assert.IsTrue(panel.IsShown(ObjectPropertySections.PositionAndSize));
                Assert.IsTrue(panel.IsShown(ObjectPropertySections.Hatch));
                Assert.IsTrue(panel.IsShown(ObjectPropertySections.Projection));
                Assert.IsTrue(position.HasSelection);
                Assert.AreEqual(-20, position.X);
                Assert.AreEqual(10, position.Y);
                Assert.AreEqual(19.939, position.Z, 1e-9);
                Assert.IsFalse(position.HasPending);
            }
        }

        [TestMethod]
        public void Bind_SizeIsZeroReadOnlyAndNoKeepRatio()
        {
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel))
            using (PointPropertiesBinder binder = new PointPropertiesBinder(panel))
            {
                binder.Bind(new PointObject(1, 2, 3));
                panel.SelectSection(ObjectPropertySections.PositionAndSize);
                PositionAndDimensionsControl position = panel.PositionPanel;

                Assert.AreEqual(0, position.SizeX);
                Assert.AreEqual(0, position.SizeY);
                Assert.AreEqual(0, position.SizeZ);
                foreach (string name in new[] { "_width", "_height", "_depth" })
                {
                    DarkNumericUpDown box = Field<DarkNumericUpDown>(position, name);
                    Assert.IsTrue(box.ReadOnly, name);
                    Assert.IsFalse(box.Blank, name);
                    Assert.AreEqual(0m, box.Value, name);
                }

                Assert.IsFalse(Field<Control>(position, "_keepRatio").Visible);
                Assert.IsFalse(Field<Control>(position, "_resetButton").Visible);
                Assert.IsFalse(Field<DarkNumericUpDown>(position, "_x").ReadOnly);
                Assert.IsFalse(Field<DarkNumericUpDown>(position, "_z").ReadOnly);
            }
        }

        [TestMethod]
        public void Bind_LoadsHatchAndProjectionSettings()
        {
            PointObject point = new PointObject();
            HatchSettings hatch = point.Hatch;
            hatch.Enabled = true;
            hatch.Geometry.LineSpacing = 0.25;
            point.ReplaceHatch(hatch);
            point.ReplaceProjection(new ProjectionSettings { Enabled = true, Diameter = 300 });

            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel))
            using (PointPropertiesBinder binder = new PointPropertiesBinder(panel))
            {
                int raised = 0;
                binder.PointChanged += (s, e) => raised++;

                binder.Bind(point);

                Assert.IsTrue(panel.HatchPanel.BuildSettings().Enabled);
                Assert.AreEqual(0.25, panel.HatchPanel.BuildSettings().Geometry.LineSpacing, 1e-9);
                Assert.IsTrue(panel.ProjectionPanel.BuildSettings().Enabled);
                Assert.AreEqual(300, panel.ProjectionPanel.BuildSettings().Diameter, 1e-9);
                Assert.AreEqual(0, raised, "载入不是用户修改，不应触发 PointChanged");
            }
        }

        [TestMethod]
        public void ApplyPosition_WritesBackToPointAndClearsPending()
        {
            PointObject point = new PointObject(0, 0, 0);
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel))
            using (PointPropertiesBinder binder = new PointPropertiesBinder(panel))
            {
                int raised = 0;
                binder.PointChanged += (s, e) => raised++;
                binder.Bind(point);

                panel.SelectSection(ObjectPropertySections.PositionAndSize);
                Type(panel.PositionPanel, "_x", "12.5");
                Type(panel.PositionPanel, "_y", "-3");
                Assert.IsTrue(panel.PositionPanel.HasPending);
                Assert.AreEqual(0, point.X, "没点应用前点不变");

                ClickApply(panel.PositionPanel);

                Assert.AreEqual(12.5, point.X, 1e-9);
                Assert.AreEqual(-3, point.Y, 1e-9);
                Assert.AreEqual(0, point.Z, 1e-9);
                Assert.IsFalse(panel.PositionPanel.HasPending);
                Assert.AreEqual(1, raised);
            }
        }

        [TestMethod]
        public void EditingHatchAndProjection_WritesBackToPoint()
        {
            PointObject point = new PointObject();
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel))
            using (PointPropertiesBinder binder = new PointPropertiesBinder(panel))
            {
                int raised = 0;
                binder.PointChanged += (s, e) => raised++;
                binder.Bind(point);

                Field<FlatCheckBox>(panel.HatchPanel, "_enabled").Checked = true;
                Assert.IsTrue(point.Hatch.Enabled);
                Assert.IsFalse(point.Projection.Enabled);

                Field<System.Windows.Forms.CheckBox>(panel.ProjectionPanel, "_enabled").Checked = true;
                Assert.IsTrue(point.Projection.Enabled);
                Assert.AreEqual(2, raised);
            }
        }

        [TestMethod]
        public void Rebind_SwitchesPointAndDoesNotTouchTheOldOne()
        {
            PointObject first = new PointObject(1, 1, 1);
            PointObject second = new PointObject(5, 6, 7);
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel))
            using (PointPropertiesBinder binder = new PointPropertiesBinder(panel))
            {
                binder.Bind(first);
                Type(panel.PositionPanel, "_x", "9");
                Assert.IsTrue(panel.PositionPanel.HasPending);

                binder.Bind(second);

                Assert.AreSame(second, binder.Point);
                Assert.AreEqual(5, panel.PositionPanel.X);
                Assert.IsFalse(panel.PositionPanel.HasPending, "切换对象应丢弃未应用的草稿");

                Field<FlatCheckBox>(panel.HatchPanel, "_enabled").Checked = true;
                Assert.IsTrue(second.Hatch.Enabled);
                Assert.IsFalse(first.Hatch.Enabled);
                Assert.AreEqual(1, first.X, "旧点的位置不应被草稿改动");
            }
        }

        [TestMethod]
        public void BindNull_HidesPanelsAndStopsWriting()
        {
            PointObject point = new PointObject(1, 2, 3);
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel))
            using (PointPropertiesBinder binder = new PointPropertiesBinder(panel))
            {
                binder.Bind(point);
                binder.Bind(null);

                Assert.IsNull(binder.Point);
                Assert.IsFalse(panel.IsShown(ObjectPropertySections.PositionAndSize));
                Assert.IsFalse(panel.IsShown(ObjectPropertySections.Hatch));
                Assert.IsFalse(panel.IsShown(ObjectPropertySections.Projection));
                Assert.IsFalse(panel.PositionPanel.HasSelection);

                Field<FlatCheckBox>(panel.HatchPanel, "_enabled").Checked = true;
                Assert.IsFalse(point.Hatch.Enabled);
            }
        }

        [TestMethod]
        public void Dispose_StopsListening()
        {
            PointObject point = new PointObject();
            ObjectPropertiesPanel panel = new ObjectPropertiesPanel();
            using (Form form = ShowOffscreen(panel))
            {
                PointPropertiesBinder binder = new PointPropertiesBinder(panel);
                int raised = 0;
                binder.PointChanged += (s, e) => raised++;
                binder.Bind(point);
                binder.Dispose();
                binder.Dispose();

                Field<FlatCheckBox>(panel.HatchPanel, "_enabled").Checked = true;

                Assert.AreEqual(0, raised);
                Assert.IsFalse(point.Hatch.Enabled);
            }
        }

        [TestMethod]
        public void Constructor_NullPanel_Throws()
        {
            try
            {
                new PointPropertiesBinder(null);
                Assert.Fail();
            }
            catch (ArgumentNullException)
            {
            }
        }
    }
}
