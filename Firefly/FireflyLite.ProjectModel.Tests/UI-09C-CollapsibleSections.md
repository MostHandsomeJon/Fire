# UI-09C 公共属性分区与折叠

- 基线 32273cc，CI 47800954773：500/500。
- SectionPanel 保留原始内容区、图标、设计器与默认不折叠行为；新增 Collapsible、Collapsed、ExpandedHeight 和 CollapsedChanged。
- 公共次按钮提供可访问折叠入口，不执行验证、提交或取消；折叠仅隐藏内容、记录高度，恢复原控件实例。
- 正式基本信息卡片使用 SectionPanel 及其原有内容宿主，保留正文、输入控件、事件、完整标题提示及独占字体；FlatScrollHost 继续监听真实尺寸。
- 两项专项测试，预计联合 502。其他分组和 SectionGroupBox 保留原样；未验证实际 VS Designer、自动高度复杂组合、不同 DPI 或截图。
- 无新依赖，不修改设备及加工逻辑。
