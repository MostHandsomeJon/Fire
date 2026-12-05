namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 轮廓设置。使能轮廓与绕边一次分别保存，不能合并为一个属性。
    /// 三种界面预设是这两个布尔值的组合：
    /// 仅填充 = 两者都为 false；原始轮廓＋填充 = ContourEnabled 为 true；
    /// 填充＋绕边 = OutlineOnce 为 true。
    /// </summary>
    public sealed class HatchContourSettings
    {
        /// <summary>
        /// 是否包含源对象的原始轮廓。关闭时只影响派生结果，不删除源对象的几何。
        /// </summary>
        public bool ContourEnabled { get; set; }

        /// <summary>
        /// 轮廓与填充的加工顺序。与「使能轮廓」「绕边一次」互不约束，始终可编辑。
        /// </summary>
        public bool ContourFirst { get; set; }

        /// <summary>
        /// 是否额外包含填充区域的边界，即绕边一次。
        /// </summary>
        public bool OutlineOnce { get; set; }

        /// <summary>
        /// 复制一份轮廓设置，修改副本不影响原对象。
        /// </summary>
        public HatchContourSettings Clone()
        {
            // 1、逐项复制三个布尔值。
            return new HatchContourSettings
            {
                ContourEnabled = ContourEnabled,
                ContourFirst = ContourFirst,
                OutlineOnce = OutlineOnce
            };
        }
    }
}
