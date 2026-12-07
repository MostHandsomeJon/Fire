# UI-09B 搜索框及空列表句柄回归修复

- 基线 965aa42；CI 47800378491 失败于 ConfirmedSelectionSynchronizesNativeFocusWithoutPublishingRequests，空态隐藏列表导致句柄未创建。
- 保留列表可见属性与原生句柄，通过空提示覆盖、禁用及移除 TabStop 隔离交互。原有独立焦点测试不变；更新 UI-09A 空状态测试以验证覆盖契约。
- 新增 SearchBox 与 Designer，复用 InputTextBox、SecondaryButton，输入变化、清除及 Escape。使用文字搜索标签，未新增搜索图标。
- 正式行数组、ObjectCount、GetRows 和正式选择不受筛选影响；名称、中文类型和枚举名匹配，保留原始序号、版本和草稿。隐藏选中对象时禁止作用于该对象的工具按钮；取消选择仍可用。
- 搜索无结果复用公共空提示，状态区显示总数/匹配数，宿主错误优先。
- 新增 2 项测试，预计联合 500；真实 CI、VS Designer、截图、多 DPI 仍待验收。无新依赖，不改设备或加工逻辑。
