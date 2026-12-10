# 2D / 3D 算子配置页

## 页面职责

此页面用于离线维护一份本地算子配置 JSON，提供算子条目顺序、算子级使能、DLL 函数名及参数值的查看和编辑。

它**不是**视觉流程画布，也不是生产算法注册器：

- 视觉流程组合仍由 `FireflyLite.Model.Vision.VisionWorkflow` 保存节点、执行连接、数据绑定和显式输出。
- 算子定义仍由 `FireflyLite.Vision.Operators.OperatorDefinition` 与 `OperatorRegistry` 管理稳定类型 ID、分类、输入输出端口和参数定义。
- 参数草稿与提交仍由 `OperatorEditDraft`、`ParameterApplyService` 完成。
- `OperatorOverviewPage` 不加载 DLL、不反射调用函数、不执行视觉算法，也不产生真实图像或点云结果。

两者分开是有意的：当前设置页的 JSON 文件不能冒充 `.firefly` 工程内的视觉流程，也不能替代算法工程师交付的正式算子定义。

## 页面能力

- 2D 与 3D 两个页面分别维护独立文档。
- 新增、删除、上移、下移算子条目。
- 通过算子列表复选框修改**算子级** `enabled`。
- 编辑 DLL 函数名。
- 按参数类型动态生成文本、整数、数值、布尔及固定选项输入控件。
- 固定选项显示本地化名称，持久化使用稳定值。
- 导入、保存和另存为本地 JSON。
- 保存前完整校验；导入失败不替换当前文档。

执行、单步执行及应用到真实视觉服务的入口保持禁用，直到正式执行服务契约接入。

## JSON 格式

根对象：

| 字段 | 类型 | 说明 |
|---|---|---|
| `schemaVersion` | integer | 当前为 1 |
| `dimension` | string | 必须与当前页面一致：`2D` 或 `3D` |
| `operators` | array | 有序算子条目，最多 512 个 |

算子条目：

| 字段 | 类型 | 说明 |
|---|---|---|
| `sequence` | integer | 唯一正整数执行序号 |
| `dllFunctionName` | string | 已使能算子必须填写；禁用算子可留空 |
| `enabled` | boolean | 算子级使能，不是参数级使能 |
| `parameters` | array | 最多 256 个参数 |

参数条目：

| 字段 | 类型 | 说明 |
|---|---|---|
| `key` | string | 算子内唯一稳定键 |
| `name` | string | 显示名称 |
| `type` | string | `string`、`integer`、`number`、`boolean`、`choice` |
| `value` | 对应类型 | 当前值 |
| `unit` | string | 可选单位 |
| `minimum` / `maximum` | number | 数值参数可选上下界，含边界 |
| `choices` | array | 仅 `choice` 参数使用，1 至 128 项 |

`choice` 的每项必须包含唯一的稳定 `value` 和非空显示 `name`。参数的 `value` 必须匹配其中一个稳定值。非 `choice` 参数不能携带 `choices`。

## 导入安全与校验

- 文件最大 256 KB，JSON 最大深度 32。
- 拒绝重复 JSON 属性名、额外 JSON 内容、未知参数类型及错误数据类型。
- 拒绝重复算子序号、重复参数键、重复选项稳定值。
- 数值范围必须合法，当前值必须处于范围内。
- 参数对象不允许出现 `enabled`；使能状态只属于算子条目。
- 2D 文件不能导入 3D 页面，反之亦然。

## 当前边界与下一步

当前文件是本地算子条目配置，不包含正式算子类型 ID、输入输出端口定义、工程流程连线、算法运行结果或原生资源句柄。后续接入正式算子目录时，应以 `OperatorDefinition` / `OperatorRegistry` 为唯一元数据来源，再由视觉流程工程保存节点实例及参数，而不是把此页面的本地列表直接当作生产执行图。
