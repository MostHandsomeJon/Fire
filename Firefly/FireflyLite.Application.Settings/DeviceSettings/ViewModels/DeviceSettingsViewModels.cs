using System.Collections.Generic;

namespace FireflyLite.Application.Settings.DeviceSettings.ViewModels
{
    #region 枚举

    /// <summary>
    /// 设备种类。决定列表分组和详情里显示哪些资源。
    /// </summary>
    public enum DeviceKind
    {
        /// <summary>
        /// 相机。
        /// </summary>
        Camera,

        /// <summary>
        /// 振镜。
        /// </summary>
        Galvo
    }

    #endregion

    #region 列表项

    /// <summary>
    /// 设备列表里的一项。视图只认这个对象，不直接接触业务模型。
    /// </summary>
    public sealed class DeviceListItem
    {
        /// <summary>
        /// 列表行标识，形如 C0、G1。按装配顺序编号，重复 Key 的两台设备也能分开。
        /// </summary>
        public string Id
        {
            get;
            set;
        }

        /// <summary>
        /// 设备 Key。
        /// </summary>
        public string Key
        {
            get;
            set;
        }

        /// <summary>
        /// 显示名称。设备文件读不出来时用 Key 代替。
        /// </summary>
        public string Name
        {
            get;
            set;
        }

        /// <summary>
        /// 设备种类。
        /// </summary>
        public DeviceKind Kind
        {
            get;
            set;
        }

        /// <summary>
        /// 副标题，如“KWM · 单目”。
        /// </summary>
        public string Subtitle
        {
            get;
            set;
        }

        /// <summary>配置文件中的启用意愿；未知为空，不代表实际连接状态。</summary>
        public bool? ConfiguredEnabled { get; set; }

        /// <summary>是否取得设备配置对象；不表示该对象已通过校验。</summary>
        public bool HasDeviceFile { get; set; }

        /// <summary>设备文件声明的原始 Key，仅用于配置浏览；文件缺失时为空。</summary>
        public string FileKey { get; set; }

        /// <summary>装配项与已读取文件的 Key 是否存在精确文本差异；不判断实际设备状态。</summary>
        public bool HasFileKeyMismatch { get; set; }

        /// <summary>装配项是否缺少非空身份；行号仍只属于本次展示清单。</summary>
        public bool HasMissingKey => string.IsNullOrWhiteSpace(Key);

        /// <summary>非空 Key 在本次装配中是否重复，包含跨类别重复。</summary>
        public bool HasDuplicateKey { get; set; }

        /// <summary>
        /// 这台设备相关的装配问题数量。大于 0 时列表里标红。
        /// </summary>
        public int IssueCount
        {
            get;
            set;
        }
    }

    #endregion

    #region 名称值

    /// <summary>
    /// 一行“名称：值”。设备信息和资源内容里的参数都用它。
    /// </summary>
    public sealed class NameValue
    {
        /// <summary>
        /// 创建一行。
        /// </summary>
        /// <param name="name">名称。</param>
        /// <param name="value">已经格式化好的显示文字。</param>
        public NameValue(string name, string value)
        {
            Name = name;
            Value = value;
        }

        /// <summary>
        /// 名称。
        /// </summary>
        public string Name
        {
            get;
            private set;
        }

        /// <summary>
        /// 显示文字。
        /// </summary>
        public string Value
        {
            get;
            private set;
        }
    }

    #endregion

    #region 内容小节

    /// <summary>
    /// 资源内容里的一个小节。要么是一组“名称：值”，要么是一个矩阵。
    /// </summary>
    public sealed class ContentSection
    {
        /// <summary>
        /// 创建一个参数表小节。
        /// </summary>
        /// <param name="title">小节标题。</param>
        /// <param name="rows">参数行。</param>
        public ContentSection(string title, List<NameValue> rows)
        {
            Title = title;
            Rows = rows;
        }

        /// <summary>
        /// 创建一个矩阵小节。
        /// </summary>
        /// <param name="title">小节标题。</param>
        /// <param name="matrix">按行存放的矩阵。向量就是只有一行的矩阵。</param>
        public ContentSection(string title, double[][] matrix)
        {
            Title = title;
            Matrix = matrix;
        }

