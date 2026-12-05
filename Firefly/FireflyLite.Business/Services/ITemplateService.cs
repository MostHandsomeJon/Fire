using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace FireflyLite.Business.Services
{
    /// <summary>
    /// 模板服务接口
    /// </summary>
    public interface ITemplateService
    {
        /// <summary>
        /// 加载模板
        /// </summary>
        /// <param name="templatePath">模板文件路径</param>
        /// <returns>加载操作结果</returns>
        Task<TemplateLoadResult> LoadTemplateAsync(string templatePath);

        /// <summary>
        /// 保存模板
        /// </summary>
        /// <param name="template">模板数据</param>
        /// <param name="templatePath">保存路径</param>
        /// <returns>保存操作结果</returns>
        Task<bool> SaveTemplateAsync(Template template, string templatePath);

        /// <summary>
        /// 获取模板列表
        /// </summary>
        /// <returns>模板列表</returns>
        Task<List<Template>> GetTemplateListAsync();

        /// <summary>
        /// 删除模板
        /// </summary>
        /// <param name="templateId">模板ID</param>
        /// <returns>删除操作结果</returns>
        Task<bool> DeleteTemplateAsync(Guid templateId);
    }

    /// <summary>
    /// 模板数据
    /// </summary>
    public class Template
    {
        /// <summary>
        /// 模板ID
        /// </summary>
        public Guid Id { get; set; }

        /// <summary>
        /// 模板名称
        /// </summary>
        public string Name { get; set; }

        /// <summary>
        /// 模板文件路径
        /// </summary>
        public string FilePath { get; set; }

        /// <summary>
        /// 模板描述
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// 创建时间
        /// </summary>
        public DateTime CreatedAtUtc { get; set; }

        /// <summary>
        /// 更新时间
        /// </summary>
        public DateTime UpdatedAtUtc { get; set; }

        /// <summary>
        /// 模板参数
        /// </summary>
        public Dictionary<string, object> Parameters { get; set; }
    }

    /// <summary>
    /// 模板加载结果
    /// </summary>
    public class TemplateLoadResult
    {
        /// <summary>
        /// 是否成功
        /// </summary>
        public bool IsSuccess { get; set; }

        /// <summary>
        /// 模板数据
        /// </summary>
        public Template Template { get; set; }

        /// <summary>
        /// 错误信息
        /// </summary>
        public string ErrorMessage { get; set; }
    }
}
