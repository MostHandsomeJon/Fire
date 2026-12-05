using System;

namespace FireflyLite.Model.Hatch
{
    /// <summary>
    /// 一条校验问题。第一阶段所有配置问题都会阻止应用。
    /// 「背景结果为空」不是配置问题，由派生结果报告，不在这里出现。
    /// </summary>
    public sealed class HatchIssue
    {
        /// <summary>
        /// 创建一条不针对具体对象的问题。<see cref="SourceId"/> 为 <see cref="Guid.Empty"/>。
        /// </summary>
        /// <param name="code">问题代码。</param>
        /// <param name="message">面向用户的说明文字。</param>
        public HatchIssue(HatchIssueCode code, string message)
            : this(code, message, Guid.Empty)
        {
        }

        /// <summary>
        /// 创建一条问题，并指明它关联的背景来源对象 ID。
        /// </summary>
        /// <param name="code">问题代码。</param>
        /// <param name="message">面向用户的说明文字。</param>
        /// <param name="sourceId">关联的背景来源对象 ID。与来源列表无关的问题传 <see cref="Guid.Empty"/>。</param>
        public HatchIssue(HatchIssueCode code, string message, Guid sourceId)
        {
            // 1、保存代码、说明和关联对象。
            Code = code;
            Message = message;
            SourceId = sourceId;
        }

        /// <summary>
        /// 问题代码。
        /// </summary>
        public HatchIssueCode Code { get; private set; }

        /// <summary>
        /// 面向用户的说明文字，中文。
        /// </summary>
        public string Message { get; private set; }

        /// <summary>
        /// 关联的背景来源对象 ID。界面用它定位列表中的对应项。
        /// 只有 <see cref="HatchIssueCode.BackgroundSourceDuplicate"/> 等来源相关问题有值；其它问题为 <see cref="Guid.Empty"/>。
        /// </summary>
        public Guid SourceId { get; private set; }
    }
}
