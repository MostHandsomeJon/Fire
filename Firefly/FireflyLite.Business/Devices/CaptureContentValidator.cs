using System;
using System.Collections.Generic;
using FireflyLite.Model.Devices;

namespace FireflyLite.Business.Devices
{
    /// <summary>
    /// 采集参数的内容检查。只检查“这份参数自己是否自洽”：必填项在不在、选项是否合法、数值有没有越出明显的范围。
    /// 不判断参数在真实相机上拍出来效果好不好，也不判断 LedCurrent、Confidence 这类范围以 SDK 或设备为准的数值上限。
    /// 所有检查只往 issues 里记问题，不抛异常，也不改传入的对象。
    /// </summary>
    internal sealed class CaptureContentValidator
    {
        /// <summary>
        /// 如本投影颜色目前只支持蓝色，写成别的值就是配置错误。
        /// </summary>
        private const string SupportedProjectionColor = "Blue";

        /// <summary>
        /// 如本 HDR 固定三组，对应界面上的 [1]、[2]、[3]。
        /// </summary>
        private const int RvbHdrItemCount = 3;

        /// <summary>
        /// Kwm 重复曝光次数的合法范围。
        /// </summary>
        private const int KwmRepeatMax = 10;

        /// <summary>
        /// 当前检查所属的设备 Key，写进每一条问题里，让界面能定位到设备。
        /// </summary>
        private readonly string _deviceKey;

        /// <summary>
        /// 采集参数文件的完整路径，写进每一条问题里。
        /// </summary>
        private readonly string _filePath;

        /// <summary>
        /// 问题列表，发现的问题追加到这里。
        /// </summary>
        private readonly IList<AssemblyIssue> _issues;

        /// <summary>
        /// 创建一次检查。
        /// </summary>
        /// <param name="deviceKey">采集参数所属设备的 Key。</param>
        /// <param name="filePath">采集参数文件的完整路径。</param>
        /// <param name="issues">问题列表，发现的问题追加到这里。</param>
        public CaptureContentValidator(string deviceKey, string filePath, IList<AssemblyIssue> issues)
        {
            _deviceKey = deviceKey;
            _filePath = filePath;
            _issues = issues;
        }

        /// <summary>
        /// 按采集参数的具体品牌类型，检查它的内容。
        /// </summary>
        /// <param name="capture">读出的采集参数。</param>
        public void Validate(CameraCaptureConfig capture)
        {
            // 1、不同品牌的字段完全不同，所以按具体类型分别检查。
            KwmCaptureConfig kwm = capture as KwmCaptureConfig;
            if (kwm != null)
            {
                ValidateKwm(kwm);
                return;
            }

            RvbCaptureConfig rvb = capture as RvbCaptureConfig;
            if (rvb != null)
            {
                ValidateRvb(rvb);
            }
        }

        /// <summary>
        /// 检查 Kwm 采集参数：引擎模式、深度范围、曝光和曝光模式。
        /// </summary>
        /// <param name="kwm">Kwm 采集参数。</param>
        private void ValidateKwm(KwmCaptureConfig kwm)
        {
            // 1、引擎模式的 Current 必须是 Options 里有的英文 Key，下发 SDK 时靠它映射。
            CheckOption(kwm.EngineMode, "EngineMode");

            // 2、显示深度：下限不能为负，上限必须大于下限。
            if (kwm.DepthMinMm < 0)
            {
                Add("DepthMinMm", "深度下限不能小于 0。");
            }

            if (kwm.DepthMaxMm <= kwm.DepthMinMm)
            {
                Add("DepthMaxMm", "深度上限必须大于深度下限。");
            }

            // 3、增益、曝光、置信度、平滑等级都不能为负；曝光时间必须大于 0。
            //    LedCurrent、Confidence、SmoothLevel 的上限以 SDK 和设备为准，这里只拦明显的负数。
            CheckNotNegative(kwm.Gain, "Gain");
            if (kwm.ExposureTimeUs <= 0)
            {
                Add("ExposureTimeUs", "曝光时间必须大于 0。");
            }

            CheckNotNegative(kwm.LedCurrent, "LedCurrent");
            CheckNotNegative(kwm.Confidence, "Confidence");
            CheckNotNegative(kwm.SmoothLevel, "SmoothLevel");

            // 4、曝光模式。
            ValidateKwmExposureMode(kwm.ExposureMode);
        }

