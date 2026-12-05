using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Hatch;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Hatch
{
    /// <summary>
    /// 配置校验：只检查当前可编辑参数；背景来源按 ID 判重，并定位到重复的 ID。
    /// </summary>
    [TestClass]
    public class HatchValidatorTests
    {
        [TestMethod]
        public void Validate_NullSettings_Throws()
        {
            Assert.ThrowsException<ArgumentNullException>(() => HatchValidator.Validate(null));
        }

        [TestMethod]
        public void Validate_DisabledSettings_NoIssuesEvenWithBadValues()
        {
            HatchSettings settings = new HatchSettings();
            settings.Enabled = false;
            settings.Type = HatchType.Unidirectional;
            settings.Geometry.LineSpacing = 0;
            settings.Geometry.Angle = double.NaN;

            Assert.AreEqual(0, HatchValidator.Validate(settings).Count);
        }

        [TestMethod]
        public void Validate_DefaultEnabledUnidirectional_NoIssues()
        {
            Assert.AreEqual(0, HatchValidator.Validate(HatchTestData.Enabled(HatchType.Unidirectional)).Count);
        }

        [DataTestMethod]
        [DataRow("LineSpacing0", "LineSpacingNotPositive")]
        [DataRow("LineSpacingNaN", "LineSpacingNotPositive")]
        [DataRow("AngleInfinity", "AngleNotFinite")]
        [DataRow("EdgeMarginNegative", "EdgeMarginNegative")]
        [DataRow("StartOffsetNaN", "OffsetNotFinite")]
        [DataRow("EndOffsetNaN", "OffsetNotFinite")]
        [DataRow("LineInsetNaN", "LineInsetNotFinite")]
        [DataRow("BorderLoopNegative", "BorderLoopCountNegative")]
        [DataRow("LoopSpacing0WithBorderLoops", "LoopSpacingNotPositive")]
        [DataRow("MarkCount0", "MarkCountBelowOne")]
        [DataRow("PenNumberTooLarge", "PenNumberOutOfRange")]
        [DataRow("PenNumberNegative", "PenNumberOutOfRange")]
        [DataRow("AutoRotateAngleNaN", "AutoRotateAngleNotFinite")]
        public void Validate_BadEditableValue_ReportsExpectedCode(string scenario, string expectedCode)
        {
            HatchSettings settings = BuildBadScenario(scenario);

            IReadOnlyList<HatchIssue> issues = HatchValidator.Validate(settings);

            HatchIssueCode expected = (HatchIssueCode)Enum.Parse(typeof(HatchIssueCode), expectedCode);
            Assert.IsTrue(issues.Any(issue => issue.Code == expected), "expected " + expectedCode);
        }

        [TestMethod]
        public void Validate_GreyedBackgroundParameters_NotValidated()
        {
            // 背景填充下，线间距、开始/结束偏移灰显，即使保存了非法值也不报；
            // 没有边界环时允许预设环间距，正数约束只在使用时检查。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.Geometry.LineSpacing = 0;
            settings.Geometry.StartOffset = double.NaN;
            settings.Geometry.EndOffset = double.NaN;
            settings.Geometry.BorderLoopCount = 0;
            settings.Geometry.LoopSpacing = -1;
            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(1) });

            Assert.AreEqual(0, HatchValidator.Validate(settings).Count);
        }

        [TestMethod]
        public void Validate_BackgroundEdgeMarginNegative_Reported()
        {
            // 背景填充的边距可用，非法值要报。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.Geometry.EdgeMargin = -1;
            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(1) });

            Assert.IsTrue(HatchValidator.Validate(settings).Any(issue => issue.Code == HatchIssueCode.EdgeMarginNegative));
        }

        [TestMethod]
        public void Validate_GreyedBowOffsets_NotValidated()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Bow);
            settings.Geometry.StartOffset = double.NaN;
            settings.Geometry.EndOffset = double.NaN;

            Assert.AreEqual(0, HatchValidator.Validate(settings).Count);
        }

        [TestMethod]
        public void Validate_BowLineInsetNaN_Reported()
        {
            // 弓形的直线缩进可用，非法值要报。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Bow);
            settings.Geometry.LineInset = double.NaN;

            Assert.IsTrue(HatchValidator.Validate(settings).Any(issue => issue.Code == HatchIssueCode.LineInsetNotFinite));
        }

        [TestMethod]
        public void Validate_HiddenContourAngle_NotValidated()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Contour);
            settings.Geometry.Angle = double.NaN;

            Assert.AreEqual(0, HatchValidator.Validate(settings).Count);
        }

        [TestMethod]
        public void Validate_LoopSpacingZeroWithoutBorderLoops_NotValidated()
        {
            // 没有边界环时仍可编辑环间距，允许保存为 0。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Unidirectional);
            settings.Geometry.BorderLoopCount = 0;
            settings.Geometry.LoopSpacing = 0;

            Assert.AreEqual(0, HatchValidator.Validate(settings).Count);
        }

        [TestMethod]
        public void Validate_AutoRotateOff_NaNAngleNotValidated()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Unidirectional);
            settings.Process.AutoRotateEnabled = false;
            settings.Process.AutoRotateAngle = double.NaN;

            Assert.AreEqual(0, HatchValidator.Validate(settings).Count);
        }

        [TestMethod]
        public void Validate_UnselectableType_ReportsTypeNotAvailable()
        {
            // 八个类型都可选；只有不在枚举中的数值才会报不可用。
            HatchSettings settings = HatchTestData.Enabled((HatchType)99);

            Assert.IsTrue(HatchValidator.Validate(settings).Any(issue => issue.Code == HatchIssueCode.TypeNotAvailable));
        }

        [TestMethod]
        public void Validate_PolylineAndArbitraryAngle_NoTypeIssue()
        {
            Assert.IsFalse(HatchValidator.Validate(HatchTestData.Enabled(HatchType.Polyline))
                .Any(issue => issue.Code == HatchIssueCode.TypeNotAvailable));
            Assert.IsFalse(HatchValidator.Validate(HatchTestData.Enabled(HatchType.ArbitraryAngle))
                .Any(issue => issue.Code == HatchIssueCode.TypeNotAvailable));
        }

        [TestMethod]
        public void Validate_ContourLoopSpacingZero_NotValidatedBecauseGreyed()
        {
            // 回形的环间距灰显，即使保存了 0 也不报。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Contour);
            settings.Geometry.LoopSpacing = 0;
            settings.Geometry.BorderLoopCount = 2;

            Assert.AreEqual(0, HatchValidator.Validate(settings).Count);
        }

        [TestMethod]
        public void Validate_BackgroundLineSpacingZero_NotValidatedBecauseGreyed()
        {
            // 背景填充的线间距灰显，保存的非法值不参与校验。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.Geometry.LineSpacing = 0;
            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(1) });

            Assert.AreEqual(0, HatchValidator.Validate(settings).Count);
        }

        [DataTestMethod]
        [DataRow(0, true)]
        [DataRow(255, true)]
        [DataRow(-1, false)]
        [DataRow(256, false)]
        public void Validate_PenNumber_RangeIs0To255(int penNumber, bool expectedValid)
        {
            // 笔号范围 0 到 255：边界值有效，越界值报告。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Unidirectional);
            settings.Process.PenNumber = penNumber;

            bool valid = HatchValidator.Validate(settings).Count == 0;

            Assert.AreEqual(expectedValid, valid);
        }

        [TestMethod]
        public void Validate_BackgroundEmptySourceList_ReportsEmpty()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);

            Assert.IsTrue(HatchValidator.Validate(settings).Any(issue => issue.Code == HatchIssueCode.BackgroundSourceEmpty));
        }

        [TestMethod]
        public void Validate_BackgroundDistinctIds_NoIssues()
        {
            // [A, B, C] 合法。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSources(new[] { HatchTestData.Id(1), HatchTestData.Id(2), HatchTestData.Id(3) });

            Assert.AreEqual(0, HatchValidator.Validate(settings).Count);
        }

        [TestMethod]
        public void Validate_BackgroundRepeatedId_ReportsDuplicateWithThatId()
        {
            // [A, B, A] 报重复，问题定位到 A。
            Guid a = HatchTestData.Id(1);
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSources(new[] { a, HatchTestData.Id(2), a });

            List<HatchIssue> duplicates = HatchValidator.Validate(settings)
                .Where(issue => issue.Code == HatchIssueCode.BackgroundSourceDuplicate)
                .ToList();

            Assert.AreEqual(1, duplicates.Count);
            Assert.AreEqual(a, duplicates[0].SourceId);
            Assert.AreEqual("背景曲线不能重复选择。", duplicates[0].Message);
        }

        [TestMethod]
        public void Validate_BackgroundTripleRepeat_ReportsDuplicateOnce()
        {
            Guid a = HatchTestData.Id(1);
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSources(new[] { a, a, a });

            int count = HatchValidator.Validate(settings).Count(issue => issue.Code == HatchIssueCode.BackgroundSourceDuplicate);

            Assert.AreEqual(1, count);
        }

        [TestMethod]
        public void Validate_BackgroundTwoRepeatedIds_ReportsEachId()
        {
            Guid a = HatchTestData.Id(1);
            Guid b = HatchTestData.Id(2);
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSources(new[] { a, b, a, b });

            HashSet<Guid> reported = new HashSet<Guid>(HatchValidator.Validate(settings)
                .Where(issue => issue.Code == HatchIssueCode.BackgroundSourceDuplicate)
                .Select(issue => issue.SourceId));

            CollectionAssert.AreEquivalent(new[] { a, b }, reported.ToList());
        }

        [TestMethod]
        public void Validate_BackgroundEmptyGuid_ReportsIdEmpty()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSources(new[] { Guid.Empty });

            Assert.IsTrue(HatchValidator.Validate(settings).Any(issue => issue.Code == HatchIssueCode.BackgroundSourceIdEmpty));
        }

        [TestMethod]
        public void Validate_NonBackgroundType_IgnoresSourceList()
        {
            // 非背景类型不检查来源列表，即使有重复也不报。
            Guid a = HatchTestData.Id(1);
            HatchSettings settings = HatchTestData.Enabled(HatchType.Unidirectional);
            settings.ReplaceBackgroundSources(new[] { a, a });

            Assert.AreEqual(0, HatchValidator.Validate(settings).Count);
        }

        [TestMethod]
        public void Validate_ZeroScale_ReportsPlacementInvalidWithSourceId()
        {
            Guid a = HatchTestData.Id(1);
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSourceEntries(new[] { Placement(a, 0, 1) });

            HatchIssue issue = HatchValidator.Validate(settings).Single(i => i.Code == HatchIssueCode.BackgroundPlacementInvalid);

            Assert.AreEqual(a, issue.SourceId);
        }

        [DataTestMethod]
        [DataRow(-2.0, 1.0, 0.0, 0.0)]
        [DataRow(1.0, double.NaN, 0.0, 0.0)]
        [DataRow(1.0, 1.0, double.PositiveInfinity, 0.0)]
        [DataRow(1.0, 1.0, 0.0, double.NaN)]
        public void Validate_BadScaleOrOffset_ReportsPlacementInvalid(double scaleX, double scaleY, double offsetX, double offsetY)
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            HatchBackgroundSource bad = Placement(HatchTestData.Id(1), scaleX, scaleY);
            bad.OffsetX = offsetX;
            bad.OffsetY = offsetY;
            settings.ReplaceBackgroundSourceEntries(new[] { bad });

            Assert.IsTrue(HatchValidator.Validate(settings).Any(i => i.Code == HatchIssueCode.BackgroundPlacementInvalid));
        }

        [TestMethod]
        public void Validate_ValidPlacement_NoIssue()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSourceEntries(new[] { Placement(HatchTestData.Id(1), 2, 0.5) });

            Assert.AreEqual(0, HatchValidator.Validate(settings).Count);
        }

        [TestMethod]
        public void Validate_NoOverlapOfBackgroundIsNotAnError()
        {
            // 包围盒不重叠只在界面提示，不是配置错误。这里的配置没有位置问题，只有合法变换。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);
            settings.ReplaceBackgroundSourceEntries(new[] { Placement(HatchTestData.Id(1), 1, 1) });

            Assert.AreEqual(0, HatchValidator.Validate(settings).Count);
        }

        private static HatchBackgroundSource Placement(Guid id, double scaleX, double scaleY)
        {
            HatchBackgroundSource placement = new HatchBackgroundSource(id);
            placement.ScaleX = scaleX;
            placement.ScaleY = scaleY;
            return placement;
        }

        private static HatchSettings BuildBadScenario(string scenario)
        {
            switch (scenario)
            {
                case "LineSpacing0":
                    return WithGeometry(HatchType.Unidirectional, g => g.LineSpacing = 0);
                case "LineSpacingNaN":
                    return WithGeometry(HatchType.Unidirectional, g => g.LineSpacing = double.NaN);
                case "AngleInfinity":
                    return WithGeometry(HatchType.Unidirectional, g => g.Angle = double.PositiveInfinity);
                case "EdgeMarginNegative":
                    return WithGeometry(HatchType.Unidirectional, g => g.EdgeMargin = -1);
                case "StartOffsetNaN":
                    return WithGeometry(HatchType.Unidirectional, g => g.StartOffset = double.NaN);
                case "EndOffsetNaN":
                    return WithGeometry(HatchType.Unidirectional, g => g.EndOffset = double.NaN);
                case "LineInsetNaN":
                    return WithGeometry(HatchType.Unidirectional, g => g.LineInset = double.NaN);
                case "BorderLoopNegative":
                    return WithGeometry(HatchType.Unidirectional, g => g.BorderLoopCount = -1);
                case "LoopSpacing0WithBorderLoops":
                    return WithGeometry(HatchType.Unidirectional, g =>
                    {
                        g.BorderLoopCount = 1;
                        g.LoopSpacing = 0;
                    });
                case "MarkCount0":
                    {
                        HatchSettings settings = HatchTestData.Enabled(HatchType.Unidirectional);
                        settings.Process.MarkCount = 0;
                        return settings;
                    }
                case "PenNumberTooLarge":
                    {
                        HatchSettings settings = HatchTestData.Enabled(HatchType.Unidirectional);
                        settings.Process.PenNumber = 256;
                        return settings;
                    }
                case "PenNumberNegative":
                    {
                        HatchSettings settings = HatchTestData.Enabled(HatchType.Unidirectional);
                        settings.Process.PenNumber = -1;
                        return settings;
                    }                case "AutoRotateAngleNaN":
                    {
                        HatchSettings settings = HatchTestData.Enabled(HatchType.Unidirectional);
                        settings.Process.AutoRotateEnabled = true;
                        settings.Process.AutoRotateAngle = double.NaN;
                        return settings;
                    }
                default:
                    throw new ArgumentException("未知场景: " + scenario, "scenario");
            }
        }

        private static HatchSettings WithGeometry(HatchType type, Action<HatchGeometrySettings> change)
        {
            HatchSettings settings = HatchTestData.Enabled(type);
            change(settings.Geometry);
            return settings;
        }
    }
}
