namespace FireflyLite.Model.Projection
{
    /// <summary>
    /// 一条校验问题。所有配置问题都会阻止应用。
    /// </summary>
    public sealed class ProjectionIssue
    {
        /// <summary>
        /// 创建一条问题。
        /// </summary>
        /// <param name="code">问题代码。</param>
        /// <param name="parameter">出问题的参数；与具体参数无关时传 null。</param>
        /// <param name="message">面向用户的说明文字。</param>
        public ProjectionIssue(ProjectionIssueCode code, ProjectionParameter? parameter, string message)
        {
            // 1、保存代码、参数和说明。
            Code = code;
            Parameter = parameter;
            Message = message;
        }

        /// <summary>
        /// 问题代码。
        /// </summary>
        public ProjectionIssueCode Code { get; private set; }

        /// <summary>
        /// 出问题的参数。界面用它定位输入框；与具体参数无关的问题为 null。
        /// </summary>
        public ProjectionParameter? Parameter { get; private set; }

        /// <summary>
        /// 面向用户的说明文字，中文。
        /// </summary>
        public string Message { get; private set; }
    }
}