        /// <summary>
        /// 检查 Kwm 曝光模式。只检查当前选中模式用到的那一块，没选中的块里写什么都不影响。
        /// </summary>
        /// <param name="mode">曝光模式。</param>
        private void ValidateKwmExposureMode(KwmExposureMode mode)
        {
            // 1、整块必须存在。
            if (mode == null)
            {
                Add("ExposureMode", "缺少曝光模式。");
                return;
            }

            // 2、Current 必须是 Options 里有的英文 Key。
            if (string.IsNullOrWhiteSpace(mode.Current))
            {
                Add("ExposureMode.Current", "缺少当前曝光模式。");
                return;
            }

            if (mode.Options == null || !mode.Options.ContainsKey(mode.Current))
            {
                Add("ExposureMode.Current", "当前曝光模式 " + mode.Current + " 不在 Options 里。");
            }

            // 3、重复曝光：次数 0 到 10。
            if (mode.Current == "Repeat")
            {
                if (mode.Repeat == null)
                {
                    Add("ExposureMode.Repeat", "当前是重复曝光，但缺少 Repeat 参数。");
                }
                else if (mode.Repeat.Count < 0 || mode.Repeat.Count > KwmRepeatMax)
                {
                    Add("ExposureMode.Repeat.Count", "重复曝光次数应在 0 到 " + KwmRepeatMax + " 之间。");
                }
            }

            // 4、高动态：有效组数不能超过 Items 实际有的组数，用到的每一组曝光时间都必须大于 0。
            if (mode.Current == "Hdr")
            {
                ValidateKwmHdr(mode.Hdr);
            }
        }

        /// <summary>
        /// 检查 Kwm 高动态参数。
        /// </summary>
        /// <param name="hdr">高动态参数。</param>
        private void ValidateKwmHdr(KwmHdrExposure hdr)
        {
            if (hdr == null || hdr.Items == null)
            {
                Add("ExposureMode.Hdr", "当前是高动态，但缺少 Hdr 参数。");
                return;
            }

            // 1、Count 是有效组数，只用 Items 的前 Count 组，所以不能多于实际组数。
            if (hdr.Count < 1 || hdr.Count > hdr.Items.Count)
            {
                Add("ExposureMode.Hdr.Count", "高动态有效组数应在 1 到 " + hdr.Items.Count + " 之间，实际是 " + hdr.Count + "。");
                return;
            }

            // 2、只检查会被用到的前 Count 组。
            for (int i = 0; i < hdr.Count; i++)
            {
                KwmHdrItem item = hdr.Items[i];
                string field = "ExposureMode.Hdr.Items[" + i + "]";
                if (item == null)
                {
                    Add(field, "高动态参数组不能为空。");
                    continue;
                }

                if (item.ExposureTimeUs <= 0)
                {
                    Add(field + ".ExposureTimeUs", "曝光时间必须大于 0。");
                }

                CheckNotNegative(item.LedCurrent, field + ".LedCurrent");
            }
        }

        /// <summary>
        /// 检查如本采集参数：拍摄参数和 HDR 三组。
        /// </summary>
        /// <param name="rvb">如本采集参数。</param>
        private void ValidateRvb(RvbCaptureConfig rvb)
        {
            // 1、拍摄参数整块必须存在，否则后面没法检查。
            RvbCaptureParameters p = rvb.CaptureParameters;
            if (p == null)
            {
                Add("CaptureParameters", "缺少拍摄参数。");
            }
            else
            {
                // 2、拍摄模式必须是 Options 里有的英文 Key；投影颜色目前只支持蓝色。
                CheckOption(p.CaptureMode, "CaptureParameters.CaptureMode");
                if (p.ProjectionColor != SupportedProjectionColor)
                {
                    Add("CaptureParameters.ProjectionColor", "投影颜色目前只支持 " + SupportedProjectionColor + "。");
                }

                // 3、曝光时间必须大于 0；增益、投影亮度、对比度阈值不能为负；Gamma 必须大于 0。
                CheckPositive(p.Exposure2dMs, "CaptureParameters.Exposure2dMs");
                CheckNotNegative(p.Gain2d, "CaptureParameters.Gain2d");
                CheckPositive(p.Gamma2d, "CaptureParameters.Gamma2d");
                CheckPositive(p.Exposure3dMs, "CaptureParameters.Exposure3dMs");
                CheckNotNegative(p.Gain3d, "CaptureParameters.Gain3d");
                CheckNotNegative(p.ContrastThreshold, "CaptureParameters.ContrastThreshold");
                CheckNotNegative(p.ProjectionBrightness, "CaptureParameters.ProjectionBrightness");

                // 4、扫描次数至少 1 次；带宽是百分比，必须在 (0, 100]。
                if (p.ScanCount < 1)
                {
                    Add("CaptureParameters.ScanCount", "扫描次数至少为 1。");
                }

                // 带宽字段是普通配置百分比；NaN 不满足任何大小比较，必须显式拒绝。
                // 只核对配置值是否为有限数，不推断实际设备的能力或参数有效性。
                if (double.IsNaN(p.BandwidthPercent) || double.IsInfinity(p.BandwidthPercent)
                    || p.BandwidthPercent <= 0 || p.BandwidthPercent > 100)
                {
                    Add("CaptureParameters.BandwidthPercent", "带宽应在 0 到 100 之间。");
                }
            }

            // 5、HDR。
            ValidateRvbHdr(rvb.Hdr);
        }

