# 独立离线 VTK 浏览验证

## 范围
独立 WinForms / .NET Framework 4.8.1 / x64 示例，仅供普通本地 STL 浏览。未加入正式解决方案，不接入 MainView、工程会话、设备、工件定位、加工或投影包裹计算；不修改正式项目的依赖。不包含或分发 SDK DLL。

## 源码依据
用户上传 MartianTool ZIP 的 IntelliCarve.DebugTools.csproj 第 91–96 行声明 ActiViz 5.8.0.607、mummy 1.0.2.599、AMD64。VtkRenderHost.cs 第 2382–2395 行读取 STL，第 2490–2502 行检查宿主，第 3201–3226 行建立控件，第 6357–6371 行记录缓存导航及原生资源重复释放问题。ZIP 未包含 Kitware/VTK DLL。
官方资料：
- https://examples.vtk.org/site/CSharp/IO/ReadSTL/
- https://vtk.org/doc/nightly/html/classvtkRenderer.html
- https://vtk.org/doc/nightly/html/classvtkRenderWindow.html
- https://www.kitware.com/activiz-9-5-release/
现代 C++ API 文档仅作语义参考，不保证旧 C# 包装器签名兼容。新版 ActiViz 目标框架不同，不能直接替换旧 DLL。

## 改进与边界
- 持久视口、Renderer、Reader、Mapper、Actor；普通显示模式切换不重新读盘或构建网格。
- 主动刷新请求由 UI Timer 合并；不限制原生交互器的内部帧率，不承诺 60 FPS。
- 记录读取及管线建立时间与主动 Render 调用时间，后者在辅助描述中。不是 GPU 帧时间，也不是完整交互 P95。
- 非空、扩展名、文件大小检查是基本浏览输入约束，不是完整 STL 安全或拓扑校验。旧版包装器的 Unicode 路径、异常行为及内存上限需要在隔离环境验证。
- 独立项目要求 VtkSdkDir 指向已有且获授权的相同版本 SDK；原生运行依赖须由维护人员依据其合法 SDK 部署清单配置。没有实际 DLL，故本次没有进行 Windows 编译、渲染、原生资源释放或性能验收。
- 需要在隔离环境验证空模型、取消选择、连续替换、实体/线框切换、反复关闭、DPI 以及长时间渲染；在通过之前不得将本示例描述为正式主界面集成或完整三维功能。
- 基线集成 CI #133 已失败，已知为上一轮工程窗口剪贴板断言。此次不修改该测试，不宣称已有回归恢复。

## 第二轮：可独立验证的主动刷新统计
新增 RenderRefreshTracker，统计请求、合并请求、成功/失败次数和最近 120 个成功 Render 调用耗时的中位数及 P95（nearest-rank）。UI Timer 仍是唯一主动刷新入口，渲染中的请求延后，不允许重入，释放后拒绝新请求。统计不是 GPU 帧时间。独立 Checks 控制台直接编译同一份托管源码，不引用 VTK 或设备程序集；独立 CI 负责执行六组确定性用例。CI 成功仅证明托管刷新状态与统计规则，不证明旧版 ActiViz 编译或原生渲染。初始化失败时禁用浏览命令。另修正工程窗口剪贴板回归用例，使其走实际鼠标事件而不是直接修改内部手势；未删减原断言，结果以集成 CI 为准。

## 第三轮：诊断降频与清理异常保护
前置基线 6086888 的 Offline VTK managed #1 及 Integration #135 均通过。新增独立 250 ms 诊断刷新，在统计改变时才生成显示文字；排序工作区复用，不在每个主动 Render 后生成摘要。ResourceCleanup 顺序执行全部清理步骤，保留并汇总普通托管异常；旧模型及自有 Renderer 清理前撤销字段所有权，普通清理错误停止浏览入口并记录 Trace。候选未尝试加入场景时不调用 RemoveActor。新增三组托管测试，固定 CI 总数为九组。该机制不保证能够捕获 AccessViolationException、原生进程崩溃或释放失败后的实际图形状态；这些仍需真实 SDK 隔离运行验证。未接入正式解决方案，未新增设备、定位或加工逻辑。

## 第四轮：独立依赖元数据审查
前置基线 dd15864 的 Offline VTK managed #2 和 Integration #136 均 completed / success。Checks 项目新增只读 SdkMetadataAudit，从独立浏览 csproj 读取两项显式程序集声明，使用 .NET Framework AssemblyName.GetAssemblyName 检查既有文件的名称、版本、区域、公钥标识和声明架构，不加载 SDK 执行代码，也不下载或分发任何组件。结果区分 MATCH、MISMATCH、MISSING、INVALID_IMAGE、READ_ERROR；匹配仅表示托管元数据相符，不验证强名称签名、PE 全部属性、API 兼容性、传递依赖或原生运行行为。新增三组托管测试，CI 总数十二组，另外针对真实项目声明与人工空目录验证缺失报告。参考 Microsoft Learn: https://learn.microsoft.com/en-us/dotnet/api/system.reflection.assemblyname.getassemblyname?view=netframework-4.8.1 。本轮未修改正式主界面、设备、加工或实际渲染实现；真实 SDK 不在仓库中，原生构建和运行仍未验收。

