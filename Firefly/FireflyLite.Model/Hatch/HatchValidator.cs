using System;
using System.Collections.Generic;

namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 填充配置校验。只检查当前可编辑的参数：隐藏或禁用的旧值不会阻止应用。
    /// 关闭填充时不校验，配置原样保留。
    /// 只检查配置本身；背景来源是否存在、是否带填充、是否循环引用，需要对象模型，由 Presenter 检查。
    /// </summary>
    public static class HatchValidator
    {
        /// <summary>
        /// 校验一份配置，返回全部问题。没有问题时返回空列表。
        /// </summary>
        /// <param name="settings">要校验的配置。</param>
        public static IReadOnlyList<HatchIssue> Validate(HatchSettings settings)
        {
            // 1、参数检查，空配置是调用方的错误。
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            List<HatchIssue> issues = new List<HatchIssue>();

            // 2、关闭填充时不校验，保留配置即可。
            if (!settings.Enabled)
            {
                return issues;
            }

            // 3、类型不可选时直接报错，不再继续检查参数。
            if (!HatchUiCapabilities.IsSelectable(settings.Type))
            {
                issues.Add(new HatchIssue(HatchIssueCode.TypeNotAvailable, "当前填充类型不可用。"));
                return issues;
            }

            // 4、几何参数：只检查当前可编辑的项。
            CheckGeometry(settings, issues);

            // 5、加工属性：加工次数与笔号。
            CheckProcess(settings, issues);

            // 6、背景来源：只在背景填充下检查。
            if (settings.Type == HatchType.Background)
            {
                CheckBackgroundSources(settings, issues);
                CheckBackgroundPlacements(settings, issues);
            }

            return issues;
        }

        /// <summary>
        /// 检查几何参数。每一项先看是否可编辑，不可编辑的不校验。
        /// </summary>
        private static void CheckGeometry(HatchSettings settings, List<HatchIssue> issues)
        {
            HatchGeometrySettings geometry = settings.Geometry;

            // 1、角度与旋转增量必须是有限数值。
            if (HatchUiCapabilities.IsEditable(settings, HatchParameter.Angle) && !IsFinite(geometry.Angle))
            {
                issues.Add(new HatchIssue(HatchIssueCode.AngleNotFinite, "填充角度不是有效数值。"));
            }

            // 2、线间距必须大于 0。NaN 也会被判为不合法。
            if (HatchUiCapabilities.IsEditable(settings, HatchParameter.LineSpacing) && !(IsFinite(geometry.LineSpacing) && geometry.LineSpacing > 0))
            {
                issues.Add(new HatchIssue(HatchIssueCode.LineSpacingNotPositive, "线间距必须大于 0。"));
            }

            // 3、边距不能为负。
            if (HatchUiCapabilities.IsEditable(settings, HatchParameter.EdgeMargin) && !(IsFinite(geometry.EdgeMargin) && geometry.EdgeMargin >= 0))
            {
                issues.Add(new HatchIssue(HatchIssueCode.EdgeMarginNegative, "填充边距不能为负。"));
            }

            // 4、开始偏移与结束偏移允许为负，只要求是有限数值。
            if (HatchUiCapabilities.IsEditable(settings, HatchParameter.StartOffset) && !IsFinite(geometry.StartOffset))
            {
                issues.Add(new HatchIssue(HatchIssueCode.OffsetNotFinite, "开始偏移不是有效数值。"));
            }
            if (HatchUiCapabilities.IsEditable(settings, HatchParameter.EndOffset) && !IsFinite(geometry.EndOffset))
            {
                issues.Add(new HatchIssue(HatchIssueCode.OffsetNotFinite, "结束偏移不是有效数值。"));
            }

            // 5、直线缩进允许为负，只要求是有限数值。
            if (HatchUiCapabilities.IsEditable(settings, HatchParameter.LineInset) && !IsFinite(geometry.LineInset))
            {
                issues.Add(new HatchIssue(HatchIssueCode.LineInsetNotFinite, "直线缩进不是有效数值。"));
            }

            // 6、边界环数不能为负。
            if (HatchUiCapabilities.IsEditable(settings, HatchParameter.BorderLoopCount) && geometry.BorderLoopCount < 0)
            {
                issues.Add(new HatchIssue(HatchIssueCode.BorderLoopCountNegative, "边界环数不能为负。"));
            }

            // 7、环间距可提前编辑。实际使用边界环时才要求它为有限正数。
            if (geometry.BorderLoopCount > 0 && HatchUiCapabilities.IsEditable(settings, HatchParameter.LoopSpacing)
                && !(IsFinite(geometry.LoopSpacing) && geometry.LoopSpacing > 0))
            {
                issues.Add(new HatchIssue(HatchIssueCode.LoopSpacingNotPositive, "环间距必须大于 0。"));
            }

            // 8、旋转增量必须是有限数值，且只在启用自动旋转时检查。
            if (HatchUiCapabilities.IsEditable(settings, HatchParameter.PointSpacing)
                && !(IsFinite(settings.Process.PointSpacing) && settings.Process.PointSpacing > 0))
            {
                issues.Add(new HatchIssue(HatchIssueCode.PointSpacingNotPositive, "点间距必须大于 0。"));
            }

            if (HatchUiCapabilities.IsEditable(settings, HatchParameter.AutoRotateAngle) && !IsFinite(settings.Process.AutoRotateAngle))
            {
                issues.Add(new HatchIssue(HatchIssueCode.AutoRotateAngleNotFinite, "旋转增量不是有效数值。"));
            }
        }

        /// <summary>
        /// 检查加工次数与笔号。
        /// </summary>
        private static void CheckProcess(HatchSettings settings, List<HatchIssue> issues)
        {
            HatchProcessSettings process = settings.Process;

            // 1、加工次数至少为 1。
            if (process.MarkCount < 1)
            {
                issues.Add(new HatchIssue(HatchIssueCode.MarkCountBelowOne, "加工次数至少为 1。"));
            }

            // 2、填充笔号可编辑时必须在 0 到 255 之间。
            if (HatchUiCapabilities.IsEditable(settings, HatchParameter.PenNumber)
                && (process.PenNumber < HatchProcessSettings.MinPenNumber || process.PenNumber > HatchProcessSettings.MaxPenNumber))
            {
                issues.Add(new HatchIssue(HatchIssueCode.PenNumberOutOfRange, "填充笔号必须在 0 到 255 之间。"));
            }
        }

        /// <summary>
        /// 检查背景来源列表：不能为空，ID 不能是空值，不能重复。
        /// </summary>
        private static void CheckBackgroundSources(HatchSettings settings, List<HatchIssue> issues)
        {
            IReadOnlyList<Guid> ids = settings.BackgroundSourceIds;

            // 1、背景填充至少要有一个来源。
            if (ids.Count == 0)
            {
                issues.Add(new HatchIssue(HatchIssueCode.BackgroundSourceEmpty, "请选择至少一个背景曲线对象。"));
                return;
            }

            // 2、逐项检查空 ID。
            //    重复判断只看 ID：同一 ID 出现两次即报错，两个不同 ID 即使几何相同也不算重复。
            //    每个重复的 ID 只报告一次，并带上该 ID，界面据此定位列表项。
            HashSet<Guid> seen = new HashSet<Guid>();
            HashSet<Guid> reported = new HashSet<Guid>();
            foreach (Guid id in ids)
            {
                if (id == Guid.Empty)
                {
                    issues.Add(new HatchIssue(HatchIssueCode.BackgroundSourceIdEmpty, "背景曲线对象的标识为空。"));
                    continue;
                }

                if (!seen.Add(id) && reported.Add(id))
                {
                    issues.Add(new HatchIssue(HatchIssueCode.BackgroundSourceDuplicate, "背景曲线不能重复选择。", id));
                }
            }
        }

        /// <summary>
        /// 检查每个背景来源的局部变换：偏移必须是有限数值，缩放必须是大于 0 的有限数值。
        /// 只检查合法性；包围盒是否重叠属于界面提示，不在这里判断。
        /// </summary>
        private static void CheckBackgroundPlacements(HatchSettings settings, List<HatchIssue> issues)
        {
            // 1、逐项检查，同一个无效变换只报告一次，并带上它的来源 ID。
            foreach (HatchBackgroundSource source in settings.BackgroundSources)
            {
                if (!HatchBackgroundPlacement.IsValid(source))
                {
                    issues.Add(new HatchIssue(HatchIssueCode.BackgroundPlacementInvalid, "背景曲线的位置或缩放无效。", source.SourceId));
                }
            }
        }

        /// <summary>
        /// 是否为有限数值，排除 NaN 和正负无穷。
        /// </summary>
        private static bool IsFinite(double value)
        {
            return !double.IsNaN(value) && !double.IsInfinity(value);
        }
    }
}
