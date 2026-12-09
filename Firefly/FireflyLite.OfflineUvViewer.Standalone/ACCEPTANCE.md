# 独立固定 UV 预研模块：架构审查及验收基线

## 1. 范围

独立普通图形预研，基于 .NET Framework 4.8.1、C# 7.3、AnyCPU 和 WinForms/GDI+。仅显示固定合成立方体和六种二维三角形样本；不接收实际工件、外部 STL、图像、设备参数，不提供通用曲面参数化或实际加工精度评价。独立 csproj，不加入正式解决方案。

## 2. 职责与依赖

| 层级 | 类或项目 | 职责 |
| --- | --- | --- |
| 固定只读数据 | Geometry.Preview | 内置图集、固定形状对比与无量纲指标 |
| 显示状态 | FixedChartSelection / ShapeComparisonSession | 窗口内固定编号及观察状态、样本切换 |
| 显示偏好 | PreviewDisplayPreferences / PreviewPreferencesStore | 不可变偏好、严格文件校验及主动保存 |
| 绘制 | UvAtlasPainter / CubePreviewPainter / FixedChartPainter / ShapeComparisonPainter | 固定屏幕显示、GDI 资源管理 |
| 控件 | UvAtlasControl / CubePreviewControl / ComparisonCanvas | 双缓冲、显示事件及刷新 |
| 主题 | PreviewControlFactory / 复用 FireflyTheme | 创建普通主题控件；不保存状态、不注册业务事件 |
| 窗口 | OfflineUvViewerForm / ShapeComparisonForm | 组织界面、事件协调、控件所有权 |
| 检查 | UvViewerChecks / UvWindowChecks / Geometry.Checks | 独立托管与窗口自动验证 |

主窗口与子窗口通过只读偏好快照传递状态，不直接操作彼此控件。两个预览画布共享固定只读模型；选中区域不持久化。窗口关闭不隐式保存；配置回退不自动覆盖原文件。绘制器不依赖窗口，工厂创建的控件由窗体负责释放；共享主题字体不由单个绘制器释放。

## 3. 已核验基线

下列结果对应已完成的历史提交，不代表本次修改后的结果。

