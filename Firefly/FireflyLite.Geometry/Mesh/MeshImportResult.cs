using System;

namespace FireflyLite.Geometry
{
    /// <summary>一次离线模型文件解析的结果；成功和失败互斥。</summary>
    public sealed class MeshImportResult
    {
        #region 字段与属性

        /// <summary>成功时为独立模型文档，失败时为空。</summary>
        public MeshDocument Document { get; }

        /// <summary>成功时的基础诊断报告；失败时为空。</summary>
        public MeshValidationReport Validation { get; }

        /// <summary>失败原因；成功时为空字符串。</summary>
        public string Error { get; }

        /// <summary>文件解析及结构检查是否成功，不代表所有诊断项均正常。</summary>
        public bool Succeeded => Document != null;

        #endregion

        #region 构造函数

        /// <summary>由导入实现创建结果，外部不能构造相互矛盾的状态。</summary>
        /// <param name="document">成功文档。</param>
        /// <param name="validation">成功诊断。</param>
        /// <param name="error">失败原因。</param>
        private MeshImportResult(MeshDocument document, MeshValidationReport validation, string error)
        {
            Document = document;
            Validation = validation;
            Error = error ?? string.Empty;
        }

        #endregion

        #region 内部方法

        /// <summary>生成成功结果及基础诊断。</summary>
        /// <param name="document">已经构造的文档。</param>
        /// <returns>成功结果。</returns>
        internal static MeshImportResult Success(MeshDocument document)
        {
            return new MeshImportResult(document, MeshValidator.Validate(document.Mesh), null);
        }

        /// <summary>生成不带部分网格的失败结果。</summary>
        /// <param name="error">错误说明。</param>
        /// <returns>失败结果。</returns>
        internal static MeshImportResult Failure(string error)
        {
            return new MeshImportResult(null, null, error);
        }

        #endregion
    }
}
