using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>
    /// 离线二维矩形对象。位置以左下角为参考，宽高为正数。
    /// 只保存图形编辑数据，不包含设备参数或路径生成。
    /// </summary>
    public sealed class RectangleObject : IGeometryObject
    {
        #region 字段与属性

        /// <summary>稳定对象编号。</summary>
        public Guid Id { get; private set; }

        /// <summary>显示名称。</summary>
        public string Name { get; private set; }

        /// <summary>编辑视图可见性。</summary>
        public bool Visible { get; private set; }

        /// <summary>统一对象类型。</summary>
        public GeometryObjectType ObjectType => GeometryObjectType.Rectangle;

        /// <summary>矩形支持位置与二维尺寸。</summary>
        public ObjectCapabilities Capabilities => ObjectCapabilities.Position | ObjectCapabilities.Size2D;

        /// <summary>左下角 X 坐标，毫米。</summary>
        public double X { get; private set; }

        /// <summary>左下角 Y 坐标，毫米，Y 向上。</summary>
        public double Y { get; private set; }

        /// <summary>编辑平面 Z 坐标，毫米。</summary>
        public double Z { get; private set; }

        /// <summary>宽度，毫米。</summary>
        public double Width { get; private set; }

        /// <summary>高度，毫米。</summary>
        public double Height { get; private set; }

        #endregion

        #region 构造函数

        /// <summary>创建默认 10×10 的离线示例矩形。</summary>
        public RectangleObject() : this(0, 0, 0, 10, 10)
        {
        }

        /// <summary>创建指定位置和尺寸的矩形。</summary>
        /// <param name="x">左下角 X。</param>
        /// <param name="y">左下角 Y。</param>
        /// <param name="z">编辑平面 Z。</param>
        /// <param name="width">宽度。</param>
        /// <param name="height">高度。</param>
        public RectangleObject(double x, double y, double z, double width, double height)
        {
            Id = Guid.NewGuid();
            Name = "矩形";
            Visible = true;
            SetBounds(x, y, z, width, height);
        }

        #endregion

        #region 公共方法

        /// <summary>整体修改位置与尺寸，任一参数非法时不修改原属性。</summary>
        /// <param name="x">左下角 X。</param>
        /// <param name="y">左下角 Y。</param>
        /// <param name="z">编辑平面 Z。</param>
        /// <param name="width">正宽度。</param>
        /// <param name="height">正高度。</param>
        public void SetBounds(double x, double y, double z, double width, double height)
        {
            // 1、沿用已有点对象的坐标输入范围；尺寸单独要求为正。
            CheckValue(x, nameof(x), false);
            CheckValue(y, nameof(y), false);
            CheckValue(z, nameof(z), false);
            CheckValue(width, nameof(width), true);
            CheckValue(height, nameof(height), true);

            // 2、所有输入通过后才整体更新。
            X = x;
            Y = y;
            Z = z;
            Width = width;
            Height = height;
        }

        /// <summary>修改显示名称。</summary>
        /// <param name="name">新名称。</param>
        public void Rename(string name)
        {
            Name = ObjectMetadata.ValidateName(name);
        }

        /// <summary>修改编辑视图的可见性。</summary>
        /// <param name="visible">是否显示。</param>
        public void SetVisible(bool visible)
        {
            Visible = visible;
        }

        /// <summary>创建同 ID 的独立编辑副本。</summary>
        /// <returns>编辑副本。</returns>
        public IGeometryObject CloneForEdit()
        {
            return new RectangleObject(X, Y, Z, Width, Height)
            {
                Id = Id,
                Name = Name,
                Visible = Visible
            };
        }

        /// <summary>创建具有新 ID 的独立矩形。</summary>
        /// <returns>新矩形。</returns>
        public IGeometryObject Duplicate()
        {
            var copy = (RectangleObject)CloneForEdit();
            copy.Id = Guid.NewGuid();
            return copy;
        }

        #endregion

        #region 私有方法

        /// <summary>校验有限坐标或正尺寸。</summary>
        /// <param name="value">待检查值。</param>
        /// <param name="name">参数名称。</param>
        /// <param name="positive">是否必须大于零。</param>
        private static void CheckValue(double value, string name, bool positive)
        {
            if (double.IsNaN(value) || double.IsInfinity(value) ||
                Math.Abs(value) > PointObject.MaxCoordinate || (positive && value <= 0))
            {
                throw new ArgumentOutOfRangeException(name, value, "矩形属性超出离线编辑范围。");
            }
        }

        #endregion
    }
}
