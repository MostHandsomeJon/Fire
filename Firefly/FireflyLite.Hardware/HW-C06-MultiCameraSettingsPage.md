# HW-C06 — 正式 Settings 多相机离线页面验收

## 前置验收
HW-C05 最终提交 87b1b0b 的 Hardware offline contract checks 48027664006、Settings offline page checks 48027664385 均 completed / success。

## 本轮修改
复用 Run-SettingsPageChecks.ps1 的正式 Settings Debug/Release x64 构建、STA 窗体及现有主题。使用五条人工文本身份记录和正式视图模型构建器，核对相机分组、重复名称与 Key、行顺序、选择身份、缺失提示、既有诊断颜色，以及 Kwm、如本单目/双目与未知布局的只读摘要。通过现有页面公开 API 绑定只读摘要文本，切换缺失资源时检查上一摘要隐藏。未绑定实际设备参数或运行时实例，不启动 Shell/Presenter、不修改生产代码或配置文件。

## 验收产物
新增 offline-multi-camera-unknown.png、offline-multi-camera-stereo.png、offline-multi-camera-missing.png、multi-camera-checks.log；工作流核对非空产物与 PASS SettingsPageMultiCameraOfflineDisplay。实际结果以最终 CI 为准。截图生成与控件断言不等于人工视觉审查，也不证明整个业务流程已接入。

## 未完成项
三相机项目为离线资料类库，设备基类、实际驱动和 SDK 尚未实现；真实设备及其安全验收由合格维护人员负责。正式编辑会话、完整解决方案构建及历史 Prism.Core 清理仍未验收。下一阶段 HW-C07 进行相机资料模块正式构建及离线验收汇总，不宣称实机完成。
