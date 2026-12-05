using System;
using System.IO;
using System.Windows.Forms;
using FireflyLite.Application.Settings.DeviceSettings.Services;
using FireflyLite.Application.Settings.DeviceSettings.ViewModels;
using FireflyLite.Application.UI.Forms;
using FireflyLite.Model.Devices;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Application.Settings.DeviceSettings.Views
{
    /// <summary>
    /// 导入资源的窗口。窗体壳在设计器里改尺寸；内容是 <see cref="DeviceEditView"/>。
    /// 这里只负责选文件、预览和保存装配引用。
    /// </summary>
    internal sealed partial class DeviceEditDialog : FireflyForm
    {
        #region 字段

        /// <summary>
        /// 这次编辑的数据。界面不直接改文件。设计器入口下为 null。
        /// </summary>
        private DeviceEditSession session;

        /// <summary>
        /// 设计器里排好的导入界面。
        /// </summary>
        private readonly DeviceEditView view = new DeviceEditView { Dock = DockStyle.Fill };

        #endregion

        #region 构造

        /// <summary>
        /// 设计器入口。运行时请用带会话的构造。
        /// </summary>
        internal DeviceEditDialog()
        {
            InitializeComponent();
        }

        /// <summary>
        /// 创建导入窗口。
        /// </summary>
        /// <param name="edit">当前设备的编辑会话。</param>
        /// <param name="adding">是否正在新增设备。</param>
        internal DeviceEditDialog(DeviceEditSession edit, bool adding)
        {
            // 1、设计器布局（ClientSize 等在 Designer.cs）。
            InitializeComponent();

            // 2、运行时：标题、层级描边；内容放进 contentHost。
            //    DeviceEditView 是 Dock.Fill，改它的 Size 不会撑大窗口。
            session = edit;
            Text = (adding ? "添加" : "导入") + (edit.Camera ? "相机" : "振镜");
            ShowLanguageButton = false;
            UseLayeredFrame = true;
            contentHost.Controls.Add(view);

            // 3、相机和振镜的页签不一样，先藏掉用不到的。
            view.ShowSlots(edit.Camera);
            view.SaveClicked += Save;
            view.CancelClicked += (sender, e) =>
            {
                DialogResult = DialogResult.Cancel;
                Close();
            };
            view.ImportClicked += Import;

            // 4、设备文件两种设备都有。其余页签按种类补上，并显示已经装配的路径。
            BindSlot("Device");
            if (edit.Camera)
            {
                BindSlot("Capture");
                BindSlot("Intrinsic");
                BindSlot("Extrinsic");
            }
            else
            {
                BindSlot("Correction");
            }
        }

        #endregion

        #region 打开与导入

        /// <summary>
        /// 打开窗口时显示已经装配的文件。
        /// </summary>
        private void BindSlot(string slot)
        {
            // 1、先把装配里记的路径显示出来。没有路径就只给说明，不预览。
            string initial = session.Reference(slot);
            view.SetPath(slot, initial);
            if (string.IsNullOrWhiteSpace(initial))
            {
                ShowHint(slot, "尚未导入。可以选本机任意位置的文件，不在 Config 里的会复制到 Config\\Imported。");
                return;
            }

            // 2、路径还在就读文件并预览。文件丢了或格式不对，把原因写在预览区，不打断开窗口。
            try
            {
                session.SelectFile(slot, initial);
                ShowPreview(slot);
            }
            catch (Exception ex)
            {
                ShowHint(slot, ex.Message);
            }
        }

        /// <summary>
        /// 弹出文件框并导入。
        /// </summary>
        private void Import(object sender, string slot)
        {
            using (OpenFileDialog picker = new OpenFileDialog())
            {
                // 1、校正文件是 COR，其余资源是 JSON。两种都允许选所有文件，避免扩展名不一致时选不到。
                picker.Title = "导入";
                picker.Filter = slot == "Correction" ? "COR 文件|*.cor|所有文件|*.*" : "JSON 配置|*.json|所有文件|*.*";
                if (picker.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                // 2、导入成功后刷新路径和预览。失败只提示，不关掉窗口。
                try
                {
                    string relative = session.Import(slot, picker.FileName);
                    view.SetPath(slot, relative);
                    ShowPreview(slot);
                }
                catch (Exception ex)
                {
                    MessageBox.Show(this, ex.Message, "导入失败");
                }
            }
        }

        #endregion

        #region 预览

        /// <summary>
        /// 用现有只读控件预览这个资源。
        /// </summary>
        private void ShowPreview(string slot)
        {
            // 1、换预览前先清掉上一份，避免两个控件叠在一起。
            Panel host = view.Preview(slot);
            host.Controls.Clear();

            // 2、校正文件没有 JSON，只把路径交给校正预览。
            if (!session.Resources.ContainsKey(slot))
            {
                if (slot == "Correction")
                {
                    GalvoCorrectionControl correction = new GalvoCorrectionControl { Dock = DockStyle.Fill };
                    correction.SetData(session.Reference(slot));
                    host.Controls.Add(correction);
                }

                return;
            }

            // 3、其余资源按 JSON 内容选对应的只读控件。
            Control preview = CreatePreview(slot, session.Resources[slot].Value);
            preview.Dock = DockStyle.Fill;
            host.Controls.Add(preview);
        }

        /// <summary>
        /// 按资源种类选择预览控件。
        /// </summary>
        private static Control CreatePreview(string slot, JObject json)
        {
            // 1、设备文件：有相机类型或品牌是 KWM 就用相机控件，否则当振镜。
            if (slot == "Device")
            {
                if (string.Equals((string)json["Brand"], "KWM", StringComparison.OrdinalIgnoreCase) || json["CameraType"] != null)
                {
                    CameraDeviceControl camera = new CameraDeviceControl();
                    camera.SetData(json.ToObject<CameraDeviceFile>());
                    return camera;
                }

                GalvoDeviceControl galvo = new GalvoDeviceControl();
                galvo.SetData(json.ToObject<GalvoDeviceFile>());
                return galvo;
            }

            // 2、采集参数按品牌分开。不是如本就按 Kwm 的字段来预览。
            if (slot == "Capture")
            {
                if (string.Equals((string)json["Brand"], "RVBUST", StringComparison.OrdinalIgnoreCase))
                {
                    RvbCaptureControl rvb = new RvbCaptureControl();
                    rvb.SetData(json.ToObject<RvbCaptureConfig>());
                    return rvb;
                }

                KwmCaptureControl kwm = new KwmCaptureControl();
                kwm.SetData(json.ToObject<KwmCaptureConfig>());
                return kwm;
            }

            // 3、内参看单目还是双目，控件不一样。
            if (slot == "Intrinsic")
            {
                CameraIntrinsicConfig intrinsic = json.ToObject<CameraIntrinsicConfig>();
                if (string.Equals(intrinsic.CameraType, "Stereo", StringComparison.OrdinalIgnoreCase))
                {
                    StereoIntrinsicControl stereo = new StereoIntrinsicControl();
                    stereo.SetData(intrinsic);
                    return stereo;
                }

                MonoIntrinsicControl mono = new MonoIntrinsicControl();
                mono.SetData(intrinsic);
                return mono;
            }

            // 4、剩下的是外参：只要旋转矩阵和平移向量。
            CameraExtrinsicConfig extrinsic = json.ToObject<CameraExtrinsicConfig>();
            CameraExtrinsicControl extrinsicView = new CameraExtrinsicControl();
            extrinsicView.SetData(new ExtrinsicViewData
            {
                RotationMatrix = extrinsic.RotationMatrix,
                TranslationVector = extrinsic.TranslationVector
            }, null);
            return extrinsicView;
        }

        /// <summary>
        /// 预览区只显示一句说明。
        /// </summary>
        private void ShowHint(string slot, string text)
        {
            // 1、说明和预览共用同一块区域，先清掉原来的控件。
            Panel host = view.Preview(slot);
            host.Controls.Clear();
            host.Controls.Add(new Label
            {
                Dock = DockStyle.Fill,
                Text = text,
                TextAlign = System.Drawing.ContentAlignment.MiddleCenter
            });
        }

        #endregion

        #region 保存

        /// <summary>
        /// 保存装配引用。
        /// </summary>
        private void Save(object sender, EventArgs e)
        {
            try
            {
                // 1、保存成功才关窗口。失败留在这里，用户还能改路径再试。
                session.Save(false);
                DialogResult = DialogResult.OK;
                Close();
            }
            catch (Exception ex)
            {
                MessageBox.Show(this, ex.Message, "无法保存");
            }
        }

        #endregion
    }
}
