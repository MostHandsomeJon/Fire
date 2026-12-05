using System.ComponentModel;
using System.Windows.Forms.Design;

namespace FireflyLite.Application.UI.ControlStyle.Panel
{
    public sealed class SectionPanelDesigner : ControlDesigner
    {
        public override void Initialize(IComponent component)
        {
            base.Initialize(component);

            // 内容区作为独立的设计宿主接收拖放，标题和边框仍由 SectionPanel 管理。
            var section = (SectionPanel)component;
            EnableDesignMode(section.ContentPanel, nameof(SectionPanel.ContentPanel));
        }
    }
}
