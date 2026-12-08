# HW-C07 — 相机资料类库独立构建与专项阶段验收

## 前置验收
HW-C06 最终提交 44a1d78 的 Hardware offline contract checks 48028199639、Settings offline page checks 48028199427 均 completed / success。正式 Settings 页面检查包含多相机人工资料的树节点、选择身份、摘要和截图产物；尚未人工审阅截图。

## 本轮修改
在现有双模式 CI 的 formal-model 任务中，分别重新构建 Camera.Base、Camera.Kwm、Camera.Rvb 的 Debug / Release x64 原始项目，共六次项目构建。核对实际 DLL 的程序集名称、Amd64 元数据、文件长度与 SHA256，保存独立日志和 camera-library-build-inventory.csv；核对六个唯一构建记录后生成 camera-library-build-checks.log（PASS OfflineCameraStandaloneBuilds 6/6）。只进行当前离线资料类库构建与文件元数据检查，不实例化设备或加载实际厂家 SDK。保留原双模式公共契约回归及 Settings 独立页面验收。

## 阶段状态
| 范围 | 状态 |
| --- | --- |
| 三个独立相机项目及解决方案节点 | 已建立，原 Release 联合构建通过 |
| 现有配置 DTO 复用、离线资料浏览 | 已实现，双模式回归通过 |
| Kwm / Rvb 模块文档 | 已提交，厂家资料尚未核实 |
| 多相机只读列表与正式 Settings 页面 | HW-C05 / HW-C06 回归通过 |
| 三项目 Debug / Release 独立构建 | 本轮新增，实际结果以 CI 为准 |
| 实际相机设备基类、厂家驱动、SDK、真实采集 | 未实现 |
| 完整解决方案、正式编辑会话、历史 Prism.Core 清理 | 未完成或未验收 |

## 边界
本轮未修改生产类、设备状态或控制、厂家依赖、配置文件、正式 UI。构建与离线测试通过不代表实际相机接入完成。涉及真实设备及危险设备联动的实现和安全验收由合格维护人员负责。后续离线软件工作应优先处理明确的用户界面或配置文档缺陷，不重复扩大审查框架。