        /// <summary>
        /// 小节标题。
        /// </summary>
        public string Title
        {
            get;
            private set;
        }

        /// <summary>
        /// 参数行。矩阵小节为 null。
        /// </summary>
        public List<NameValue> Rows
        {
            get;
            private set;
        }

        /// <summary>
        /// 矩阵。参数表小节为 null。
        /// </summary>
        public double[][] Matrix
        {
            get;
            private set;
        }

        /// <summary>
        /// 是否是矩阵小节。
        /// </summary>
        public bool IsMatrix
        {
            get
            {
                return Matrix != null;
            }
        }
    }

    #endregion

    #region 外参视图

    /// <summary>
    /// 外参资源在界面上绑定的旋转矩阵与平移向量。
    /// </summary>
    public sealed class ExtrinsicViewData
    {
        /// <summary>
        /// 旋转矩阵（3×3）。
        /// </summary>
        public double[][] RotationMatrix
        {
            get;
            set;
        }

        /// <summary>
        /// 平移向量（长度 3，对应 X/Y/Z）。
        /// </summary>
        public double[] TranslationVector
        {
            get;
            set;
        }
    }

    #endregion

    #region 装配概览

    /// <summary>
    /// 选中“装配”导航项时，右侧概览页要显示的路径与设备引用表。
    /// </summary>
    public sealed class AssemblyViewData
    {
        /// <summary>
        /// 列表里装配概览行的固定标识。
        /// </summary>
        public const string NavigationId = "Assembly";

        /// <summary>
        /// 相机引用表：每行是完整配置身份文案、采集 Key、内参 Key、外参 Key。
        /// </summary>
        public List<string[]> CameraRows
        {
            get;
        } = new List<string[]>();

        /// <summary>
        /// 振镜引用表：每行是完整配置身份文案、设备文件名、校正文件名。
        /// </summary>
        public List<string[]> GalvoRows
        {
            get;
        } = new List<string[]>();

        /// <summary>
        /// 装配配置路径的缩短显示。
        /// </summary>
        public string ConfigPath
        {
            get;
            set;
        }

        /// <summary>
        /// PLY 路径；未配置时为“—”。
        /// </summary>
        public string PlyPath
        {
            get;
            set;
        }

        /// <summary>
        /// STL 路径；未配置时为“—”。
        /// </summary>
        public string StlPath
        {
            get;
            set;
        }

        /// <summary>
        /// 底部汇总说明，如相机/振镜数量与问题数。
        /// </summary>
        public string Summary
        {
            get;
            set;
        }
    }

    #endregion

    #region 资源内容

    /// <summary>
    /// 选中某个资源后，下方“资源内容”区要显示的全部东西。
    /// </summary>
    public sealed class ResourceContent
    {
        /// <summary>
        /// 创建一份空内容。
        /// </summary>
        public ResourceContent()
        {
            Sections = new List<ContentSection>();
        }

        /// <summary>
        /// 供专用控件绑定的业务对象（设备文件、采集参数等）；无绑定时为 null。
        /// </summary>
        public object Data
        {
            get;
            set;
        }

        /// <summary>
        /// 外参专用视图数据；非外参资源时为 null。
        /// </summary>
        public ExtrinsicViewData Extrinsic
        {
            get;
            set;
        }

        /// <summary>
        /// 提示文字，如“资源未能读取”。没有提示时为 null。
        /// </summary>
        public string Message
        {
            get;
            set;
        }

        /// <summary>
        /// 离线配置摘要，仅供浏览态显示；不参与控件数据收集或配置序列化。
        /// 未提供时为空。
        /// </summary>
        public string OfflineSummary { get; set; }

        /// <summary>
        /// 内容小节，按显示顺序排列。
        /// </summary>
        public List<ContentSection> Sections
        {
            get;
            private set;
        }
    }

    #endregion

    #region 资源行

    /// <summary>
    /// “装配资源”表里的一行。
    /// </summary>
    public sealed class ResourceRow
    {
        /// <summary>
        /// 行标识。选中资源时回传给 Presenter，取值是资源类型的名字。
        /// </summary>
        public string Id
        {
            get;
            set;
        }

