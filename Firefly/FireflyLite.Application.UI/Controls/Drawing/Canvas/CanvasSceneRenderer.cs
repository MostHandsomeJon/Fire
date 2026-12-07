using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>
    /// 只负责屏幕绘制分发，保持正式列表顺序。默认全部对象采用参考显示；
    /// 可在创建时提供独立类型渲染器，当前不会自动生成真实形状。
    /// </summary>
    public sealed class CanvasSceneRenderer
    {
        #region 字段与属性

        /// <summary>缺少类型实现时使用的参考显示器。</summary>
        private readonly ICanvasItemRenderer _fallback = new CanvasReferenceRenderer();

        /// <summary>构造时复制的类型映射，不允许外部后续更改注册。</summary>
        private readonly Dictionary<GeometryObjectType, ICanvasItemRenderer> _renderers =
            new Dictionary<GeometryObjectType, ICanvasItemRenderer>();

        #endregion

        #region 构造函数

        /// <summary>创建默认或指定类型的屏幕显示分发器。</summary>
        /// <param name="renderers">可选类型映射；实现由调用方拥有，不转移资源所有权。</param>
        public CanvasSceneRenderer(IEnumerable<KeyValuePair<GeometryObjectType, ICanvasItemRenderer>> renderers = null)
        {
            if (renderers == null) return;
            foreach (var pair in renderers)
            {
                if (!ObjectFactory.SupportedTypes.Contains(pair.Key) || pair.Value == null ||
                    _renderers.ContainsKey(pair.Key))
                    throw new ArgumentException("渲染器登记包含未知类型、空实现或重复类型。", nameof(renderers));
                _renderers.Add(pair.Key, pair.Value);
            }
        }

        #endregion

        #region 公共方法

        /// <summary>创建当前工程窗使用的离线屏幕预览分发器。</summary>
        /// <returns>基础、扩展图形及普通文字屏幕预览、其他类别参考显示的分发器。</returns>
        public static CanvasSceneRenderer CreateScreenPreview() => CreateScreenPreview(null);

        /// <summary>注入当前工程的资源解析器，不转移其生命周期。</summary>
        public static CanvasSceneRenderer CreateScreenPreview(IImageAssetResolver resolver)
        {
            var basic = new BasicShapeRenderer();
            var extended = new ExtendedShapeRenderer();
            return new CanvasSceneRenderer(new[]
            {
                new KeyValuePair<GeometryObjectType, ICanvasItemRenderer>(GeometryObjectType.Point, basic),
                new KeyValuePair<GeometryObjectType, ICanvasItemRenderer>(GeometryObjectType.Line, basic),
                new KeyValuePair<GeometryObjectType, ICanvasItemRenderer>(GeometryObjectType.Rectangle, basic),
                new KeyValuePair<GeometryObjectType, ICanvasItemRenderer>(GeometryObjectType.Circle, basic),
                new KeyValuePair<GeometryObjectType, ICanvasItemRenderer>(GeometryObjectType.Ellipse, basic),
                new KeyValuePair<GeometryObjectType, ICanvasItemRenderer>(GeometryObjectType.Curve, extended),
                new KeyValuePair<GeometryObjectType, ICanvasItemRenderer>(GeometryObjectType.Polygon, extended),
                new KeyValuePair<GeometryObjectType, ICanvasItemRenderer>(GeometryObjectType.Spiral, extended),
                new KeyValuePair<GeometryObjectType, ICanvasItemRenderer>(GeometryObjectType.Text, new TextScreenRenderer()),
                new KeyValuePair<GeometryObjectType, ICanvasItemRenderer>(GeometryObjectType.Barcode, new BarcodeScreenRenderer()),
                new KeyValuePair<GeometryObjectType, ICanvasItemRenderer>(GeometryObjectType.Image,
                    new ImageScreenRenderer(ImagePreviewService.CreateScreenPreview(resolver)))
            });
        }

        /// <summary>按正式顺序分发可见对象，隔离各实现的绘图状态。</summary>
        /// <param name="graphics">由调用方管理的绘图上下文。</param>
        /// <param name="frame">当前不可变显示帧。</param>
        /// <param name="font">由调用方管理的显示字体。</param>
        public void Draw(Graphics graphics, CanvasRenderFrame frame, Font font)
        {
            if (graphics == null) throw new ArgumentNullException(nameof(graphics));
            if (frame == null) throw new ArgumentNullException(nameof(frame));
            if (font == null) throw new ArgumentNullException(nameof(font));

            frame.BeginDrawing();
            // 1、不可见对象不进入任何对象渲染器。
            foreach (var item in frame.Scene.Items)
            {
                if (!item.Visible) continue;
                var renderer = _renderers.TryGetValue(item.Type, out var registered) ? registered : _fallback;

                // 2、隔离变换、裁剪及抗锯齿等 Graphics 状态；异常不伪造成功。
                var state = graphics.Save();
                frame.BeginItem(item);
                try { renderer.Draw(graphics, item, frame, font); frame.EndItem(item); }
                finally { graphics.Restore(state); }
            }
            frame.CompleteDrawing();
            // 选中框由同一显示记录生成，不参与命中；裁剪至客户区。
            if(frame.SelectedId.HasValue&&frame.TryGetDisplayBounds(frame.SelectedId.Value,out var box))
            {
                box.Inflate(3,3);
                var state=graphics.Save();
                try
                {
                    graphics.SetClip(new Rectangle(0,0,frame.Size.Width,frame.Size.Height),
                        System.Drawing.Drawing2D.CombineMode.Intersect);
                    using(var pen=new Pen(Color.FromArgb(235,192,112),1))
                    {
                        pen.DashStyle=System.Drawing.Drawing2D.DashStyle.Dash;
                        graphics.DrawRectangle(pen,box.X,box.Y,box.Width,box.Height);
                    }
                }
                finally{graphics.Restore(state);}
            }
        }

        #endregion
    }
}
