using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>单个离线参考标记的不可变快照；不是实际轮廓或加工数据。</summary>
    public sealed class CanvasReference
    {
        public ObjectVersionStamp Version { get; }
        public Guid Id => Version.ObjectId;
        public string Name { get; }
        public GeometryObjectType Type { get; }
        public bool Visible { get; }
        public PlacementSnapshot Placement { get; }
        /// <summary>私有离线原稿副本，仅用于从同一基线创建编辑候选，永不向外部暴露。</summary>
        private readonly IGeometryObject _editSource;
        /// <summary>私有基础图形屏幕预览参数；不对业务层公开。</summary>
        internal BasicShapePreview BasicPreview { get; }
        /// <summary>私有扩展图形屏幕显示参数。</summary>
        internal ExtendedShapePreview ExtendedPreview { get; }
        /// <summary>私有文字屏幕预览快照。</summary>
        internal TextScreenPreview TextPreview { get; }
        /// <summary>冻结的条码屏幕预览请求，不含编码结果。</summary>
        internal BarcodePreviewRequest BarcodePreview { get; }
        /// <summary>冻结的图片预览请求，不包含资源字节或显示句柄。</summary>
        internal ImagePreviewRequest ImagePreview { get; }

        /// <summary>读取正式对象的公共参考边界。</summary>
        internal CanvasReference(IGeometryObject item, ObjectVersionStamp version)
        {
            Version = version; Name = item.Name; Type = item.ObjectType; Visible = item.Visible;
            _editSource = item.CloneForEdit();
            Placement = ObjectPlacementAdapter.Read(item);
            BasicPreview = BasicShapePreview.Capture(item);
            ExtendedPreview = ExtendedShapePreview.Capture(item);
            TextPreview = item is TextObject text ? new TextScreenPreview(text) : null;
            BarcodePreview = item is BarcodeObject barcode ? new BarcodePreviewRequest(barcode) : null;
            ImagePreview = item is ImageObject image ? new ImagePreviewRequest(image) : null;
        }

        /// <summary>由正式版本的独立副本生成临时显示项，复用提交时的候选和校验规则。</summary>
        /// <param name="request">具有当前对象版本凭据的编辑意图。</param>
        /// <returns>同身份的临时显示项，不修改原稿快照。</returns>
        internal CanvasReference CreateEditPreview(CanvasEditRequest request)
        {
            // 与集合版本契约一致，凭据必须是同一实例，禁止跨集合或过期预览。
            if (!Visible || !ReferenceEquals(Version, request.Version))
                throw new ArgumentException("画布编辑对象或版本已变化。");
            var candidate = CanvasEditCandidate.Edit(_editSource.CloneForEdit(), request);
            CanvasEditCandidate.ValidatePlacement(candidate);
            return new CanvasReference(candidate, Version);
        }

        /// <summary>获取屏幕参考框；未知边界及零尺寸对象使用原稿参考点。</summary>
        public RectangleF ScreenFrame(CanvasViewport viewport, Size size)
        {
            var p = Placement;
            var a = viewport.ToScreen(p.MinX, p.MinY, size);
            var b = viewport.ToScreen(p.MinX + p.Width.GetValueOrDefault(),
                p.MinY + p.Height.GetValueOrDefault(), size);
            return RectangleF.FromLTRB(Math.Min(a.X,b.X), Math.Min(a.Y,b.Y), Math.Max(a.X,b.X), Math.Max(a.Y,b.Y));
        }
    }

    /// <summary>正式集合的有序离线显示快照；只含公共参考信息。</summary>
    public sealed class CanvasScene
    {
        public long Revision { get; }
        public IReadOnlyList<CanvasReference> Items { get; }

        private CanvasScene(long revision, CanvasReference[] items)
        {
            Revision = revision;
            Items = Array.AsReadOnly(items);
        }

        /// <summary>在同一 UI 线程从正式集合捕获一致读数。</summary>
        public static CanvasScene Capture(ObjectCollection collection)
        {
            if (collection == null) throw new ArgumentNullException(nameof(collection));
            var rows = collection.GetSnapshot().Select(item =>
            {
                if (!collection.TryGetVersion(item.Id, out var version))
                    throw new InvalidOperationException("对象快照版本不一致。");
                return new CanvasReference(item, version);
            }).ToArray();
            return new CanvasScene(collection.Revision, rows);
        }

        /// <summary>从独立原稿建立单对象屏幕场景，仅供独立参数窗口渲染。</summary>
        internal static CanvasScene CaptureSingle(IGeometryObject item,ObjectVersionStamp version,long revision)
        {
            if(item==null||version==null||item.Id!=version.ObjectId)
                throw new ArgumentException("显示对象与版本不一致。");
            return new CanvasScene(revision,new[]{new CanvasReference(item,version)});
        }

        /// <summary>构建只用于绘制的临时场景，保持对象列表顺序及正式场景不变。</summary>
        /// <param name="request">当前拖动或待确认的编辑请求。</param>
        /// <param name="selected">正式选中对象身份。</param>
        /// <returns>仅替换目标显示项的独立场景，不能用于正式提交。</returns>
        internal CanvasScene BuildEditPreview(CanvasEditRequest request, Guid? selected)
        {
            if (request == null || request.Version == null || request.Revision != Revision ||
                selected != request.Version.ObjectId)
                throw new ArgumentException("画布草稿已过期或选择已变化。");
            // 1、严格查找正式显示项，不通过名称或索引推断对象身份。
            var original = Items.FirstOrDefault(item => item.Id == selected);
            if (original == null) throw new ArgumentException("画布编辑对象不存在。");
            // 2、仅替换被编辑的项，其余显示项和顺序保持原样。
            var candidate = original.CreateEditPreview(request);
            return new CanvasScene(Revision, Items.Select(item =>
                ReferenceEquals(item, original) ? candidate : item).ToArray());
        }

        /// <summary>按反向显示顺序命中参考框；隐藏对象不参加。容差固定为屏幕像素。</summary>
        public Guid? HitTest(CanvasViewport view, Size size, PointF screen)
        {
            for (int i = Items.Count - 1; i >= 0; i--)
            {
                var item = Items[i];
                if (!item.Visible) continue;
                var box = item.ScreenFrame(view, size);
                box.Inflate(6, 6);
                if (box.Contains(screen)) return item.Id;
            }
            return null;
        }

        /// <summary>适配全部可见参考框及参考点，不将未知边界伪装成尺寸。</summary>
        public bool FitVisible(CanvasViewport view, Size size)
        {
            var items = Items.Where(x => x.Visible).Select(x => x.Placement).ToArray();
            if (items.Length == 0 || size.Width <= 0 || size.Height <= 0) return false;
            view.Fit(items.Min(p => p.MinX), items.Min(p => p.MinY),
                items.Max(p => p.MinX + p.Width.GetValueOrDefault()),
                items.Max(p => p.MinY + p.Height.GetValueOrDefault()), size);
            return true;
        }
    }
}
