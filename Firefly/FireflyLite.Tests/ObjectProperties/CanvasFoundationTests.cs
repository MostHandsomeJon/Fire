using System;
using System.Drawing;
using System.Reflection;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;
using System.Windows.Forms;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线二维参考显示、坐标及宿主选择契约测试。</summary>
    [TestClass]
    public sealed class CanvasFoundationTests
    {
        private static readonly Size ViewSize = new Size(800, 600);

        #region 测试方法

        /// <summary>五类冻结参数使用统一绝对基准，参考预览与已有变换语义一致。</summary>
        [TestMethod]
        public void GeometricRequest_ResolvesAllFiveKindsFromSameBaseline()
        {
            var item=new RectangleObject(10,20,0,40,10);
            var items=new ObjectCollection();
            items.Add(item);
            Assert.IsTrue(items.TryGetVersion(item.Id,out var version));
            var baseline=ObjectPlacementAdapter.Read(item);
            var draft=new DisplayTransformDraft(baseline);
            var center=new PlanarPoint(30,25);
            var input=new[]{
                TransformParametersSnapshot.Move(5,8),
                TransformParametersSnapshot.Rotate(90,new PlanarPoint(2,-3),true),
                TransformParametersSnapshot.Scale(200,50,6,false),
                TransformParametersSnapshot.Mirror(true,2),
                TransformParametersSnapshot.Skew(false,30,4)};
            var expected=new[]{
                draft.Move(5,8),
                draft.Rotate(90,new PlanarPoint(32,22)),
                draft.Scale(200,50,draft.GetPivot(6)),
                draft.Mirror(true,draft.GetPivot(2)),
                draft.Skew(false,30,center)};
            for(int i=0;i<input.Length;i++)
            {
                var request=new GeometricTransformRequest(items.Revision,version,baseline,input[i],TransformApplyTarget.Copy);
                Assert.AreSame(version,request.Version);
                Assert.AreSame(input[i],request.Parameters);
                Assert.AreEqual(TransformApplyTarget.Copy,request.Target);
                Assert.AreEqual(expected[i].GetFramePoints().Count,request.ReferencePreview.GetFramePoints().Count);
                for(int j=0;j<expected[i].GetFramePoints().Count;j++)
                {
                    var a=expected[i].GetFramePoints()[j];
                    var b=request.ReferencePreview.GetFramePoints()[j];
                    Assert.AreEqual(a.X,b.X,1e-8);
                    Assert.AreEqual(a.Y,b.Y,1e-8);
                }
                Assert.AreEqual(1L,items.Revision);
            }
            Assert.AreEqual(new PlanarPoint(32,22),new GeometricTransformRequest(1,version,baseline,input[1],
                TransformApplyTarget.Original).ResolvedPivot.Value);
            Assert.IsFalse(new GeometricTransformRequest(1,version,baseline,input[0],
                TransformApplyTarget.Original).ResolvedPivot.HasValue);
        }

        /// <summary>参数快照拒绝非法比例、倾斜及不匹配身份，不影响正式原稿。</summary>
        [TestMethod]
        public void GeometricRequest_RejectsInvalidParametersAndMismatchedIdentity()
        {
            var items=new ObjectCollection();
            var circle=new CircleObject();
            items.Add(circle);
            Assert.IsTrue(items.TryGetVersion(circle.Id,out var version));
            var baseline=ObjectPlacementAdapter.Read(circle);
            Assert.ThrowsException<ArgumentException>(()=>TransformParametersSnapshot.Scale(100,200,4,true));
            Assert.ThrowsException<ArgumentOutOfRangeException>(()=>TransformParametersSnapshot.Skew(true,90,4));
            Assert.ThrowsException<ArgumentException>(()=>new GeometricTransformRequest(1,version,baseline,
                TransformParametersSnapshot.Scale(100,200,4,false),TransformApplyTarget.Original));
            Assert.ThrowsException<NotSupportedException>(()=>new GeometricTransformRequest(1,version,baseline,
                TransformParametersSnapshot.Skew(true,20,4),TransformApplyTarget.Original));
            Assert.ThrowsException<ArgumentException>(()=>new GeometricTransformRequest(1,version,
                ObjectPlacementAdapter.Read(new RectangleObject()),TransformParametersSnapshot.Move(1,1),
                TransformApplyTarget.Original));
            Assert.AreEqual(1L,items.Revision);
        }

        /// <summary>公共参数页冻结后切换页签不污染快照，原有参考预览仍不发布应用。</summary>
        [TestMethod]
        public void GeometricControl_CapturesPageAndKeepsReferenceModeReadOnly()
        {
            using(var control=new GeometricTransformControl())
            {
                var baseline=ObjectPlacementAdapter.Read(new RectangleObject(10,20,0,40,10));
                control.UseReferencePreview(baseline);
                control.SelectKind(TransformKind.Move);
                var frozen=control.CaptureParameters();
                Assert.AreEqual(TransformKind.Move,frozen.Kind);
                control.SelectKind(TransformKind.Scale);
                Assert.AreEqual(TransformKind.Scale,control.CaptureParameters().Kind);
                Assert.AreEqual(TransformKind.Move,frozen.Kind);
                Assert.AreEqual(baseline.ObjectId,control.ReadReferencePreview().ObjectId);
                int events=0;
                control.ApplyRequested+=(sender,args)=>events++;
                typeof(GeometricTransformControl).GetMethod("Submit",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(control,new object[]{TransformApplyTarget.Copy});
                Assert.AreEqual(0,events);
            }
            using(var control=new GeometricTransformControl())
            {
                TransformApplyEventArgs received=null;
                control.ApplyRequested+=(sender,args)=>received=args;
                control.SelectKind(TransformKind.Move);
                typeof(GeometricTransformControl).GetMethod("Submit",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(control,new object[]{TransformApplyTarget.Original});
                Assert.IsNotNull(received);
                Assert.AreEqual(TransformApplyTarget.Original,received.Target);
                Assert.AreEqual(TransformKind.Move,received.Parameters.Kind);
                control.SelectKind(TransformKind.Rotate);
                Assert.AreEqual(TransformKind.Move,received.Parameters.Kind);
            }
        }

        /// <summary>悬停与点击共享控制点命中；悬停不修改对象或创建编辑草稿。</summary>
        [TestMethod]
        public void CanvasHover_UsesCurrentDisplayAndExistingHandlesWithoutEdits()
        {
            using (var canvas = new DrawingCanvasControl())
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(DrawingCanvasControl);
                var surface = (Control)type.GetField("_surface", flags).GetValue(canvas);
                surface.ClientSize = ViewSize;
                var view = (CanvasViewport)type.GetField("_view", flags).GetValue(canvas);
                var items = new ObjectCollection();
                var rectangle = new RectangleObject(0, 0, 0, 20, 20);
                items.Add(rectangle);
                canvas.LoadScene(CanvasScene.Capture(items), rectangle.Id);
                long revision = items.Revision;
                int events = 0;
                canvas.EditDraftChanged += (sender, args) => events++;
                var resolve = type.GetMethod("ResolveIdleCursor", flags);
                Func<PointF, Cursor> cursor = point => (Cursor)resolve.Invoke(canvas, new object[] { point });

                // 1、从实际屏幕渲染获得同一帧，验证尺寸控制点优先于普通对象命中。
                using (var bitmap = new Bitmap(surface.ClientSize.Width, surface.ClientSize.Height))
                using (var graphics = Graphics.FromImage(bitmap))
                    type.GetMethod("PaintScene", flags).Invoke(canvas, new object[]
                    {
                        surface, new PaintEventArgs(graphics, surface.ClientRectangle)
                    });
                var center = view.ToScreen(10, 10, surface.ClientSize);
                var handle = view.ToScreen(20, 20, surface.ClientSize);
                Assert.AreEqual(Cursors.SizeAll, cursor(center));
                Assert.AreEqual(Cursors.SizeNESW, cursor(handle));
                Assert.AreEqual(Cursors.Default, cursor(new PointF(-1, -1)));

                // 2、视口改变而未重绘时，不允许用旧显示记录提示移动。
                view.Pan(40, 0);
                Assert.AreEqual(Cursors.Default, cursor(center));
                Assert.AreEqual(revision, items.Revision);
                Assert.AreEqual(rectangle.Id, canvas.SelectedId.Value);
                Assert.AreEqual(0, events);
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
            }
        }

        /// <summary>旋转手柄只在支持类型及当前有效显示帧中出现，不产生编辑草稿。</summary>
        [TestMethod]
        public void CanvasRotationHandle_RequiresSupportedObjectAndCurrentFrame()
        {
            using(var canvas=new DrawingCanvasControl())
            {
                const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
                var type=typeof(DrawingCanvasControl);
                var surface=(Control)type.GetField("_surface",flags).GetValue(canvas);
                surface.ClientSize=ViewSize;
                var items=new ObjectCollection();
                var line=new LineObject(new PlanarPoint(0,0),new PlanarPoint(10,0),0);
                items.Add(line);
                var scene=CanvasScene.Capture(items);
                canvas.LoadScene(scene,line.Id);
                var method=type.GetMethod("TryEditHandle",flags);
                object[] args={scene.Items[0],CanvasEditTool.Rotate,PointF.Empty};
                Assert.IsFalse((bool)method.Invoke(canvas,args));
                using(var bitmap=new Bitmap(surface.ClientSize.Width,surface.ClientSize.Height))
                using(var graphics=Graphics.FromImage(bitmap))
                    type.GetMethod("PaintScene",flags).Invoke(canvas,new object[]
                    {surface,new PaintEventArgs(graphics,surface.ClientRectangle)});
                Assert.IsTrue((bool)method.Invoke(canvas,args));
                var handle=(PointF)args[2];
                var cursor=(Cursor)type.GetMethod("ResolveIdleCursor",flags).Invoke(canvas,new object[]{handle});
                Assert.AreEqual(Cursors.Hand,cursor);
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
                Assert.AreEqual(1L,items.Revision);
                var view=(CanvasViewport)type.GetField("_view",flags).GetValue(canvas);
                view.Pan(20,0);
                Assert.IsFalse((bool)method.Invoke(canvas,args));
            }
        }

        /// <summary>实际候选场景渲染的椭圆边界与正式提交一致，原稿及版本在预览期间不变。</summary>
        [TestMethod]
        public void CanvasEditPreview_RendersCandidateAndKeepsFormalSceneIsolated()
        {
            var items=new ObjectCollection();
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var coordinator=new ObjectListCoordinator(items,list,panel))
            using(var canvas=new DrawingCanvasControl())
            {
                Assert.IsTrue(coordinator.TryApplyCanvasEdit(new CanvasEditRequest(CanvasEditTool.Ellipse,0,null,
                    new PlanarPoint(0,0),new PlanarPoint(20,8))));
                var id=coordinator.SelectedId.Value;
                Assert.IsTrue(items.TryGetVersion(id,out var version));
                var original=CanvasScene.Capture(items);
                var request=new CanvasEditRequest(CanvasEditTool.Rotate,items.Revision,version,
                    new PlanarPoint(20,4),new PlanarPoint(10,14));
                const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
                var build=typeof(CanvasScene).GetMethod("BuildEditPreview",flags);
                var preview=(CanvasScene)build.Invoke(original,new object[]{request,id});
                Assert.AreNotSame(original,preview);
                Assert.AreEqual(original.Revision,preview.Revision);
                Assert.AreSame(version,preview.Items[0].Version);
                Assert.AreEqual(0d,((EllipseObject)items.GetSnapshot()[0]).RotationAngle);
                var view=new CanvasViewport();
                var renderer=CanvasSceneRenderer.CreateScreenPreview();
                using(var bitmap=new Bitmap(800,600))
                using(var graphics=Graphics.FromImage(bitmap))
                {
                    // 1、用实际类型渲染器记录旋转后的真实屏幕边界。
                    var baseline=new CanvasRenderFrame(original,view,bitmap.Size,id);
                    var candidate=new CanvasRenderFrame(preview,view,bitmap.Size,id);
                    renderer.Draw(graphics,baseline,SystemFonts.DefaultFont);
                    renderer.Draw(graphics,candidate,SystemFonts.DefaultFont);
                    Assert.IsTrue(baseline.TryGetDisplayBounds(id,out var before));
                    Assert.IsTrue(candidate.TryGetDisplayBounds(id,out var after));
                    Assert.IsTrue(before.Width>before.Height);
                    Assert.IsTrue(after.Height>after.Width);
                    Assert.AreEqual(1L,items.Revision);
                    // 2、正式提交同一意图后，用同一渲染器比较实际边界。
                    Assert.IsTrue(coordinator.TryApplyCanvasEdit(request));
                    var applied=new CanvasRenderFrame(CanvasScene.Capture(items),view,bitmap.Size,id);
                    renderer.Draw(graphics,applied,SystemFonts.DefaultFont);
                    Assert.IsTrue(applied.TryGetDisplayBounds(id,out var committed));
                    Assert.AreEqual(after,committed);
                    Assert.AreEqual(2L,items.Revision);
                }
            }
        }

        /// <summary>候选绘制不发布正式命中帧，取消后恢复原场景，非法尺寸不允许提交。</summary>
        [TestMethod]
        public void CanvasEditPreview_InvalidCandidateAndCancelRestoreFormalDisplay()
        {
            var items=new ObjectCollection();
            var rectangle=new RectangleObject(0,0,0,20,20);
            items.Add(rectangle);
            using(var canvas=new DrawingCanvasControl())
            {
                const BindingFlags flags=BindingFlags.Instance|BindingFlags.NonPublic;
                var type=typeof(DrawingCanvasControl);
                var surface=(Control)type.GetField("_surface",flags).GetValue(canvas);
                surface.ClientSize=ViewSize;
                var scene=CanvasScene.Capture(items);
                canvas.LoadScene(scene,rectangle.Id);
                var gesture=(CanvasEditGesture)type.GetField("_gesture",flags).GetValue(canvas);
                var reference=type.GetField("_editReference",flags);
                var last=type.GetField("_lastDisplay",flags);
                var paint=type.GetMethod("PaintScene",flags);
                var build=type.GetMethod("TryBuildGesturePreview",flags);
                reference.SetValue(canvas,scene.Items[0]);
                gesture.Begin(CanvasEditTool.Resize,scene.Revision,scene.Items[0].Version,new PlanarPoint(20,20));
                gesture.Update(new PlanarPoint(30,40));
                object[] args={null,null};
                Assert.IsTrue((bool)build.Invoke(canvas,args));
                Assert.AreEqual(30d,((CanvasScene)args[0]).Items[0].Placement.Width.Value);
                using(var bitmap=new Bitmap(surface.Width,surface.Height))
                using(var graphics=Graphics.FromImage(bitmap))
                {
                    var e=new PaintEventArgs(graphics,surface.ClientRectangle);
                    paint.Invoke(canvas,new object[]{surface,e});
                    Assert.IsNull(last.GetValue(canvas));
                    // 1、越过固定锚点后不再返回上一有效候选。
                    Assert.IsTrue(gesture.Finish(new PlanarPoint(-1,-1)));
                    Assert.IsFalse((bool)build.Invoke(canvas,args));
                    Assert.IsNull(args[0]);
                    int requests=0;
                    canvas.EditRequested+=(sender,eventArgs)=>requests++;
                    type.GetMethod("ApplyGesture",flags).Invoke(canvas,null);
                    Assert.AreEqual(0,requests);
                    paint.Invoke(canvas,new object[]{surface,e});
                    Assert.IsNull(last.GetValue(canvas));
                    // 2、取消重新绘制正式场景；对象原稿从未发生修改。
                    canvas.DiscardCanvasEdit();
                    paint.Invoke(canvas,new object[]{surface,e});
                    Assert.IsNotNull(last.GetValue(canvas));
                    Assert.IsFalse(canvas.HasPendingCanvasEdit);
                    Assert.AreEqual(1L,items.Revision);
                    Assert.AreEqual(20d,ObjectPlacementAdapter.Read(items.GetSnapshot()[0]).Width.Value);
                }
            }
        }

        /// <summary>世界 Y 向上，屏幕 Y 向下，正反转换一致。</summary>
        [TestMethod]
        public void Viewport_CoordinatesRoundTrip()
        {
            var view = new CanvasViewport();
            view.Set(10, 20, 4);
            var screen = view.ToScreen(13, 25, ViewSize);
            Assert.AreEqual(412f, screen.X);
            Assert.AreEqual(280f, screen.Y);
            view.ToWorld(screen, ViewSize, out double x, out double y);
            Assert.AreEqual(13.0, x, 1e-9);
            Assert.AreEqual(25.0, y, 1e-9);
        }

        /// <summary>围绕光标缩放不改变光标下的世界坐标，缩放有界。</summary>
        [TestMethod]
        public void Viewport_ZoomKeepsPivot()
        {
            var view = new CanvasViewport();
            var pivot = new PointF(123, 456);
            view.ToWorld(pivot, ViewSize, out double x, out double y);
            view.Zoom(2.5, pivot, ViewSize);
            view.ToWorld(pivot, ViewSize, out double a, out double b);
            Assert.AreEqual(x, a, 1e-9);
            Assert.AreEqual(y, b, 1e-9);
            view.Zoom(1e6, pivot, ViewSize);
            Assert.AreEqual(CanvasViewport.MaximumScale, view.Scale);
            view.Zoom(1e-12, pivot, ViewSize);
            Assert.AreEqual(CanvasViewport.MinimumScale, view.Scale);
        }

        /// <summary>平移与鼠标同向，非法视图输入不破坏已知状态。</summary>
        [TestMethod]
        public void Viewport_PanAndReject()
        {
            var view = new CanvasViewport();
            view.Pan(40, -20);
            var p = view.ToScreen(0, 0, ViewSize);
            Assert.AreEqual(440f, p.X);
            Assert.AreEqual(280f, p.Y);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => view.Set(0, double.NaN, 5));
            Assert.AreEqual(-8.0, view.CenterX);
            Assert.AreEqual(-4.0, view.CenterY);
            Assert.ThrowsException<ArgumentOutOfRangeException>(() => view.Zoom(0, p, ViewSize));
            Assert.AreEqual(5.0, view.Scale);
        }

        /// <summary>适配已知范围和单点，网格间距随缩放变化。</summary>
        [TestMethod]
        public void Viewport_FitAndGrid()
        {
            var view = new CanvasViewport();
            view.Fit(-40, -20, 40, 20, ViewSize);
            Assert.AreEqual(9.0, view.Scale, 1e-9);
            Assert.AreEqual(0.0, view.CenterX);
            Assert.IsTrue(view.GridStep() * view.Scale >= 65);
            view.Fit(15, 25, 15, 25, ViewSize);
            Assert.AreEqual(15.0, view.CenterX);
            Assert.AreEqual(25.0, view.CenterY);
            Assert.AreEqual(5.0, view.Scale);
        }

        /// <summary>重叠参考框按反向列表顺序命中；隐藏对象不命中。</summary>
        [TestMethod]
        public void Scene_HitOrderAndVisibility()
        {
            var items = new ObjectCollection();
            var a = new RectangleObject();
            var b = new RectangleObject();
            items.Add(a);
            items.Add(b);
            var view = new CanvasViewport();
            var scene = CanvasScene.Capture(items);
            var frame = scene.Items[0].ScreenFrame(view, ViewSize);
            var p = new PointF(frame.Left + frame.Width / 2, frame.Top + frame.Height / 2);
            Assert.AreEqual(b.Id, scene.HitTest(view, ViewSize, p).Value);
            items.Move(a.Id, 1);
            Assert.AreEqual(a.Id, CanvasScene.Capture(items).HitTest(view, ViewSize, p).Value);
            var edit = items.BeginEdit(a.Id);
            edit.Draft.SetVisible(false);
            Assert.IsTrue(items.TryApply(edit));
            Assert.AreEqual(b.Id, CanvasScene.Capture(items).HitTest(view, ViewSize, p).Value);
            Assert.AreEqual(b.Id, scene.HitTest(view, ViewSize, p).Value);
            Assert.IsNull(CanvasScene.Capture(items).HitTest(view, ViewSize, new PointF(0, 0)));
        }

        /// <summary>未知文字边界使用参考点，名义图片框保持独立语义。</summary>
        [TestMethod]
        public void Scene_ReferenceAndDisplayFrame()
        {
            var items = new ObjectCollection();
            var text = new TextObject();
            var image = new ImageObject();
            items.Add(text);
            items.Add(image);
            var scene = CanvasScene.Capture(items);
            Assert.AreEqual(PlacementBoundsKind.ReferenceOnly, scene.Items[0].Placement.BoundsKind);
            Assert.IsNull(scene.Items[0].Placement.Width);
            Assert.AreEqual(PlacementBoundsKind.DisplayFrame, scene.Items[1].Placement.BoundsKind);
            var frame = scene.Items[0].ScreenFrame(new CanvasViewport(), ViewSize);
            Assert.AreEqual(0f, frame.Width);
            Assert.AreEqual(0f, frame.Height);
            Assert.IsTrue(scene.FitVisible(new CanvasViewport(), ViewSize));
            var empty = CanvasScene.Capture(new ObjectCollection());
            Assert.IsFalse(empty.FitVisible(new CanvasViewport(), ViewSize));
        }

        /// <summary>三处选择一致，非法或未提交草稿拦截画布选择。</summary>
        [TestMethod]
        public void Bridge_SelectionAndPending()
        {
            using (var list = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            using (var canvas = new DrawingCanvasControl())
            using (var objects = new ObjectListCoordinator(new ObjectCollection(), list, panel))
            using (var bridge = new CanvasSelectionCoordinator(canvas, objects))
            {
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                var a = objects.SelectedId.Value;
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Point));
                var b = objects.SelectedId.Value;
                Assert.AreEqual(b, canvas.SelectedId.Value);
                panel.ObjectName = "草稿";
                Request(canvas, a);
                Assert.AreEqual(b, canvas.SelectedId.Value);
                Assert.AreEqual(b, list.SelectedId.Value);
                Assert.AreEqual("草稿", panel.ObjectName);
                Assert.IsTrue(objects.TrySelect(a, true));
                Request(canvas, null);
                Assert.IsNull(canvas.SelectedId);
                Assert.IsNull(list.SelectedId);
                Assert.IsNull(objects.Properties.ObjectId);
            }
        }

        /// <summary>正式属性提交、列表排序及外部显式刷新更新画布快照。</summary>
        [TestMethod]
        public void Bridge_RefreshRevisions()
        {
            var items = new ObjectCollection();
            using (var list = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            using (var canvas = new DrawingCanvasControl())
            using (var objects = new ObjectListCoordinator(items, list, panel))
            using (var bridge = new CanvasSelectionCoordinator(canvas, objects))
            {
                Assert.AreEqual(0L, canvas.SceneRevision.Value);
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                panel.ObjectName = "新名称";
                objects.Properties.GetType().GetMethod("OnBasicApply", BindingFlags.Instance | BindingFlags.NonPublic)
                    .Invoke(objects.Properties, new object[] { null, EventArgs.Empty });
                Assert.AreEqual(items.Revision, canvas.SceneRevision.Value);
                items.Add(new PointObject());
                Assert.AreNotEqual(items.Revision, canvas.SceneRevision.Value);
                Assert.IsTrue(objects.TryRefresh());
                Assert.AreEqual(items.Revision, canvas.SceneRevision.Value);
                Assert.IsTrue(objects.TryMove(1));
                Assert.AreEqual(items.Revision, canvas.SceneRevision.Value);
                Assert.AreEqual(2, objects.CaptureCanvasScene().Items.Count);
            }
        }

        /// <summary>画布独占协调器，列表协调器先释放后不再持有连接。</summary>
        [TestMethod]
        public void Bridge_ExclusiveAndLifetime()
        {
            using (var list = new ObjectListControl())
            using (var panel = new ObjectPropertiesPanel())
            using (var canvas = new DrawingCanvasControl())
            using (var objects = new ObjectListCoordinator(new ObjectCollection(), list, panel))
            using (var bridge = new CanvasSelectionCoordinator(canvas, objects))
            {
                Assert.ThrowsException<InvalidOperationException>(() => new CanvasSelectionCoordinator(canvas, objects));
                objects.Dispose();
                Request(canvas, null);
                bridge.Dispose();
                using (var next = new ObjectListCoordinator(new ObjectCollection(), list, panel))
                using (var nextBridge = new CanvasSelectionCoordinator(canvas, next))
                    Assert.IsTrue(next.TryAdd(GeometryObjectType.Point));
            }
        }

        /// <summary>验证二维参考画布外壳及纯视图按钮复用公共主题；不涉及图形计算或真实 DPI。</summary>
        [TestMethod]
        public void ViewToolbar_UsesSharedTheme()
        {
            using (var canvas = new DrawingCanvasControl())
            {
                // 1、检查外壳的字体与背景，以及设计器中的实际容器主题。
                Assert.AreEqual(FireflyTheme.ContentBack, canvas.BackColor);
                Assert.AreEqual(FireflyTheme.Text, canvas.ForeColor);
                Assert.AreEqual(FireflyTheme.UiFont.Name, canvas.Font.Name);
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(DrawingCanvasControl);
                foreach (string name in new[] { "_layout", "_tools", "_footer" })
                {
                    var container = (Control)type.GetField(name, flags).GetValue(canvas);
                    Assert.AreEqual(FireflyTheme.ContentBack, container.BackColor, name);
                }

                // 2、只检查四个纯显示操作按钮的公共类型、字体及辅助访问名称。
                //    不触发编辑命令，不把控件属性断言当作实际桌面渲染验收。
                foreach (string name in new[] { "_zoomIn", "_zoomOut", "_fit", "_reset" })
                {
                    var button = (Button)type.GetField(name, flags).GetValue(canvas);
                    Assert.IsInstanceOfType(button, typeof(SecondaryButton));
                    Assert.AreEqual(FireflyTheme.UiFont.Name, button.Font.Name, name);
                    Assert.AreEqual(button.Text, button.AccessibleName, name);
                    Assert.IsTrue(button.AutoSize, name);
                }
            }
        }

        /// <summary>真实参考状态栏在窄区仍分配两列，长文字完整提示且窗口间隔离。</summary>
        [TestMethod]
        public void ViewStatus_IndependentColumnsAndFullText()
        {
            using (var canvas = new DrawingCanvasControl())
            using (var other = new DrawingCanvasControl())
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var type = typeof(DrawingCanvasControl);
                var footer = (TableLayoutPanel)type.GetField("_footer", flags).GetValue(canvas);
                var position = (Label)type.GetField("_position", flags).GetValue(canvas);
                var scale = (Label)type.GetField("_scale", flags).GetValue(canvas);
                var hint = (Label)type.GetField("_hint", flags).GetValue(canvas);
                var tips = (ToolTip)type.GetField("_statusTips", flags).GetValue(canvas);
                var otherTips = (ToolTip)type.GetField("_statusTips", flags).GetValue(other);
                var otherHint = (Label)type.GetField("_hint", flags).GetValue(other);
                string originalOther = otherHint.Text;

                // 1、使用真实控件的显示样本文字，验证不截断原文及独立资源。
                position.Text = "参考位置：" + new string('字', 80);
                hint.Text = "普通参考提示：" + new string('字', 80);
                Assert.AreEqual(position.Text, tips.GetToolTip(position));
                Assert.AreEqual(scale.Text, tips.GetToolTip(scale));
                Assert.AreEqual(hint.Text, tips.GetToolTip(hint));
                Assert.AreEqual(hint.Text, hint.AccessibleDescription);
                Assert.AreEqual(originalOther, otherTips.GetToolTip(otherHint));
                Assert.AreNotSame(tips, otherTips);
                Assert.IsTrue(position.AutoEllipsis && scale.AutoEllipsis && hint.AutoEllipsis);
                Assert.AreEqual(0, footer.GetColumn(position));
                Assert.AreEqual(1, footer.GetColumn(scale));

                // 2、直接改变状态栏可用空间，保留两项显示且不触碰参考图形或编辑状态。
                var parent = footer.Parent;
                parent.SuspendLayout();
                try
                {
                    foreach (int width in new[] { 240, 500 })
                    {
                        footer.Width = width;
                        footer.PerformLayout();
                        Assert.IsTrue(position.Width > 0 && scale.Width > 0);
                        Assert.IsTrue(position.Right <= scale.Left);
                        Assert.IsTrue(footer.ClientRectangle.Contains(scale.Bounds));
                        Assert.AreEqual(position.Text, tips.GetToolTip(position));
                    }
                }
                finally { parent.ResumeLayout(true); }
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
                Assert.IsNull(canvas.SceneRevision);
            }
        }

        /// <summary>显示配置可独立切换及静默恢复，不改变正式对象或视图草稿。</summary>
        [TestMethod]
        public void DisplaySettings_IndependentAndCoalesced()
        {
            using (var canvas = new DrawingCanvasControl())
            {
                var items = new ObjectCollection();
                var point = new PointObject();
                items.Add(point);
                canvas.LoadScene(CanvasScene.Capture(items), point.Id);
                long revision = items.Revision;
                int notifications = 0;
                int editEvents = 0;
                bool notifiedGrid = true;
                bool notifiedAxes = true;
                canvas.DisplaySettingsChanged += (sender, args) =>
                {
                    notifications++;
                    notifiedGrid = canvas.ShowGrid;
                    notifiedAxes = canvas.ShowAxes;
                };
                canvas.EditDraftChanged += (sender, args) => editEvents++;
                Assert.IsTrue(canvas.ShowGrid);
                Assert.IsTrue(canvas.ShowAxes);

                // 1、批量更新只发布最终状态，不暴露中间组合。
                canvas.SetDisplaySettings(false, false);
                Assert.AreEqual(1, notifications);
                Assert.IsFalse(notifiedGrid);
                Assert.IsFalse(notifiedAxes);
                canvas.SetDisplaySettings(false, false);
                Assert.AreEqual(1, notifications);

                // 2、静默装载及单独修改属性，验证两项开关不会互相覆盖。
                canvas.SetDisplaySettings(true, false, false);
                Assert.AreEqual(1, notifications);
                Assert.IsTrue(canvas.ShowGrid);
                Assert.IsFalse(canvas.ShowAxes);
                canvas.ShowAxes = true;
                Assert.AreEqual(2, notifications);
                Assert.IsTrue(notifiedGrid);
                Assert.IsTrue(notifiedAxes);

                // 3、真实复选框输入应走同一通知路径，显示改变不产生对象编辑事件。
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var grid = (CheckBox)typeof(DrawingCanvasControl).GetField("_grid", flags).GetValue(canvas);
                var axes = (CheckBox)typeof(DrawingCanvasControl).GetField("_axes", flags).GetValue(canvas);
                grid.Checked = false;
                Assert.AreEqual(3, notifications);
                Assert.IsFalse(notifiedGrid);
                Assert.IsTrue(notifiedAxes);
                axes.Checked = false;
                Assert.AreEqual(4, notifications);
                Assert.IsFalse(notifiedGrid);
                Assert.IsFalse(notifiedAxes);
                Assert.AreEqual(point.Id, canvas.SelectedId);
                Assert.AreEqual(revision, canvas.SceneRevision);
                Assert.AreEqual(revision, items.Revision);
                Assert.AreEqual(0, editEvents);
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
            }
        }

        /// <summary>通过实际参考层绘制验证网格与坐标轴四种组合，不涉及对象加工。</summary>
        [TestMethod]
        public void DisplaySettings_RenderFourIndependentCombinations()
        {
            using (var canvas = new DrawingCanvasControl())
            using (var bitmap = new Bitmap(321, 241))
            using (var graphics = Graphics.FromImage(bitmap))
            {
                const BindingFlags flags = BindingFlags.Instance | BindingFlags.NonPublic;
                var draw = typeof(DrawingCanvasControl).GetMethod("DrawGrid", flags);
                Assert.IsNotNull(draw);
                var background = Color.FromArgb(32, 43, 62);
                // 1、四种组合均使用相同视口与画布尺寸；按颜色统计实际绘制结果。
                foreach (bool grid in new[] { false, true })
                foreach (bool axes in new[] { false, true })
                {
                    canvas.SetDisplaySettings(grid, axes, false);
                    graphics.Clear(background);
                    draw.Invoke(canvas, new object[] { graphics, bitmap.Size });
                    bool hasGrid = false, hasX = false, hasY = false;
                    for (int y = 0; y < bitmap.Height; y++)
                    for (int x = 0; x < bitmap.Width; x++)
                    {
                        int pixel = bitmap.GetPixel(x, y).ToArgb();
                        hasGrid |= pixel == Color.FromArgb(53, 68, 87).ToArgb();
                        hasX |= pixel == Color.FromArgb(190, 115, 115).ToArgb();
                        hasY |= pixel == Color.FromArgb(109, 174, 142).ToArgb();
                    }
                    // 2、轴线与网格各自独立，颜色证据来自实际绘制而非复选框状态。
                    Assert.AreEqual(grid, hasGrid, "网格像素与显示配置不一致。");
                    Assert.AreEqual(axes, hasX, "X轴像素与显示配置不一致。");
                    Assert.AreEqual(axes, hasY, "Y轴像素与显示配置不一致。");
                }
            }
        }

        #endregion

        /// <summary>模拟画布选择意图；不替代实际鼠标消息循环测试。</summary>
        private static void Request(DrawingCanvasControl canvas, Guid? id) =>
            canvas.GetType().GetMethod("RequestSelection", BindingFlags.Instance | BindingFlags.NonPublic)
                .Invoke(canvas, new object[] { id });
    }
}