        /// <summary>
        /// 检查如本 HDR：额外曝光次数和固定三组参数。
        /// </summary>
        /// <param name="hdr">如本 HDR 参数。</param>
        private void ValidateRvbHdr(RvbHdr hdr)
        {
            if (hdr == null)
            {
                Add("Hdr", "缺少 HDR 参数。");
                return;
            }

            if (hdr.ExtraExposureCount < 0)
            {
                Add("Hdr.ExtraExposureCount", "额外曝光次数不能小于 0。");
            }

            // 1、Items 固定三组，对应界面上的 [1]、[2]、[3]，多了少了都不对。
            if (hdr.Items == null || hdr.Items.Count != RvbHdrItemCount)
            {
                int actual = hdr.Items == null ? 0 : hdr.Items.Count;
                Add("Hdr.Items", "HDR 必须正好有 " + RvbHdrItemCount + " 组，实际是 " + actual + "。");
                return;
            }

            // 2、逐组检查。
            for (int i = 0; i < hdr.Items.Count; i++)
            {
                RvbHdrItem item = hdr.Items[i];
                string field = "Hdr.Items[" + i + "]";
                if (item == null)
                {
                    Add(field, "HDR 参数组不能为空。");
                    continue;
                }

                CheckPositive(item.ExposureTimeMs, field + ".ExposureTimeMs");
                CheckNotNegative(item.Gain, field + ".Gain");
                CheckNotNegative(item.ProjectionBrightness, field + ".ProjectionBrightness");
                if (item.ScanCount < 1)
                {
                    Add(field + ".ScanCount", "扫描次数至少为 1。");
                }
            }
        }

        /// <summary>
        /// 检查带可选项的参数：整块必须存在，Current 必须是 Options 里有的英文 Key。
        /// </summary>
        /// <param name="option">要检查的参数。</param>
        /// <param name="field">字段名，用在问题里。</param>
        private void CheckOption(NamedOption option, string field)
        {
            if (option == null)
            {
                Add(field, "缺少参数。");
                return;
            }

            if (string.IsNullOrWhiteSpace(option.Current))
            {
                Add(field + ".Current", "缺少当前选项。");
                return;
            }

            if (option.Options == null || !option.Options.ContainsKey(option.Current))
            {
                Add(field + ".Current", "当前选项 " + option.Current + " 不在 Options 里。");
            }
        }

        /// <summary>
        /// 数值不能为负，也不能是 NaN 或无穷大。
        /// </summary>
        private void CheckNotNegative(double value, string field)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value < 0)
            {
                Add(field, "不能为负，且必须是有效数值。");
            }
        }

        /// <summary>
        /// 数值必须大于 0，也不能是 NaN 或无穷大。
        /// </summary>
        private void CheckPositive(double value, string field)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || value <= 0)
            {
                Add(field, "必须大于 0，且必须是有效数值。");
            }
        }

        /// <summary>
        /// 记一条采集参数问题。
        /// </summary>
        /// <param name="field">相关字段。</param>
        /// <param name="message">问题说明。</param>
        private void Add(string field, string message)
        {
            _issues.Add(new AssemblyIssue(_deviceKey, AssemblyResourceType.Capture, _filePath, field, message));
        }
    }
}
