using System;
using System.Collections.Generic;

namespace FireflyLite.Application.Vtk
{
    /// <summary>
    /// 顺序执行资源清理操作，汇总普通托管异常而不跳过后续步骤。
    /// </summary>
    internal static class ResourceCleanup
    {
        #region 顺序清理

        /// <summary>
        /// 执行全部非空操作；无异常返回 null，调用方负责报告失败。
        /// </summary>
        /// <param name="actions">按资源依赖逆序排列的清理操作，可含空项。</param>
        /// <returns>普通托管异常汇总；成功返回空。</returns>
        public static AggregateException Run(params Action[] actions)
        {
            if (actions == null)
            {
                throw new ArgumentNullException(nameof(actions));
            }
            List<Exception> errors = null;
            foreach (Action action in actions)
            {
                if (action == null)
                {
                    continue;
                }
                try 
                { 
                    action(); 
                }
                catch (Exception ex)
                {
                    // 先保留原始异常；继续处理剩余对象，避免普通异常导致整条管线泄漏。
                    if (errors == null)
                    {
                        errors = new List<Exception>();
                    }
                    errors.Add(ex);
                }
            }
            return errors == null ? null : new AggregateException("离线显示资源清理失败。", errors);
        }

        #endregion
    }
}
