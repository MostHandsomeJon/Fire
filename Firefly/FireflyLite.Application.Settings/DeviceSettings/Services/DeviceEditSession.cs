using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using FireflyLite.Business.Devices;
using FireflyLite.Model.Devices;
using Newtonsoft.Json.Linq;

namespace FireflyLite.Application.Settings.DeviceSettings.Services
{
    /// <summary>
    /// 一次设备编辑。读入 DeviceConfig.json 里的一台相机或振镜，记下用户导入的资源文件，保存时写回装配。
    /// 不改界面。窗口只通过这里拿路径、导入文件和保存。
    /// </summary>
    internal sealed class DeviceEditSession
    {
        #region 字段

        /// <summary>
        /// DeviceConfig.json 的完整路径。
        /// </summary>
        private readonly string manifest;

        /// <summary>
        /// 打开时读到的原文。保存前再读一遍，原文变了就放弃，避免盖掉别人刚写的内容。
        /// </summary>
        private readonly string original;

        /// <summary>
        /// 内存里的装配 JSON。导入只改这一份，点保存才落盘。
        /// </summary>
        private readonly JObject document;

        /// <summary>
        /// 当前这一组设备：相机是 Camera，振镜是 Galvo。
        /// </summary>
        private readonly JArray devices;

        /// <summary>
        /// 同时只允许一次保存，避免两个人一起写同一份装配文件。
        /// </summary>
        private static readonly object SaveLock = new object();

        /// <summary>
        /// 正在编辑的那一台设备。新增时是空对象，已经加进 <see cref="devices"/>。
        /// </summary>
        internal readonly JObject Entry;

        /// <summary>
        /// 按 Config 目录解析相对路径。
        /// </summary>
        internal readonly ResourceLoader Loader;

        /// <summary>
        /// true 表示相机，false 表示振镜。
        /// </summary>
        internal readonly bool Camera;

        /// <summary>
        /// 这次导入过的资源。键是 Device、Capture、Intrinsic、Extrinsic。校正文件不进这里。
        /// </summary>
        internal readonly Dictionary<string, ResourceDraft> Resources = new Dictionary<string, ResourceDraft>();

        /// <summary>
        /// 打开编辑时 Entry 的快照。用来判断装配引用有没有改过。
        /// </summary>
        private readonly JObject _entrySnapshot;

        #endregion

        #region 构造

        /// <summary>
        /// 打开装配文件，定位要编辑的那一台设备。
        /// </summary>
        /// <param name="path">DeviceConfig.json 的完整路径。</param>
        /// <param name="camera">true 编辑相机，false 编辑振镜。</param>
        /// <param name="index">在数组里的下标。小于 0 表示新增一台。</param>
        /// <param name="expectedKey">打开时界面上的设备 Key。和文件不一致就拒绝编辑。</param>
        internal DeviceEditSession(string path, bool camera, int index, string expectedKey)
        {
            // 1、整份文件读进内存，并记住原文。
            manifest = path;
            original = File.ReadAllText(path);
            document = JObject.Parse(original);
            Loader = new ResourceLoader(Path.GetDirectoryName(path));
            Camera = camera;

            // 2、取出相机或振镜数组。文件里没写这一节就补一个空数组。
            string group = camera ? "Camera" : "Galvo";
            devices = document[group] as JArray ?? new JArray();
            if (document[group] == null || document[group].Type == JTokenType.Null)
            {
                document[group] = devices;
            }

            // 3、新增一台空设备；编辑现有设备时核对下标和 Key。
            if (index < 0)
            {
                Entry = new JObject();
                devices.Add(Entry);
            }
            else
            {
                Entry = devices.ElementAtOrDefault(index) as JObject;
                if (Entry == null || (string)Entry["Key"] != expectedKey)
                {
                    throw new IOException("设备列表已改变，请刷新后再编辑。");
                }
            }

            // 4、留下 Entry 快照，供 IsDirty 比较装配引用。
            _entrySnapshot = (JObject)Entry.DeepClone();
        }

        #endregion