## 第五轮：离线浏览交互与 CI 误报修正
06aeacb 对应 CI #3 的实际十二组托管测试全部通过，人工空目录审查也输出两条 MISSING 及边界说明；整个步骤由于预期非零退出码被 PowerShell runner 传播而失败。现在仅在原退出码、两项报告和临时目录清理成功之后明确返回 0，未放宽原断言。Integration #137 已通过。独立浏览窗口新增模型摘要区域，模型身份和普通操作反馈分别呈现；候选模型成功接管后才更新身份，适应视图失败单独报告；实体/线框命令按当前模式启用，重复选择不重新请求渲染。清空模型重置摘要，资源异常标记显示状态不可确认。此次未取得实际 SDK，窗口改动仍为源码级，未进行原生编译或运行验证；不接入正式主界面或任何加工设备。

## 第六轮：独立窗口、浏览控件和显示场景分层
基线 c4f2f38：Offline VTK managed #4 与 Integration #138 均通过。参考上传源码 VtkRenderHost.cs 3191–3226 的宿主初始化、6357–6371 的缓存页面生命周期说明，以及 VtkSceneRenderer.cs 1149–1169 的 STL 清理职责，拆出 OfflineVtkViewerControl（界面、Renderer 宿主及刷新调度）与 OfflineMeshScene（普通本地 STL 管线、实体/线框属性、候选资源替换、模型摘要和释放）。OfflineVtkViewerForm 仅承载控件并在 Shown 后请求初始化。场景不执行 Render、不拥有 Renderer、不向上层返回原生对象。现有十二项托管检查不覆盖两个新类的真实原生行为。此次只在独立项目内复用控件，未加入正式解决方案或设备相关业务，未验证 Windows 原生编译、句柄重建或 SDK 运行。上传的托管 DLL 元数据已在此前审查，PCL ZIP 中未确认完整 ActiViz 桥接环境；未将任何二进制提交到仓库。

## 第七轮：独立浏览功能扩展
前置基线 4e9fcdd 的托管 CI #5 已通过。独立控件增加 STL/PLY 文件类型、原始点/单元数量摘要、点表示、透视/正交切换及独立二维图片窗口。点集显示采用顶点字形管线；Reader、可选 glyph、Mapper、Actor 由场景按逆序清理。相机只负责普通浏览，图片查看不涉及 VTK 纹理映射、物理坐标或加工。新增两组文件约束托管测试，不是 STL/PLY 解析测试。图片像素约束在解码后检查，不是针对恶意输入的完整内存防护。未取得完整 Windows SDK；包括 vtkPLYReader、vtkVertexGlyphFilter 的旧版 C# 签名、原生运行、图像窗口和长期性能仍未验收。本轮未完成坐标轴显示、VTK 纹理预览和 Windows 原生验收，未修改正式解决方案或连接任何设备。

## 第八轮：通用方向标识及固定纹理演示
基线 55a2d63 的 Offline VTK managed #6（14/14）与 Integration #140 均 completed / success。参考旧源码 VtkRenderHost.cs 2316–2342 的普通方向标识 API，新增 OfflineOrientationMarker，独立管理 Widget 与 AxesActor；首次启用后只切换可见性，释放早于宿主交互器。参考 VtkSceneRenderer.cs 594–630 中 BMP/Texture/Plane 的普通渲染 API，新增 OfflineTextureDemoForm：固定合成棋盘、独立窗口及独立 Renderer，不接受用户模型、位置、尺寸或加工参数；临时文件在 Reader 释放后删除。新增点集显示模式约束，避免无面的普通点集界面误称实体显示。未取得完整旧版 SDK，这些新类的真实编译、可见性、句柄及关闭测试仍未验收。没有新增设备坐标、工件定位、曲面映射或加工功能；未加入正式解决方案。当前 14 组托管测试只验证其覆盖的托管逻辑，不能替代原生运行。

