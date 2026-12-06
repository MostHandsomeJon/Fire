using System;
using FireflyLite.Model.Hatch;
using FireflyLite.Model.Projection;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 点对象。属性只有位置，以及填充和投影两份配置。
    /// 点没有宽、高、Z 向尺寸（固定为 0），所以模型里不保存尺寸，也不提供修改尺寸的入口。
    /// 只保存配置，不画图，不依赖界面。
    /// </summary>
    public sealed class PointObject : IGeometryObject
    {
        #region 字段与属性

        /// <summary>
        /// 位置允许的最大绝对值，毫米。和位置输入框的范围一致。
        /// </summary>
        public const double MaxCoordinate = 100000;

        /// <summary>
        /// 点的尺寸，毫米。固定为 0。
        /// </summary>
        public const double Size = 0;

        /// <summary>现有填充配置的独立副本。</summary>
        private HatchSettings _hatch = new HatchSettings();
        /// <summary>现有投影配置的独立副本。</summary>
        private ProjectionSettings _projection = new ProjectionSettings();

        /// <summary>
        /// 对象编号。复制出的点保留同一个编号。
        /// </summary>
        public Guid Id { get; private set; }

        /// <summary>对象显示名称。</summary>
        public string Name { get; private set; }

        /// <summary>离线编辑视图的显示状态。</summary>
        public bool Visible { get; private set; }

        /// <summary>统一对象类型。</summary>
        public GeometryObjectType ObjectType => GeometryObjectType.Point;

        /// <summary>点只具有位置能力，不具有尺寸；原有属性面板配置继续独立管理。</summary>
        public ObjectCapabilities Capabilities => ObjectCapabilities.Position;

        /// <summary>
        /// 位置 X，毫米。
        /// </summary>
        public double X { get; private set; }

        /// <summary>
        /// 位置 Y，毫米。Y 向上。
        /// </summary>
        public double Y { get; private set; }

        /// <summary>
        /// 位置 Z，毫米。
        /// </summary>
        public double Z { get; private set; }

        /// <summary>
        /// 填充配置。永不为 null。每次读取返回副本，修改副本不影响点；要改请用 <see cref="ReplaceHatch"/>。
        /// </summary>
        public HatchSettings Hatch
        {
            get { return _hatch.Clone(); }
        }

        /// <summary>
        /// 投影配置。永不为 null。每次读取返回副本，修改副本不影响点；要改请用 <see cref="ReplaceProjection"/>。
        /// </summary>
        public ProjectionSettings Projection
        {
            get { return _projection.Clone(); }
        }

        #endregion

        #region 构造函数

        /// <summary>
        /// 创建一个点，位置在原点，填充和投影都是默认（未启用）配置。
        /// </summary>
        public PointObject()
            : this(0, 0, 0)
        {
        }

        /// <summary>
        /// 创建一个点。
        /// </summary>
        /// <param name="x">位置 X，毫米。</param>
        /// <param name="y">位置 Y，毫米。Y 向上。</param>
        /// <param name="z">位置 Z，毫米。</param>
        public PointObject(double x, double y, double z)
        {
            Id = Guid.NewGuid();
            Name = "点";
            Visible = true;
            SetPosition(x, y, z);
        }

        #endregion

        #region 公共方法

        /// <summary>
        /// 设置位置。三个数都必须是有限数，且绝对值不超过 <see cref="MaxCoordinate"/>；否则不修改任何一个。
        /// </summary>
        public void SetPosition(double x, double y, double z)
        {
            // 1、先检查三个数，任何一个不合法就整体拒绝，避免只改了一半。
            CheckCoordinate(x, "x");
            CheckCoordinate(y, "y");
            CheckCoordinate(z, "z");

            // 2、都合法再写入。
            X = x;
            Y = y;
            Z = z;
        }

        /// <summary>
        /// 整体替换填充配置。传入的对象会被复制。
        /// </summary>
        public void ReplaceHatch(HatchSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            _hatch = settings.Clone();
        }

        /// <summary>
        /// 整体替换投影配置。传入的对象会被复制。
        /// </summary>
        public void ReplaceProjection(ProjectionSettings settings)
        {
            if (settings == null)
            {
                throw new ArgumentNullException("settings");
            }

            _projection = settings.Clone();
        }

        /// <summary>
        /// 深复制。副本和原点编号相同，用于「取消恢复上次提交」这类场景。
        /// </summary>
        public PointObject Clone()
        {
            PointObject copy = new PointObject(X, Y, Z);
            copy.Id = Id;
            copy.Name = Name;
            copy.Visible = Visible;
            copy._hatch = _hatch.Clone();
            copy._projection = _projection.Clone();
            return copy;
        }

        /// <summary>修改对象显示名称，不改变 ID。</summary>
        /// <param name="name">新名称。</param>
        public void Rename(string name)
        {
            Name = ObjectMetadata.ValidateName(name);
        }

        /// <summary>设置编辑视图可见性，不改变几何或原有配置。</summary>
        /// <param name="visible">是否显示。</param>
        public void SetVisible(bool visible)
        {
            Visible = visible;
        }

        /// <summary>保留原有 Clone 语义，供统一编辑接口使用。</summary>
        /// <returns>同 ID 独立副本。</returns>
        public IGeometryObject CloneForEdit()
        {
            return Clone();
        }

        /// <summary>复制出新 ID 的独立点对象，区别于用于撤销的 Clone。</summary>
        /// <returns>新点对象。</returns>
        public IGeometryObject Duplicate()
        {
            // 1、复用现有深复制逻辑，确保两份配置不共享可变实例。
            PointObject copy = Clone();

            // 2、只在复制对象操作中分配新身份。
            copy.Id = Guid.NewGuid();
            return copy;
        }

        #endregion

        #region 私有方法

        /// <summary>检查坐标是否为范围内的有限值。</summary>
        /// <param name="value">坐标值。</param>
        /// <param name="name">参数名称。</param>
        private static void CheckCoordinate(double value, string name)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) || Math.Abs(value) > MaxCoordinate)
            {
                throw new ArgumentOutOfRangeException(name, value, "位置必须是有限数，且绝对值不超过 " + MaxCoordinate + " 毫米。");
            }
        }
        #endregion
    }
}
