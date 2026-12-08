using System;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class CanvasEditGestureTests
    {
        [TestMethod]
        public void Gesture_RequiresConfirmationAndCancelClearsPending()
        {
            var g=new CanvasEditGesture();
            g.Begin(CanvasEditTool.Rectangle,0,null,new PlanarPoint(1,2));
            g.Update(new PlanarPoint(4,6));
            Assert.AreEqual(CanvasEditPhase.Dragging,g.Phase);
            Assert.IsNull(g.Pending);
            Assert.IsTrue(g.Finish(new PlanarPoint(4,6)));
            Assert.AreEqual(CanvasEditPhase.AwaitingConfirmation,g.Phase);
            Assert.AreEqual(new PlanarPoint(4,6),g.Pending.End);
            g.Cancel();
            Assert.IsNull(g.Pending);
            Assert.AreEqual(CanvasEditPhase.Idle,g.Phase);
        }

        [TestMethod]
        public void Gesture_ZeroDragExceptPointIsRejected()
        {
            var g=new CanvasEditGesture();var p=new PlanarPoint(0,0);
            g.Begin(CanvasEditTool.Line,0,null,p);
            Assert.IsFalse(g.Finish(p));
            g.Begin(CanvasEditTool.Point,0,null,p);
            Assert.IsTrue(g.Finish(p));
        }

        [TestMethod]
        public void Coordinator_ConfirmedCreateMoveResizeAndStaleRequest()
        {
            var items=new ObjectCollection();
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var c=new ObjectListCoordinator(items,list,panel))
            {
                var create=new CanvasEditRequest(CanvasEditTool.Rectangle,0,null,new PlanarPoint(2,3),new PlanarPoint(12,23));
                Assert.IsTrue(c.TryApplyCanvasEdit(create));
                var id=c.SelectedId.Value;
                Assert.IsTrue(items.TryGetVersion(id,out var version));
                var move=new CanvasEditRequest(CanvasEditTool.Move,items.Revision,version,new PlanarPoint(2,3),new PlanarPoint(5,7));
                Assert.IsTrue(c.TryApplyCanvasEdit(move));
                var p=ObjectPlacementAdapter.Read(items.GetSnapshot()[0]);
                Assert.AreEqual(5d,p.MinX);Assert.AreEqual(7d,p.MinY);
                Assert.IsFalse(c.TryApplyCanvasEdit(move));
                Assert.IsTrue(items.TryGetVersion(id,out version));
                var resize=new CanvasEditRequest(CanvasEditTool.Resize,items.Revision,version,new PlanarPoint(15,27),new PlanarPoint(25,37));
                Assert.IsTrue(c.TryApplyCanvasEdit(resize));
                p=ObjectPlacementAdapter.Read(items.GetSnapshot()[0]);
                Assert.AreEqual(20d,p.Width.Value);Assert.AreEqual(30d,p.Height.Value);
                Assert.AreEqual(id,c.SelectedId.Value);
                Assert.AreEqual(3L,items.Revision);
            }
        }

        /// <summary>逐个验证八方向控制点：对侧锚点固定、单轴不变、原对象身份保留。</summary>
        [TestMethod]
        public void Coordinator_EightResizeHandlesPreserveOppositeAnchor()
        {
            var tools=new[]{CanvasEditTool.ResizeTopLeft,CanvasEditTool.ResizeTop,CanvasEditTool.Resize,
                CanvasEditTool.ResizeLeft,CanvasEditTool.ResizeRight,CanvasEditTool.ResizeBottomLeft,
                CanvasEditTool.ResizeBottom,CanvasEditTool.ResizeBottomRight};
            var indices=new[]{0,1,2,3,5,6,7,8};
            for(int i=0;i<tools.Length;i++)
            {
                var items=new ObjectCollection();
                using(var list=new ObjectListControl())
                using(var panel=new ObjectPropertiesPanel())
                using(var c=new ObjectListCoordinator(items,list,panel))
                {
                    Assert.IsTrue(c.TryApplyCanvasEdit(new CanvasEditRequest(CanvasEditTool.Rectangle,0,null,
                        new PlanarPoint(2,3),new PlanarPoint(12,23))));
                    var id=c.SelectedId.Value;
                    Assert.IsTrue(items.TryGetVersion(id,out var version));
                    var before=ObjectPlacementAdapter.Read(items.GetSnapshot()[0]);
                    int n=indices[i],col=n%3,row=n/3;
                    var start=before.GetAnchor(n);
                    var opposite=before.GetAnchor(8-n);
                    // 向外拖动 5 mm；边点的非活动轴刻意偏移，验证被忽略。
                    var end=new PlanarPoint(start.X+(col==0?-5:5),start.Y+(row==2?-5:5));
                    Assert.IsTrue(c.TryApplyCanvasEdit(new CanvasEditRequest(tools[i],items.Revision,version,start,end)));
                    var after=ObjectPlacementAdapter.Read(items.GetSnapshot()[0]);
                    Assert.AreEqual(opposite,after.GetAnchor(8-n),tools[i].ToString());
                    Assert.AreEqual(col==1?10d:15d,after.Width.Value);
                    Assert.AreEqual(row==1?20d:25d,after.Height.Value);
                    Assert.AreEqual(id,c.SelectedId.Value);
                    Assert.AreEqual(2L,items.Revision);
                }
            }
        }

        /// <summary>直线绕中心旋转后端点实际改变，保留原身份，并拒绝旧版本与无方向请求。</summary>
        [TestMethod]
        public void Coordinator_RotateLinePreservesCenterAndVersionBoundary()
        {
            var items=new ObjectCollection();
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var c=new ObjectListCoordinator(items,list,panel))
            {
                Assert.IsTrue(c.TryApplyCanvasEdit(new CanvasEditRequest(CanvasEditTool.Line,0,null,
                    new PlanarPoint(0,0),new PlanarPoint(10,0))));
                var id=c.SelectedId.Value;
                Assert.IsTrue(items.TryGetVersion(id,out var version));
                var pivot=new PlanarPoint(5,0);
                var request=new CanvasEditRequest(CanvasEditTool.Rotate,items.Revision,version,
                    new PlanarPoint(10,0),new PlanarPoint(5,5));
                Assert.IsTrue(c.TryApplyCanvasEdit(request));
                var line=(LineObject)items.GetSnapshot()[0];
                Assert.AreEqual(5d,line.Start.X,1e-8);
                Assert.AreEqual(-5d,line.Start.Y,1e-8);
                Assert.AreEqual(5d,line.End.X,1e-8);
                Assert.AreEqual(5d,line.End.Y,1e-8);
                Assert.AreEqual(id,line.Id);
                Assert.IsFalse(c.TryApplyCanvasEdit(request));
                Assert.IsTrue(items.TryGetVersion(id,out version));
                Assert.IsFalse(c.TryApplyCanvasEdit(new CanvasEditRequest(CanvasEditTool.Rotate,
                    items.Revision,version,new PlanarPoint(5,5),pivot)));
                Assert.AreEqual(2L,items.Revision);
            }
        }

        /// <summary>椭圆旋转只修改局部轴角，保留原始中心、半轴与弧段参数。</summary>
        [TestMethod]
        public void Coordinator_RotateEllipsePreservesGeometryParameters()
        {
            var items=new ObjectCollection();
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var c=new ObjectListCoordinator(items,list,panel))
            {
                Assert.IsTrue(c.TryApplyCanvasEdit(new CanvasEditRequest(CanvasEditTool.Ellipse,0,null,
                    new PlanarPoint(0,0),new PlanarPoint(10,6))));
                var id=c.SelectedId.Value;
                Assert.IsTrue(items.TryGetVersion(id,out var version));
                Assert.IsTrue(c.TryApplyCanvasEdit(new CanvasEditRequest(CanvasEditTool.Rotate,
                    items.Revision,version,new PlanarPoint(10,3),new PlanarPoint(5,8))));
                var ellipse=(EllipseObject)items.GetSnapshot()[0];
                Assert.AreEqual(new PlanarPoint(5,3),ellipse.Center);
                Assert.AreEqual(5d,ellipse.RadiusX);
                Assert.AreEqual(3d,ellipse.RadiusY);
                Assert.AreEqual(90d,ellipse.RotationAngle,1e-8);
                Assert.AreEqual(0d,ellipse.StartAngle);
                Assert.AreEqual(360d,ellipse.SweepAngle);
                Assert.AreEqual(id,ellipse.Id);
            }
        }

        /// <summary>公共移动、缩放提交共享原稿事务，固定锚点并支持历史恢复。</summary>
        [TestMethod]
        public void Coordinator_GeometricMoveAndScaleCommitOnceAndUndo()
        {
            var items=new ObjectCollection();
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var c=new ObjectListCoordinator(items,list,panel))
            {
                Assert.IsTrue(c.TryApplyCanvasEdit(new CanvasEditRequest(CanvasEditTool.Rectangle,0,null,
                    new PlanarPoint(2,3),new PlanarPoint(12,23))));
                var id=c.SelectedId.Value;
                Assert.IsTrue(items.TryGetVersion(id,out var version));
                var move=new GeometricTransformRequest(items.Revision,version,
                    ObjectPlacementAdapter.Read(items.GetSnapshot()[0]),TransformParametersSnapshot.Move(5,7),
                    TransformApplyTarget.Original);
                Assert.IsTrue(c.CanPreviewGeometricTransform(move,out _));
                Assert.AreEqual(1L,items.Revision);
                Assert.IsTrue(c.TryApplyGeometricTransform(move));
                Assert.IsFalse(c.TryApplyGeometricTransform(move));
                Assert.IsTrue(items.TryGetVersion(id,out version));
                var baseline=ObjectPlacementAdapter.Read(items.GetSnapshot()[0]);
                var scale=new GeometricTransformRequest(items.Revision,version,baseline,
                    TransformParametersSnapshot.Scale(200,50,2,false),TransformApplyTarget.Original);
                Assert.IsTrue(c.TryApplyGeometricTransform(scale));
                var after=ObjectPlacementAdapter.Read(items.GetSnapshot()[0]);
                Assert.AreEqual(baseline.GetAnchor(2),after.GetAnchor(2));
                Assert.AreEqual(20d,after.Width.Value);
                Assert.AreEqual(10d,after.Height.Value);
                Assert.AreEqual(id,c.SelectedId.Value);
                Assert.AreEqual(3L,items.Revision);
                Assert.IsTrue(c.TryUndo());
                Assert.AreEqual(10d,ObjectPlacementAdapter.Read(items.GetSnapshot()[0]).Width.Value);
                Assert.IsTrue(c.TryRedo());
                Assert.AreEqual(20d,ObjectPlacementAdapter.Read(items.GetSnapshot()[0]).Width.Value);
            }
        }

        /// <summary>非自身中心旋转同时更新椭圆位置与局部角；不支持的操作不产生正式提交。</summary>
        [TestMethod]
        public void Coordinator_GeometricRotateExternalPivotAndRejectUnsupported()
        {
            var items=new ObjectCollection();
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var c=new ObjectListCoordinator(items,list,panel))
            {
                Assert.IsTrue(c.TryApplyCanvasEdit(new CanvasEditRequest(CanvasEditTool.Ellipse,0,null,
                    new PlanarPoint(0,0),new PlanarPoint(10,6))));
                var id=c.SelectedId.Value;
                Assert.IsTrue(items.TryGetVersion(id,out var version));
                var baseline=ObjectPlacementAdapter.Read(items.GetSnapshot()[0]);
                var rotate=new GeometricTransformRequest(items.Revision,version,baseline,
                    TransformParametersSnapshot.Rotate(90,new PlanarPoint(0,0),false),TransformApplyTarget.Original);
                var copy=new GeometricTransformRequest(items.Revision,version,baseline,rotate.Parameters,TransformApplyTarget.Copy);
                Assert.IsTrue(c.CanPreviewGeometricTransform(copy,out _));
                Assert.AreEqual(1L,items.Revision);
                panel.ObjectName="未应用";
                Assert.IsFalse(c.TryApplyGeometricTransform(copy));
                Assert.IsFalse(c.TryApplyGeometricTransform(rotate));
                Assert.IsTrue(c.TrySelect(id,true));
                Assert.IsTrue(c.TryApplyGeometricTransform(rotate));
                var ellipse=(EllipseObject)items.GetSnapshot()[0];
                Assert.AreEqual(-3d,ellipse.Center.X,1e-8);
                Assert.AreEqual(5d,ellipse.Center.Y,1e-8);
                Assert.AreEqual(90d,ellipse.RotationAngle,1e-8);
                Assert.AreEqual(5d,ellipse.RadiusX);
                Assert.AreEqual(3d,ellipse.RadiusY);
                Assert.AreEqual(2L,items.Revision);
            }
        }

        /// <summary>左右及上下镜像保持矩形类型、尺寸和身份，圆角随真实角点交换。</summary>
        [TestMethod]
        public void Coordinator_GeometricMirrorRectanglePreservesCornerIdentity()
        {
            var items=new ObjectCollection();
            var rectangle=new RectangleObject(2,3,0,20,10);
            rectangle.SetRoundness(1,2,3,4);
            items.Add(rectangle);
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var c=new ObjectListCoordinator(items,list,panel))
            {
                Assert.IsTrue(c.TrySelect(rectangle.Id));
                Assert.IsTrue(items.TryGetVersion(rectangle.Id,out var version));
                var before=ObjectPlacementAdapter.Read(items.GetSnapshot()[0]);
                var horizontal=new GeometricTransformRequest(items.Revision,version,before,
                    TransformParametersSnapshot.Mirror(true,6),TransformApplyTarget.Original);
                Assert.IsTrue(c.CanPreviewGeometricTransform(horizontal,out _));
                Assert.AreEqual(1L,items.Revision);
                Assert.IsTrue(c.TryApplyGeometricTransform(horizontal));
                var after=(RectangleObject)items.GetSnapshot()[0];
                Assert.AreEqual(-18d,after.X,1e-8);
                Assert.AreEqual(3d,after.Y,1e-8);
                Assert.AreEqual(20d,after.Width);
                Assert.AreEqual(10d,after.Height);
                Assert.AreEqual(2d,after.TopLeftRoundness);
                Assert.AreEqual(1d,after.TopRightRoundness);
                Assert.AreEqual(4d,after.BottomRightRoundness);
                Assert.AreEqual(3d,after.BottomLeftRoundness);
                Assert.AreEqual(rectangle.Id,after.Id);
                Assert.IsTrue(items.TryGetVersion(rectangle.Id,out version));
                var vertical=new GeometricTransformRequest(items.Revision,version,ObjectPlacementAdapter.Read(after),
                    TransformParametersSnapshot.Mirror(false,6),TransformApplyTarget.Original);
                Assert.IsTrue(c.TryApplyGeometricTransform(vertical));
                after=(RectangleObject)items.GetSnapshot()[0];
                Assert.AreEqual(-7d,after.Y,1e-8);
                Assert.AreEqual(3d,after.TopLeftRoundness);
                Assert.AreEqual(4d,after.TopRightRoundness);
                Assert.AreEqual(1d,after.BottomRightRoundness);
                Assert.AreEqual(2d,after.BottomLeftRoundness);
                Assert.IsTrue(c.TryUndo());
                Assert.AreEqual(3d,((RectangleObject)items.GetSnapshot()[0]).Y,1e-8);
                Assert.IsTrue(c.TryRedo());
                Assert.AreEqual(-7d,((RectangleObject)items.GetSnapshot()[0]).Y,1e-8);
            }
        }

        /// <summary>倾斜映射线段端点及贝塞尔控制点，保留类型与顺序，支持 X/Y 两轴。</summary>
        [TestMethod]
        public void Coordinator_GeometricSkewLineAndCurvePreservesOriginalExpression()
        {
            var items=new ObjectCollection();
            var line=new LineObject(new PlanarPoint(2,3),new PlanarPoint(6,7),0);
            var curve=new CurveObject(new PlanarPoint(0,0),new PlanarPoint(1,2),
                new PlanarPoint(3,4),new PlanarPoint(5,6),0);
            items.Add(line);items.Add(curve);
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var c=new ObjectListCoordinator(items,list,panel))
            {
                Assert.IsTrue(c.TrySelect(line.Id));
                Assert.IsTrue(items.TryGetVersion(line.Id,out var version));
                var x=new GeometricTransformRequest(items.Revision,version,ObjectPlacementAdapter.Read(line),
                    TransformParametersSnapshot.Skew(true,45,6),TransformApplyTarget.Original);
                Assert.IsTrue(c.TryApplyGeometricTransform(x));
                var moved=(LineObject)items.GetSnapshot()[0];
                Assert.AreEqual(2d,moved.Start.X,1e-8);
                Assert.AreEqual(3d,moved.Start.Y,1e-8);
                Assert.AreEqual(10d,moved.End.X,1e-8);
                Assert.AreEqual(7d,moved.End.Y,1e-8);
                Assert.IsTrue(c.TrySelect(curve.Id));
                Assert.IsTrue(items.TryGetVersion(curve.Id,out version));
                var y=new GeometricTransformRequest(items.Revision,version,ObjectPlacementAdapter.Read(curve),
                    TransformParametersSnapshot.Skew(false,45,4),TransformApplyTarget.Original);
                Assert.IsTrue(c.TryApplyGeometricTransform(y));
                var shaped=(CurveObject)items.GetSnapshot()[1];
                Assert.AreEqual(curve.Id,shaped.Id);
                Assert.AreEqual(curve.P0,shaped.P0);
                Assert.AreEqual(3d,shaped.P1.Y,1e-8);
                Assert.AreEqual(7d,shaped.P2.Y,1e-8);
                Assert.AreEqual(11d,shaped.P3.Y,1e-8);
                Assert.AreEqual(4L,items.Revision);
            }
        }

        /// <summary>不支持的变换不得修改对象类型、原稿、集合修订及版本。</summary>
        [TestMethod]
        public void Coordinator_GeometricSkewRectangleRejectedWithoutMutation()
        {
            var items=new ObjectCollection();
            var rectangle=new RectangleObject(2,3,0,20,10);
            items.Add(rectangle);
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var c=new ObjectListCoordinator(items,list,panel))
            {
                Assert.IsTrue(c.TrySelect(rectangle.Id));
                Assert.IsTrue(items.TryGetVersion(rectangle.Id,out var version));
                var request=new GeometricTransformRequest(items.Revision,version,ObjectPlacementAdapter.Read(rectangle),
                    TransformParametersSnapshot.Skew(true,30,4),TransformApplyTarget.Original);
                Assert.IsFalse(c.CanPreviewGeometricTransform(request,out var error));
                Assert.IsFalse(string.IsNullOrEmpty(error));
                Assert.IsFalse(c.TryApplyGeometricTransform(request));
                Assert.AreEqual(1L,items.Revision);
                Assert.IsTrue(items.IsCurrent(version));
                Assert.IsInstanceOfType(items.GetSnapshot()[0],typeof(RectangleObject));
            }
        }

        /// <summary>变换副本只新增一次历史，保留源版本及顺序，一次撤销和重做即可完整恢复。</summary>
        [TestMethod]
        public void Coordinator_GeometricCopyCommitsOnceAndKeepsSourceVersion()
        {
            var items=new ObjectCollection();
            var rectangle=new RectangleObject(2,3,0,20,10);
            var tail=new PointObject();
            items.Add(rectangle);items.Add(tail);
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var c=new ObjectListCoordinator(items,list,panel))
            {
                Assert.IsTrue(c.TrySelect(rectangle.Id));
                Assert.IsTrue(items.TryGetVersion(rectangle.Id,out var version));
                var request=new GeometricTransformRequest(items.Revision,version,ObjectPlacementAdapter.Read(rectangle),
                    TransformParametersSnapshot.Move(5,7),TransformApplyTarget.Copy);
                int history=items.UndoCount;
                Assert.IsTrue(c.CanPreviewGeometricTransform(request,out _));
                Assert.AreEqual(2,items.Count);
                Assert.IsTrue(c.TryApplyGeometricTransform(request));
                var id=c.SelectedId.Value;
                Assert.AreNotEqual(rectangle.Id,id);
                Assert.AreEqual(3,items.Count);
                Assert.AreEqual(3L,items.Revision);
                Assert.AreEqual(history+1,items.UndoCount);
                Assert.AreEqual(ObjectChangeKind.Duplicated,items.LastChange.Kind);
                Assert.AreEqual(rectangle.Id,items.LastChange.SourceObjectId.Value);
                Assert.IsTrue(items.IsCurrent(version));
                var rows=items.GetSnapshot();
                Assert.AreEqual(rectangle.Id,rows[0].Id);
                Assert.AreEqual(id,rows[1].Id);
                Assert.AreEqual(tail.Id,rows[2].Id);
                Assert.AreEqual(2d,((RectangleObject)rows[0]).X);
                Assert.AreEqual(7d,((RectangleObject)rows[1]).X);
                Assert.AreEqual(10d,((RectangleObject)rows[1]).Y);
                Assert.IsFalse(c.TryApplyGeometricTransform(request));
                Assert.AreEqual(3,items.Count);
                Assert.IsTrue(c.TryUndo());
                Assert.AreEqual(2,items.Count);
                Assert.IsTrue(items.IsCurrent(version));
                Assert.IsTrue(c.TryRedo());
                Assert.AreEqual(id,c.SelectedId.Value);
                Assert.AreEqual(7d,((RectangleObject)items.GetSnapshot()[1]).X);
                Assert.IsTrue(items.IsCurrent(version));
            }
        }

        /// <summary>集合副本会话拒绝跨集合、过期和重复提交，不产生中间对象。</summary>
        [TestMethod]
        public void Collection_ApplyToCopyProtectsSessionAndHistory()
        {
            var items=new ObjectCollection();
            var other=new ObjectCollection();
            var point=new PointObject();
            items.Add(point);other.Add(point);
            var stale=items.BeginEdit(point.Id);
            var edit=items.BeginEdit(point.Id);
            ((PointObject)edit.Draft).SetPosition(12,8,0);
            Assert.IsFalse(other.TryApplyToCopy(edit,out var rejected));
            Assert.AreEqual(Guid.Empty,rejected);
            Assert.IsTrue(items.TryApplyToCopy(edit,out var id));
            Assert.AreNotEqual(point.Id,id);
            Assert.IsFalse(items.TryApplyToCopy(edit,out rejected));
            Assert.IsFalse(items.TryApply(edit));
            Assert.IsTrue(items.IsCurrent(stale.BaseVersion));
            ((PointObject)stale.Draft).SetPosition(3,4,0);
            Assert.IsTrue(items.TryApply(stale));
            var old=items.BeginEdit(point.Id);
            var changed=items.BeginEdit(point.Id);
            ((PointObject)changed.Draft).SetPosition(6,9,0);
            Assert.IsTrue(items.TryApply(changed));
            int count=items.Count,history=items.UndoCount;
            long revision=items.Revision;
            Assert.IsFalse(items.TryApplyToCopy(old,out rejected));
            Assert.AreEqual(Guid.Empty,rejected);
            Assert.AreEqual(count,items.Count);
            Assert.AreEqual(history,items.UndoCount);
            Assert.AreEqual(revision,items.Revision);
        }

        [TestMethod]
        public void Coordinator_LineEndpointEditPreservesOtherEndpointAndIdentity()
        {
            var items=new ObjectCollection();
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var c=new ObjectListCoordinator(items,list,panel))
            {
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Line));
                var id=c.SelectedId.Value;
                items.TryGetVersion(id,out var version);
                var r=new CanvasEditRequest(CanvasEditTool.LineStart,items.Revision,version,
                    new PlanarPoint(0,0),new PlanarPoint(-2,3));
                Assert.IsTrue(c.TryApplyCanvasEdit(r));
                var line=(LineObject)items.GetSnapshot()[0];
                Assert.AreEqual(new PlanarPoint(-2,3),line.Start);
                Assert.AreEqual(new PlanarPoint(10,0),line.End);
                Assert.AreEqual(id,line.Id);
                items.TryGetVersion(id,out version);
                var invalid=new CanvasEditRequest(CanvasEditTool.LineEnd,items.Revision,version,
                    line.End,line.Start);
                Assert.IsFalse(c.TryApplyCanvasEdit(invalid));
                Assert.AreEqual(2L,items.Revision);
            }
        }

        [TestMethod]
        public void Coordinator_PendingAttributesAndInvalidSizeDoNotCommit()
        {
            var items=new ObjectCollection();
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var c=new ObjectListCoordinator(items,list,panel))
            {
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Rectangle));
                var id=c.SelectedId.Value;
                items.TryGetVersion(id,out var version);
                panel.ObjectName="未应用";
                var request=new CanvasEditRequest(CanvasEditTool.Move,items.Revision,version,new PlanarPoint(0,0),new PlanarPoint(5,5));
                Assert.IsFalse(c.TryApplyCanvasEdit(request));
                Assert.AreEqual("未应用",panel.ObjectName);
                Assert.IsTrue(c.TrySelect(id,true));
                var bad=new CanvasEditRequest(CanvasEditTool.Resize,items.Revision,version,new PlanarPoint(10,10),new PlanarPoint(-1,-1));
                Assert.IsFalse(c.TryApplyCanvasEdit(bad));
                Assert.AreEqual(1L,items.Revision);
            }
        }
    }
}
