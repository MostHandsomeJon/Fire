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