        #region 草稿/编辑

        /// <summary>
        /// 把当前设备已配置的资源读进 <see cref="Resources"/>，供原位编辑共用一份草稿。
        /// </summary>
        internal void LoadExistingResources()
        {
            // 1、相机加载四类资源；振镜只加载设备文件。
            if (Camera)
            {
                TryLoadSlot("Device");
                TryLoadSlot("Capture");
                TryLoadSlot("Intrinsic");
                TryLoadSlot("Extrinsic");
                return;
            }

            TryLoadSlot("Device");
        }

        /// <summary>
        /// 有相对路径才加载；缺失的 slot 跳过。
        /// </summary>
        /// <param name="slot">资源种类。</param>
        private void TryLoadSlot(string slot)
        {
            // 1、装配里没写路径则跳过。
            string relative = Reference(slot);
            if (string.IsNullOrWhiteSpace(relative))
            {
                return;
            }

            // 2、按相对路径挂到草稿字典。
            SelectFile(slot, relative);
        }

        /// <summary>
        /// 把界面收集到的 JSON 写进指定 slot 的草稿，并同步装配引用里的 Key。
        /// </summary>
        /// <param name="slot">Device、Capture、Intrinsic、Extrinsic。</param>
        /// <param name="edited">控件回读后的完整资源对象。</param>
        internal void ApplyResourceJson(string slot, JObject edited)
        {
            // 1、edited 不可为空。
            if (edited == null)
            {
                throw new ArgumentNullException(nameof(edited));
            }

            // 2、必须先有草稿，否则说明还没选资源文件。
            ResourceDraft draft;
            if (!Resources.TryGetValue(slot, out draft))
            {
                throw new InvalidDataException(slot + "：尚未加载资源草稿，请先选择资源文件。");
            }

            // 3、合并字段，并用路径 + Key 写回装配引用。
            draft.MergeValue(edited);
            string key = (string)draft.Value["Key"];
            string relative = Reference(slot);
            if (string.IsNullOrWhiteSpace(relative))
            {
                throw new InvalidDataException(slot + "：缺少资源路径。");
            }

            SetReference(slot, relative, key);
        }

        /// <summary>
        /// 只更换资源文件引用（内容以新文件为准）。等价于 <see cref="Import"/>。
        /// </summary>
        /// <param name="slot">资源种类。</param>
        /// <param name="pickedFullPath">用户选中的完整路径。</param>
        /// <returns>写入装配的相对路径。</returns>
        internal string ReplaceReferenceOnly(string slot, string pickedFullPath)
        {
            // 1、直接走导入流程。
            return Import(slot, pickedFullPath);
        }

        /// <summary>
        /// 是否相对打开时有未保存改动（资源字段或装配引用）。
        /// </summary>
        /// <returns>有改动为 true。</returns>
        internal bool IsDirty()
        {
            // 1、装配引用（Entry）相对快照有变化。
            if (!JToken.DeepEquals(Entry, _entrySnapshot))
            {
                return true;
            }

            // 2、任一资源草稿相对 Initial 有变化。
            foreach (KeyValuePair<string, ResourceDraft> pair in Resources)
            {
                if (!JToken.DeepEquals(pair.Value.Value, pair.Value.Initial))
                {
                    return true;
                }
            }

            return false;
        }

        /// <summary>
        /// 保存前核对：装配引用 Key 与资源 JSON 的 Key 必须一致。
        /// </summary>
        internal void ValidateKeys()
        {
            // 1、逐个 slot 比对 JSON Key 与装配引用 Key。
            foreach (KeyValuePair<string, ResourceDraft> pair in Resources)
            {
                string jsonKey = (string)pair.Value.Value["Key"];
                string referenceKey = pair.Key == "Device"
                    ? (string)Entry["Key"]
                    : (string)(Entry[pair.Key] as JObject)?["Key"];
                if (string.IsNullOrWhiteSpace(jsonKey))
                {
                    throw new InvalidDataException(pair.Key + "：资源文件缺少 Key。");
                }

                if (!string.Equals(jsonKey, referenceKey, StringComparison.Ordinal))
                {
                    throw new InvalidDataException(
                        pair.Key + "：引用 Key（" + (referenceKey ?? "空") + "）与资源文件 Key（" + jsonKey + "）不一致。");
                }
            }
        }

