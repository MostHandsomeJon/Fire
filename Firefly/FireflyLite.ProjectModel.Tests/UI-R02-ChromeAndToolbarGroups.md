# UI-R02 — 公共标题栏、Tab 与普通编辑工具分组整改

基线 UI-R01 4b18aefdb15503e10e212e86b4ef443a8db88ee6，CI 47964559162 / Job 147135095234 实际失败：模型 323/323、公共 UI 167/167 通过，编辑器编译成功，Editor_CompactInformationUsesSharedSectionsAndScroll 在 minButton 实际宿主边界断言失败；主界面未执行。

- FireflyForm 增加 Designer 可配置 FitTitleButtonsToHeader（默认 false）。紧凑工程窗启用，按实际 Dock.Right 宿主客户区高度同步按钮，原按钮宽度/样式不变，尺寸变化时重排且防重入。原失败断言保留并增加变化高度的验证。
- PageTabControl 复用同一绘制方法，在页签完整可见时补绘实际 GetTabRect 头部、选中最后绘制；排除页面区域，溢出保持原生 OwnerDraw。新增实际位图背景及页面保护测试。
- ObjectListControl 使用既有 ResponsiveToolPanel 的 SetFlowBreak 区分新增/删除与排序/可见性；DrawingCanvasControl 复用同一公共工具栏实现网格/坐标轴小组。原控件、事件、命令保留。
- 公共 UI 新增 2 项，预计联合 542（323+169+31+19）；新增 CI 未确认前不得宣称通过。
- 未完成实际用户截图、左右面板拖动、全解决方案构建及视觉像素级人工验收。仅修改普通离线界面和测试，不接入设备或加工业务。