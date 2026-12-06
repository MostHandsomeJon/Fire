# 离线对象编辑数据契约

- 保留 PointObject 的已有属性与 Clone() 同 ID 语义；新增 Duplicate() 产生新 ID。
- IGeometryObject 为当前点、矩形的公共最小契约。Capabilities 仅描述位置和二维尺寸，不替代现有 UI 的 ObjectPropertyProfiles，也不代表任何设备或执行能力。
- RectangleObject 当前只保存左下角位置和二维尺寸，不提供专用属性绑定器、旋转等扩展属性。
- ObjectCollection 持有深复制数据，GetSnapshot 返回独立副本。修改副本不更新集合；通过 BeginEdit / TryApply 明确提交。
- 集合级 Revision 是保守的冲突检测：任何成功集合变更均使其他旧会话过期。会话成功提交一次后结束，即使参数未变化也会更新版本。
- 集合支持明确登记的点和矩形两种类型；其余类型尚未实现。名称允许重复，身份以 ID 区分。
- 现有 PointPropertiesBinder 仍然使用原模型，未接入集合。后续宿主绑定会话 Draft，明确提交后刷新列表；不能把 GetSnapshot 的对象当作实时内部引用。
- 本模块不依赖 Geometry、VTK、硬件或视觉算法，只用于离线图形编辑。
