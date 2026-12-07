using System;

namespace FireflyLite.Model.Objects
{
    /// <summary>当前已经实现数据模型的离线图形类型。</summary>
    public enum GeometryObjectType
    {
        /// <summary>点。</summary>
        Point = 1,
        /// <summary>矩形。</summary>
        Rectangle = 2,
        /// <summary>直线段。</summary>
        Line = 3,
        /// <summary>圆。</summary>
        Circle = 4,
        /// <summary>椭圆。</summary>
        Ellipse = 5,
        /// <summary>闭合多边形。</summary>
        Polygon = 6,
        /// <summary>连续三次贝塞尔曲线。</summary>
        Curve = 7,
        /// <summary>螺旋线。</summary>
        Spiral = 8,
        /// <summary>文字。</summary>
        Text = 9,
        /// <summary>统一条码对象。</summary>
        Barcode = 10,
        /// <summary>统一图片对象。</summary>
        Image = 11
    }

    /// <summary>图形属性能力，只用于界面选择，不代表任何执行能力。</summary>
    [Flags]
    public enum ObjectCapabilities
    {
        /// <summary>无扩展属性。</summary>
        None = 0,
        /// <summary>支持位置。</summary>
        Position = 1,
        /// <summary>支持二维尺寸。</summary>
        Size2D = 2,
        /// <summary>支持端点或控制点的专属编辑，不代表通用尺寸编辑。</summary>
        ControlPoints = 4
    }

    /// <summary>
    /// 离线工程对象的最小公共契约。对象专属属性由具体类持有，
    /// 不要求所有对象继承具有大量无效属性的基类。
    /// </summary>
    public interface IGeometryObject
    {
        /// <summary>稳定对象编号。</summary>
        Guid Id { get; }

        /// <summary>显示名称，不作为对象身份。</summary>
        string Name { get; }

        /// <summary>对象类型。</summary>
        GeometryObjectType ObjectType { get; }

        /// <summary>离线编辑属性能力。</summary>
        ObjectCapabilities Capabilities { get; }

        /// <summary>是否在编辑视图显示。</summary>
        bool Visible { get; }

        /// <summary>修改非空显示名称。</summary>
        /// <param name="name">新名称。</param>
        void Rename(string name);

        /// <summary>修改离线编辑视图的可见状态。</summary>
        /// <param name="visible">是否显示。</param>
        void SetVisible(bool visible);

        /// <summary>生成保留原 ID 的独立编辑副本。</summary>
        /// <returns>独立副本。</returns>
        IGeometryObject CloneForEdit();

        /// <summary>生成具有新 ID 的独立对象，用于复制对象操作。</summary>
        /// <returns>新对象。</returns>
        IGeometryObject Duplicate();
    }
}
