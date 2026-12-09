using System;
using System.Globalization;
using System.Text;
using FireflyLite.Geometry.Preview;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>将固定无量纲图形的既有统计格式化为普通文本，不执行额外几何计算。</summary>
    internal static class ShapeComparisonReport
    {
        #region 报告生成

        /// <summary>根据同一会话生成当前样本或全部固定样本的确定性文本报告。</summary>
        /// <param name="session">窗口的固定样本会话。</param>
        /// <param name="allSamples">是否汇总全部固定样本。</param>
        /// <returns>供只读预览和用户主动复制的完整报告文本。</returns>
        internal static string Build(ShapeComparisonSession session, bool allSamples)
        {
            if (session == null) throw new ArgumentNullException(nameof(session));
            var result = new StringBuilder();

            // 1、每份报告保留适用范围及单位约定，不使用实际模型验收措辞。
            result.AppendLine("FIREFLY - 固定图形变形指标报告");
            result.AppendLine("范围：固定无量纲二维图形；非 STL 展开误差或实际精度报告。");
            result.AppendLine("边长、面积为无量纲比例；角度单位为度。");
            result.AppendLine(allSamples ? "报告范围：全部固定样本" : "报告范围：当前样本");
            result.AppendLine();

            // 2、按样本固定顺序追加指标；单样本与汇总报告共用同一格式。
            if (allSamples)
                for (int i = 0; i < session.Samples.Count; i++) AppendSample(result, session.Samples[i], i);
            else
                AppendSample(result, session.Current, session.SelectedIndex);

            return result.ToString();
        }

        #endregion

        #region 样本格式化

        /// <summary>追加一个固定样本的已计算指标，统一小数格式和无效值说明。</summary>
        /// <param name="target">当前报告文本构建器。</param>
        /// <param name="sample">固定只读样本。</param>
        /// <param name="index">样本在固定集合中的编号。</param>
        private static void AppendSample(StringBuilder target, SyntheticShapeComparison sample, int index)
        {
            // 3、使用固定区域文化，报告不会因操作系统语言改变小数分隔符。
            var culture = CultureInfo.InvariantCulture;
            target.AppendLine(string.Format(culture, "[{0:D2}] {1}", index + 1, sample.Name));
            target.AppendLine(string.Format(culture, "边长比例 AB / BC / CA：{0:F3} / {1:F3} / {2:F3}",
                sample.EdgeRatios[0], sample.EdgeRatios[1], sample.EdgeRatios[2]));
            target.AppendLine(string.Format(culture, "面积比例：{0:F3}", sample.AreaRatio));
            string angle = sample.MaxAngleChangeDegrees.HasValue
                ? sample.MaxAngleChangeDegrees.Value.ToString("F2", culture) + "°" : "不可用（退化）";
            target.AppendLine("最大内角差：" + angle);

            // 4、退化没有有效绕序；镜像单独标注反向，不能因等面积被忽略。
            target.AppendLine("绕序：" + (sample.IsDegenerate ? "不可用" : sample.IsReversed ? "反向" : "正向"));
            target.AppendLine("退化：" + (sample.IsDegenerate ? "是" : "否"));
            target.AppendLine();
        }

        #endregion
    }
}
