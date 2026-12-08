# HW-03b — 相机离线样本及元数据契约

## 前置与现有边界
HW-03a 最终提交 59a1974 的 CI 47982603606 已完成且 success。已复核 MainView.CameraPreview.cs：当前预览接收亮度、深度、高度三类 Image，复制 Bitmap 并释放旧副本；本次不改动该界面。Vision 现有项目依赖 Model；本次不新增算子或执行器。

## 本次实现
新增 Model/Devices/OfflineCameraSample.cs，定义 OfflineCameraSampleOrigin、OfflineCameraSampleKind、OfflineCameraView、OfflineCameraSample、OfflineCameraSampleSet。
- 仅描述人工生成或调用方提供的离线样本，不表示真实设备采集成功。
- 图像、深度、高度、点云元数据独立；二维尺寸为像素，必须为正，点云元数据不接受二维尺寸，点数可为空或非负。
- 成像来源可为 Mono、Left、Right、Combined、Unknown；分组不保证双目同步、同一时刻或坐标配准。
- 时间使用可空 DateTimeOffset，转换为 UTC 时保留实际时刻；未知不补当前时间。
- 原始样本 ID、配置 Key、格式、单位和资源标识不自动归一化。清单按 Ordinal 检查样本 ID 唯一性。
- 只保存不可变描述，复制并包装列表；不持有 SDK、VTK、System.Drawing 类型、图像缓冲区或实际空间点列，不读取文件，不接入设备或视觉执行链。
- 本轮元数据模型不是图像解码器，也不证明实际资源存在、文件内容匹配或标定有效。

## 回归
独立检查项目显式链接新源码，固定 15 组入口内 ModelReportedValues 新增 OfflineSampleMetadata、OfflineSampleInvalidArguments、OfflineSampleSetIsolation 三组子检查，全部使用人工内存描述。原有生产逻辑、UI 样式和工程文件格式不变。
本轮验收以 GitHub Actions 实际结果为准；独立编译不等于完整解决方案编译。

## 后续
HW-03c：进一步核对公共相机描述的依赖边界和离线兼容性；审查是否需独立程序集。真实设备适配、硬件采集、真实设备安全验收不在此变更范围。
