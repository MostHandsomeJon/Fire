using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Application.UI.Controls.Hatch;
using FireflyLite.Model.Hatch;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Hatch
{
    /// <summary>
    /// 填充编辑状态：载入与工作副本、背景来源列表操作、填充笔号的载入、显隐与校验的联动。
    /// 不涉及 WinForms 控件。
    /// </summary>
    [TestClass]
    public class HatchViewModelTests
    {
        [TestMethod]
        public void Load_CopiesSettings_OriginalUntouched()
        {
            HatchSettings original = HatchTestData.Enabled(HatchType.Unidirectional);
            HatchViewModel model = new HatchViewModel();

            model.Load(original, null);
            model.Geometry.Angle = 30;

            Assert.AreEqual(0, original.Geometry.Angle);
            Assert.AreNotSame(original, model.Settings);
        }

        [TestMethod]
        public void SettingsSnapshot_CannotChangeBackgroundSources()
        {
            var original = HatchTestData.Enabled(HatchType.Background);
            Guid id = HatchTestData.Id(1);
            original.ReplaceBackgroundSources(new[] { id });
            var model = new HatchViewModel();
            model.Load(original, Catalog(1));

            model.Settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(2) });

            Assert.AreEqual(id, model.BackgroundSources.Single().ObjectId);
            Assert.AreEqual(id, model.BuildSettings().BackgroundSourceIds.Single());
        }

        [TestMethod]
        public void Load_NullSource_Throws()
        {
            HatchViewModel model = new HatchViewModel();

            Assert.ThrowsException<ArgumentNullException>(() => model.Load(null, null));
        }

        [TestMethod]
        public void Load_BackgroundSources_FollowConfigOrderFromCatalog()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(3), HatchTestData.Id(1), HatchTestData.Id(2) });
            HatchViewModel model = new HatchViewModel();

            model.Load(settings, Catalog(1, 2, 3));

            CollectionAssert.AreEqual(
                new[] { "曲线 3", "曲线 1", "曲线 2" },
                model.BackgroundSources.Select(item => item.DisplayName).ToList());
        }

        [TestMethod]
        public void Load_UnknownId_KeepsPlaceholderAndId()
        {
            // 找不到的对象保留占位项，ID 不丢，用户可以移除它。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(9) });
            HatchViewModel model = new HatchViewModel();

            model.Load(settings, Catalog(1));

            Assert.AreEqual(1, model.BackgroundSources.Count);
            Assert.AreEqual(HatchTestData.Id(9), model.BackgroundSources[0].ObjectId);
            Assert.AreEqual(HatchViewModel.MissingSourceName, model.BackgroundSources[0].DisplayName);
            CollectionAssert.AreEqual(new[] { HatchTestData.Id(9) }, model.BuildSettings().BackgroundSourceIds.ToList());
        }

        [TestMethod]
        public void Load_PenNumber_IsCopiedIntoWorkingCopy()
        {
            // 工作副本独立于输入配置：修改副本不影响输入。
            HatchSettings source = HatchTestData.Enabled(HatchType.Unidirectional);
            source.Process.PenNumber = 7;
            HatchViewModel model = new HatchViewModel();

            model.Load(source, null);
            model.Process.PenNumber = 9;

            Assert.AreEqual(9, model.Process.PenNumber);
            Assert.AreEqual(7, source.Process.PenNumber);
        }

        [TestMethod]
        public void SameDisplayName_DifferentIds_AreNotDuplicates()
        {
            // 两个不同对象即使名称相同，也都是合法来源。
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(new[]
            {
                new HatchBackgroundSourceItem(HatchTestData.Id(1), "孔"),
                new HatchBackgroundSourceItem(HatchTestData.Id(2), "孔")
            });

            Assert.IsFalse(model.Validate().Any(issue => issue.Code == HatchIssueCode.BackgroundSourceDuplicate));
            CollectionAssert.AreEqual(new[] { 0 }, model.IndexesOfSource(HatchTestData.Id(1)).ToList());
        }

        [TestMethod]
        public void SetBackgroundSources_KeepsRepeatedItemsAndReportsDuplicate()
        {
            // [A, B, A]：列表保留三项，验证报告 A 重复，并能找到 A 的两个位置。
            Guid a = HatchTestData.Id(1);
            HatchViewModel model = BackgroundModel();

            model.SetBackgroundSources(new[]
            {
                new HatchBackgroundSourceItem(a, "曲线 1"),
                new HatchBackgroundSourceItem(HatchTestData.Id(2), "曲线 2"),
                new HatchBackgroundSourceItem(a, "曲线 1")
            });

            Assert.AreEqual(3, model.BackgroundSources.Count);
            List<HatchIssue> duplicates = model.Validate()
                .Where(issue => issue.Code == HatchIssueCode.BackgroundSourceDuplicate)
                .ToList();
            Assert.AreEqual(1, duplicates.Count);
            Assert.AreEqual(a, duplicates[0].SourceId);
            CollectionAssert.AreEqual(new[] { 0, 2 }, model.IndexesOfSource(a).ToList());
        }

        [TestMethod]
        public void SetBackgroundSources_NullList_Throws()
        {
            HatchViewModel model = BackgroundModel();

            Assert.ThrowsException<ArgumentNullException>(() => model.SetBackgroundSources(null));
        }

        [TestMethod]
        public void SetBackgroundSources_NullItem_Throws()
        {
            HatchViewModel model = BackgroundModel();

            Assert.ThrowsException<ArgumentException>(() =>
                model.SetBackgroundSources(new HatchBackgroundSourceItem[] { null }));
        }

        [TestMethod]
        public void SetBackgroundSources_SyncsWorkingCopyIds()
        {
            HatchViewModel model = BackgroundModel();

            model.SetBackgroundSources(Catalog(4, 5));

            CollectionAssert.AreEqual(
                new[] { HatchTestData.Id(4), HatchTestData.Id(5) },
                model.Settings.BackgroundSourceIds.ToList());
        }

        [TestMethod]
        public void MoveSourceUp_SwapsWithPrevious_AndSyncs()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1, 2, 3));

            model.MoveSourceUp(1);

            CollectionAssert.AreEqual(
                new[] { HatchTestData.Id(2), HatchTestData.Id(1), HatchTestData.Id(3) },
                model.BuildSettings().BackgroundSourceIds.ToList());
        }

        [TestMethod]
        public void MoveSourceUp_First_IsNoOp()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1, 2));

            model.MoveSourceUp(0);

            CollectionAssert.AreEqual(
                new[] { HatchTestData.Id(1), HatchTestData.Id(2) },
                model.BuildSettings().BackgroundSourceIds.ToList());
        }

        [TestMethod]
        public void MoveSourceDown_SwapsWithNext_AndSyncs()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1, 2, 3));

            model.MoveSourceDown(0);

            CollectionAssert.AreEqual(
                new[] { HatchTestData.Id(2), HatchTestData.Id(1), HatchTestData.Id(3) },
                model.BuildSettings().BackgroundSourceIds.ToList());
        }

        [TestMethod]
        public void MoveSourceDown_Last_IsNoOp()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1, 2));

            model.MoveSourceDown(1);

            CollectionAssert.AreEqual(
                new[] { HatchTestData.Id(1), HatchTestData.Id(2) },
                model.BuildSettings().BackgroundSourceIds.ToList());
        }

        [TestMethod]
        public void MoveSource_OutOfRange_Throws()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1));

            Assert.ThrowsException<ArgumentOutOfRangeException>(() => model.MoveSourceUp(-1));
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => model.MoveSourceDown(1));
        }

        [TestMethod]
        public void RemoveSourceAt_RemovesAndSyncs()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1, 2, 3));

            model.RemoveSourceAt(1);

            CollectionAssert.AreEqual(
                new[] { HatchTestData.Id(1), HatchTestData.Id(3) },
                model.BuildSettings().BackgroundSourceIds.ToList());
        }

        [TestMethod]
        public void RemoveSourceAt_OutOfRange_Throws()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1));

            Assert.ThrowsException<ArgumentOutOfRangeException>(() => model.RemoveSourceAt(5));
        }

        [TestMethod]
        public void RemoveSourceAt_OneOfDuplicates_ClearsDuplicateIssue()
        {
            Guid a = HatchTestData.Id(1);
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(new[]
            {
                new HatchBackgroundSourceItem(a, "曲线 1"),
                new HatchBackgroundSourceItem(a, "曲线 1")
            });

            model.RemoveSourceAt(1);

            Assert.IsFalse(model.Validate().Any(issue => issue.Code == HatchIssueCode.BackgroundSourceDuplicate));
        }

        [TestMethod]
        public void BuildSettings_ReturnsCopy()
        {
            HatchViewModel model = BackgroundModel();
            HatchSettings built = model.BuildSettings();

            built.Geometry.Angle = 45;

            Assert.AreEqual(0, model.Geometry.Angle);
        }

        [TestMethod]
        public void PenNumber_NewViewModel_DefaultsToZero()
        {
            HatchViewModel model = new HatchViewModel();
            model.Load(HatchTestData.Enabled(HatchType.Unidirectional), null);

            Assert.AreEqual(0, model.Process.PenNumber);
        }

        [TestMethod]
        public void PenNumber_EditableOnlyWhenEnabled()
        {
            HatchViewModel model = new HatchViewModel();
            model.Load(HatchTestData.Enabled(HatchType.Unidirectional), null);
            Assert.IsTrue(model.IsEditable(HatchParameter.PenNumber), "enabled");

            model.Enabled = false;
            Assert.IsFalse(model.IsEditable(HatchParameter.PenNumber), "disabled");
        }
        [TestMethod]
        public void Validate_FollowsWorkingCopyEdits()
        {
            HatchViewModel model = new HatchViewModel();
            model.Load(HatchTestData.Enabled(HatchType.Unidirectional), null);
            Assert.AreEqual(0, model.Validate().Count);

            model.Geometry.LineSpacing = 0;

            Assert.IsTrue(model.Validate().Any(issue => issue.Code == HatchIssueCode.LineSpacingNotPositive));
        }

        [TestMethod]
        public void OutlineOnce_IsVisibleAndEditableInContourMode()
        {
            HatchViewModel model = new HatchViewModel();
            model.Load(HatchTestData.Enabled(HatchType.Contour), null);
            Assert.IsTrue(model.IsVisible(HatchParameter.OutlineOnce));
            Assert.IsTrue(model.IsEditable(HatchParameter.OutlineOnce));
        }

        [TestMethod]
        public void Editability_DisabledFillMakesEverythingReadOnly()
        {
            HatchViewModel model = new HatchViewModel();
            model.Load(HatchTestData.Enabled(HatchType.Unidirectional), null);
            Assert.IsTrue(model.IsEditable(HatchParameter.Angle));

            model.Enabled = false;

            Assert.IsFalse(model.IsEditable(HatchParameter.Angle));
        }

        [TestMethod]
        public void Load_PolylineConfig_NoTypeIssue()
        {
            // 折线已在界面中可选，载入不再报类型不可用。
            HatchViewModel model = new HatchViewModel();
            model.Load(HatchTestData.Enabled(HatchType.Polyline), null);

            Assert.IsFalse(model.Validate().Any(issue => issue.Code == HatchIssueCode.TypeNotAvailable));
        }

        [TestMethod]
        public void Load_OutOfRangeType_ReportsTypeNotAvailable()
        {
            HatchViewModel model = new HatchViewModel();
            model.Load(HatchTestData.Enabled((HatchType)99), null);

            Assert.IsTrue(model.Validate().Any(issue => issue.Code == HatchIssueCode.TypeNotAvailable));
        }

        [TestMethod]
        public void Visibility_PolylineGreyedOffsetIsShownButNotEditable()
        {
            HatchViewModel model = new HatchViewModel();
            model.Load(HatchTestData.Enabled(HatchType.Polyline), null);

            Assert.IsTrue(model.IsVisible(HatchParameter.StartOffset));
            Assert.IsFalse(model.IsEditable(HatchParameter.StartOffset));
        }

        [TestMethod]
        public void SetSourcePlacement_UpdatesItemAndWorkingCopy()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1, 2));

            model.SetSourcePlacement(1, Placement(2, 5, 6, 2, 3));

            Assert.AreEqual(5, model.BackgroundSources[1].Placement.OffsetX);
            Assert.AreEqual(3, model.Settings.BackgroundSources[1].ScaleY);
            Assert.AreEqual(1, model.BackgroundSources[0].Placement.ScaleX, "other item untouched");
        }

        [TestMethod]
        public void SetSourcePlacement_DoesNotTouchInputSettings()
        {
            HatchSettings source = HatchTestData.Enabled(HatchType.Background);
            source.ReplaceBackgroundSources(new[] { HatchTestData.Id(1) });
            HatchViewModel model = new HatchViewModel();
            model.Load(source, Catalog(1));

            model.SetSourcePlacement(0, Placement(1, 9, 9, 2, 2));

            Assert.AreEqual(0, source.BackgroundSources[0].OffsetX);
            Assert.AreEqual(1, source.BackgroundSources[0].ScaleX);
        }

        [TestMethod]
        public void SetSourcePlacement_WrongId_Throws()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1));

            Assert.ThrowsException<ArgumentException>(() => model.SetSourcePlacement(0, Placement(2, 0, 0, 1, 1)));
        }

        [TestMethod]
        public void SetSourcePlacement_OutOfRangeOrNull_Throws()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1));

            Assert.ThrowsException<ArgumentOutOfRangeException>(() => model.SetSourcePlacement(3, Placement(1, 0, 0, 1, 1)));
            Assert.ThrowsException<ArgumentNullException>(() => model.SetSourcePlacement(0, null));
        }

        [TestMethod]
        public void MoveSource_CarriesPlacementWithTheCurve()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1, 2, 3));
            model.SetSourcePlacement(0, Placement(1, 7, 0, 1, 1));

            model.MoveSourceDown(0);

            Assert.AreEqual(HatchTestData.Id(1), model.BackgroundSources[1].ObjectId);
            Assert.AreEqual(7, model.BackgroundSources[1].Placement.OffsetX);
            Assert.AreEqual(7, model.Settings.BackgroundSources[1].OffsetX);
            Assert.AreEqual(0, model.Settings.BackgroundSources[0].OffsetX);
        }

        [TestMethod]
        public void RemoveSource_KeepsPlacementOfRemainingCurves()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1, 2, 3));
            model.SetSourcePlacement(2, Placement(3, 4, 4, 1, 1));

            model.RemoveSourceAt(0);

            Assert.AreEqual(HatchTestData.Id(3), model.Settings.BackgroundSources[1].SourceId);
            Assert.AreEqual(4, model.Settings.BackgroundSources[1].OffsetX);
        }

        [TestMethod]
        public void SetBackgroundSources_ReusesPlacementForSameId()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1, 2));
            model.SetSourcePlacement(0, Placement(1, 8, 8, 1, 1));

            // 重新选择：曲线 1 保留原变换，曲线 3 是新的。
            model.SetBackgroundSources(Catalog(1, 3));

            Assert.AreEqual(8, model.Settings.BackgroundSources[0].OffsetX);
            Assert.AreEqual(0, model.Settings.BackgroundSources[1].OffsetX);
        }

        [TestMethod]
        public void Load_CarriesPlacementIntoList()
        {
            HatchSettings source = HatchTestData.Enabled(HatchType.Background);
            source.ReplaceBackgroundSourceEntries(new[] { Placement(2, 3, 0, 1, 1), Placement(1, 0, 0, 2, 2) });
            HatchViewModel model = new HatchViewModel();

            model.Load(source, Catalog(1, 2));

            Assert.AreEqual(3, model.BackgroundSources[0].Placement.OffsetX);
            Assert.AreEqual(2, model.BackgroundSources[1].Placement.ScaleX);
        }

        [TestMethod]
        public void BuildSettings_IncludesPlacement()
        {
            HatchViewModel model = BackgroundModel();
            model.SetBackgroundSources(Catalog(1));
            model.SetSourcePlacement(0, Placement(1, 1, 2, 3, 4));

            HatchSettings built = model.BuildSettings();

            Assert.AreEqual(3, built.BackgroundSources[0].ScaleX);
            Assert.AreEqual(4, built.BackgroundSources[0].ScaleY);
        }

        private static HatchBackgroundSource Placement(int number, double offsetX, double offsetY, double scaleX, double scaleY)
        {
            HatchBackgroundSource placement = new HatchBackgroundSource(HatchTestData.Id(number));
            placement.OffsetX = offsetX;
            placement.OffsetY = offsetY;
            placement.ScaleX = scaleX;
            placement.ScaleY = scaleY;
            return placement;
        }

        /// <summary>
        /// 一个背景填充的空模型。
        /// </summary>
        private static HatchViewModel BackgroundModel()
        {
            HatchViewModel model = new HatchViewModel();
            model.Load(HatchTestData.Enabled(HatchType.Background), null);
            return model;
        }

        /// <summary>
        /// 生成候选对象，名称为「曲线 N」。
        /// </summary>
        private static List<HatchBackgroundSourceItem> Catalog(params int[] numbers)
        {
            List<HatchBackgroundSourceItem> items = new List<HatchBackgroundSourceItem>();
            foreach (int number in numbers)
            {
                items.Add(new HatchBackgroundSourceItem(HatchTestData.Id(number), "曲线 " + number));
            }

            return items;
        }
    }
}