## 独立浏览验收记录（待实际 Windows 运行）
| 项目 | 可观测结果 | 当前证据 |
| --- | --- | --- |
| 构建 | 完整授权 SDK 与显式程序集版本一致，独立项目编译成功 | 未执行 |
| 普通模型 | 本地公开测试 STL/PLY，非空文件可显示；无效文件不覆盖旧模型 | 未执行 |
| 显示状态 | 实体/线框/点切换；无面点集只允许点显示 | 未执行 |
| 普通相机与标识 | 适应视图、正交/透视、方向标识开关，不改变模型 | 未执行 |
| 纹理演示 | 固定棋盘图在独立窗口显示；关闭后临时文件清除 | 未执行 |
| 生命周期 | 多次打开/关闭浏览及演示窗口，无原生异常；记录内存曲线 | 未执行 |
| 大模型 | 同一普通测试模型记录读取耗时、主动 Render P50/P95、进程内存 | 未执行 |
| 托管检查 | 19 组固定断言通过 | [CI #13](https://github.com/MostHandsomeJon/Fire/actions/runs/48206396624)（ca6125c），19/19，0 警告、0 错误 |

## 第九轮：实际离线验证记录
详见 [独立验证记录](OFFLINE_VALIDATION.md)。基线 #7、#141 均成功；Linux Python VTK 9.6.2 对近百万面合成 STL 连续 60 次渲染、纯点 PLY、损坏 STL 完成实际测试。Windows ActiViz 5.8 原生验收仍未执行，本轮只记录实测证据，不修改显示实现或正式解决方案。

## 第十轮：可复现的独立显示验证
基线 ff5b990 的托管 CI #8（14/14）与 Integration #142 均成功。新增 `offline_visual_checks.py`，实际在 Linux Python VTK 9.6.2 EGL 环境执行，通过方向标识显隐十轮、固定棋盘显示及移除十轮和临时文件清理；完整数据见 [OFFLINE_VALIDATION.md](OFFLINE_VALIDATION.md)。此脚本不是 Windows ActiViz 原生验收，也不纳入正式应用；不修改生产代码。新增脚本保留与实测相同的英文说明和断言。

## 第十一轮：独立窗口生命周期实测
基线 c0a5b8a 的托管 CI #9 与 Integration #143 均通过。新增 `offline_lifecycle_checks.py`，实际运行 20 轮合成球窗口创建、渲染、普通相机投影切换、清空及释放检查，数据见 [OFFLINE_VALIDATION.md](OFFLINE_VALIDATION.md)。脚本仅适用于独立 Linux/Python VTK 离屏验证，不代表旧版 Windows SDK 验收，不修改正式应用。

## 独立浏览可用性完善
基线 9d79a71 的普通文本查看器 CI #7 已通过（集成 #150 当时仍在执行）。本轮普通离线浏览器增加窗口级屏幕点大小偏好（1–8，默认 2），加载新模型时沿用本窗口设置，现有模型仅更新 Actor 显示属性；无模型时只记录设置。原生更新失败时恢复最近成功值。工具栏改为自动高度及换行；不增加实际模型定位、物理参数或加工功能。新增两组托管偏好测试，覆盖边界、去重、窗口隔离、异常及无模型更新；共 16 组固定检查。旧版 Windows SDK 仍缺失，真实原生编译、控件布局及点大小显示未验收，托管检查不替代原生测试。未改正式解决方案或设备模块。

## 公共主题与普通图片资源完善
基线 1488719 的托管 CI #11（48205329135）实际日志确认 16/16、0 警告、0 错误，集成 CI #151（48205329294）通过。本轮独立普通浏览器复用现有 FireflyTheme 的共享字体与颜色，普通按钮保留原生 Button、统一状态颜色；普通图片查看先校验实际流长度、编码与扩展名，再复制独立位图，预览前释放源流，不与模型关联。像素上限仍在解码后检查，并非完整解码内存保护。新增两组实际 Windows System.Drawing 测试，覆盖 PNG/JPEG/BMP 复制后独占打开、删除源文件仍可读，及空文件、超限、错误后缀、编码不一致时资源释放；托管固定基线提高至 18。新 CI 待确认；原生 VTK 窗口与实际布局尚未验证。未修改正式解决方案及设备代码。

## 独立浏览收尾：异常清理与验收状态
基线 23f8dcf：托管 CI #12（48205885749）日志确认 18/18、0 警告、0 错误，集成 #152（48205885735）通过。此次仅收尾普通离线浏览：释放前撤销原生对象所有权，将计时器、方向标识、场景及自有 Renderer 的清理纳入既有 ResourceCleanup；普通托管异常保留并汇总，基础控件释放置于 finally。动态方向标识及视图按钮辅助访问名称与可见文字一致。普通图片拒绝空路径，解码器 ArgumentException 转为带原始异常的 InvalidDataException，不吞掉真实内存异常。新增一组损坏图片及空路径测试，固定托管基线 19；GDI+ 可能以 OutOfMemoryException 表示无效图像，测试允许此报告但仍检查文件释放。未取得 Windows 原生 SDK，因此新增原生生命周期路径仍是源码审查，不是原生实测。下一次验收应以真实 Windows 独立浏览器为主，不再以增加无关辅助功能代替该验收。

## 当前收尾结论（2026-12-09）
ca6125c 对应托管 CI #13 实际日志确认 19/19，0 警告、0 错误。最新集成 #153 仍未确认最终结果。五个独立项目的 113 项显式源码引用静态审查无缺失、无重复，详见 [统一验收记录](../OFFLINE_REVIEW_STATUS.md)。原生浏览宿主的 13 项源码引用存在不等于旧 SDK 编译成功。原生编译、真实窗口、人工布局与长期原生资源验收仍未完成；不再以增加无关辅助功能替代验收。本次仅文档更新。