        /// <summary>
        /// 读出草稿 JSON，供界面回灌。没有该 slot 时返回 null。
        /// </summary>
        /// <param name="slot">资源种类。</param>
        /// <returns>草稿的深拷贝；无该 slot 时为 null。</returns>
        internal JObject GetResourceJson(string slot)
        {
            // 1、有草稿则返回深拷贝，避免界面改到会话内部对象。
            ResourceDraft draft;
            return Resources.TryGetValue(slot, out draft) ? (JObject)draft.Value.DeepClone() : null;
        }

        #endregion

        #region 读取引用

        /// <summary>
        /// 读出装配里某一类资源现在指向的相对路径（相对 <see cref="ResourceLoader.ConfigRoot"/>）。
        /// 抬头「路径」框、保存写盘、共享判定都读这里，不存绝对盘符路径。
        /// </summary>
        /// <param name="slot">Device、Capture、Intrinsic、Extrinsic 或 Correction。</param>
        /// <returns>如 Devices/Cameras/Kwm.json、Imported/xxx.json；未配置时为 null。</returns>
        internal string Reference(string slot)
        {
            // 1、设备文件：Entry.ConfigPath 是字符串相对路径。
            if (slot == "Device")
            {
                return (string)Entry["ConfigPath"];
            }

            // 2、振镜校正：Entry.CorrectionPath 同样是字符串相对路径（.cor，无 Key）。
            if (slot == "Correction")
            {
                return (string)Entry["CorrectionPath"];
            }

            // 3、采集 / 内参 / 外参：Entry[slot] = { Key, Path }，这里只取 Path。
            return (string)(Entry[slot] as JObject)?["Path"];
        }

        #endregion

        #region 导入

        /// <summary>
        /// 把用户浏览选中的资源挂到当前设备。
        /// 路径约定：
        /// - 装配与抬头只记「相对 Config 根」的路径（正斜杠），从不写 D:\... 这种绝对路径；
        /// - 已在 Config 树下 → 直接引用，不复制；
        /// - 在 Config 外（任意盘符）→ 复制到 Config\Imported\，再引用 Imported/文件名；
        /// - 同名已存在且不是同一文件 → 文件名加 8 位 Guid 后缀，避免盖掉别人的导入。
        /// Key 一律取自文件内容，由 <see cref="SelectFile"/> 写入装配引用。
        /// </summary>
        /// <param name="slot">资源种类：Device、Capture、Intrinsic、Extrinsic、Correction。</param>
        /// <param name="pickedFullPath">对话框返回的本机绝对路径。</param>
        /// <returns>写入装配的相对路径（相对 Config），供界面抬头显示。</returns>
        internal string Import(string slot, string pickedFullPath)
        {
            // 1、绝对路径必须指向已存在的文件。
            if (string.IsNullOrWhiteSpace(pickedFullPath) || !File.Exists(pickedFullPath))
            {
                throw new FileNotFoundException("找不到所选资源", pickedFullPath);
            }

            // 2、统一成带尾部分隔符的 Config 根，便于 StartsWith 判断「是否已在配置树内」。
            //    例：D:\App\Config\  ；选中的 full 若以其为前缀，则算内部文件。
            string root = Loader.ConfigRoot.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
                + Path.DirectorySeparatorChar;
            string full = Path.GetFullPath(pickedFullPath);
            string relative;
            if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
            {
                // 3a、已在 Config 下：去掉根前缀得到相对路径，并统一为正斜杠（与 JSON 里现有写法一致）。
                //     例：D:\App\Config\Calibration\Ext1.json → Calibration/Ext1.json
                relative = full.Substring(root.Length).Replace('\\', '/');
            }
            else
            {
                // 3b、Config 外：复制进 Config\Imported，装配只认相对路径，换机/重启仍能 Resolve。
                //     例：C:\Users\me\Desktop\PointCloudCamera1.json
                //       → 复制为 D:\App\Config\Imported\PointCloudCamera1.json
                //       → 相对路径 Imported/PointCloudCamera1.json
                string folder = Path.Combine(Loader.ConfigRoot, "Imported");
                Directory.CreateDirectory(folder);
                string name = Path.GetFileName(full);
                string dest = Path.Combine(folder, name);

                // 3c、Imported 里已有同名且不是同一文件：加短 Guid，避免覆盖历史导入。
                //     例：PointCloudCamera1.json → PointCloudCamera1-288ebabe.json
                if (File.Exists(dest) && !string.Equals(Path.GetFullPath(dest), full, StringComparison.OrdinalIgnoreCase))
                {
                    name = Path.GetFileNameWithoutExtension(name) + "-" + Guid.NewGuid().ToString("N").Substring(0, 8) + Path.GetExtension(name);
                    dest = Path.Combine(folder, name);
                }

                // 3d、源与目标不是同一路径才 Copy（防止已在 Imported 时自我覆盖异常）。
                if (!string.Equals(Path.GetFullPath(dest), full, StringComparison.OrdinalIgnoreCase))
                {
                    File.Copy(full, dest, true);
                }

                relative = "Imported/" + name;
            }

            // 4、用相对路径挂载：读 JSON/校验、写 Entry 引用、填 Resources 草稿。
            SelectFile(slot, relative);
            return relative;
        }

