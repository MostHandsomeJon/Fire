using System;
using System.IO;
using System.Runtime.CompilerServices;

namespace FireflyLite.Model.Project
{
    /// <summary>普通离线归档的目录及元数据读取阶段。</summary>
    public enum ProjectPackageReadStage
    {
        /// <summary>物理容器及目录声明预检。</summary>
        Directory = 1,
        /// <summary>固定格式声明读取及识别。</summary>
        Format = 2,
        /// <summary>基础描述读取及解码。</summary>
        Description = 3,
        /// <summary>普通对象原稿读取及解码。</summary>
        Objects = 4,
        /// <summary>正式资源声明读取及解码。</summary>
        Resources = 5,
        /// <summary>正式资源清单与目录声明核对。</summary>
        ResourceDirectory = 6
    }

    /// <summary>进程内离线归档阶段诊断，不替换原始异常或单项资源诊断。</summary>
    public sealed class ProjectPackageReadFailure
    {
        /// <summary>弱引用关联，避免 Exception.Data 的框架序列化限制。</summary>
        private static readonly ConditionalWeakTable<Exception, ProjectPackageReadFailure> Diagnostics =
            new ConditionalWeakTable<Exception, ProjectPackageReadFailure>();

        /// <summary>发生异常的读取阶段。</summary>
        public ProjectPackageReadStage Stage { get; }

        /// <summary>固定元数据条目名称；全局目录阶段为空。</summary>
        public string EntryName { get; }

        /// <summary>创建不可变阶段诊断。</summary>
        /// <param name="stage">实际失败阶段。</param>
        /// <param name="entryName">固定名称或空值。</param>
        private ProjectPackageReadFailure(ProjectPackageReadStage stage, string entryName)
        {
            Stage = stage;
            EntryName = entryName;
        }

        /// <summary>按异常实例读取阶段诊断，不依赖异常消息。</summary>
        /// <param name="exception">实际捕获的异常。</param>
        /// <param name="failure">存在诊断时返回独立记录。</param>
        /// <returns>存在阶段诊断时为 true。</returns>
        public static bool TryGet(Exception exception, out ProjectPackageReadFailure failure)
        {
            failure = null;
            return exception != null && Diagnostics.TryGetValue(exception, out failure);
        }

        /// <summary>仅关联已知读取失败，保留原有异常类型、堆栈及其他诊断。</summary>
        /// <param name="exception">实际读取异常。</param>
        /// <param name="stage">失败阶段。</param>
        /// <param name="entryName">固定元数据条目名称或空值。</param>
        internal static void Record(Exception exception, ProjectPackageReadStage stage, string entryName = null)
        {
            // 1、只记录已知数据或流异常，非预期程序异常保持原样。
            if (!(exception is InvalidDataException) && !(exception is IOException) &&
                !(exception is NotSupportedException) && !(exception is UnauthorizedAccessException)) return;

            // 2、记录首次具体阶段；上层不得覆盖下层已有诊断。
            Diagnostics.GetValue(exception, key => new ProjectPackageReadFailure(stage, entryName));
        }

        /// <summary>执行一个元数据读取阶段，失败时补充诊断后原样传播。</summary>
        /// <typeparam name="T">独立候选类型。</typeparam>
        /// <param name="stage">实际处理阶段。</param>
        /// <param name="entryName">固定条目名称。</param>
        /// <param name="read">内部读取操作。</param>
        /// <returns>成功读取的候选值。</returns>
        internal static T Run<T>(ProjectPackageReadStage stage, string entryName, Func<T> read)
        {
            try { return read(); }
            catch (Exception ex)
            {
                // 保留原有资源状态与底层异常，不创建新的包装层。
                Record(ex, stage, entryName);
                throw;
            }
        }
    }
}
