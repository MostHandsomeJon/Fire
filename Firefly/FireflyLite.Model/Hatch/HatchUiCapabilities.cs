using System;
using System.Collections.Generic;

namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 填充能力规则。集中回答三个问题：
    /// 某类型界面能选吗；某类型下某参数是隐藏、灰显还是可用；当前配置下某参数可以编辑吗。
    /// 纯计算，不依赖界面或对象模型，控件和 Presenter 都只读它的结果。
    /// 规则以金橙子 EZCAD3 填充面板的高清截图为准（八个类型，隐藏、灰显、可用三态与截图一致）。
    /// 截图只确认界面状态，不代表参数在路径算法中的具体作用；当前只复现前端三态。
    /// </summary>
    public static class HatchUiCapabilities
    {
        /// <summary>
        /// 界面中可选的类型，顺序即界面排列顺序（四列两行）。
        /// </summary>
        private static readonly HatchType[] selectableTypes =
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

        /// <summary>
        /// 可选类型的只读包装。不能把它转换回数组来修改内部顺序。
        /// </summary>
        private static readonly IReadOnlyList<HatchType> selectableTypesView = new System.Collections.ObjectModel.ReadOnlyCollection<HatchType>(selectableTypes);

        /// <summary>
        /// 界面中可选的类型，只读。
        /// </summary>
        public static IReadOnlyList<HatchType> SelectableTypes
        {
            get
            {
                // 1、返回只读包装，外部无法改写内部数组。
                return selectableTypesView;
            }
        }

        /// <summary>
        /// 某类型是否在界面中可选。
        /// </summary>
        public static bool IsSelectable(HatchType type)
        {
            // 1、线性查找，类型数量很少。
            return Array.IndexOf(selectableTypes, type) >= 0;
        }

        /// <summary>
        /// 某类型下某参数的界面状态：隐藏、灰显或可用。
        /// 不可选的类型所有参数都隐藏。
        /// </summary>
        public static HatchParameterState GetState(HatchType type, HatchParameter parameter)
        {
            // 1、不可选的类型不显示任何参数。
            if (!IsSelectable(type))
            {
                return HatchParameterState.Hidden;
            }

            // 2、按参数逐一对照能力矩阵。
            switch (parameter)
            {
                case HatchParameter.ContourEnabled:
                case HatchParameter.ContourFirst:
                case HatchParameter.OutlineOnce:
                case HatchParameter.PenNumber:
                case HatchParameter.MarkCount:
                case HatchParameter.PointMode:
                case HatchParameter.PointSpacing:
                    return HatchParameterState.Enabled;

                case HatchParameter.Angle:
                    // 回形与背景的填充角度灰显。
                    return IsRingOrBackground(type) ? HatchParameterState.Disabled : HatchParameterState.Enabled;

                case HatchParameter.LineSpacing:
                    // 回形可用线间距（截图）；背景填充的线间距灰显。
                    return type == HatchType.Background ? HatchParameterState.Disabled : HatchParameterState.Enabled;

                case HatchParameter.EdgeMargin:
                    // 所有类型都显示并可用，背景填充也一样（高清截图）。
                    return HatchParameterState.Enabled;

                case HatchParameter.EvenDistribution:
                case HatchParameter.CrossHatch:
                case HatchParameter.AutoRotate:
                case HatchParameter.AutoRotateAngle:
                case HatchParameter.WholeObjectCalc:
                    // 回形与背景灰显（截图）。
                    return IsRingOrBackground(type) ? HatchParameterState.Disabled : HatchParameterState.Enabled;

                case HatchParameter.StartOffset:
                case HatchParameter.EndOffset:
                    // 回形、折线、弓形、优化弓形、背景灰显；其余类型可用（高清截图）。
                    // 任意角度的开始/结束偏移同样灰显。
                    return type == HatchType.Unidirectional || type == HatchType.Bidirectional
                        ? HatchParameterState.Enabled
                        : HatchParameterState.Disabled;

                case HatchParameter.LineInset:
                    return IsRingOrBackground(type) ? HatchParameterState.Disabled : HatchParameterState.Enabled;

                case HatchParameter.BorderLoopCount:
                case HatchParameter.LoopSpacing:
                    // 只有回形灰显；其余类型（含折线、弓形、背景）显示并可用（高清截图）。
                    return type == HatchType.Contour
                        ? HatchParameterState.Disabled
                        : HatchParameterState.Enabled;

                case HatchParameter.BackgroundSources:
                    return type == HatchType.Background ? HatchParameterState.Enabled : HatchParameterState.Hidden;

                default:
                    return HatchParameterState.Hidden;
            }
        }

        /// <summary>
        /// 某类型下，某参数是否显示（可用或灰显都算显示）。隐藏的参数不参与编辑和验证。
        /// </summary>
        public static bool IsVisible(HatchType type, HatchParameter parameter)
        {
            // 1、只要不是隐藏，就显示。
            return GetState(type, parameter) != HatchParameterState.Hidden;
        }

        /// <summary>
        /// 当前配置下，某参数是否可以编辑。
        /// 灰显或隐藏的参数一定不可编辑；关闭填充时所有参数都不可编辑。
        /// </summary>
        /// <param name="settings">当前配置。</param>
        /// <param name="parameter">参数。</param>
        public static bool IsEditable(HatchSettings settings, HatchParameter parameter)
        {
            // 1、空配置，直接不可编辑。
            if (settings == null)
            {
                return false;
            }

            // 2、只有可用状态的参数才可能编辑。
            if (GetState(settings.Type, parameter) != HatchParameterState.Enabled)
            {
                return false;
            }

            // 3、关闭填充时，保留配置但全部禁用。
            if (!settings.Enabled)
            {
                return false;
            }

            // 4、依赖关系：某些参数只在前置条件满足时才可编辑。
            switch (parameter)
            {
                case HatchParameter.AutoRotateAngle:
                    // 未启用自动旋转时，旋转增量禁用。
                    return settings.Process.AutoRotateEnabled;

                case HatchParameter.PointSpacing:
                    return settings.Process.PointModeEnabled;

                default:
                    return true;
            }
        }

        /// <summary>
        /// 回形与背景填充。这两类的交叉、平均分布、自动旋转、填充角度等参数灰显。
        /// </summary>
        private static bool IsRingOrBackground(HatchType type)
        {
            return type == HatchType.Contour || type == HatchType.Background;
        }
    }
}
