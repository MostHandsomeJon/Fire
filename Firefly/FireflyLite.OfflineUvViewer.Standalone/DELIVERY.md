# 独立固定图形预览交付说明

仅用于内置固定示例的 Windows WinForms 普通图形查看与分析。不是正式生产软件、曲面参数化求解器或原生 VTK 程序。

## 交付来源与条件

由 Offline UV viewer checks 工作流生成。Release / AnyCPU / .NET Framework 4.8.1。仅当原构建目录及独立交付目录的 20 项托管、5 组窗口检查及 4 个固定数学例子全部通过时上传 artifact。Actions 运行页的 Artifacts 区域提供 ZIP，需有仓库访问权限；保留期 14 天，过期需重新运行工作流。不创建 GitHub Release 或安装程序，不承诺已签名。

## 白名单内容

| 文件 | 说明 |
| --- | --- |
| FireflyLite.OfflineUvViewer.exe | 独立固定示例查看器 |
| FireflyLite.Geometry.dll | 既有托管几何依赖 |
| FireflyLite.OfflineUvViewer.exe.config | 若构建生成则包含 |
| README.md / ACCEPTANCE.md / MANUAL_ACCEPTANCE.md / DELIVERY.md / CURVATURE_STUDY.md | 使用与验收记录 |
| self-test.log / window-test.log / curvature-study.log | 从交付目录执行的实际检查输出 |
| build-info.json | 提交 SHA、运行 ID、构建配置与检查结果 |
| SHA256SUMS.txt | 上述文件的 SHA-256，不含清单自身 |

不包含用户显示偏好、生产配置、实际工件、外部模型、相机、振镜、机械臂或原生 SDK 文件。测试使用隔离临时目录，不访问实际用户配置。

## 独立验收

下载已成功工作流的 artifact 并解压至普通独立目录。使用满足 .NET Framework 4.8.1 要求的 Windows 环境，不需要安装 VTK 或设备 SDK。按 build-info.json 核对源码提交；可使用 Windows PowerShell 的 Get-FileHash -Algorithm SHA256 比对清单。哈希仅用于文件一致性，不等同数字签名。

无参数启动查看器；--self-test 验证 20 组托管检查；--window-test 验证 5 组窗口检查；--curvature-study 核对 4 个固定数学例子。人工桌面结果填写 MANUAL_ACCEPTANCE.md，不能以 CI 代替实际 DPI、多显示器、真实剪贴板及长时间资源验收。用户偏好仍沿用独立本地目录；人工测试建议使用隔离测试账号。
