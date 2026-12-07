# 独立普通文档编辑器

此项目仅用于普通文字与静态图片文档。复用原有 FireflyTheme 和公共控件，无主应用或设备依赖。

## 构建及运行

Windows 上使用安装了 .NET Framework 4.8.1 开发包的 Visual Studio 打开本目录的 csproj，选择 Release / x64 构建，再单独运行输出目录中的 FireflyLite.OfflineDocument.Standalone.exe。启动后默认无文档，不加载任何外部文件。

## 人工检查（未执行）

1. 新建普通文档，输入名称和说明、导入静态图片，观察实时字节数、预览与未保存提示。
2. 保存至新的 .odoc 文件，关闭并重新打开，检查文字与图片一致。
3. 修改后分别检查应用草稿、放弃草稿、恢复已保存及关闭取消。
4. 检查快捷键、输入框删除、资源列表选择和文件冲突提示。
5. 在实际 Windows 环境检查不同 DPI、窗口缩放和预览释放。

自动化基线为 67 项独立回归；宿主仅进行构建及输出检查，不声称上述人工操作已通过。原生标题栏和系统对话框仍由 Windows 绘制。

## CI 构建产物

构建和 67 项回归全部通过后，对应 GitHub Actions 运行记录将提供 offline-document-standalone-x64 产物。BuildInfo.txt 记录源码提交及 EXE 的 SHA-256，供下载后核对。该产物不是签名安装包；需要 Windows 和 .NET Framework 4.8.1 运行环境。构建成功不等于实际窗口交互验收通过。
