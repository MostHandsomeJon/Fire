# UI-04A 公共输入与选择控件

- 基线：3bdefec，联合回归 449/449（CI 47791983613）。
- DarkComboBox 增加原生格式化事件、显示文本和只读选择模式兼容入口。
- 画布及对象列表改为 Designer 声明的公共紧凑下拉框，保留原有选项、选择和业务事件。
- DarkNumericUpDown 修复舍入边界、极值步进溢出、禁用/只读 Enter 与滚轮状态。
- 原有测试仅更新对象列表选择框的正式公共类型断言，其他断言保留；新增 4 项回归。
- 本轮不更改 InputTextBox、RoundedTextBox、NumberInput 的公开行为；主题及实际显示验收继续 UI-04B。
- 未引入第三方依赖。实际 VS Designer、Windows 截图和人工交互未验收。
