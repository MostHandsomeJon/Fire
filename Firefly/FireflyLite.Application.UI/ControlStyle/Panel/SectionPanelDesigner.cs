using System.ComponentModel;
using System.Windows.Forms.Design;

namespace FireflyLite.Application.UI.ControlStyle.Panel
{
    /// <summary>保留原生内容区设计宿主；运行时折叠状态不进入设计器序列化。</summary>
    public sealed class SectionPanelDesigner : ControlDesigner
    {
        /// <summary>启用内容区拖放与可视化编辑。</summary>
        public override void Initialize(IComponent component)
        {
            base.Initialize(component);

            // 内容区作为独立的设计宿主接收拖放，标题和边框仍由 SectionPanel 管理。
            var section = (SectionPanel)component;
            EnableDesignMode(section.ContentPanel, nameof(SectionPanel.ContentPanel));
        }
    }
}
