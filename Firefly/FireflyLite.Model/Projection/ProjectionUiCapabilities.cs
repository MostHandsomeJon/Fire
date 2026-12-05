using System;
using System.Collections.Generic;

namespace FireflyLite.Model.Projection
{
    /// <summary>
    /// 投影 / 包裹能力规则。集中回答三个问题：
    /// 某模式界面能选吗；某模式是否支持某参数；当前配置下某参数可以编辑吗。
    /// 纯计算，不依赖界面或对象模型，控件和 Presenter 都只读它的结果。
    /// 规则以 IntelliCarve.DebugTools 调试软件的六种模式界面和 MarkedObject.cs 的参数可用性判断为准，
    /// 不是对 EZCAD3 原生软件的独立验证；尤其是球面包裹的「偏移」按调试软件保持可用，不对其几何语义作结论。
    /// 面板不隐藏任何参数：不支持的参数灰显，原有数值和勾选状态保留。
    /// 「是否参与当前几何计算」（IsEffective）留待几何算法阶段定义，这里不假定灰显参数的旧值有效。
    /// </summary>
    public static class ProjectionUiCapabilities
    {
        /// <summary>
        /// 界面中可选的模式，顺序即界面排列顺序（三列两行）：投影、包裹、包裹 XY、圆柱包裹、球面包裹、旋转体包裹。
        /// </summary>
        private static readonly ProjectionType[] selectableTypes =
        {
            ProjectionType.Projection,
            ProjectionType.Wrap,
            ProjectionType.WrapXY,
            ProjectionType.CylinderWrap,
            ProjectionType.SphereWrap,
            ProjectionType.RevolutionWrap
        };

        /// <summary>
        /// 可选模式的只读包装。不能把它转换回数组来修改内部顺序。
        /// </summary>
        private static readonly IReadOnlyList<ProjectionType> selectableTypesView =
            new System.Collections.ObjectModel.ReadOnlyCollection<ProjectionType>(selectableTypes);

        /// <summary>
        /// 界面中可选的模式，只读。
        /// </summary>
        public static IReadOnlyList<ProjectionType> SelectableTypes
        {
            get
            {
                // 1、返回只读包装，外部无法改写内部数组。
                return selectableTypesView;
            }
        }

        /// <summary>
        /// 某模式是否在界面中可选。
        /// </summary>
        public static bool IsSelectable(ProjectionType type)
        {
            // 1、线性查找，模式数量很少。
            return Array.IndexOf(selectableTypes, type) >= 0;
        }

        /// <summary>
        /// 某模式的 SDK 模式编号。不可选的模式没有编号，抛出异常，避免把无效值写给设备。
        /// </summary>
        public static int GetSdkMode(ProjectionType type)
        {
            // 1、不可选的模式不能下发给 SDK。
            if (!IsSelectable(type))
            {
                throw new ArgumentException("投影模式不可用: " + type, "type");
            }

            // 2、枚举数值就是 SDK 编号。
            return (int)type;
        }

        /// <summary>
        /// 某模式是否支持某参数。不支持的参数在界面里灰显，但保留原值。
        /// 不可选的模式不支持任何参数。
        /// </summary>
        public static bool IsSupported(ProjectionType type, ProjectionParameter parameter)
        {
            // 1、不可选的模式不支持任何参数。
            if (!IsSelectable(type))
            {
                return false;
            }

            // 2、按参数逐一对照能力矩阵。
            switch (parameter)
            {
                // 包裹方向：包裹、圆柱包裹、旋转体包裹。
                case ProjectionParameter.WrapAlongY:
                    return type == ProjectionType.Wrap
                        || type == ProjectionType.CylinderWrap
                        || type == ProjectionType.RevolutionWrap;

                // 投影、包裹 XY。
                case ProjectionParameter.RemoveNoIntersection:
                case ProjectionParameter.MaxVerticalLine:
                    return type == ProjectionType.Projection
                        || type == ProjectionType.WrapXY;

                // 仅普通投影。
                case ProjectionParameter.ProjectToLowerSurface:
                case ProjectionParameter.ZLimit:
                    return type == ProjectionType.Projection;

                // 包裹、圆柱包裹、球面包裹。
                case ProjectionParameter.Diameter:
                case ProjectionParameter.Offset:
                    return type == ProjectionType.Wrap
                        || type == ProjectionType.CylinderWrap
                        || type == ProjectionType.SphereWrap;

                // 所有模式。
                case ProjectionParameter.AutoReduce:
                case ProjectionParameter.ReduceTolerance:
                    return true;

                // 仅旋转体包裹。
                case ProjectionParameter.RotateEnabled:
                case ProjectionParameter.RotateX:
                case ProjectionParameter.RotateY:
                case ProjectionParameter.RotateZ:
                    return type == ProjectionType.RevolutionWrap;

                default:
                    return false;
            }
        }

        /// <summary>
        /// 当前配置下，某参数是否可以编辑。
        /// 空配置、关闭投影、当前模式不支持的参数一定不可编辑；其余再看前置条件。
        /// </summary>
        /// <param name="settings">当前配置。</param>
        /// <param name="parameter">参数。</param>
        public static bool IsEditable(ProjectionSettings settings, ProjectionParameter parameter)
        {
            // 1、空配置或关闭投影时，保留配置但全部禁用。
            if (settings == null || !settings.Enabled)
            {
                return false;
            }

            // 2、当前模式不支持的参数灰显。
            if (!IsSupported(settings.Type, parameter))
            {
                return false;
            }

            // 3、依赖关系：某些参数只在前置开关打开时才可编辑。
            switch (parameter)
            {
                case ProjectionParameter.ReduceTolerance:
                    return settings.Reduce.Enabled;

                case ProjectionParameter.RotateX:
                case ProjectionParameter.RotateY:
                case ProjectionParameter.RotateZ:
                    return settings.Rotation.Enabled;

                default:
                    return true;
            }
        }
    }
}
