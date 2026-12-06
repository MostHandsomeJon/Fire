using System;
using System.Drawing;
using System.Reflection;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>普通文字离线显示回归测试；不读取字形几何，不连接设备。</summary>
    [TestClass]
    public sealed class TextScreenPreviewTests
    {
        #region 测试方法

        /// <summary>普通文字使用系统字体显示，场景修订不变。</summary>
        [TestMethod]
        public void Preview_PlainText()
        {
            var items = new ObjectCollection();
            items.Add(Create("Firefly"));
            using (var bitmap = DrawDirect(CanvasScene.Capture(items), out var reason))
            {
                Assert.IsNull(reason);
                Assert.IsTrue(CountInk(bitmap, 160,120,300,165)>0);
            }
            Assert.AreEqual(1L,items.Revision);
        }

        /// <summary>横向对齐使用同一参考点，改变显示位置而不修改原稿。</summary>
        [TestMethod]
        public void Preview_Alignment()
        {
            var left = Scene(Create("MMMM",new TextLayoutSettings(alignment:TextAlignment.Left)));
            var right = Scene(Create("MMMM",new TextLayoutSettings(alignment:TextAlignment.Right)));
            using (var a=DrawDirect(left,out var first))
            using (var b=DrawDirect(right,out var second))
            {
                Assert.IsNull(first);
                Assert.IsNull(second);
                Assert.IsTrue(CountInk(a,165,120,315,165)>0);
                Assert.IsTrue(CountInk(b,5,120,155,165)>0);
                Assert.AreEqual(0,CountInk(a,5,120,155,165));
                Assert.AreEqual(0,CountInk(b,165,120,315,165));
            }
        }

        /// <summary>多行及附加行距在屏幕上保留空行和文本分组。</summary>
        [TestMethod]
        public void Preview_Multiline()
        {
            var scene=Scene(Create("M\r\nM",new TextLayoutSettings(characterHeight:3,lineSpacing:5)));
            using(var bitmap=DrawDirect(scene,out var reason))
            {
                Assert.IsNull(reason);
                Assert.IsTrue(CountInk(bitmap,160,120,210,145)>0);
                Assert.IsTrue(CountInk(bitmap,160,150,210,200)>0);
                Assert.AreEqual(0,CountInk(bitmap,160,142,210,152));
            }
        }

        /// <summary>未安装字体不静默改用默认字体。</summary>
        [TestMethod]
        public void Preview_RejectsMissingFont()
        {
            var item=Create("ABC",font:new FontSettings(TextFontKind.TrueType,"FireflyMissing_"+Guid.NewGuid().ToString("N")));
            using(var bitmap=DrawDirect(Scene(item),out var reason))
            {
                Assert.AreEqual(FontResourceManager.Describe(FontResourceStatus.FamilyUnavailable),reason);
                Assert.AreEqual(0,CountInk(bitmap,0,0,320,240));
            }
        }

        /// <summary>暂不支持的字体、造型和排版应明确拒绝，而非忽略参数。</summary>
        [TestMethod]
        public void Preview_UnsupportedConfigurations()
        {
            foreach(var item in new[]
            {
                Create("ABC",font:new FontSettings(TextFontKind.SingleLine,"Example")),
                Create("ABC",shape:TextShapeSettings.AlongCurve(new CurveTextSettings(Guid.NewGuid()))),
                Create("ABC",new TextLayoutSettings(arrangement:TextArrangement.Vertical,characterWidth:2)),
                Create("ABC",new TextLayoutSettings(slantAngle:10)),
                Create("ABC",new TextLayoutSettings(fixedTextLength:20,spacingMode:TextSpacingMode.ExtraGap,characterSpacing:1))
            })
            using(var bitmap=DrawDirect(Scene(item),out var reason))
            {
                Assert.IsFalse(string.IsNullOrEmpty(reason));
                Assert.AreEqual(0,CountInk(bitmap,0,0,320,240));
            }
        }

        /// <summary>变量配置仅绘制人工示例，与相同固定文本的显示一致。</summary>
        [TestMethod]
        public void Preview_VariableSample()
        {
            var item=Create("不使用固定原稿",variables:new VariableTextSettings(true,new[]
            {
                new VariableTextPart(TextSourceKind.File,"sample-only","ABC")
            }));
            using(var a=DrawDirect(Scene(item),out var first))
            using(var b=DrawDirect(Scene(Create("ABC")),out var second))
            {
                Assert.IsNull(first);
                Assert.IsNull(second);
                Assert.IsTrue(CountInk(a,160,120,300,165)>0);
                AssertSamePixels(a,b);
            }
        }

        /// <summary>已创建的显示快照不受后续正式文字修改影响。</summary>
        [TestMethod]
        public void Preview_SnapshotIsolation()
        {
            var items=new ObjectCollection();
            var item=Create("I");
            items.Add(item);
            var before=CanvasScene.Capture(items);
            var edit=items.BeginEdit(item.Id);
            var draft=(TextObject)edit.Draft;
            draft.SetTextProperties("MMMM",draft.Font,draft.Layout,draft.Shape,draft.Variables);
            Assert.IsTrue(items.TryApply(edit));
            using(var a=DrawDirect(before,out var first))
            using(var b=DrawDirect(CanvasScene.Capture(items),out var second))
            {
                Assert.IsNull(first);
                Assert.IsNull(second);
                Assert.IsTrue(CountInk(a,0,0,320,240)<CountInk(b,0,0,320,240));
            }
        }

        /// <summary>空文本及超过屏幕长度限制的原稿不被截断后冒充完整显示。</summary>
        [TestMethod]
        public void Preview_EmptyAndOversize()
        {
            foreach(var content in new[]{"",new string('A',4097)})
            using(var bitmap=DrawDirect(Scene(Create(content)),out var reason))
            {
                Assert.IsFalse(string.IsNullOrEmpty(reason));
                Assert.AreEqual(0,CountInk(bitmap,0,0,320,240));
            }
        }

        /// <summary>自定义平均字符宽度改变屏幕显示，不修改正式对象。</summary>
        [TestMethod]
        public void Extended_CharacterWidth()
        {
            var scene = Scene(Create("MMMM", new TextLayoutSettings(characterWidth: 1)));
            using (var narrow = DrawDirect(scene, out var a))
            using (var wide = DrawDirect(Scene(Create("MMMM", new TextLayoutSettings(characterWidth: 5))), out var b))
            {
                Assert.IsNull(a);
                Assert.IsNull(b);
                Assert.IsTrue(CountInk(narrow,160,120,190,170)>0);
                Assert.AreEqual(0,CountInk(narrow,210,120,315,170));
                Assert.IsTrue(CountInk(wide,210,120,315,170)>0);
            }
            Assert.AreEqual(1L,scene.Revision);
        }

        /// <summary>显式空格宽度改变第二个字符的位置。</summary>
        [TestMethod]
        public void Extended_SpaceWidth()
        {
            using (var narrow = DrawDirect(Scene(Create("I I",new TextLayoutSettings(spaceWidth:0))),out var a))
            using (var wide = DrawDirect(Scene(Create("I I",new TextLayoutSettings(spaceWidth:15))),out var b))
            {
                Assert.IsNull(a);
                Assert.IsNull(b);
                Assert.AreEqual(0,CountInk(narrow,210,120,315,170));
                Assert.IsTrue(CountInk(wide,230,120,315,170)>0);
            }
        }

        /// <summary>额外字距与固定前进距离均能改变独立字符显示。</summary>
        [TestMethod]
        public void Extended_SpacingModes()
        {
            using (var extra = DrawDirect(Scene(Create("II",new TextLayoutSettings(
                spacingMode:TextSpacingMode.ExtraGap,characterSpacing:15))),out var a))
            using (var fixedAdvance = DrawDirect(Scene(Create("II",new TextLayoutSettings(
                spacingMode:TextSpacingMode.FixedAdvance,characterSpacing:12))),out var b))
            {
                Assert.IsNull(a);
                Assert.IsNull(b);
                Assert.IsTrue(CountInk(extra,230,120,315,170)>0);
                Assert.IsTrue(CountInk(fixedAdvance,220,120,245,170)>0);
                Assert.AreEqual(0,CountInk(fixedAdvance,245,120,315,170));
            }
        }

        /// <summary>独立定长按自然整行测量结果改变屏幕宽度。</summary>
        [TestMethod]
        public void Extended_FixedLength()
        {
            using (var narrow = DrawDirect(Scene(Create("MMMM",new TextLayoutSettings(fixedTextLength:5))),out var a))
            using (var wide = DrawDirect(Scene(Create("MMMM",new TextLayoutSettings(fixedTextLength:25))),out var b))
            {
                Assert.IsNull(a);
                Assert.IsNull(b);
                Assert.AreEqual(0,CountInk(narrow,200,120,315,170));
                Assert.IsTrue(CountInk(wide,240,120,295,170)>0);
            }
        }

        /// <summary>竖排字符分布于不同屏幕行，而非普通横排。</summary>
        [TestMethod]
        public void Extended_Vertical()
        {
            using(var bitmap=DrawDirect(Scene(Create("MM",new TextLayoutSettings(
                characterHeight:4,arrangement:TextArrangement.Vertical))),out var reason))
            {
                Assert.IsNull(reason);
                Assert.IsTrue(CountInk(bitmap,160,120,200,145)>0);
                Assert.IsTrue(CountInk(bitmap,160,145,200,190)>0);
                Assert.AreEqual(0,CountInk(bitmap,210,120,315,190));
            }
        }

        /// <summary>扩展独立字符模式拒绝复杂字符，不影响默认整行模式。</summary>
        [TestMethod]
        public void Extended_ComplexTextRejected()
        {
            using(var bitmap=DrawDirect(Scene(Create("A\u0301",new TextLayoutSettings(
                spacingMode:TextSpacingMode.ExtraGap,characterSpacing:1))),out var reason))
            {
                Assert.IsFalse(string.IsNullOrEmpty(reason));
                Assert.AreEqual(0,CountInk(bitmap,0,0,320,240));
            }
            using(var bitmap=DrawDirect(Scene(Create("A\u0301")),out var reason))
            {
                Assert.IsNull(reason);
                Assert.IsTrue(CountInk(bitmap,0,0,320,240)>0);
            }
        }

        /// <summary>负前进距离及极端拉伸拒绝，校验失败不产生局部文字。</summary>
        [TestMethod]
        public void Extended_InvalidRange()
        {
            foreach(var layout in new[]{
                new TextLayoutSettings(spacingMode:TextSpacingMode.ExtraGap,characterSpacing:-100),
                new TextLayoutSettings(fixedTextLength:100000)
            })
            using(var bitmap=DrawDirect(Scene(Create("II",layout)),out var reason))
            {
                Assert.IsFalse(string.IsNullOrEmpty(reason));
                Assert.AreEqual(0,CountInk(bitmap,0,0,320,240));
            }
        }

        /// <summary>圆弧预览只显示字符，不在参考圆心填充文字。</summary>
        [TestMethod]
        public void Arc_Preview()
        {
            var scene = Scene(Create("ABC", new TextLayoutSettings(characterHeight:2,alignment:TextAlignment.Center),
                shape:TextShapeSettings.ForArc(new ArcTextSettings(24,90))));
            using (var bitmap = DrawDirect(scene,out var reason))
            {
                Assert.IsNull(reason);
                Assert.IsTrue(CountInk(bitmap,80,15,240,100)>0);
                Assert.AreEqual(0,CountInk(bitmap,145,105,175,135));
            }
            Assert.AreEqual(1L,scene.Revision);
        }

        /// <summary>角度限制不足时不截断原稿，也不局部绘制。</summary>
        [TestMethod]
        public void Arc_AngleLimit()
        {
            using (var bitmap=DrawDirect(Scene(Create("MMMM",shape:
                TextShapeSettings.ForArc(new ArcTextSettings(20,angleLimit:1)))),out var reason))
            {
                Assert.AreEqual("文字超出圆弧预览角度限制",reason);
                Assert.AreEqual(0,CountInk(bitmap,0,0,320,240));
            }
        }

        /// <summary>反序仅改变显示，原始文字仍不变。</summary>
        [TestMethod]
        public void Arc_ReverseOrder()
        {
            var layout=new TextLayoutSettings(characterHeight:2,alignment:TextAlignment.Center);
            var reversed=Create("ABC",layout,shape:TextShapeSettings.ForArc(new ArcTextSettings(24,90,reverseOrder:true)));
            using(var a=DrawDirect(Scene(reversed),out var first))
            using(var b=DrawDirect(Scene(Create("CBA",layout,shape:TextShapeSettings.ForArc(new ArcTextSettings(24,90)))),out var second))
            {
                Assert.IsNull(first);
                Assert.IsNull(second);
                AssertSamePixels(a,b);
            }
            Assert.AreEqual("ABC",reversed.Content);
        }

        /// <summary>翻转朝向使屏幕字符向参考圆内侧显示。</summary>
        [TestMethod]
        public void Arc_FlipVertical()
        {
            var layout=new TextLayoutSettings(characterHeight:3,alignment:TextAlignment.Center);
            using(var a=DrawDirect(Scene(Create("M",layout,shape:TextShapeSettings.ForArc(new ArcTextSettings(24,90)))),out var first))
            using(var b=DrawDirect(Scene(Create("M",layout,shape:TextShapeSettings.ForArc(new ArcTextSettings(24,90,flipVertical:true)))),out var second))
            {
                Assert.IsNull(first);
                Assert.IsNull(second);
                Assert.IsTrue(CountInk(a,130,25,190,60)>0);
                Assert.IsTrue(CountInk(b,130,60,190,100)>0);
                Assert.AreEqual(0,CountInk(a,130,70,190,100));
            }
        }

        /// <summary>不支持的圆弧组合明确降级，不产生局部绘制。</summary>
        [TestMethod]
        public void Arc_UnsupportedConfigurations()
        {
            var arc=TextShapeSettings.ForArc(new ArcTextSettings(24));
            foreach(var item in new[]{
                Create("A\nB",shape:arc),
                Create("ABC",new TextLayoutSettings(characterWidth:2),shape:arc),
                Create("ABC",new TextLayoutSettings(arrangement:TextArrangement.Vertical),shape:arc),
                Create("A\u0301",shape:arc)
            })
            using(var bitmap=DrawDirect(Scene(item),out var reason))
            {
                Assert.IsFalse(string.IsNullOrEmpty(reason));
                Assert.AreEqual(0,CountInk(bitmap,0,0,320,240));
            }
        }

        /// <summary>沿曲线只检查参考对象是否存在及类别，不生成文字布局。</summary>
        [TestMethod]
        public void CurveText_ReferenceDiagnostics()
        {
            var curve=new CurveObject();
            var rectangle=new RectangleObject();
            foreach(var reference in new IGeometryObject[]{curve,rectangle})
            {
                var items=new ObjectCollection();
                items.Add(Create("ABC",shape:TextShapeSettings.AlongCurve(new CurveTextSettings(reference.Id))));
                using(var bitmap=DrawDirect(CanvasScene.Capture(items),out var missing))
                    Assert.AreEqual("参考曲线不存在",missing);
                items.Add(reference);
                using(var bitmap=DrawDirect(CanvasScene.Capture(items),out var present))
                {
                    Assert.AreEqual(reference.ObjectType==GeometryObjectType.Curve?
                        "参考曲线存在，沿曲线排版尚未接入":"参考对象不是曲线",present);
                    Assert.AreEqual(0,CountInk(bitmap,0,0,320,240));
                }
            }
        }

        #endregion

        #region 私有方法

        /// <summary>使用当前 Windows 环境可用的通用字体族构造测试对象。</summary>
        private static TextObject Create(string content, TextLayoutSettings layout=null,
            FontSettings font=null, TextShapeSettings shape=null, VariableTextSettings variables=null)
        {
            var item=new TextObject();
            using(var family=FontFamily.GenericSansSerif)
                item.SetTextProperties(content,font??new FontSettings(TextFontKind.TrueType,family.Name),
                    layout??item.Layout,shape??item.Shape,variables??item.Variables);
            return item;
        }

        /// <summary>捕获测试对象的独立正式快照。</summary>
        private static CanvasScene Scene(TextObject item)
        {
            var items=new ObjectCollection();
            items.Add(item);
            return CanvasScene.Capture(items);
        }

        /// <summary>仅测试私有屏幕绘制，不包含参考标记或提示文字。</summary>
        private static Bitmap DrawDirect(CanvasScene scene,out string reason)
        {
            var bitmap=new Bitmap(320,240);
            try
            {
                using(var g=Graphics.FromImage(bitmap))
                using(var ink=new SolidBrush(Color.White))
                {
                    g.Clear(Color.Black);
                    var preview=typeof(CanvasReference).GetProperty("TextPreview",BindingFlags.Instance|BindingFlags.NonPublic)
                        .GetValue(scene.Items[0]);
                    var args=new object[]{g,new CanvasRenderFrame(scene,new CanvasViewport(),bitmap.Size,null),ink,null};
                    bool ok=(bool)preview.GetType().GetMethod("TryDraw",BindingFlags.Instance|BindingFlags.NonPublic).Invoke(preview,args);
                    reason=(string)args[3];
                    Assert.AreEqual(ok,reason==null);
                }
                return bitmap;
            }
            catch { bitmap.Dispose(); throw; }
        }

        /// <summary>计算指定区域的非背景像素，仅用于位图测试。</summary>
        private static int CountInk(Bitmap bitmap,int left,int top,int right,int bottom)
        {
            int count=0;
            for(int y=top;y<bottom;y++)
                for(int x=left;x<right;x++)
                    if(bitmap.GetPixel(x,y).ToArgb()!=Color.Black.ToArgb()) count++;
            return count;
        }

        /// <summary>比较同一运行环境内的两份测试位图。</summary>
        private static void AssertSamePixels(Bitmap a,Bitmap b)
        {
            for(int y=0;y<a.Height;y++)
                for(int x=0;x<a.Width;x++)
                    if(a.GetPixel(x,y).ToArgb()!=b.GetPixel(x,y).ToArgb())
                        Assert.Fail("固定文本与示例文本显示不一致。");
        }

        #endregion
    }
}
