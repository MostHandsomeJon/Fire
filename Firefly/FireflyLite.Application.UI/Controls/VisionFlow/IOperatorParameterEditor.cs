using System;
using FireflyLite.Vision.Workflow;

namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    /// <summary>
    /// 参数编辑器契约。实现者应为 WinForms Control，只读写独立草稿。
    /// 不持有执行器，不修改工程节点，不生成或操作实际设备数据。
    /// </summary>
    public interface IOperatorParameterEditor
    {
        /// <summary>用户改变草稿后通知宿主重新校验。</summary>
        event EventHandler DraftChanged;

        /// <summary>绑定待编辑草稿；null 表示解除绑定。</summary>
        /// <param name="draft">当前独立参数草稿。</param>
        void BindDraft(OperatorEditDraft draft);

        /// <summary>从草稿刷新全部控件；刷新时不得反向改写草稿或触发用户编辑通知。</summary>
        void RefreshValues();
    }
}
