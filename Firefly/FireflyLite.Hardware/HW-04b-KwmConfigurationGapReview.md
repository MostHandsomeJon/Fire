# HW-04b — Kwm 旧配置字段差异与离线展示查询

## 前置验收与来源
HW-04a 最终提交 06d745f 的双模式 CI 47986528141 已完成且 success。本轮重新打开原始 MartianTool-曲面贴图-振镜-相机.zip 中 IntelliCarve.DebugTools/Config/Camera/KwmCameraProfile.json，核对字段声明；同时读取本分支 Model/Devices/CameraCaptureConfig.cs 和 OfflineCameraSample.cs。仅审查结构，不执行旧程序集、不复制配置数值、不实现设备参数转换或写入。

## 旧字段结构差异报告
下表描述旧文件中的实际字段分区与现有软件模型的覆盖范围，不是参数迁移规则、设备兼容性结论或实际配置建议。

| 旧配置字段或分区 | 静态审查结果 |
|---|---|
| SchemaVersion、ProfileKey、Name、CameraKey（3–9 行） | 旧配置具有独立的文件身份、显示名称和相机身份。现有 CameraCaptureConfig 有 Key、Brand；不应把两个身份混为一谈，旧版本及显示名称的迁移语义未确认。 |
| Capture（11–69 行） | 现有 KwmCaptureConfig 有独立采集参数 DTO，但字段组织不同，不能认为旧 JSON 可以直接加载。 |
| Capture.EngineMode、Capture.ExposureMode、Capture.RepeatExposureCount、Capture.Hdr | 旧文件采用平铺字段及分组，现有 DTO 使用嵌套类型；未验证值域或枚举兼容性。 |
| Capture.Brightness（40–45 行） | 旧文件存在独立亮度生成分区，现有 KwmCaptureConfig 无同名嵌套分区。 |
| Capture.RadiusFilter、DepthFilter、ReflectFilter（47–69 行） | 旧文件存在三个过滤配置分区，现有 KwmCaptureConfig 无同名分区；不推断视觉算法或硬件实现等价性。 |
| Roi（71–109 行） | 旧文件包含独立 ROI/Obb 分区；视觉工作流相关职责需独立审查。 |
| Processing（111–135 行） | 旧文件包含 OperatorOrder、StatisticalFilter、VoxelDownsample；不合并到相机公共数据模型。 |
| Calibration（137–140 行） | 旧文件有 FilePath 字段，现有软件独立管理标定资源；尚未验证文件格式与坐标语义。 |
| Output（142–153 行） | 旧文件含多项输出意愿字段；现有资源模型及输出目录体系不同，保存策略需要另行审查。 |
| Preview（155–164 行） | 旧文件包含 ImageMode、ShowOverexposure、DepthDisplayMinMm、DepthDisplayMaxMm；现有采集 DTO 具有部分相关描述，但不证明预览行为等价。 |

上述分区差异不表示现有软件缺少全部对应功能，只说明未发现同构字段或尚未完成兼容性验证。未进行自动迁移，也未改变任何现有 JSON、设备操作或工艺逻辑。

## 本轮代码
在既有 OfflineCameraSampleSet 增加 FindById 与 FilterForDisplay，供离线清单的选择及类别/成像来源筛选。ID 精确匹配，不归一化；Unknown 来源与不限来源不同；返回只读集合并保留原始顺序；缺少高度图等样本时返回空集合，不用其他样本替代。仅操作不可变元数据，不读取资源、不创建图像、不接入真实预览界面。

## 回归和后续
OfflineSampleDisplaySelection 验证原始 ID、大小写、空白、图像类别、来源、顺序、未知来源、缺失样本、非法输入及只读集合。仍纳入固定 15 组 ModelReportedValues 子检查，双模式 CI 实际结果为准。
HW-04 的旧配置结构审查已记录；实际 SDK 接入、旧配置转换、真实图像展示及完整解决方案编译尚未完成。本轮下一阶段为 HW-05a 如本单目/双目配置与资料审查；不将旧项目中未确认的相机品牌视作如本 SDK。
