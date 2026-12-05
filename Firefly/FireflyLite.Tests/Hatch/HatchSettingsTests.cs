using System;
using System.Linq;
using FireflyLite.Model.Hatch;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Hatch
{
    /// <summary>
    /// 配置对象：默认值、复制独立性、背景来源列表的顺序与保留输入。
    /// </summary>
    [TestClass]
    public class HatchSettingsTests
    {
        [TestMethod]
        public void NewSettings_HasDocumentedDefaults()
        {
            HatchSettings settings = new HatchSettings();

            Assert.IsFalse(settings.Enabled);
            Assert.AreEqual(HatchType.Unidirectional, settings.Type);
            Assert.IsFalse(settings.CrossHatch);
            Assert.IsNotNull(settings.Contour);
            Assert.IsNotNull(settings.Geometry);
            Assert.IsNotNull(settings.Process);
            Assert.AreEqual(0, settings.Process.PenNumber);
            Assert.AreEqual(1, settings.Process.MarkCount);
            Assert.AreEqual(0.1, settings.Geometry.LineSpacing, 1e-9);
            Assert.AreEqual(0.1, settings.Geometry.LoopSpacing, 1e-9);
            Assert.AreEqual(0, settings.BackgroundSourceIds.Count);
        }

        [TestMethod]
        public void Clone_GeometryIsIndependent()
        {
            HatchSettings original = HatchTestData.Enabled(HatchType.Unidirectional);
            HatchSettings copy = original.Clone();

            copy.Geometry.Angle = 90;

            Assert.AreEqual(0, original.Geometry.Angle);
            Assert.AreNotSame(original.Geometry, copy.Geometry);
        }

        [TestMethod]
        public void Clone_ContourIsIndependent()
        {
            HatchSettings original = HatchTestData.Enabled(HatchType.Contour);
            HatchSettings copy = original.Clone();

            copy.Contour.ContourEnabled = true;

            Assert.IsFalse(original.Contour.ContourEnabled);
            Assert.AreNotSame(original.Contour, copy.Contour);
        }

        [TestMethod]
        public void Clone_ProcessIsIndependent()
        {
            HatchSettings original = HatchTestData.Enabled(HatchType.Unidirectional);
            HatchSettings copy = original.Clone();

            copy.Process.MarkCount = 5;
            copy.Process.PenNumber = 7;

            Assert.AreEqual(1, original.Process.MarkCount);
            Assert.AreEqual(0, original.Process.PenNumber);
            Assert.AreNotSame(original.Process, copy.Process);
        }

        [TestMethod]
        public void Clone_BackgroundIdListIsIndependent()
        {
            HatchSettings original = HatchTestData.Enabled(HatchType.Background);
            original.ReplaceBackgroundSources(new[] { HatchTestData.Id(1) });

            HatchSettings copy = original.Clone();
            copy.ReplaceBackgroundSources(new[] { HatchTestData.Id(2), HatchTestData.Id(3) });

            CollectionAssert.AreEqual(new[] { HatchTestData.Id(1) }, original.BackgroundSourceIds.ToList());
        }

        [TestMethod]
        public void Clone_KeepsBackgroundOrder()
        {
            HatchSettings original = HatchTestData.Enabled(HatchType.Background);
            original.ReplaceBackgroundSources(new[] { HatchTestData.Id(3), HatchTestData.Id(1), HatchTestData.Id(2) });

            HatchSettings copy = original.Clone();

            CollectionAssert.AreEqual(
                new[] { HatchTestData.Id(3), HatchTestData.Id(1), HatchTestData.Id(2) },
                copy.BackgroundSourceIds.ToList());
        }

        [TestMethod]
        public void Clone_CopiesPenNumber()
        {
            HatchSettings original = HatchTestData.Enabled(HatchType.Unidirectional);
            original.Process.PenNumber = 4;

            HatchSettings copy = original.Clone();

            Assert.AreEqual(4, copy.Process.PenNumber);
        }

        [TestMethod]
        public void Clone_CopiesPlacementsIndependently()
        {
            HatchSettings original = HatchTestData.Enabled(HatchType.Background);
            HatchBackgroundSource placement = new HatchBackgroundSource(HatchTestData.Id(1));
            placement.OffsetX = 3;
            placement.ScaleX = 2;
            original.ReplaceBackgroundSourceEntries(new[] { placement });

            HatchSettings copy = original.Clone();
            HatchBackgroundSource changed = copy.BackgroundSources[0];
            changed.OffsetX = 99;
            copy.ReplaceBackgroundSourceEntries(new[] { changed });

            Assert.AreEqual(3, original.BackgroundSources[0].OffsetX);
            Assert.AreEqual(99, copy.BackgroundSources[0].OffsetX);
            Assert.AreEqual(2, copy.BackgroundSources[0].ScaleX);
        }

        [TestMethod]
        public void BackgroundSources_ReturnedItemsDoNotChangeSettings()
        {
            // 读取返回的是快照：改写返回的对象不影响配置本身。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(1) });

            settings.BackgroundSources[0].OffsetX = 50;

            Assert.AreEqual(0, settings.BackgroundSources[0].OffsetX);
        }
        [TestMethod]
        public void ReplaceBackgroundSourceEntries_CopiesInputObjects()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            HatchBackgroundSource placement = new HatchBackgroundSource(HatchTestData.Id(1));

            settings.ReplaceBackgroundSourceEntries(new[] { placement });
            placement.OffsetX = 50;

            Assert.AreEqual(0, settings.BackgroundSources[0].OffsetX);
        }

        [TestMethod]
        public void ReplaceBackgroundSourceEntries_Null_Throws()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);

            Assert.ThrowsException<ArgumentNullException>(() => settings.ReplaceBackgroundSourceEntries(null));
        }

        [TestMethod]
        public void ReplaceBackgroundSources_ResetsPlacementsToIdentity()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            HatchBackgroundSource placement = new HatchBackgroundSource(HatchTestData.Id(1));
            placement.OffsetX = 5;
            settings.ReplaceBackgroundSourceEntries(new[] { placement });

            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(1) });

            Assert.AreEqual(0, settings.BackgroundSources[0].OffsetX);
            Assert.AreEqual(1, settings.BackgroundSources[0].ScaleX);
        }

        [TestMethod]
        public void Clone_CopiesWholeObjectCalcIndependently()
        {
            HatchSettings original = HatchTestData.Enabled(HatchType.Unidirectional);
            original.Process.WholeObjectCalc = true;

            HatchSettings copy = original.Clone();
            copy.Process.WholeObjectCalc = false;

            Assert.IsTrue(original.Process.WholeObjectCalc);
            Assert.IsFalse(copy.Process.WholeObjectCalc);
        }

        [TestMethod]
        public void Clone_IsNotTheSameObject()
        {
            HatchSettings original = HatchTestData.Enabled(HatchType.Unidirectional);

            Assert.AreNotSame(original, original.Clone());
        }

        [TestMethod]
        public void ReplaceBackgroundSources_KeepsInputOrder()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);

            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(2), HatchTestData.Id(1), HatchTestData.Id(3) });

            CollectionAssert.AreEqual(
                new[] { HatchTestData.Id(2), HatchTestData.Id(1), HatchTestData.Id(3) },
                settings.BackgroundSourceIds.ToList());
        }

        [TestMethod]
        public void ReplaceBackgroundSources_DoesNotDeduplicate()
        {
            // 输入的重复 ID 原样保留，由 HatchValidator 报告，前端不静默去重。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);

            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(1), HatchTestData.Id(1) });

            Assert.AreEqual(2, settings.BackgroundSourceIds.Count);
        }

        [TestMethod]
        public void ReplaceBackgroundSources_ReplacesPreviousList()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(1), HatchTestData.Id(2) });

            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(3) });

            CollectionAssert.AreEqual(new[] { HatchTestData.Id(3) }, settings.BackgroundSourceIds.ToList());
        }

        [TestMethod]
        public void ReplaceBackgroundSources_WithOwnList_KeepsItems()
        {
            // 用自己的列表回填自己，不能被清空。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(1), HatchTestData.Id(2) });

            settings.ReplaceBackgroundSources(settings.BackgroundSourceIds);

            CollectionAssert.AreEqual(
                new[] { HatchTestData.Id(1), HatchTestData.Id(2) },
                settings.BackgroundSourceIds.ToList());
        }

        [TestMethod]
        public void ReplaceBackgroundSources_Null_Throws()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);

            Assert.ThrowsException<ArgumentNullException>(() => settings.ReplaceBackgroundSources(null));
        }

        [TestMethod]
        public void ReplaceBackgroundSources_Empty_ClearsList()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(1) });

            settings.ReplaceBackgroundSources(Enumerable.Empty<Guid>());

            Assert.AreEqual(0, settings.BackgroundSourceIds.Count);
        }
    }
}
