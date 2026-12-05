using System;
using System.Collections.Generic;

namespace FireflyLite.Model.Projection
{
    /// <summary>
    /// 投影 / 包裹配置校验。只检查当前可编辑的参数：灰显参数的旧值不会阻止应用。
    /// 关闭投影时不校验，配置原样保留。
    /// 只检查数值是否有效，不对参数在几何算法里的语义（例如球面偏移的含义）作判断。
    /// </summary>
    public static class ProjectionValidator
    {
        /// <summary>
        /// 校验一份配置，返回全部问题。没有问题时返回空列表。
        /// </summary>
        /// <param name="settings">要校验的配置。</param>
        public static IReadOnlyList<ProjectionIssue> Validate(ProjectionSettings settings)
        {
            // 1、参数检查，空配置是调用方的错误。
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            List<ProjectionIssue> issues = new List<ProjectionIssue>();

            // 2、关闭投影时不校验，保留配置即可。
            if (!settings.Enabled)
            {
                return issues;
            }

            // 3、模式不可选时直接报错，不再继续检查参数。
            if (!ProjectionUiCapabilities.IsSelectable(settings.Type))
            {
                issues.Add(new ProjectionIssue(ProjectionIssueCode.TypeNotAvailable, null, "当前投影模式不可用。"));
                return issues;
            }

            // 4、长度类参数：有限且不能为负。
            CheckLength(settings, ProjectionParameter.MaxVerticalLine, settings.MaxVerticalLine, "最大垂直线", issues);
            CheckLength(settings, ProjectionParameter.Diameter, settings.Diameter, "直径", issues);
            CheckLength(settings, ProjectionParameter.ReduceTolerance, settings.Reduce.Tolerance, "减点精度", issues);

            // 5、位置类参数：只要求有限，允许为负。
            CheckFinite(settings, ProjectionParameter.ZLimit, settings.ZLimit, "Z 极限值", issues);
            CheckFinite(settings, ProjectionParameter.Offset, settings.Offset, "偏移", issues);

            // 6、旋转角度：只要求有限。
            CheckFinite(settings, ProjectionParameter.RotateX, settings.Rotation.X, "X 旋转角度", issues);
            CheckFinite(settings, ProjectionParameter.RotateY, settings.Rotation.Y, "Y 旋转角度", issues);
            CheckFinite(settings, ProjectionParameter.RotateZ, settings.Rotation.Z, "Z 旋转角度", issues);

            return issues;
        }

        /// <summary>
        /// 检查一个只要求有限的数值。参数不可编辑时跳过。
        /// </summary>
        private static void CheckFinite(ProjectionSettings settings, ProjectionParameter parameter, double value, string name, List<ProjectionIssue> issues)
        {
            // 1、灰显的参数旧值不参与校验。
            if (!ProjectionUiCapabilities.IsEditable(settings, parameter))
            {
                return;
            }

            // 2、NaN 和无穷都不是有效数值。
            if (!IsFinite(value))
            {
                issues.Add(new ProjectionIssue(ProjectionIssueCode.ValueNotFinite, parameter, name + "不是有效数值。"));
            }
        }

        /// <summary>
        /// 检查一个有限且不能为负的数值。参数不可编辑时跳过。
        /// </summary>
        private static void CheckLength(ProjectionSettings settings, ProjectionParameter parameter, double value, string name, List<ProjectionIssue> issues)
        {
            // 1、灰显的参数旧值不参与校验。
            if (!ProjectionUiCapabilities.IsEditable(settings, parameter))
            {
                return;
            }

            // 2、先判有限，再判符号，同一个参数只报一条。
            if (!IsFinite(value))
            {
                issues.Add(new ProjectionIssue(ProjectionIssueCode.ValueNotFinite, parameter, name + "不是有效数值。"));
            }
            else if (value < 0)
            {
                issues.Add(new ProjectionIssue(ProjectionIssueCode.ValueNegative, parameter, name + "不能为负。"));
            }
        }

        /// <summary>
        /// 是否为有限数。
        /// </summary>
        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
