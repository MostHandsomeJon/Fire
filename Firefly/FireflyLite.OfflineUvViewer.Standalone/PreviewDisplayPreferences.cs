using System;

namespace FireflyLite.OfflineUvViewer
{
    /// <summary>独立固定示例的只读显示偏好；不保存模型、选中区域、报告正文或设备配置。</summary>
    internal sealed class PreviewDisplayPreferences
    {
        #region 属性

        /// <summary>是否显示三角网格。</summary>
        internal bool Mesh { get; }
        /// <summary>是否显示区域编号。</summary>
        internal bool Labels { get; }
        /// <summary>是否显示固定棋盘。</summary>
        internal bool Checker { get; }
        /// <summary>是否显示另一固定观察视图。</summary>
        internal bool Opposite { get; }
        /// <summary>固定图形样本编号，范围 0 至 5。</summary>
        internal int SampleIndex { get; }
        /// <summary>是否显示全部固定样本报告。</summary>
        internal bool AllSamples { get; }

        #endregion

        #region 构造与快照更新

        /// <summary>创建经过编号边界检查的只读显示偏好。</summary>
        /// <param name="mesh">三角网格开关。</param>
        /// <param name="labels">区域编号开关。</param>
        /// <param name="checker">固定棋盘开关。</param>
        /// <param name="opposite">固定观察视图开关。</param>
        /// <param name="sampleIndex">固定样本编号。</param>
        /// <param name="allSamples">报告范围开关。</param>
        internal PreviewDisplayPreferences(bool mesh, bool labels, bool checker, bool opposite,
            int sampleIndex, bool allSamples)
        {
            if (sampleIndex < 0 || sampleIndex > 5) throw new ArgumentOutOfRangeException(nameof(sampleIndex));
            Mesh = mesh;
            Labels = labels;
            Checker = checker;
            Opposite = opposite;
            SampleIndex = sampleIndex;
            AllSamples = allSamples;
        }

        /// <summary>创建独立的默认显示偏好。</summary>
        /// <returns>新默认快照。</returns>
        internal static PreviewDisplayPreferences Defaults() =>
            new PreviewDisplayPreferences(true, true, true, false, 0, false);

        /// <summary>更新主窗口显示选项，保留分析窗口偏好。</summary>
        /// <param name="mesh">网格开关。</param>
        /// <param name="labels">编号开关。</param>
        /// <param name="checker">棋盘开关。</param>
        /// <param name="opposite">观察视图开关。</param>
        /// <returns>新的只读偏好快照。</returns>
        internal PreviewDisplayPreferences WithAtlas(bool mesh, bool labels, bool checker, bool opposite) =>
            new PreviewDisplayPreferences(mesh, labels, checker, opposite, SampleIndex, AllSamples);

        /// <summary>更新分析窗口显示偏好，保留主窗口选项。</summary>
        /// <param name="sampleIndex">当前固定样本编号。</param>
        /// <param name="allSamples">是否汇总全部样本。</param>
        /// <returns>新的只读偏好快照。</returns>
        internal PreviewDisplayPreferences WithAnalysis(int sampleIndex, bool allSamples) =>
            new PreviewDisplayPreferences(Mesh, Labels, Checker, Opposite, sampleIndex, allSamples);

        #endregion
    }
}