        /// <summary>
        /// 资源类型的显示文字，如“采集参数”。
        /// </summary>
        public string TypeText
        {
            get;
            set;
        }

        /// <summary>
        /// 装配里写的资源 Key。没有 Key 的资源（如校正文件）显示“—”。
        /// </summary>
        public string Key
        {
            get;
            set;
        }

        /// <summary>
        /// 装配里写的原始路径，原样显示，不做任何改写。
        /// </summary>
        public string Path
        {
            get;
            set;
        }

        /// <summary>
        /// 状态文字，如“正常”“异常（2）”“未配置”。
        /// </summary>
        public string StatusText
        {
            get;
            set;
        }

        /// <summary>
        /// 是否正常。为 false 时状态列标红。
        /// </summary>
        public bool IsOk
        {
            get;
            set;
        }

        /// <summary>
        /// 选中这一行时要显示的内容。
        /// </summary>
        public ResourceContent Content
        {
            get;
            set;
        }
    }

    #endregion

    #region 设备详情

    /// <summary>
    /// 选中一台设备后右侧要显示的全部东西。
    /// </summary>
    public sealed class DeviceDetail
    {
        /// <summary>
        /// 创建一份空详情。
        /// </summary>
        public DeviceDetail()
        {
            Info = new List<NameValue>();
            Resources = new List<ResourceRow>();
        }

        /// <summary>
        /// 设备 Key。
        /// </summary>
        public string Key
        {
            get;
            set;
        }

        /// <summary>
        /// 相机或振镜。用来写“当前相机 / 当前振镜”。
        /// </summary>
        public DeviceKind Kind
        {
            get;
            set;
        }

        /// <summary>
        /// 标题，设备的显示名称。
        /// </summary>
        public string Title
        {
            get;
            set;
        }

        /// <summary>
        /// 副标题，如“KWM · 单目”。
        /// </summary>
        public string Subtitle
        {
            get;
            set;
        }

        /// <summary>
        /// 只读详情标题中的配置问题及资源异常摘要。
        /// </summary>
        public string StatusText
        {
            get;
            set;
        }

        /// <summary>
        /// 只读详情的显示颜色标记，不代表运行许可或真实设备状态。
        /// </summary>
        public bool IsOk
        {
            get;
            set;
        }

        /// <summary>
        /// 设备信息。
        /// </summary>
        public List<NameValue> Info
        {
            get;
            private set;
        }

        /// <summary>
        /// 装配资源，按显示顺序排列。
        /// </summary>
        public List<ResourceRow> Resources
        {
            get;
            private set;
        }
    }

    #endregion

    #region 问题行

    /// <summary>
    /// “装配问题”表里的一行。
    /// </summary>
    public sealed class IssueRow
    {
        /// <summary>
        /// 要跳转的设备行标识。问题不属于某台设备时为 null。
        /// </summary>
        public string DeviceId
        {
            get;
            set;
        }

        /// <summary>
        /// 要选中的资源行标识，与 <see cref="ResourceRow.Id"/> 相同。
        /// </summary>
        public string ResourceId
        {
            get;
            set;
        }

        /// <summary>
        /// 设备 Key。问题不属于某台设备时为 null。
        /// </summary>
        public string DeviceKey
        {
            get;
            set;
        }

        /// <summary>
        /// 设备列的显示文字。不属于某台设备时显示“整份配置”。
        /// </summary>
        public string DeviceText
        {
            get;
            set;
        }

        /// <summary>
        /// 资源类型的显示文字。
        /// </summary>
        public string ResourceText
        {
            get;
            set;
        }

        /// <summary>
        /// 出问题的字段。
        /// </summary>
        public string Field
        {
            get;
            set;
        }

        /// <summary>
        /// 问题说明。
        /// </summary>
        public string Message
        {
            get;
            set;
        }

        /// <summary>
        /// 相关文件的完整路径，可能为空。
        /// </summary>
        public string FilePath
        {
            get;
            set;
        }
    }

    #endregion
}
