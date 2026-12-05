using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Hatch;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Hatch
{
    /// <summary>
    /// 界面能力规则：可选类型、三态矩阵（隐藏/灰显/可用）、可编辑条件。
    /// 这些是产品规则，改动时应同时更新这里的期望值。
    /// </summary>
    [TestClass]
    public class HatchUiCapabilitiesTests
    {
        /// <summary>
        /// 界面可选类型的期望顺序，与 HatchModeSelector 的 4 列 2 行排列一致（从左到右，从上到下）。
        /// </summary>
        private static readonly HatchType[] ExpectedSelectable =
        {
            HatchType.Unidirectional,
            HatchType.Bidirectional,
            HatchType.Polyline,
            HatchType.ArbitraryAngle,
            HatchType.Contour,
            HatchType.Bow,
            HatchType.OptimizedBow,
            HatchType.Background
        };

        [TestMethod]
        public void SelectableTypes_HasExactlyEightItems()
        {
            Assert.AreEqual(8, HatchUiCapabilities.SelectableTypes.Count);
        }

        [TestMethod]
        public void SelectableTypes_HasNoDuplicates()
        {
            List<HatchType> types = HatchUiCapabilities.SelectableTypes.ToList();
            Assert.AreEqual(types.Count, types.Distinct().Count());
        }

        [TestMethod]
        public void SelectableTypes_OrderMatchesSelectorLayout()
        {
            CollectionAssert.AreEqual(ExpectedSelectable, HatchUiCapabilities.SelectableTypes.ToList());
        }

        [TestMethod]
        public void SelectableTypes_AreAllSelectable()
        {
            foreach (HatchType type in HatchUiCapabilities.SelectableTypes)
            {
                Assert.IsTrue(HatchUiCapabilities.IsSelectable(type), type.ToString());
            }
        }

        [TestMethod]
        public void IsSelectable_OutOfRangeValue_ReturnsFalse()
        {
            Assert.IsFalse(HatchUiCapabilities.IsSelectable((HatchType)99));
        }

        [TestMethod]
        public void UnselectableType_HidesEveryParameter()
        {
            // 不在界面列表中的类型值（例如写错的工程数据）所有参数都隐藏。
            foreach (HatchParameter parameter in Enum.GetValues(typeof(HatchParameter)))
            {
                Assert.AreEqual(HatchParameterState.Hidden, HatchUiCapabilities.GetState((HatchType)99, parameter), parameter.ToString());
            }
        }

        [TestMethod]
        public void HatchType_NumericValuesAreStable()
        {
            // 数值写入工程文件，只能在末尾追加，不能重排。
            Assert.AreEqual(0, (int)HatchType.Unidirectional);
            Assert.AreEqual(1, (int)HatchType.Bidirectional);
            Assert.AreEqual(2, (int)HatchType.Contour);
            Assert.AreEqual(3, (int)HatchType.Bow);
            Assert.AreEqual(4, (int)HatchType.OptimizedBow);
            Assert.AreEqual(5, (int)HatchType.Background);
            Assert.AreEqual(6, (int)HatchType.Polyline);
            Assert.AreEqual(7, (int)HatchType.ArbitraryAngle);
        }

        [DataTestMethod]
        // 回形：交叉、平均分布、自动旋转、填充角度、对象整体计算灰显；线间距可用。
        [DataRow("Contour", "ContourEnabled", "Enabled")]
        [DataRow("Contour", "ContourFirst", "Enabled")]
        [DataRow("Contour", "OutlineOnce", "Enabled")]
        [DataRow("Contour", "Angle", "Disabled")]
        [DataRow("Contour", "LineSpacing", "Enabled")]
        [DataRow("Contour", "EdgeMargin", "Enabled")]
        [DataRow("Contour", "EvenDistribution", "Disabled")]
        [DataRow("Contour", "StartOffset", "Disabled")]
        [DataRow("Contour", "EndOffset", "Disabled")]
        [DataRow("Contour", "LineInset", "Disabled")]
        [DataRow("Contour", "BorderLoopCount", "Disabled")]
        [DataRow("Contour", "LoopSpacing", "Disabled")]
        [DataRow("Contour", "CrossHatch", "Disabled")]
        [DataRow("Contour", "AutoRotate", "Disabled")]
        [DataRow("Contour", "AutoRotateAngle", "Disabled")]
        [DataRow("Contour", "WholeObjectCalc", "Disabled")]
        [DataRow("Contour", "PenNumber", "Enabled")]
        [DataRow("Contour", "MarkCount", "Enabled")]
        [DataRow("Contour", "BackgroundSources", "Hidden")]
        // 背景填充（高清截图）：对象整体计算、交叉、角度、线间距、平均分布、偏移、自动旋转灰显；
        // 绕边、边距、边界环数、环间距可用，直线缩进灰显。
        [DataRow("Background", "ContourEnabled", "Enabled")]
        [DataRow("Background", "ContourFirst", "Enabled")]
        [DataRow("Background", "OutlineOnce", "Enabled")]
        [DataRow("Background", "Angle", "Disabled")]
        [DataRow("Background", "LineSpacing", "Disabled")]
        [DataRow("Background", "EdgeMargin", "Enabled")]
        [DataRow("Background", "EvenDistribution", "Disabled")]
        [DataRow("Background", "StartOffset", "Disabled")]
        [DataRow("Background", "EndOffset", "Disabled")]
        [DataRow("Background", "LineInset", "Disabled")]
        [DataRow("Background", "BorderLoopCount", "Enabled")]
        [DataRow("Background", "LoopSpacing", "Enabled")]
        [DataRow("Background", "CrossHatch", "Disabled")]
        [DataRow("Background", "AutoRotate", "Disabled")]
        [DataRow("Background", "AutoRotateAngle", "Disabled")]
        [DataRow("Background", "WholeObjectCalc", "Disabled")]
        [DataRow("Background", "PenNumber", "Enabled")]
        [DataRow("Background", "MarkCount", "Enabled")]
        [DataRow("Background", "BackgroundSources", "Enabled")]
        // 折线（高清截图）：只有开始/结束偏移灰显；直线缩进、边界环数、环间距可用。
        [DataRow("Polyline", "Angle", "Enabled")]
        [DataRow("Polyline", "LineSpacing", "Enabled")]
        [DataRow("Polyline", "EdgeMargin", "Enabled")]
        [DataRow("Polyline", "CrossHatch", "Enabled")]
        [DataRow("Polyline", "StartOffset", "Disabled")]
        [DataRow("Polyline", "EndOffset", "Disabled")]
        [DataRow("Polyline", "LineInset", "Enabled")]
        [DataRow("Polyline", "BorderLoopCount", "Enabled")]
        [DataRow("Polyline", "LoopSpacing", "Enabled")]
        [DataRow("Polyline", "WholeObjectCalc", "Enabled")]
        [DataRow("Polyline", "BackgroundSources", "Hidden")]
        // 任意角度（高清截图）：与折线一致，开始/结束偏移灰显，直线缩进可用。
        [DataRow("ArbitraryAngle", "Angle", "Enabled")]
        [DataRow("ArbitraryAngle", "StartOffset", "Disabled")]
        [DataRow("ArbitraryAngle", "EndOffset", "Disabled")]
        [DataRow("ArbitraryAngle", "LineInset", "Enabled")]
        [DataRow("ArbitraryAngle", "BorderLoopCount", "Enabled")]
        [DataRow("ArbitraryAngle", "LoopSpacing", "Enabled")]
        [DataRow("ArbitraryAngle", "CrossHatch", "Enabled")]
        // 直线类与弓形类。
        [DataRow("Unidirectional", "LineInset", "Enabled")]
        [DataRow("Unidirectional", "BackgroundSources", "Hidden")]
        [DataRow("Bidirectional", "CrossHatch", "Enabled")]
        [DataRow("Unidirectional", "StartOffset", "Enabled")]
        [DataRow("Bidirectional", "EndOffset", "Enabled")]
        // 弓形与优化弓形（高清截图）：偏移灰显，直线缩进、边界环数、环间距可用。
        [DataRow("Bow", "LineInset", "Enabled")]
        [DataRow("Bow", "StartOffset", "Disabled")]
        [DataRow("Bow", "EndOffset", "Disabled")]
        [DataRow("Bow", "BorderLoopCount", "Enabled")]
        [DataRow("Bow", "LoopSpacing", "Enabled")]
        [DataRow("Bow", "OutlineOnce", "Enabled")]
        [DataRow("OptimizedBow", "AutoRotateAngle", "Enabled")]
        [DataRow("OptimizedBow", "LineInset", "Enabled")]
        [DataRow("OptimizedBow", "StartOffset", "Disabled")]
        [DataRow("OptimizedBow", "EndOffset", "Disabled")]
        public void GetState_MatchesMatrix(string type, string parameter, string expected)
        {
            HatchType hatchType = (HatchType)Enum.Parse(typeof(HatchType), type);
            HatchParameter hatchParameter = (HatchParameter)Enum.Parse(typeof(HatchParameter), parameter);
            HatchParameterState expectedState = (HatchParameterState)Enum.Parse(typeof(HatchParameterState), expected);

            Assert.AreEqual(expectedState, HatchUiCapabilities.GetState(hatchType, hatchParameter));
        }

        [DataTestMethod]
        [DataRow("Contour", "Angle", true)]
        [DataRow("Contour", "OutlineOnce", true)]
        [DataRow("Contour", "BackgroundSources", false)]
        [DataRow("Background", "LineSpacing", true)]
        [DataRow("Background", "StartOffset", true)]
        [DataRow("Background", "EdgeMargin", true)]
        [DataRow("Background", "LineInset", true)]
        [DataRow("Polyline", "LineInset", true)]
        public void IsVisible_DisabledStillShown_HiddenNot(string type, string parameter, bool expected)
        {
            HatchType hatchType = (HatchType)Enum.Parse(typeof(HatchType), type);
            HatchParameter hatchParameter = (HatchParameter)Enum.Parse(typeof(HatchParameter), parameter);

            Assert.AreEqual(expected, HatchUiCapabilities.IsVisible(hatchType, hatchParameter));
        }

        [TestMethod]
        public void IsEditable_DisabledSettings_NothingEditable()
        {
            // 关闭填充时，即使参数可见，也全部不可编辑。
            HatchSettings settings = new HatchSettings();
            settings.Enabled = false;
            settings.Type = HatchType.Unidirectional;

            foreach (HatchParameter parameter in Enum.GetValues(typeof(HatchParameter)))
            {
                Assert.IsFalse(HatchUiCapabilities.IsEditable(settings, parameter), parameter.ToString());
            }
        }

        [TestMethod]
        public void IsEditable_GreyedParameter_NotEditableEvenWhenFillEnabled()
        {
            // 灰显参数即使填充已启用也不能编辑。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Contour);
            settings.Geometry.BorderLoopCount = 2;

            Assert.IsFalse(HatchUiCapabilities.IsEditable(settings, HatchParameter.Angle));
            Assert.IsFalse(HatchUiCapabilities.IsEditable(settings, HatchParameter.CrossHatch));
            Assert.IsFalse(HatchUiCapabilities.IsEditable(settings, HatchParameter.WholeObjectCalc));
            Assert.IsFalse(HatchUiCapabilities.IsEditable(settings, HatchParameter.LoopSpacing));
        }

        [TestMethod]
        public void IsEditable_ContourLineSpacing_Editable()
        {
            // 回形的线间距截图中可用。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Contour);

            Assert.IsTrue(HatchUiCapabilities.IsEditable(settings, HatchParameter.LineSpacing));
        }

        [TestMethod]
        public void IsEditable_BackgroundLineSpacing_NotEditable()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Background);

            Assert.IsFalse(HatchUiCapabilities.IsEditable(settings, HatchParameter.LineSpacing));
        }

        [TestMethod]
        public void IsEditable_HiddenParameter_NotEditableEvenWhenEnabled()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Contour);

            Assert.IsFalse(HatchUiCapabilities.IsEditable(settings, HatchParameter.BackgroundSources));
        }

        [TestMethod]
        public void IsEditable_NullSettings_ReturnsFalse()
        {
            Assert.IsFalse(HatchUiCapabilities.IsEditable(null, HatchParameter.Angle));
        }

        [DataTestMethod]
        [DataRow(false, false)]
        [DataRow(true, false)]
        [DataRow(false, true)]
        [DataRow(true, true)]
        public void IsEditable_ContourFirst_IndependentOfContourAndOutline(bool contour, bool outline)
        {
            // 「轮廓优先」与「使能轮廓」「绕边一次」没有必然联系，任何组合下都可编辑。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Unidirectional);
            settings.Contour.ContourEnabled = contour;
            settings.Contour.OutlineOnce = outline;

            Assert.IsTrue(HatchUiCapabilities.IsEditable(settings, HatchParameter.ContourFirst));
        }

        [TestMethod]
        public void IsEditable_LoopSpacing_NeverForContourEvenWithBorderLoops()
        {
            // 回形的环间距灰显（截图），即使有边界环也不可编辑。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Contour);
            settings.Geometry.BorderLoopCount = 2;

            Assert.IsFalse(HatchUiCapabilities.IsEditable(settings, HatchParameter.LoopSpacing));
        }

        [TestMethod]
        public void IsEditable_LoopSpacing_DoesNotRequireBorderLoops()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Unidirectional);

            settings.Geometry.BorderLoopCount = 0;
            Assert.IsTrue(HatchUiCapabilities.IsEditable(settings, HatchParameter.LoopSpacing));

            settings.Geometry.BorderLoopCount = 2;
            Assert.IsTrue(HatchUiCapabilities.IsEditable(settings, HatchParameter.LoopSpacing));
        }

        [DataTestMethod]
        [DataRow(HatchType.Unidirectional, true)]
        [DataRow(HatchType.Bow, true)]
        [DataRow(HatchType.Polyline, true)]
        [DataRow(HatchType.ArbitraryAngle, true)]
        [DataRow(HatchType.Contour, false)]
        [DataRow(HatchType.Background, false)]
        public void IsEditable_WholeObjectCalc_OnlyForLinesAndArcs(HatchType type, bool expected)
        {
            HatchSettings settings = HatchTestData.Enabled(type);

            Assert.AreEqual(expected, HatchUiCapabilities.IsEditable(settings, HatchParameter.WholeObjectCalc));
        }

        [TestMethod]
        public void IsEditable_AutoRotateAngle_OnlyWhenAutoRotateEnabled()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Bow);

            settings.Process.AutoRotateEnabled = false;
            Assert.IsFalse(HatchUiCapabilities.IsEditable(settings, HatchParameter.AutoRotateAngle));

            settings.Process.AutoRotateEnabled = true;
            Assert.IsTrue(HatchUiCapabilities.IsEditable(settings, HatchParameter.AutoRotateAngle));
        }

        [TestMethod]
        public void IsEditable_ContourFirst_EditableInContourModeWithoutContourOrOutline()
        {
            HatchSettings settings = HatchTestData.Enabled(HatchType.Contour);
            settings.Contour.ContourEnabled = false;
            settings.Contour.OutlineOnce = false;

            Assert.IsTrue(HatchUiCapabilities.IsEditable(settings, HatchParameter.ContourFirst));
        }

        [TestMethod]
        public void SelectableTypes_CannotBeChangedThroughReturnedValue()
        {
            var types = HatchUiCapabilities.SelectableTypes;

            Assert.IsFalse(types is HatchType[], "must not expose the internal array");
            Assert.AreEqual(8, types.Count);
            Assert.AreEqual(HatchType.Unidirectional, types[0]);
        }
        [TestMethod]
        public void IsEditable_PenNumber_FollowsEnabled()
        {
            // 填充笔号没有继承开关，可编辑只看填充是否启用。
            HatchSettings settings = HatchTestData.Enabled(HatchType.Unidirectional);
            Assert.IsTrue(HatchUiCapabilities.IsEditable(settings, HatchParameter.PenNumber));

            settings.Enabled = false;
            Assert.IsFalse(HatchUiCapabilities.IsEditable(settings, HatchParameter.PenNumber));
        }
    }
}