        /// <summary>
        /// 把「已在 Config 下」的相对路径挂到当前设备：解析成绝对路径 → 校验 → 写引用与草稿。
        /// 相对路径由 <see cref="Import"/> 或装配原文提供，禁止传入盘符绝对路径。
        /// </summary>
        /// <param name="slot">资源种类。</param>
        /// <param name="relative">相对 Config 的路径，如 Devices/Cameras/Kwm.json。</param>
        internal void SelectFile(string slot, string relative)
        {
            // 1、相对 → 绝对：Loader.ConfigRoot + relative；文件必须真实存在。
            string full = Loader.Resolve(relative);
            if (!File.Exists(full))
            {
                throw new FileNotFoundException("找不到所选资源", full);
            }

            // 2、校正文件：二进制 .cor，装配只记 CorrectionPath，不进 Resources 草稿、无 Key。
            if (slot == "Correction")
            {
                if (!string.Equals(Path.GetExtension(full), ".cor", StringComparison.OrdinalIgnoreCase))
                {
                    throw new InvalidDataException("请选择 COR 文件。");
                }

                Entry["CorrectionPath"] = relative;
                return;
            }

            // 3、其余资源必须是 JSON；禁止把 DeviceConfig.json 自己当成设备/标定资源选进来。
            if (!string.Equals(Path.GetExtension(full), ".json", StringComparison.OrdinalIgnoreCase) ||
                string.Equals(full, manifest, StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidDataException("请选择设备或标定资源 JSON。");
            }

            // 4、读入草稿并做 slot 结构校验；装配引用的 Key 以文件内 Key 为准（与抬头同步）。
            ResourceDraft draft = new ResourceDraft(full);
            ValidateDraftForSlot(slot, draft, Camera);
            Resources[slot] = draft;
            SetReference(slot, relative, (string)draft.Value["Key"]);
        }

        /// <summary>
        /// 导入/挂载时校验资源 JSON 的最小结构，避免选错文件拖到保存才失败。
        /// 这里只做「能不能当该 slot 用」的门槛检查；品牌与设备是否一致等跨资源规则
        /// 仍由保存时的 <see cref="DeviceAssemblyService"/> / ResourceValidator 做完整校验。
        /// </summary>
        /// <param name="slot">Device / Capture / Intrinsic / Extrinsic。</param>
        /// <param name="draft">已读入的资源草稿。</param>
        /// <param name="camera">true 按相机设备文件校验 Device；false 按振镜。</param>
        private static void ValidateDraftForSlot(string slot, ResourceDraft draft, bool camera)
        {
            // 1、所有进 Resources 的 JSON 都必须有业务 Key（装配引用与抬头都靠它）。
            string key = (string)draft.Value["Key"];
            if (string.IsNullOrWhiteSpace(key))
            {
                throw new InvalidDataException(slot + "：所选文件缺少 Key，请选择正确的资源 JSON。");
            }

            // 2、设备文件：相机要 Brand + Mono/Stereo；振镜能反序列化即可（网口路径等保存时再查）。
            if (string.Equals(slot, "Device", StringComparison.OrdinalIgnoreCase))
            {
                if (camera)
                {
                    // 2a、相机：Brand 决定采集/内参能否配对；CameraType 决定内参单元个数。
                    CameraDeviceFile device = draft.Value.ToObject<CameraDeviceFile>();
                    if (device == null)
                    {
                        throw new InvalidDataException("设备文件：无法解析所选文件。");
                    }

                    if (string.IsNullOrWhiteSpace(device.Brand))
                    {
                        throw new InvalidDataException("设备文件：缺少 Brand。");
                    }

                    if (!IsMonoOrStereo(device.CameraType))
                    {
                        throw new InvalidDataException("设备文件：CameraType 必须是 Mono 或 Stereo。");
                    }
                }
                else
                {
                    // 2b、振镜：结构与相机不同，至少要能解成 GalvoDeviceFile。
                    GalvoDeviceFile galvo = draft.Value.ToObject<GalvoDeviceFile>();
                    if (galvo == null)
                    {
                        throw new InvalidDataException("振镜设备文件：无法解析所选文件。");
                    }
                }

                return;
            }

            // 3、采集参数：必须有 Brand；并用特征字段区分 KWM（ExposureTimeUs）与如本（CaptureParameters）。
            if (string.Equals(slot, "Capture", StringComparison.OrdinalIgnoreCase))
            {
                if (string.IsNullOrWhiteSpace((string)draft.Value["Brand"]))
                {
                    throw new InvalidDataException("采集参数：缺少 Brand。");
                }

                if (draft.Value["ExposureTimeUs"] == null && draft.Value["CaptureParameters"] == null)
                {
                    throw new InvalidDataException("采集参数：不是可识别的 KWM / 如本采集文件。");
                }

                return;
            }

            // 4、内参：CameraType 与成像单元个数一致，且每个单元的 3×3 矩阵有效。
            if (string.Equals(slot, "Intrinsic", StringComparison.OrdinalIgnoreCase))
            {
                CameraIntrinsicConfig intrinsic = draft.Value.ToObject<CameraIntrinsicConfig>();
                if (intrinsic == null)
                {
                    throw new InvalidDataException("内参：无法解析所选文件。");
                }

                if (!IsMonoOrStereo(intrinsic.CameraType))
                {
                    throw new InvalidDataException("内参：CameraType 必须是 Mono 或 Stereo。");
                }

                // 4a、单目 1 个单元，双目 2 个（左/右）。
                int expected = string.Equals(intrinsic.CameraType, "Stereo", StringComparison.OrdinalIgnoreCase) ? 2 : 1;
                int actual = intrinsic.Cameras == null ? 0 : intrinsic.Cameras.Count;
                if (actual != expected)
                {
                    throw new InvalidDataException("内参：成像单元数量应为 " + expected + "，实际是 " + actual + "。");
                }

                // 4b、逐单元检查内参矩阵，避免空单元或坏数据进草稿。
                if (intrinsic.Cameras != null)
                {
                    for (int i = 0; i < intrinsic.Cameras.Count; i++)
                    {
                        if (intrinsic.Cameras[i] == null || !IsMatrix3x3(intrinsic.Cameras[i].Matrix))
                        {
                            throw new InvalidDataException("内参：Cameras[" + i + "] 矩阵必须为 3×3 有效数值。");
                        }
                    }
                }

                return;
            }

            // 5、外参：旋转 3×3 + 平移三元，与品牌/单双目无关（任意相机可共用一份外参）。
            if (string.Equals(slot, "Extrinsic", StringComparison.OrdinalIgnoreCase))
            {
                CameraExtrinsicConfig extrinsic = draft.Value.ToObject<CameraExtrinsicConfig>();
                if (extrinsic == null)
                {
                    throw new InvalidDataException("外参：无法解析所选文件。");
                }

                if (!IsMatrix3x3(extrinsic.RotationMatrix))
                {
                    throw new InvalidDataException("外参：旋转矩阵必须为 3×3 有效数值。");
                }

                if (extrinsic.TranslationVector == null
                    || extrinsic.TranslationVector.Length != 3
                    || !AllFinite(extrinsic.TranslationVector))
                {
                    throw new InvalidDataException("外参：平移向量必须包含三个有效数值。");
                }
            }
        }

        /// <summary>
        /// CameraType 是否为约定的 Mono / Stereo（忽略大小写）。
        /// </summary>
        private static bool IsMonoOrStereo(string cameraType)
        {
            return string.Equals(cameraType, "Mono", StringComparison.OrdinalIgnoreCase)
                || string.Equals(cameraType, "Stereo", StringComparison.OrdinalIgnoreCase);
        }

        /// <summary>
        /// 是否为 3 行×每行 3 列、且元素均为有限数值的矩阵（内参 K / 外参 R）。
        /// </summary>
        private static bool IsMatrix3x3(double[][] matrix)
        {
            // 1、外层必须正好 3 行。
            if (matrix == null || matrix.Length != 3)
            {
                return false;
            }

            // 2、每一行必须 3 列且无 NaN/Infinity。
            for (int row = 0; row < 3; row++)
            {
                if (matrix[row] == null || matrix[row].Length != 3 || !AllFinite(matrix[row]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 数组元素是否均为有限 double（排除 null 数组、NaN、Infinity）。
        /// </summary>
        private static bool AllFinite(double[] values)
        {
            if (values == null)
            {
                return false;
            }

            for (int i = 0; i < values.Length; i++)
            {
                if (double.IsNaN(values[i]) || double.IsInfinity(values[i]))
                {
                    return false;
                }
            }

            return true;
        }

        /// <summary>
        /// 把路径和 Key 写进当前设备的装配项。
        /// </summary>
        /// <param name="slot">资源种类。</param>
        /// <param name="path">相对路径。</param>
        /// <param name="key">资源文件里的 Key。</param>
        /// <summary>
        /// 把相对路径与 Key 写入当前设备的装配项（内存中的 Entry，保存时才写 DeviceConfig.json）。
        /// path 必须是相对 Config 的路径，与 <see cref="Reference"/> 读出的格式一致。
        /// </summary>
        /// <param name="slot">资源种类。</param>
        /// <param name="path">相对 Config 的路径。</param>
        /// <param name="key">资源文件里的 Key；校正文件不会走到这里。</param>
        private void SetReference(string slot, string path, string key)
        {
            // 1、设备文件：ConfigPath + 整机 Entry.Key 一起改（换设备 JSON 往往换 Key）。
            if (slot == "Device")
            {
                Entry["ConfigPath"] = path;
                Entry["Key"] = key;
                return;
            }

            // 2、采集 / 内参 / 外参：写成 { Key, Path } 引用对象。
            Entry[slot] = new JObject { ["Key"] = key, ["Path"] = path };
        }

        #endregion

        #region 保存

        /// <summary>
        /// 别的设备是不是也指向同一个文件。是的话不能直接改原文件，要另存一份。
        /// </summary>
        /// <param name="full">资源文件的完整路径。</param>
        /// <returns>还有别的设备在用时为 true。</returns>
        private bool Shared(string full)
        {
            // 1、相机和振镜都要查。当前正在编辑的那一台不算，只看别人是不是还指着这个文件。
            foreach (string group in new[] { "Camera", "Galvo" })
            {
                foreach (JObject device in (document[group] as JArray ?? new JArray()).OfType<JObject>())
                {
                    if (ReferenceEquals(device, Entry))
                    {
                        continue;
                    }

                    List<string> paths = new List<string> { (string)device["ConfigPath"] };
                    foreach (string slot in new[] { "Capture", "Intrinsic", "Extrinsic" })
                    {
                        paths.Add((string)(device[slot] as JObject)?["Path"]);
                    }

                    foreach (string path in paths.Where(item => !string.IsNullOrWhiteSpace(item)))
                    {
                        if (string.Equals(Loader.Resolve(path), full, StringComparison.OrdinalIgnoreCase))
                        {
                            return true;
                        }
                    }
                }
            }

            return false;
        }

        /// <summary>
        /// 把这次编辑写回 DeviceConfig.json。写之前再用装配服务检查一遍这台设备。
        /// </summary>
        /// <param name="delete">true 表示从装配里移除这台设备，资源文件留在磁盘上。</param>
        internal void Save(bool delete)
        {
            lock (SaveLock)
            {
                // 1、打开之后文件被别人改过，就不再覆盖。
                if (File.ReadAllText(manifest) != original)
                {
                    throw new IOException("装配配置已被修改，请取消并刷新。");
                }

                // 2、在副本上改。失败时用 undo 把已经写出去的文件退回去。
                JObject candidate = (JObject)document.DeepClone();
                JArray list = (JArray)candidate[Camera ? "Camera" : "Galvo"];
                JObject edited = (JObject)list[devices.IndexOf(Entry)];
                Stack<Action> undo = new Stack<Action>();
                List<string> cleanup = new List<string>();
                string staged = Path.Combine(Loader.ConfigRoot, ".assembly-" + Guid.NewGuid().ToString("N") + ".json");
                try
                {
                    if (delete)
                    {
                        edited.Remove();
                    }
                    else
                    {
                        ValidateKeys();
                        WriteResources(edited, undo, cleanup);
                        if (string.IsNullOrWhiteSpace((string)edited["Key"]))
                        {
                            throw new InvalidDataException("请选择设备文件并填写设备 Key。");
                        }
                    }

                    // 3、先写到临时文件，让装配服务按这台设备检查。通过了再替换正式文件。
                    File.WriteAllText(staged, candidate.ToString());
                    if (!delete)
                    {
                        DeviceAssembly check = new DeviceAssemblyService(staged).Load();
                        List<AssemblyIssue> issues = check.Issues
                            .Where(issue => string.Equals(issue.DeviceKey, (string)edited["Key"], StringComparison.OrdinalIgnoreCase))
                            .ToList();
                        if (issues.Count > 0)
                        {
                            throw new InvalidDataException(string.Join(Environment.NewLine, issues.Select(issue => issue.FieldName + "：" + issue.Message)));
                        }
                    }

                    // 4、落盘前再确认原文未变，然后原子替换。
                    if (File.ReadAllText(manifest) != original)
                    {
                        throw new IOException("配置已改变，请刷新。");
                    }

                    File.Replace(staged, manifest, null);
                }
                catch
                {
                    while (undo.Count > 0)
                    {
                        undo.Pop()();
                    }

                    throw;
                }
                finally
                {
                    if (File.Exists(staged))
                    {
                        File.Delete(staged);
                    }
                }

                // 5、成功后清理临时备份文件。
                foreach (string file in cleanup)
                {
                    if (File.Exists(file))
                    {
                        File.Delete(file);
                    }
                }
            }
        }

        /// <summary>
        /// 把导入过的资源写进副本里的那一台设备。内容没变就只更新引用。
        /// </summary>
        /// <param name="edited">副本里正在编辑的设备。</param>
        /// <param name="undo">失败时按相反顺序执行的恢复动作。</param>
        /// <param name="cleanup">成功后可以删掉的临时文件。</param>
        private void WriteResources(JObject edited, Stack<Action> undo, List<string> cleanup)
        {
            foreach (KeyValuePair<string, ResourceDraft> pair in Resources)
            {
                ResourceDraft draft = pair.Value;
                if (File.ReadAllText(draft.Path) != draft.Original)
                {
                    throw new IOException("资源文件已改变：" + draft.Path);
                }

                JObject data = (JObject)draft.Value.DeepClone();
                string key = (string)data["Key"];
                string relative = Reference(pair.Key);

                // 1、内容有改动：别人也在用这个文件就另存，否则替换原文件并留下备份。
                if (!JToken.DeepEquals(data, draft.Initial))
                {
                    string token = Guid.NewGuid().ToString("N");
                    if (Shared(draft.Path))
                    {
                        string name = Path.GetFileNameWithoutExtension(relative) + "-" + token + ".json";
                        relative = Path.Combine(Path.GetDirectoryName(relative) ?? string.Empty, name).Replace('\\', '/');
                        if (pair.Key != "Device" && key == (string)draft.Initial["Key"])
                        {
                            data["Key"] = key = key + "_" + token.Substring(0, 8);
                        }

                        string copy = Loader.Resolve(relative);
                        using (StreamWriter writer = new StreamWriter(new FileStream(copy, FileMode.CreateNew)))
                        {
                            undo.Push(() => File.Delete(copy));
                            writer.Write(data.ToString());
                        }
                    }
                    else
                    {
                        string pending = draft.Path + "." + token + ".tmp";
                        string backup = pending + ".bak";
                        cleanup.Add(pending);
                        File.WriteAllText(pending, data.ToString());
                        File.Replace(pending, draft.Path, backup);
                        undo.Push(() => File.Replace(backup, draft.Path, null));
                        cleanup.Add(backup);
                    }
                }

                // 2、引用写回这台设备。
                if (pair.Key == "Device")
                {
                    edited["Key"] = key;
                    edited["ConfigPath"] = relative;
                }
                else
                {
                    edited[pair.Key] = new JObject { ["Key"] = key, ["Path"] = relative };
                }
            }
        }

        #endregion
    }

    /// <summary>
    /// 一份已经读入内存的资源 JSON。保存时用它和磁盘上的原文比较，避免盖掉导入之后又被别人改过的文件。
    /// </summary>
    internal sealed class ResourceDraft
    {
        #region 字段

        /// <summary>
        /// 资源文件的完整路径。
        /// </summary>
        internal readonly string Path;

        /// <summary>
        /// 读入时的原文。
        /// </summary>
        internal readonly string Original;

        /// <summary>
        /// 读入时解析出的对象。用来判断这次有没有改过内容。
        /// </summary>
        internal readonly JObject Initial;

        /// <summary>
        /// 可以改的副本。原位编辑把界面字段写进这里。
        /// </summary>
        private JObject _value;

        /// <summary>
        /// 可以改的副本。原位编辑把界面字段写进这里。
        /// </summary>
        internal JObject Value
        {
            get
            {
                return _value;
            }

            private set
            {
                _value = value;
            }
        }

        #endregion

        #region 构造

        /// <summary>
        /// 读入一份资源 JSON。
        /// </summary>
        /// <param name="path">完整路径。</param>
        internal ResourceDraft(string path)
        {
            // 1、原文留着做比较，解析结果再复制一份给后续修改。
            Path = path;
            Original = File.ReadAllText(path);
            Initial = JObject.Parse(Original);
            Value = (JObject)Initial.DeepClone();
        }

        #endregion

        #region 辅助

        /// <summary>
        /// 合并界面回读的对象字段，保留未出现在补丁中的嵌套属性。
        /// 数组仍按完整值替换；显式 null 仍表示清空。
        /// </summary>
        /// <param name="edited">界面回读的对象；不能为 null。</param>
        internal void MergeValue(JObject edited)
        {
            // 1、在独立副本上完成覆盖，避免失败时留下部分修改的草稿。
            // 2、仅保留补丁未包含的字段，不把完整 DTO 自动解释为用户实际修改集合。
            // 3、合并成功后才替换当前值；原始 Initial 快照和输入对象均不修改。
            Value = JsonDraftOverlay.Apply(Value, edited);
        }

        #endregion
    }
}
