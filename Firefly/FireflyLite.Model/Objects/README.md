# 离线对象编辑数据契约

- PointObject 保留原有 API 和 Clone() 同 ID 语义；Duplicate() 生成新 ID。矩形继续使用左下角及宽高。
- ObjectFactory 显式登记点、矩形、直线、圆、椭圆、多边形和单段三次贝塞尔曲线，共七类。其他图元未实现。
- PlanarObject 只为新增类型复用身份、显示名称、可见性及平面高度；不引入无关的属性。
- PlanarPoint 为有限二维坐标，单位毫米，Y 向上。线段使用端点，圆和椭圆使用中心和半径，多边形隐式闭合且不重复首点，曲线允许部分控制点重合或闭合。多边形未检查共线、自交、绕序。
- Capabilities 只描述实际实现的编辑数据属性；圆和椭圆的半径通过专用属性编辑，不宣称已支持通用宽高面板。线段、多边形、曲线声明 ControlPoints，不宣称已支持通用位置或尺寸编辑。
- ObjectCollection 持有深复制数据，GetSnapshot 返回独立副本；通过 BeginEdit / TryApply 明确提交。任何集合变更使旧会话过期；会话只能成功提交一次。
- 现有 AnchorPoint 仍位于 UI 层，九宫格与位置读数的转换、变换属性及实际绑定器留待下一独立阶段；不创建重复枚举。现有 ObjectPropertyProfiles 尚未与新增模型建立映射。
- PointPropertiesBinder 保持原行为，未接入集合；后续绑定会话 Draft，明确提交后刷新列表。
- 本模块只保存离线编辑数据，不生成几何路径，不依赖显示组件或设备。
