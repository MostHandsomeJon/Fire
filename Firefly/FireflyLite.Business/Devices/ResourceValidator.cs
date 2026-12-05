using System;
using System.Collections.Generic;
using System.IO;
using FireflyLite.Model.Devices;

namespace FireflyLite.Business.Devices
{
    /// <summary>
    /// 离线装配检查。核对 Key、品牌、单双目、矩阵形状、采集参数内容和文件是否存在，
    /// 不判断标定在真实设备上是否有效。
    /// 所有检查都只往 issues 里记问题，不抛异常，也不改传入的对象。
    /// 每条问题都带设备 Key 和资源类型，界面据此把问题归到具体设备的具体资源上。
    /// </summary>
    public sealed class ResourceValidator
    {
        /// <summary>
        /// 检查相机设备文件：Key 是否等于装配项的 Key，品牌和单双目是否写了合法的值。
        /// </summary>
        /// <param name="deviceKey">设备 Key，写进每条问题里。</param>
        /// <param name="entry">DeviceConfig.json 里的相机装配项。</param>
        /// <param name="device">读出的相机设备文件。</param>
        /// <param name="filePath">设备文件的完整路径，用在问题里定位文件。</param>
        /// <param name="issues">问题列表，发现的问题追加到这里。</param>
        public void ValidateCameraDevice(string deviceKey, CameraAssemblyConfig entry, CameraDeviceFile device, string filePath, IList<AssemblyIssue> issues)
        {
            // 1、设备文件没有内容，后面的核对没有意义。
            if (device == null)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Device, filePath, "Device", "相机设备文件内容为空。"));
                return;
            }

            // 2、文件里的 Key 必须等于装配里的 Key，防止路径指错了文件。
            CheckKey(deviceKey, AssemblyResourceType.Device, "设备文件", entry == null ? null : entry.Key, device.Key, filePath, issues);

            // 3、品牌必须写上。采集参数和内参都要拿它来核对，没写就核对不了。
            if (string.IsNullOrWhiteSpace(device.Brand))
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Device, filePath, "Brand", "设备文件缺少 Brand。"));
            }

            // 4、单双目必须是 Mono 或 Stereo，它决定内参里应该有几个成像单元。
            if (ExpectedUnitCount(device.CameraType) == 0)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Device, filePath, "CameraType", "设备文件的 CameraType 必须是 Mono 或 Stereo。"));
            }
        }

        /// <summary>
        /// 检查采集参数的 Key、品牌和内容。
        /// </summary>
        /// <param name="deviceKey">设备 Key，写进每条问题里。</param>
        /// <param name="reference">装配里的采集参数引用（Key 和路径）。</param>
        /// <param name="device">这台相机的设备文件。设备文件没读出来时为 null，品牌检查随之跳过。</param>
        /// <param name="capture">读出的采集参数。</param>
        /// <param name="filePath">采集参数文件的完整路径。</param>
        /// <param name="issues">问题列表，发现的问题追加到这里。</param>
        public void ValidateCapture(string deviceKey, ResourceReference reference, CameraDeviceFile device, CameraCaptureConfig capture, string filePath, IList<AssemblyIssue> issues)
        {
            // 1、装配里没有写采集参数。
            if (reference == null)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Capture, filePath, "Capture", "缺少采集参数。"));
                return;
            }

            // 2、文件没有内容。
            if (capture == null)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Capture, filePath, "Capture", "采集参数内容为空。"));
                return;
            }

            // 3、文件里的 Key 必须等于装配里的 Key。
            CheckKey(deviceKey, AssemblyResourceType.Capture, "采集参数", reference.Key, capture.Key, filePath, issues);

            // 4、品牌必须和相机一致，不同牌子的采集参数不能混用。
            //    设备文件没读出来、或设备文件没写品牌时跳过：这两种情况已经有各自的问题了。
            if (device != null && !string.IsNullOrWhiteSpace(device.Brand) && capture.Brand != device.Brand)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Capture, filePath, "Brand", "采集参数品牌与相机品牌不一致。"));
            }

            // 5、检查参数内容本身：选项是否合法、数值是否越界、HDR 组数是否对得上。
            new CaptureContentValidator(deviceKey, filePath, issues).Validate(capture);
        }

        /// <summary>
        /// 检查内参的 Key、品牌、单双目、矩阵和畸变系数。
        /// </summary>
        /// <param name="deviceKey">设备 Key，写进每条问题里。</param>
        /// <param name="reference">装配里的内参引用（Key 和路径）。</param>
        /// <param name="device">这台相机的设备文件。设备文件没读出来时为 null。</param>
        /// <param name="intrinsic">读出的内参。</param>
        /// <param name="filePath">内参文件的完整路径。</param>
        /// <param name="issues">问题列表，发现的问题追加到这里。</param>
        public void ValidateIntrinsic(string deviceKey, ResourceReference reference, CameraDeviceFile device, CameraIntrinsicConfig intrinsic, string filePath, IList<AssemblyIssue> issues)
        {
            // 1、装配里没有写内参，或文件没有内容，都没法继续核对。
            if (reference == null)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Intrinsic, filePath, "Intrinsic", "缺少内参。"));
                return;
            }

            if (intrinsic == null)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Intrinsic, filePath, "Intrinsic", "内参内容为空。"));
                return;
            }

            // 2、文件里的 Key 必须等于装配里的 Key。
            CheckKey(deviceKey, AssemblyResourceType.Intrinsic, "内参", reference.Key, intrinsic.Key, filePath, issues);

            // 3、品牌和单双目必须和相机设备一致。设备文件没读出来时跳过这两项。
            if (device != null && intrinsic.Brand != device.Brand)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Intrinsic, filePath, "Brand", "内参品牌与相机品牌不一致。"));
            }

            if (device != null && intrinsic.CameraType != device.CameraType)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Intrinsic, filePath, "CameraType", "内参单双目与相机不一致。"));
            }

            // 4、成像单元数量：单目 1 个，双目 2 个。
            //    以设备文件的类型为准；设备文件读不出来时退而用内参文件自己写的类型。
            int expected = ExpectedUnitCount(device == null ? intrinsic.CameraType : device.CameraType);
            int actual = intrinsic.Cameras == null ? 0 : intrinsic.Cameras.Count;
            if (expected == 0)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Intrinsic, filePath, "CameraType", "无法确定成像单元数量。"));
            }
            else if (actual != expected)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Intrinsic, filePath, "Cameras", "成像单元数量应为 " + expected + "，实际是 " + actual + "。"));
            }

            // 5、没有成像单元列表就没有矩阵可查，数量问题上面已经记了。
            if (intrinsic.Cameras == null)
            {
                return;
            }

            // 6、逐个成像单元检查：内参矩阵必须是 3×3 的有限数值，畸变系数五个都要有。
            //    field 里带下标，如 Cameras[1].Matrix，能直接定位到是左相机还是右相机。
            for (int i = 0; i < intrinsic.Cameras.Count; i++)
            {
                CameraIntrinsicUnit unit = intrinsic.Cameras[i];
                string prefix = "Cameras[" + i + "]";
                if (unit == null)
                {
                    issues.Add(Issue(deviceKey, AssemblyResourceType.Intrinsic, filePath, prefix, "成像单元不能为空。"));
                    continue;
                }

                if (!IsMatrix3x3(unit.Matrix))
                {
                    issues.Add(Issue(deviceKey, AssemblyResourceType.Intrinsic, filePath, prefix + ".Matrix", "内参矩阵必须为 3×3。"));
                }

                ValidateDistortion(deviceKey, unit.Distortion, prefix + ".Distortion", filePath, issues);
            }
        }

        /// <summary>
        /// 检查外参的 Key 和矩阵。不检查品牌、单双目或设备身份。
        /// 外参格式统一，任何相机都可以指向任何一份外参，所以这里不核对它属于哪台相机。
        /// </summary>
        /// <param name="deviceKey">设备 Key，写进每条问题里。</param>
        /// <param name="reference">装配里的外参引用（Key 和路径）。</param>
        /// <param name="extrinsic">读出的外参。</param>
        /// <param name="filePath">外参文件的完整路径。</param>
        /// <param name="issues">问题列表，发现的问题追加到这里。</param>
        public void ValidateExtrinsic(string deviceKey, ResourceReference reference, CameraExtrinsicConfig extrinsic, string filePath, IList<AssemblyIssue> issues)
        {
            // 1、文件没有内容。
            if (extrinsic == null)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Extrinsic, filePath, "Extrinsic", "外参内容为空。"));
                return;
            }

            // 2、文件里的 Key 必须等于装配里的 Key。
            CheckKey(deviceKey, AssemblyResourceType.Extrinsic, "外参", reference == null ? null : reference.Key, extrinsic.Key, filePath, issues);

            // 3、旋转矩阵必须是 3×3 的有限数值。
            if (!IsMatrix3x3(extrinsic.RotationMatrix))
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Extrinsic, filePath, "RotationMatrix", "旋转矩阵必须为 3×3。"));
            }

            // 4、平移向量必须正好 3 个有限数值。
            if (extrinsic.TranslationVector == null || extrinsic.TranslationVector.Length != 3 || !AllFinite(extrinsic.TranslationVector))
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Extrinsic, filePath, "TranslationVector", "平移向量必须包含三个有效数值。"));
            }
        }

        /// <summary>
        /// 检查振镜：设备文件 Key、网口配置文件，以及校正文件是否存在且文件头为 JCZ_COR。
        /// </summary>
        /// <param name="deviceKey">设备 Key，写进每条问题里。</param>
        /// <param name="entry">DeviceConfig.json 里的振镜装配项。</param>
        /// <param name="device">读出的振镜设备文件。没读出来时为 null。</param>
        /// <param name="deviceFilePath">设备文件的完整路径，用在设备文件相关的问题里定位文件。</param>
        /// <param name="correctionFullPath">校正文件的完整路径。路径解析失败时为空。</param>
        /// <param name="etherNetFullPath">网口配置文件的完整路径（相对于程序目录解析）。
        /// 设备没读出来、没启用、没填写或路径解析失败时为 null。</param>
        /// <param name="issues">问题列表，发现的问题追加到这里。</param>
        public void ValidateGalvo(string deviceKey, GalvoAssemblyConfig entry, GalvoDeviceFile device, string deviceFilePath, string correctionFullPath, string etherNetFullPath, IList<AssemblyIssue> issues)
        {
            if (device != null)
            {
                // 1、设备文件里的 Key 必须等于装配里的 Key。
                CheckKey(deviceKey, AssemblyResourceType.Device, "振镜设备文件", entry == null ? null : entry.Key, device.Key, deviceFilePath, issues);

                // 2、已启用的振镜必须有网口配置文件。没启用的振镜不会被连接，这里不要求。
                //    路径解析失败时，装配阶段已经记过问题，所以 etherNetFullPath 为 null 就不重复记。
                if (device.Enabled)
                {
                    if (string.IsNullOrWhiteSpace(device.EtherNetConfigFilePath))
                    {
                        issues.Add(Issue(deviceKey, AssemblyResourceType.Device, deviceFilePath, "EtherNetConfigFilePath", "已启用的振镜必须配置网口配置文件。"));
                    }
                    else if (etherNetFullPath != null && !File.Exists(etherNetFullPath))
                    {
                        issues.Add(Issue(deviceKey, AssemblyResourceType.Device, etherNetFullPath, "EtherNetConfigFilePath", "振镜网口配置文件不存在。"));
                    }
                }
            }

            // 3、校正文件路径没解析出来，说明装配阶段已经记过问题，这里不重复记。
            if (string.IsNullOrWhiteSpace(correctionFullPath))
            {
                return;
            }

            // 4、校正文件必须真实存在。
            if (!File.Exists(correctionFullPath))
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Correction, correctionFullPath, "CorrectionPath", "振镜校正文件不存在。"));
                return;
            }

            // 5、COR 是二进制文件，没有业务 Key，只能靠文件头 JCZ_COR 判断是不是校正文件。
            //    文件被占用或没有权限时读不出来，记成一条问题，不让异常冲掉整次装配。
            try
            {
                if (!HasJczHeader(correctionFullPath))
                {
                    issues.Add(Issue(deviceKey, AssemblyResourceType.Correction, correctionFullPath, "CorrectionPath", "振镜校正文件头不是 JCZ_COR。"));
                }
            }
            catch (Exception ex) when (ex is IOException || ex is UnauthorizedAccessException)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Correction, correctionFullPath, "CorrectionPath", "无法读取振镜校正文件：" + ex.Message));
            }
        }

        /// <summary>
        /// 检查一个成像单元的畸变系数：整块要有，五个系数都要写，并且是有限数值。
        /// 系数是可空类型，没写的系数读出来是 null，不会被悄悄当成 0。
        /// </summary>
        /// <param name="deviceKey">设备 Key。</param>
        /// <param name="distortion">畸变系数。</param>
        /// <param name="field">畸变块的字段路径，如 Cameras[1].Distortion。</param>
        /// <param name="filePath">内参文件的完整路径。</param>
        /// <param name="issues">问题列表，发现的问题追加到这里。</param>
        private static void ValidateDistortion(string deviceKey, CameraDistortion distortion, string field, string filePath, IList<AssemblyIssue> issues)
        {
            // 1、整块都没写。
            if (distortion == null)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Intrinsic, filePath, field, "缺少畸变系数。"));
                return;
            }

            // 2、五个系数逐个检查，每个缺的系数单独一条，方便直接定位。
            CheckCoefficient(deviceKey, distortion.K1, field + ".K1", filePath, issues);
            CheckCoefficient(deviceKey, distortion.K2, field + ".K2", filePath, issues);
            CheckCoefficient(deviceKey, distortion.K3, field + ".K3", filePath, issues);
            CheckCoefficient(deviceKey, distortion.P1, field + ".P1", filePath, issues);
            CheckCoefficient(deviceKey, distortion.P2, field + ".P2", filePath, issues);
        }

        /// <summary>
        /// 检查一个畸变系数：必须写了，并且不是 NaN 或无穷大。
        /// </summary>
        private static void CheckCoefficient(string deviceKey, double? value, string field, string filePath, IList<AssemblyIssue> issues)
        {
            if (!value.HasValue)
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Intrinsic, filePath, field, "缺少畸变系数。"));
            }
            else if (double.IsNaN(value.Value) || double.IsInfinity(value.Value))
            {
                issues.Add(Issue(deviceKey, AssemblyResourceType.Intrinsic, filePath, field, "畸变系数必须是有效数值。"));
            }
        }

        /// <summary>
        /// 核对文件里的 Key 和装配里的 Key。两边都必须写了，并且完全一致（区分大小写）。
        /// 两边都为空不能算一致：之前用 != 比较时 null 等于 null，会让两边都没写的配置悄悄通过。
        /// </summary>
        /// <param name="deviceKey">设备 Key，写进问题里。</param>
        /// <param name="resourceType">资源类型，写进问题里。</param>
        /// <param name="label">资源名称，用在说明文字里，如“采集参数”。</param>
        /// <param name="expectedKey">装配里写的 Key。</param>
        /// <param name="actualKey">文件里读出的 Key。</param>
        /// <param name="filePath">文件的完整路径。</param>
        /// <param name="issues">问题列表，发现的问题追加到这里。</param>
        private static void CheckKey(string deviceKey, AssemblyResourceType resourceType, string label, string expectedKey, string actualKey, string filePath, IList<AssemblyIssue> issues)
        {
            // 1、装配里没写 Key，就没有核对的依据。
            if (string.IsNullOrWhiteSpace(expectedKey))
            {
                issues.Add(Issue(deviceKey, resourceType, filePath, "Key", "装配里的" + label + " Key 不能为空。"));
            }

            // 2、文件里没写 Key，说明这不是一份合格的资源文件。
            if (string.IsNullOrWhiteSpace(actualKey))
            {
                issues.Add(Issue(deviceKey, resourceType, filePath, "Key", label + "文件里缺少 Key。"));
            }

            // 3、两边都写了才比较内容。
            if (!string.IsNullOrWhiteSpace(expectedKey) && !string.IsNullOrWhiteSpace(actualKey) &&
                !string.Equals(expectedKey, actualKey, StringComparison.Ordinal))
            {
                issues.Add(Issue(deviceKey, resourceType, filePath, "Key", label + " Key 与装配不一致：文件里是 " + actualKey + "，装配里是 " + expectedKey + "。"));
            }
        }

        /// <summary>
        /// 按相机类型给出应有的成像单元数量。
        /// </summary>
        /// <param name="cameraType">相机类型，Mono 或 Stereo。</param>
        /// <returns>Mono 返回 1，Stereo 返回 2，其他（包括未填写）返回 0 表示无法确定。</returns>
        private static int ExpectedUnitCount(string cameraType)
        {
            if (cameraType == "Mono")
            {
                return 1;
            }

            if (cameraType == "Stereo")
            {
                return 2;
            }

            return 0;
        }

        /// <summary>
        /// 判断是不是合格的 3×3 矩阵：恰好 3 行，每行恰好 3 个，且全是有限数值。
        /// </summary>
        /// <param name="matrix">按行存放的矩阵。</param>
        /// <returns>合格返回 true；为空、行列数不对或含 NaN、无穷大返回 false。</returns>
        private static bool IsMatrix3x3(double[][] matrix)
        {
            // 1、必须有 3 行。
            if (matrix == null || matrix.Length != 3)
            {
                return false;
            }

            // 2、每一行必须存在、正好 3 个数，且都是有限数值。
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
        /// 判断一组数是否全是有限数值。
        /// </summary>
        /// <param name="values">要检查的数值。</param>
        /// <returns>没有 NaN 和无穷大返回 true，否则返回 false。</returns>
        private static bool AllFinite(double[] values)
        {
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
        /// 判断文件开头 7 个字节是不是 JCZ_COR，用来确认它是振镜校正文件。
        /// </summary>
        /// <param name="filePath">校正文件的完整路径。</param>
        /// <returns>文件头匹配返回 true；文件不足 7 个字节或头部不符返回 false。</returns>
        /// <exception cref="IOException">文件被占用或读取失败。调用方负责转成问题。</exception>
        /// <exception cref="UnauthorizedAccessException">没有读取权限。调用方负责转成问题。</exception>
        private static bool HasJczHeader(string filePath)
        {
            // 1、只读开头 7 个字节，校正文件很大（可达上百万字节），不需要整个读入。
            byte[] head = new byte[7];
            using (FileStream stream = File.OpenRead(filePath))
            {
                if (stream.Read(head, 0, head.Length) != head.Length)
                {
                    return false;
                }
            }

            // 2、逐字节比较 J C Z _ C O R。
            return head[0] == (byte)'J'
                && head[1] == (byte)'C'
                && head[2] == (byte)'Z'
                && head[3] == (byte)'_'
                && head[4] == (byte)'C'
                && head[5] == (byte)'O'
                && head[6] == (byte)'R';
        }

        /// <summary>
        /// 创建一条装配问题。只是让上面的调用写起来短一点。
        /// </summary>
        /// <param name="deviceKey">问题所属设备的 Key。</param>
        /// <param name="resourceType">资源类型。</param>
        /// <param name="filePath">相关文件。</param>
        /// <param name="fieldName">相关字段。</param>
        /// <param name="message">问题说明。</param>
        /// <returns>新建的问题对象。</returns>
        private static AssemblyIssue Issue(string deviceKey, AssemblyResourceType resourceType, string filePath, string fieldName, string message)
        {
            return new AssemblyIssue(deviceKey, resourceType, filePath, fieldName, message);
        }
    }
}