| 检查 | 提交 | CI | 结果 |
| --- | --- | --- | --- |
| Geometry 离线检查 | e488bdf | [#3](https://github.com/MostHandsomeJon/Fire/actions/runs/48224220053) | 15/15 |
| UV 托管与窗口检查 | 6402f8b | [#7](https://github.com/MostHandsomeJon/Fire/actions/runs/48228139330) | 20/20 + 3/3；0 警告、0 错误 |
| 集成回归 | 6402f8b | [#173](https://github.com/MostHandsomeJon/Fire/actions/runs/48228139421) | 成功 |
| 主题重构回归 | e09b846 | [#8](https://github.com/MostHandsomeJon/Fire/actions/runs/48229455776) | 成功 |
| 集成回归 | e09b846 | [#174](https://github.com/MostHandsomeJon/Fire/actions/runs/48229455676) | 成功 |
| 布局与短周期资源 | 7ea986a | [#9](https://github.com/MostHandsomeJon/Fire/actions/runs/48229799807) | 20/20 + 5/5；0 警告、0 错误 |
| 集成回归 | 7ea986a | [#175](https://github.com/MostHandsomeJon/Fire/actions/runs/48229800021) | 成功 |
| 归档回归 | af9d781 | [UV #10](https://github.com/MostHandsomeJon/Fire/actions/runs/48230070265) | 成功 |
| 集成回归 | af9d781 | [#176](https://github.com/MostHandsomeJon/Fire/actions/runs/48230070240) | 成功 |

7ea986a 的 20 组托管及 5 组窗口检查已从实际日志核验。当前归档仅修改说明文档，不修改任何源码、项目文件或测试成功条件；新提交的 CI 结果仍须独立确认。

## 4. 独立程序验收

构建 FireflyLite.OfflineUvViewer.Standalone.csproj，Release / AnyCPU；可执行文件为 bin/Release/FireflyLite.OfflineUvViewer.exe。无参数显示独立预研窗口，--self-test 运行 20 组托管检查，--window-test 运行 5 组真实 WinForms 窗口检查（合成事件、实际控件位图及临时配置文件）。不访问真实用户配置或剪贴板的自动测试与人工操作验收须分开记录。

| 人工验收项目 | 预期 | 当前状态 |
| --- | --- | --- |
| 正常窗口、最小窗口及工具栏换行 | 控件不遮挡，画布仍可见 | 自动边界检查通过；未人工验收 |
| 100%、125%、150%、200% DPI | 字体、标签、图形及按钮可读 | 未人工验收 |
| 双显示器窗口移动 | 布局及显示保持合理 | 未人工验收 |
| 实际鼠标及 Esc | 固定区域高亮与取消一致 | 未人工验收 |
| 实际剪贴板复制 | 报告与预览一致，异常有提示 | 未人工验收 |
| 重复开启关闭及长时间运行 | 无持续异常资源增长 | 短周期检查通过；未测长时间 |
| 旧版 VTK 原生渲染 | 独立 SDK 与真实显示验收 | 未验收、非本模块 |

## 5. 架构审查收尾

已收敛两个窗体的普通主题控件构造；共用字体及次级按钮颜色以 FireflyTheme 为准。保留既有配置格式、文件路径、窗口交互和测试隔离。未对实际物理对象建立参数化、加工映射或生产集成，不应以独立固定图形模块的测试通过替代上述能力的验收。

当前风险：工具栏布局与视觉对比需要人工确认；配置并发写入不承诺跨进程事务；关闭未保存偏好属现有约定；长期 GDI/句柄趋势尚未实测。后续只在上述独立普通图形范围内修复验收问题。

## 6. 短周期诊断说明

自动窗口测试新增 2 轮预热及 2 批各 8 轮关闭检查，日志记录 RESOURCE warmup、batch1、batch2。严格断言窗口及已检查子控件释放、句柄销毁、OpenForms 数量恢复；进程级句柄及 GDI/USER 对象数量只作观察，不设任意增长阈值，也不替代长时间人工验收。LAYOUT 日志记录两种窗口三档尺寸；工具栏边界及控件不重叠是自动断言，不等于实际字体可读性或 DPI 验收。

## 7. 布局和资源实测归档（2026-12-09）

来源：[UV Viewer #9](https://github.com/MostHandsomeJon/Fire/actions/runs/48229799807)，源码提交 `7ea986a5a0161285a6862351b760cbea4ca9afd7`。Windows CI 编译 0 Warning(s)、0 Error(s)，托管 20/20，窗口 5/5。以下为日志原始尺寸与计数，未进行外推。

| 窗口 | 实际外部尺寸（px） | 工具栏尺寸（px） |
| --- | --- | --- |
| 主窗口默认 | 1016 × 619 | 994 × 43 |
| 主窗口缩小 | 800 × 480 | 778 × 43 |
| 主窗口最小 | 640 × 360 | 618 × 78 |
| 分析窗口默认 | 876 × 659 | 854 × 43 |
| 分析窗口缩小 | 760 × 520 | 738 × 43 |
| 分析窗口最小 | 620 × 480 | 598 × 43 |

| 采样阶段 | 进程句柄 | GDI 对象 | USER 对象 |
| --- | ---: | ---: | ---: |
| 2 轮预热后 | 379 | 29 | 19 |
| 第一批 8 轮后 | 380 | 31 | 19 |
| 第二批 8 轮后 | 380 | 31 | 19 |

逐轮窗体、受检子控件及其句柄销毁断言和 OpenForms 恢复断言全部通过。相较预热后，最终句柄 +1、GDI +2、USER 0；第二批三个计数均无新增。不证明长期无泄漏，不是内存占用测量，不能外推其他 DPI、显示器或操作系统。

## 8. 阶段收尾判定

固定合成示例独立模块的自动验收已形成可复现基线。人工桌面验收仍为开放项，记录模板见 [MANUAL_ACCEPTANCE.md](MANUAL_ACCEPTANCE.md)。不将固定示例、GDI+ 轴测显示和普通二维形状统计认定为任意 STL 曲面参数化或原生 VTK 纹理渲染成果。后续仅针对独立普通图形模块的实际验收问题调整，不通过增加演示样本冒充求解功能完成。

## 9. 独立交付验证

新增 CI 白名单交付目录，在 Release 构建及原有回归成功后，仅复制固定图形查看器及所需 Geometry DLL、可选构建生成的运行时配置和说明文件；从交付目录重新执行 20/20 与 5/5 两套检查。成功后归档检查日志、提交标识与 SHA-256 清单，并上传 Actions artifact。交付包保留 14 天；不发布正式生产版本、不加入正式解决方案，不含用户配置、实际模型或设备 SDK。当前新增打包步骤尚须以新 CI 实际结果确认。人工桌面验收仍未执行。

## 10. 已验证交付结果

80c6479 的 [UV Viewer #11](https://github.com/MostHandsomeJon/Fire/actions/runs/48231847921) 成功：原始目录及交付目录分别 20/20 + 5/5，0 警告、0 错误；上传 artifact 16248909699，56458 字节。[交付包](https://github.com/MostHandsomeJon/Fire/actions/runs/48231847921/artifacts/16248909699) 保留至 2026-12-23 04:54:36 UTC。集成 #177 成功。公开资料调研仅记录在 OPEN_SOURCE_REVIEW.md，不修改已验收源码。
