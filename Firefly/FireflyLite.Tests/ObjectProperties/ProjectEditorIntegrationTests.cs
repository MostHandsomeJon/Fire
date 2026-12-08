using System;
using System.Reflection;
using System.Linq;
using System.Drawing;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Application.UI.Forms;
using FireflyLite.Application.UI.ControlStyle;
using SectionPanel = FireflyLite.Application.UI.ControlStyle.Panel.SectionPanel;
using System.Windows.Forms;
using FireflyLite.Application.ProjectEditor;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Model.Objects;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    /// <summary>离线工程窗口的组件整合及草稿保护契约测试。</summary>
    [TestClass]
    public sealed class ProjectEditorIntegrationTests
    {
        #region 测试方法

        /// <summary>真实会话窗口装载正式对象，关闭或应用不释放宿主会话。</summary>
        [TestMethod]
        public void Editor_SessionWindowLoadsAndAppliesFormalObjects()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("工程"))
            {
                var draft = session.BeginDraft();
                var original = new RectangleObject();
                draft.Objects = new FireflyLite.Model.Project.ProjectObjectDocument(new[] { original });
                Assert.IsTrue(session.TryApplyDraft(draft, out var validation));
                using (var form = new ProjectEditorForm(session, message => true))
                {
                    var collection = Field<ObjectCollection>(form, "_collection");
                    var coordinator = Field<ObjectListCoordinator>(form, "_objects");
                    var list = Field<ObjectListControl>(form, "objectList");
                    // 1、真实窗口加载正式快照，加载不生成撤销记录或修改提示。
                    Assert.AreEqual(1, list.ObjectCount);
                    Assert.AreEqual(original.Id, collection.GetSnapshot()[0].Id);
                    Assert.IsFalse(collection.CanUndo);
                    Assert.IsTrue(form.HasUnsavedWork);
                    Assert.IsTrue(session.HasActiveDraft);
                    Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Text));
                    Assert.IsTrue(form.HasUnsavedWork);
                    Assert.AreEqual(1, session.Current.Objects.Count);
                    // 2、首次保存成功后才发布正式对象，避免弹出实际路径对话框。
                    string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid() + ".firefly");
                    try
                    {
                        Invoke(form, "TrySaveProject", path);
                        Assert.IsFalse(session.HasActiveDraft);
                        Assert.AreEqual(2, session.Current.Objects.Count);
                        Assert.AreEqual(path, session.FilePath);
                    }
                    finally { System.IO.File.Delete(path); }
                }
                Assert.AreEqual(2, session.Current.Objects.Count);
            }
        }

        /// <summary>直接释放会话窗口只结束草稿，不覆盖原正式对象。</summary>
        [TestMethod]
        public void Editor_SessionWindowDisposalKeepsFormalDocument()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("工程"))
            {
                var original = session.Current;
                using (var form = new ProjectEditorForm(session, message => false))
                {
                    var coordinator = Field<ObjectListCoordinator>(form, "_objects");
                    Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Rectangle));
                    Assert.IsTrue(form.HasUnsavedWork);
                    Assert.IsTrue(session.HasActiveDraft);
                    // 3、显式释放后允许宿主查询状态，不得访问已释放的 Presenter。
                    form.Dispose();
                    Assert.IsFalse(form.HasUnsavedWork);
                    Assert.IsFalse(form.HasPendingEdits);
                    Assert.IsFalse(form.HasEditorChanges);
                    form.Dispose();
                    Assert.IsFalse(form.HasUnsavedWork);
                }
                Assert.AreSame(original, session.Current);
                Assert.IsFalse(session.HasActiveDraft);
                Assert.AreEqual(0, session.Current.Objects.Count);
            }
        }

        /// <summary>实际工程窗口恢复显示偏好；单独修改、恢复和保存不影响对象历史。</summary>
        [TestMethod]
        public void Editor_WorkspaceDisplaySettingsSaveAndReopen()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid() + ".firefly");
            try
            {
                using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("工程"))
                {
                    var draft = session.BeginDraft();
                    draft.SetWorkspaceDisplayOptions(false, true);
                    Assert.IsTrue(session.TryApplyDraft(draft, out var validation));
                    session.SaveAs(path);
                    var original = session.Current;
                    using (var form = new ProjectEditorForm(session, message => false))
                    {
                        var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                        var collection = Field<ObjectCollection>(form, "_collection");
                        Assert.IsFalse(canvas.ShowGrid);
                        Assert.IsTrue(canvas.ShowAxes);
                        Assert.IsFalse(form.HasUnsavedWork);
                        canvas.ShowGrid = true;
                        Assert.IsTrue(form.HasUnsavedWork);
                        canvas.ShowGrid = false;
                        Assert.IsFalse(form.HasUnsavedWork);
                        canvas.ShowAxes = false;
                        Assert.IsTrue(form.HasEditorChanges);
                        Assert.IsFalse(collection.CanUndo);
                        Assert.AreSame(original, session.Current);
                        Invoke(form, "TrySaveProject", new object[] { null });
                        Assert.IsFalse(form.HasUnsavedWork);
                        Assert.AreSame(original.Objects, session.Current.Objects);
                        Assert.AreSame(original.Resources, session.Current.Resources);
                    }
                }
                using (var reopened = FireflyLite.Model.Project.ProjectSession.OpenSaved(path))
                using (var form = new ProjectEditorForm(reopened, message => false))
                {
                    var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                    Assert.IsFalse(canvas.ShowGrid);
                    Assert.IsFalse(canvas.ShowAxes);
                    Assert.IsFalse(form.HasUnsavedWork);
                }
            }
            finally { System.IO.File.Delete(path); }
        }

        /// <summary>未保存的显示修改在窗口释放时放弃，不影响正式工程。</summary>
        [TestMethod]
        public void Editor_WorkspaceDisplaySettingsDiscardKeepsDocument()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("工程"))
            {
                var original = session.Current;
                using (var form = new ProjectEditorForm(session, message => false))
                {
                    var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                    canvas.SetDisplaySettings(false, false);
                    Assert.IsTrue(form.HasEditorChanges);
                    form.Dispose();
                    Assert.IsFalse(form.HasEditorChanges);
                }
                Assert.AreSame(original, session.Current);
                Assert.IsTrue(session.Current.Workspace.ShowGrid);
                Assert.IsTrue(session.Current.Workspace.ShowAxes);
                Assert.IsFalse(session.HasActiveDraft);
            }
        }

        /// <summary>工程基础信息独立于对象选择；空名称不保存，恢复原值清除修改状态。</summary>
        [TestMethod]
        public void Editor_ProjectInfoInputsAndSaveRoundTrip()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid() + ".firefly");
            try
            {
                using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("原工程"))
                {
                    session.SaveAs(path);
                    var original = session.Current;
                    using (var form = new ProjectEditorForm(session, message => false))
                    {
                        var name = Field<TextBox>(form, "_projectNameInput");
                        var id = Field<TextBox>(form, "_projectIdInput");
                        var description = Field<TextBox>(form, "_projectDescriptionInput");
                        Assert.IsTrue(id.ReadOnly);
                        Assert.AreEqual(original.Info.Id.ToString("D"), id.Text);
                        Assert.IsFalse(form.HasUnsavedWork);
                        name.Text = " ";
                        Assert.IsTrue(form.HasUnsavedWork);
                        Invoke(form, "TrySaveProject", new object[] { null });
                        Assert.AreSame(original, session.Current);
                        Assert.IsTrue(session.HasActiveDraft);
                        name.Text = " 原工程 ";
                        Assert.IsFalse(form.HasUnsavedWork);
                        name.Text = "新工程";
                        description.Text = "工程说明";
                        Assert.IsTrue(form.HasUnsavedWork);
                        Invoke(form, "TrySaveProject", new object[] { null });
                        Assert.AreEqual(original.Info.Id, session.Current.Info.Id);
                        Assert.AreSame(original.Objects, session.Current.Objects);
                        // 正式会话检查磁盘保存基线，窗口检查尚未提交的编辑状态。
                        Assert.IsFalse(session.IsDirty);
                        Assert.IsFalse(session.HasActiveDraft);
                        Assert.IsFalse(form.HasUnsavedWork);
                    }
                }
                using (var reopened = FireflyLite.Model.Project.ProjectSession.OpenSaved(path))
                using (var form = new ProjectEditorForm(reopened, message => false))
                {
                    Assert.AreEqual("新工程", Field<TextBox>(form, "_projectNameInput").Text);
                    Assert.AreEqual("工程说明", Field<TextBox>(form, "_projectDescriptionInput").Text);
                    Assert.IsFalse(form.HasUnsavedWork);
                }
            }
            finally { System.IO.File.Delete(path); }
        }

        /// <summary>真实工件描述输入验证、恢复原值和保存重开，不触发对象历史。</summary>
        [TestMethod]
        public void Editor_WorkpieceDescriptionInputsRoundTrip()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid() + ".firefly");
            try
            {
                using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("工程"))
                {
                    session.SaveAs(path);
                    var original = session.Current;
                    using (var form = new ProjectEditorForm(session, message => false))
                    {
                        var inputs = Field<TextBox[]>(form, "_workpieceInputs");
                        Assert.IsFalse(form.HasUnsavedWork);
                        inputs[3].Text = "0";
                        Assert.IsTrue(form.HasUnsavedWork);
                        Invoke(form, "TrySaveProject", new object[] { null });
                        Assert.AreSame(original, session.Current);
                        Assert.IsTrue(session.HasActiveDraft);
                        inputs[3].Text = "";
                        Assert.IsFalse(form.HasUnsavedWork);
                        inputs[0].Text = "样品";
                        inputs[1].Text = "资料";
                        inputs[3].Text = "12";
                        Assert.IsFalse(Field<ObjectCollection>(form, "_collection").CanUndo);
                        Invoke(form, "TrySaveProject", new object[] { null });
                        Assert.AreSame(original.Objects, session.Current.Objects);
                        Assert.IsFalse(session.IsDirty);
                    }
                }
                using (var reopened = FireflyLite.Model.Project.ProjectSession.OpenSaved(path))
                using (var form = new ProjectEditorForm(reopened, message => false))
                {
                    var inputs = Field<TextBox[]>(form, "_workpieceInputs");
                    Assert.AreEqual("样品", inputs[0].Text);
                    Assert.AreEqual("12", inputs[3].Text);
                    Assert.AreEqual("", inputs[4].Text);
                    Assert.IsFalse(form.HasUnsavedWork);
                }
            }
            finally { System.IO.File.Delete(path); }
        }

        /// <summary>逐字段错误反馈、原文保留及保存前定位，不修改正式快照。</summary>
        [TestMethod]
        public void Editor_InformationFeedbackPreservesNullableDraft()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("信息验收"))
            using (var form = new ProjectEditorForm(session, message => false))
            {
                form.Show();
                var original = session.Current;
                var inputs = Field<TextBox[]>(form, "_workpieceInputs");
                var lengthLabel = Field<Label>(form, "workpieceLengthLabel");
                var widthLabel = Field<Label>(form, "workpieceWidthLabel");
                var name = Field<TextBox>(form, "_projectNameInput");
                var nameLabel = Field<Label>(form, "projectNameLabel");
                // 未归档的新工程本身可能处于未保存状态，记录初始状态而不是强制为 false。
                bool baselineUnsaved = form.HasUnsavedWork;
                name.Text = "";
                Assert.AreEqual(FireflyTheme.InputInvalidText, nameLabel.ForeColor);
                name.Text = "信息验收";
                Assert.AreEqual(FireflyTheme.MutedText, nameLabel.ForeColor);

                inputs[3].Text = "0";
                inputs[4].Text = "NaN";
                Assert.AreEqual(FireflyTheme.InputInvalidText, lengthLabel.ForeColor);
                Assert.AreEqual(FireflyTheme.InputInvalidText, widthLabel.ForeColor);
                Assert.IsTrue(lengthLabel.Text.EndsWith("*"));
                Assert.IsTrue(inputs[3].AccessibleDescription.Contains("有限正数"));
                Invoke(form, "SaveFromWindow", false, true);
                Assert.AreEqual(1, Field<TabControl>(form, "_infoTabs").SelectedIndex);
                Assert.AreEqual("0", inputs[3].Text);
                Assert.AreEqual("NaN", inputs[4].Text);
                Assert.AreSame(original, session.Current);

                inputs[3].Text = "";
                Assert.AreEqual(FireflyTheme.MutedText, lengthLabel.ForeColor);
                Assert.AreEqual(FireflyTheme.InputInvalidText, widthLabel.ForeColor);
                inputs[4].Text = "";
                Assert.AreEqual(FireflyTheme.MutedText, widthLabel.ForeColor);
                Assert.IsFalse(form.HasEditorChanges);
                Assert.IsFalse(form.HasPendingEdits);
                Assert.IsFalse(session.HasDraftChanges);
                Assert.AreEqual(baselineUnsaved, form.HasUnsavedWork);
                for (int i = 0; i < inputs.Length; i++) Assert.AreEqual(i, inputs[i].TabIndex);
                var path = Field<TextBox>(form, "_projectPathInput");
                Assert.IsTrue(path.ReadOnly);
                Assert.IsFalse(path.TabStop);
                Assert.AreEqual(path.Text, Field<ToolTip>(form, "informationTips").GetToolTip(path));
            }
        }

        /// <summary>实际编辑窗连续保存，保持画布、对象集合及编辑状态。</summary>
        [TestMethod]
        public void Editor_SaveAndContinuePreservesViewAndNewBaseline()
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), Guid.NewGuid() + ".firefly");
            try
            {
                using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("工程"))
                using (var form = new ProjectEditorForm(session, message => false))
                {
                    var collection = Field<ObjectCollection>(form, "_collection");
                    var name = Field<TextBox>(form, "_projectNameInput");
                    int saved = 0;
                    form.ProjectSaved += (sender, args) => saved++;
                    name.Text = "第一次保存";
                    Invoke(form, "TrySaveProjectAndContinue", path);
                    Assert.AreEqual(1, saved);
                    Assert.IsTrue(session.HasActiveDraft);
                    Assert.IsFalse(form.HasUnsavedWork);
                    Assert.AreSame(collection, Field<ObjectCollection>(form, "_collection"));
                    name.Text = "第二次保存";
                    Assert.IsTrue(form.HasUnsavedWork);
                    Invoke(form, "TrySaveProjectAndContinue", new object[] { null });
                    Assert.AreEqual(2, saved);
                    Assert.IsTrue(session.HasActiveDraft);
                    Assert.IsFalse(form.HasUnsavedWork);
                    name.Text = "放弃此次修改";
                    Assert.IsTrue(form.HasUnsavedWork);
                }
                using (var reopened = FireflyLite.Model.Project.ProjectSession.OpenSaved(path))
                    Assert.AreEqual("第二次保存", reopened.Current.Info.Name);
            }
            finally { System.IO.File.Delete(path); }
        }

        /// <summary>三个独立控件位于同一三栏布局，初始集合为空。</summary>
        [TestMethod]
        public void Editor_InitialLayoutAndSession()
        {
            using (var form = new ProjectEditorForm(message => false))
            {
                var layout = Field<TableLayoutPanel>(form, "editorLayout");
                var list = Field<ObjectListControl>(form, "objectList");
                var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                var panel = Field<ObjectPropertiesPanel>(form, "propertiesPanel");
                Assert.AreEqual(5, layout.ColumnCount);
                var listSection = Field<SectionPanel>(form, "_objectSection");
                var canvasSection = Field<SectionPanel>(form, "_canvasSection");
                var propertySection = Field<SectionPanel>(form, "_propertySection");
                Assert.AreEqual(0, layout.GetColumn(listSection));
                Assert.AreEqual(1, layout.GetColumn(Field<Panel>(form, "_leftGrip")));
                Assert.AreEqual(2, layout.GetColumn(canvasSection));
                Assert.AreEqual(3, layout.GetColumn(Field<Panel>(form, "_rightGrip")));
                Assert.AreEqual(4, layout.GetColumn(propertySection));
                Assert.AreSame(listSection.ContentPanel, list.Parent);
                Assert.AreSame(canvasSection.ContentPanel, canvas.Parent);
                Assert.AreSame(propertySection.ContentPanel, panel.Parent);
                Assert.AreEqual(0, list.ObjectCount);
                Assert.AreEqual(0L, canvas.SceneRevision.Value);
                Assert.IsFalse(form.HasUnsavedWork);
            }
        }

        /// <summary>普通工程窗口必须复用无边框基类、公共按钮、页签及输入控件。</summary>
        [TestMethod]
        public void Editor_UsesSharedWindowAndDesignerControls()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("样式验收"))
            using (var form = new ProjectEditorForm(session, message => false))
            {
                form.Show();
                Assert.IsInstanceOfType(form, typeof(FireflyForm));
                Assert.AreEqual(FormBorderStyle.None, form.FormBorderStyle);
                Assert.AreEqual("contentHost", Field<TableLayoutPanel>(form, "rootLayout").Parent.Name);
                Assert.IsInstanceOfType(Field<Button>(form, "_applyProjectButton"), typeof(PrimaryButton));
                Assert.IsInstanceOfType(Field<Button>(form, "_saveAsButton"), typeof(SecondaryButton));
                Assert.IsInstanceOfType(Field<Button>(form, "editorCloseButton"), typeof(SecondaryButton));
                Assert.IsInstanceOfType(Field<TabControl>(form, "_infoTabs"), typeof(PageTabControl));
                Assert.IsInstanceOfType(Field<TextBox>(form, "_projectNameInput"), typeof(InputTextBox));
                foreach (var input in Field<TextBox[]>(form, "_workpieceInputs"))
                    Assert.IsInstanceOfType(input, typeof(InputTextBox));
                Assert.AreEqual(2, Field<TabControl>(form, "_infoTabs").TabCount);
                Assert.IsFalse(form.HasEditorChanges);
                Assert.IsFalse(form.HasPendingEdits);
            }
        }

        /// <summary>在正式普通编辑窗内逐页生成可供人工评审的真实控件渲染证据，不启动 Shell。</summary>
        [TestMethod]
        public void Editor_RenderOfflineReviewEvidence()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("界面验收示例"))
            using (var form = new ProjectEditorForm(session, message => false))
            {
                form.ShowInTaskbar = false;
                form.Show();
                form.ClientSize = new Size(1360, 800);
                var original = session.Current;
                var coordinator = Field<ObjectListCoordinator>(form, "_objects");
                var panel = Field<ObjectPropertiesPanel>(form, "propertiesPanel");
                var information = Field<SectionPanel>(form, "_informationSection");
                var infoTabs = Field<PageTabControl>(form, "_infoTabs");
                var directory = Environment.GetEnvironmentVariable("FIREFLY_OFFLINE_UI_EVIDENCE_DIR");

                // 1、空选择和折叠信息区：实际窗体、公共标题、工具栏和三栏均进入渲染。
                CaptureReviewFrame(form, directory, "01-empty");
                Assert.IsTrue(information.Collapsed);
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Rectangle));
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Basic));
                CaptureReviewFrame(form, directory, "02-rectangle-basic");

                // 2、复用原位置尺寸及专属属性页，记录实际显示结果，不应用任何参数。
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.PositionAndSize));
                CaptureReviewFrame(form, directory, "03-rectangle-transform");
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Specific));
                CaptureReviewFrame(form, directory, "04-rectangle-specific");
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Text));
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Specific));
                CaptureReviewFrame(form, directory, "05-text-specific");

                // 3、缩至既有最小参考尺寸，展开工件信息，验证真实页签和画布仍有显示空间。
                form.ClientSize = new Size(1100, 620);
                information.Collapsed = false;
                infoTabs.SelectedIndex = 1;
                CaptureReviewFrame(form, directory, "06-compact-workpiece");

                // 4、恢复常用尺寸，逐一查看统一条码、统一图片及基础图元专属编辑页。
                //    仅使用默认示例对象，不读取外部资源。
                form.ClientSize=new Size(1360,800);
                information.Collapsed=true;
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Barcode));
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Specific));
                CaptureReviewFrame(form,directory,"07-barcode-specific");
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Image));
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Specific));
                CaptureReviewFrame(form,directory,"08-image-specific");
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Ellipse));
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Specific));
                CaptureReviewFrame(form,directory,"09-ellipse-specific");

                // 5、所有折叠分组仅改变显示状态；保留正式选择及对象版本。
                var collection=Field<ObjectCollection>(form,"_collection");
                var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                long revision=collection.Revision;
                var selected=coordinator.SelectedId;
                foreach(string field in new[]{"_positionSection","_transformSection","_specificSection","_basicCard"})
                    Field<SectionPanel>(panel,field).Collapsed=true;
                CaptureReviewFrame(form,directory,"10-collapsed-properties");
                Assert.AreEqual(revision,collection.Revision);
                Assert.AreEqual(selected,canvas.SelectedId);

                // 6、记录合法、非法独立二维草稿的实际底部状态；仅预览，不提交候选。
                //    使用已回归的手势入口，不伪造状态标签或替换画布控件。
                var gesture=Field<CanvasEditGesture>(canvas,"_gesture");
                var status=Field<Label>(canvas,"_editStatus");
                gesture.Begin(CanvasEditTool.Line,revision,null,new PlanarPoint(-10,-10));
                Assert.IsTrue(gesture.Finish(new PlanarPoint(20,20)));
                Invoke(canvas,"RefreshPendingConfirmation");
                Assert.IsTrue(status.Text.Contains("待确认"));
                CaptureReviewFrame(form,directory,"11-valid-draft");
                canvas.DiscardCanvasEdit();
                gesture.Begin(CanvasEditTool.Rectangle,revision,null,new PlanarPoint(0,0));
                Assert.IsTrue(gesture.Finish(new PlanarPoint(10,0)));
                Invoke(canvas,"RefreshPendingConfirmation");
                Assert.IsTrue(status.Text.Contains("无效草稿"));
                Assert.IsFalse(Field<PrimaryButton>(canvas,"_applyGesture").Enabled);
                CaptureReviewFrame(form,directory,"12-invalid-draft");
                canvas.DiscardCanvasEdit();
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
                Assert.AreEqual(revision,collection.Revision);
                Assert.AreEqual(selected,coordinator.SelectedId);
                Assert.AreSame(original, session.Current);
                Assert.IsTrue(form.HasUnsavedWork);
            }
        }

        /// <summary>将真实 WinForms 控件树绘制为 PNG，并记录实际尺寸与 DPI；不是屏幕抓图。</summary>
        /// <param name="form">已显示的普通工程编辑窗口。</param>
        /// <param name="directory">可选证据目录，由独立离线回归脚本提供。</param>
        /// <param name="name">固定的验收场景文件名。</param>
        private static void CaptureReviewFrame(ProjectEditorForm form, string directory, string name)
        {
            // 1、先完成现有容器布局并核对各主要区域边界，避免只输出空白位图。
            form.PerformLayout();
            var root = Field<TableLayoutPanel>(form, "rootLayout");
            var editor = Field<TableLayoutPanel>(form, "editorLayout");
            var left = Field<SectionPanel>(form, "_objectSection");
            var center = Field<SectionPanel>(form, "_canvasSection");
            var right = Field<SectionPanel>(form, "_propertySection");
            root.PerformLayout();
            editor.PerformLayout();
            form.Refresh();
            Assert.IsTrue(left.Right <= center.Left && center.Right <= right.Left, name);
            Assert.IsTrue(center.Width > 100 && center.Height > 80, name);

            // 2、本地普通测试也绘制真实控件；只有显式提供目录时才保留 PNG。
            // DrawToBitmap 不等同桌面截图，原生子控件、弹出窗及遮挡效果仍需人工验收。
            using (var bitmap = new Bitmap(form.Width, form.Height))
            {
                form.DrawToBitmap(bitmap, new Rectangle(Point.Empty, bitmap.Size));
                var colors = new System.Collections.Generic.HashSet<int>();
                for (int y = 0; y < bitmap.Height; y += Math.Max(1, bitmap.Height / 24))
                    for (int x = 0; x < bitmap.Width; x += Math.Max(1, bitmap.Width / 24))
                        colors.Add(bitmap.GetPixel(x, y).ToArgb());
                Assert.IsTrue(colors.Count >= 3, "渲染结果疑似空白：" + name);
                if (!string.IsNullOrWhiteSpace(directory))
                {
                    System.IO.Directory.CreateDirectory(directory);
                    bitmap.Save(System.IO.Path.Combine(directory, name + ".png"),
                        System.Drawing.Imaging.ImageFormat.Png);
                    // 每帧记录原生布局实际尺寸及 DPI，不将设计值误作实际截图测量值。
                    var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                    var surface=Field<Control>(canvas,"_surface");
                    System.IO.File.AppendAllText(System.IO.Path.Combine(directory, "render-metadata.txt"),
                        name + " | window=" + form.Size + " | client=" + form.ClientSize +
                        " | dpi=" + form.DeviceDpi + " | left=" + left.Size +
                        " | center=" + center.Size + " | right=" + right.Size +
                        " | surface=" + surface.Size + " | DrawToBitmap" + Environment.NewLine);
                }
            }
        }

        /// <summary>实际普通工程编辑窗口在最小、默认及较大尺寸间切换，验证区域互不覆盖。</summary>
        [TestMethod]
        public void Editor_SessionLayoutResizeKeepsThreeColumns()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("布局验收"))
            using (var form = new ProjectEditorForm(session, message => false))
            {
                var root = Field<TableLayoutPanel>(form, "rootLayout");
                var editor = Field<TableLayoutPanel>(form, "editorLayout");
                var tabs = Field<TabControl>(form, "_infoTabs");
                var list = Field<ObjectListControl>(form, "objectList");
                var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                var properties = Field<ObjectPropertiesPanel>(form, "propertiesPanel");
                var status = Field<TableLayoutPanel>(form, "statusLayout");
                var infoSection = Field<SectionPanel>(form, "_informationSection");
                var listSection = Field<SectionPanel>(form, "_objectSection");
                var canvasSection = Field<SectionPanel>(form, "_canvasSection");
                var propertySection = Field<SectionPanel>(form, "_propertySection");
                var original = session.Current;
                var baseline = Field<ObjectCollection>(form, "_collection");
                // 1、在同一真实窗口内反复调整大小，不重建控件或修改文档。
                // 显示独立普通编辑窗，确保原生 TabControl 完成首次布局；不启动主程序。
                form.Show();
                foreach (var size in new[] { new Size(1360, 800), new Size(1100, 620),
                    new Size(1600, 900), new Size(1360, 800) })
                {
                    form.ClientSize = size;
                    form.PerformLayout();
                    root.PerformLayout();
                    editor.PerformLayout();
                    tabs.PerformLayout();
                    Assert.AreEqual(6, root.RowCount);
                    Assert.AreEqual(2, root.GetRow(infoSection));
                    Assert.AreEqual(3, root.GetRow(Field<ResponsiveToolPanel>(form, "_commandBar")));
                    Assert.AreEqual(4, root.GetRow(editor));
                    Assert.AreEqual(5, root.GetRow(status));
                    Assert.IsTrue(infoSection.Bottom <= editor.Top, "信息区遮挡编辑区");
                    Assert.IsTrue(editor.Bottom <= status.Top, "编辑区遮挡状态栏");
                    Assert.IsTrue(listSection.Right <= canvasSection.Left, "对象列表遮挡画布");
                    Assert.IsTrue(canvasSection.Right <= propertySection.Left, "画布遮挡属性区");
                    Assert.IsTrue(canvas.Width >= 200 && canvas.Height >= 120,
                        "普通画布空间不足：" + canvas.Size);
                    Assert.IsTrue(editor.ClientRectangle.Contains(canvasSection.Bounds));
                    Assert.AreSame(baseline, Field<ObjectCollection>(form, "_collection"));
                    Assert.AreSame(original, session.Current);
                    Assert.IsFalse(form.HasEditorChanges);
                    Assert.IsFalse(form.HasPendingEdits);
                }
            }
        }

        /// <summary>大窗口优先扩展画布，两侧列宽受限；调整尺寸不会覆盖未保存文字。</summary>
        [TestMethod]
        public void Editor_ResponsiveColumnsPrioritizeCanvasAndRetainDraft()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("响应布局"))
            using (var form = new ProjectEditorForm(session, message => false))
            {
                form.Show();
                var editor = Field<TableLayoutPanel>(form, "editorLayout");
                var list = Field<ObjectListControl>(form, "objectList");
                var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                var properties = Field<ObjectPropertiesPanel>(form, "propertiesPanel");
                var name = Field<TextBox>(form, "_projectNameInput");
                var original = session.Current;
                name.Text = "待保存的名称";

                // CI 的桌面最大跟踪尺寸可能限制顶层窗口；直接改变真实布局区域，
                // 与生产路径使用相同 SizeChanged 事件及三栏控件，不绕过列宽算法。
                var root = Field<TableLayoutPanel>(form, "rootLayout");
                root.SuspendLayout();
                try
                {
                    editor.Width = 1360;
                    editor.PerformLayout();
                    Assert.AreEqual(1360, editor.Width);
                    int initialCanvas = canvas.Width;
                    editor.Width = 1800;
                    editor.PerformLayout();
                    Assert.AreEqual(1800, editor.Width);
                    int expandedCanvas = canvas.Width;
                    int left = editor.GetColumnWidths()[0];
                    int right = editor.GetColumnWidths()[4];
                    double scale = editor.DeviceDpi / 96d;
                    Assert.IsTrue(left <= Math.Round(300 * scale) + 2, "列表列超过上限：" + left);
                    Assert.IsTrue(right <= Math.Round(390 * scale) + 2, "属性列超过上限：" + right);
                    Assert.IsTrue(expandedCanvas > initialCanvas, "放大编辑区应扩展中央画布");
                }
                finally { root.ResumeLayout(true); }

                form.ClientSize = new Size(1100, 620);
                editor.PerformLayout();
                var listSection = Field<SectionPanel>(form, "_objectSection");
                var canvasSection = Field<SectionPanel>(form, "_canvasSection");
                var propertySection = Field<SectionPanel>(form, "_propertySection");
                Assert.IsTrue(listSection.Right <= canvasSection.Left);
                Assert.IsTrue(canvasSection.Right <= propertySection.Left);
                Assert.IsTrue(editor.ClientRectangle.Contains(canvasSection.Bounds));
                Assert.AreEqual("待保存的名称", name.Text);
                Assert.AreSame(original, session.Current);
                Assert.AreSame(canvas, Field<DrawingCanvasControl>(form, "drawingCanvas"));
                Assert.AreEqual(SizeType.Absolute, editor.ColumnStyles[0].SizeType);
                Assert.AreEqual(SizeType.Percent, editor.ColumnStyles[2].SizeType);
                Assert.AreEqual(SizeType.Absolute, editor.ColumnStyles[4].SizeType);
            }
        }

        /// <summary>真实分隔区的拖动回调、单侧重置及窄窗恢复不产生工程修改。</summary>
        [TestMethod]
        public void Editor_ResizeGripsPreserveIndependentWidthsAndDraft()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("拖动布局"))
            using (var form = new ProjectEditorForm(session, message => false))
            {
                form.Show();
                var root = Field<TableLayoutPanel>(form, "rootLayout");
                var layout = Field<TableLayoutPanel>(form, "editorLayout");
                var left = Field<Panel>(form, "_leftGrip");
                var right = Field<Panel>(form, "_rightGrip");
                var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                var original = session.Current;
                var name = Field<TextBox>(form, "_projectNameInput");
                name.Text = "保留草稿";
                root.SuspendLayout();
                try
                {
                    // 1、使用真实布局宽度避开 CI 屏幕最大跟踪尺寸限制。
                    layout.Width = 1800;
                    layout.PerformLayout();
                    var initial = layout.GetColumnWidths();

                    // 2、调用实际已绑定的鼠标回调；坐标由真实分隔区换算。
                    Invoke(form, "OnGripMouseDown", left, new MouseEventArgs(MouseButtons.Left, 1, 1, 10, 0));
                    Assert.IsTrue(left.Capture);
                    Invoke(form, "OnGripMouseMove", left, new MouseEventArgs(MouseButtons.Left, 0, 41, 10, 0));
                    Invoke(form, "OnGripMouseUp", left, new MouseEventArgs(MouseButtons.Left, 1, 1, 10, 0));
                    var afterLeft = layout.GetColumnWidths();
                    Assert.IsTrue(afterLeft[0] > initial[0]);
                    Assert.AreEqual(initial[4], afterLeft[4]);
                    Assert.IsFalse(left.Capture);
                    Assert.AreEqual(FireflyTheme.Divider, left.BackColor);

                    Invoke(form, "OnGripMouseDown", right, new MouseEventArgs(MouseButtons.Left, 1, 1, 10, 0));
                    Invoke(form, "OnGripMouseMove", right, new MouseEventArgs(MouseButtons.Left, 0, -39, 10, 0));
                    Invoke(form, "OnGripMouseUp", right, new MouseEventArgs(MouseButtons.Left, 1, 1, 10, 0));
                    var desired = layout.GetColumnWidths();
                    Assert.AreEqual(afterLeft[0], desired[0]);
                    Assert.IsTrue(desired[4] > afterLeft[4]);

                    // 3、窄窗不覆盖中间区域；恢复宽度后还原原偏好。
                    layout.Width = 1100;
                    layout.PerformLayout();
                    var narrow = layout.GetColumnWidths();
                    Assert.IsTrue(narrow[2] >= Math.Min(420, 1100 / 3));
                    layout.Width = 1800;
                    layout.PerformLayout();
                    Assert.AreEqual(desired[0], layout.GetColumnWidths()[0]);
                    Assert.AreEqual(desired[4], layout.GetColumnWidths()[4]);

                    // 4、双击恢复仅一侧，未保存输入、正式快照和画布实例不变。
                    Invoke(form, "OnGripDoubleClick", left, EventArgs.Empty);
                    Assert.AreEqual(initial[0], layout.GetColumnWidths()[0]);
                    Assert.AreEqual(desired[4], layout.GetColumnWidths()[4]);
                    Assert.AreSame(canvas, Field<DrawingCanvasControl>(form, "drawingCanvas"));
                    Assert.AreEqual("保留草稿", name.Text);
                    Assert.AreSame(original, session.Current);
                    Assert.IsTrue(form.HasUnsavedWork);
                }
                finally { root.ResumeLayout(true); }
            }
        }

        /// <summary>实际普通工程属性草稿在折叠基本卡片后仍可通过固定取消按钮恢复。</summary>
        [TestMethod]
        public void Editor_BasicFooterCancelsDraftWhileCardCollapsed()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("属性布局"))
            using (var form = new ProjectEditorForm(session, message => false))
            {
                form.Show();
                var panel = Field<ObjectPropertiesPanel>(form, "propertiesPanel");
                var coordinator = Field<ObjectListCoordinator>(form, "_objects");
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Rectangle));
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Basic));
                var card = Field<SectionPanel>(panel, "_basicCard");
                var actions = Field<TableLayoutPanel>(panel, "_basicActions");
                var viewport = Field<Panel>(panel, "_basicViewport");
                var name = Field<TextBox>(panel, "_nameBox");
                var cancel = Field<Button>(panel, "_basicCancelButton");
                var original = session.Current;
                var collection = Field<ObjectCollection>(form, "_collection");
                long revision = collection.Revision;
                string before = name.Text;

                // 1、正常原生输入产生待应用草稿；折叠不会隐式提交。
                name.Text = before + " 待应用";
                Assert.IsTrue(form.HasPendingEdits);
                card.Collapsed = true;
                Assert.IsTrue(cancel.Visible);
                Assert.AreSame(actions, cancel.Parent);
                Assert.IsTrue(viewport.Bottom <= actions.Top);
                Assert.AreEqual(revision, collection.Revision);
                Assert.AreSame(original, session.Current);

                // 2、使用固定取消按钮，仍通过现有绑定器恢复原值与状态。
                cancel.PerformClick();
                Assert.AreEqual(before, name.Text);
                Assert.IsFalse(form.HasPendingEdits);
                Assert.AreEqual(revision, collection.Revision);
                Assert.AreSame(original, session.Current);
                card.Collapsed = false;
                Assert.AreSame(name, Field<TextBox>(panel, "_nameBox"));
            }
        }

        /// <summary>专属页复用原编辑器，滚动范围随显隐变化，取消按钮保持在内容区之外。</summary>
        [TestMethod]
        public void Editor_SpecificPageUsesSharedScrollAndSeparateFooter()
        {
            using (var form = new ProjectEditorForm(message => false))
            {
                form.Show();
                var panel = Field<ObjectPropertiesPanel>(form, "propertiesPanel");
                var coordinator = Field<ObjectListCoordinator>(form, "_objects");
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Rectangle));
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Specific));
                var page = Field<Panel>(panel, "_stackSpecific");
                Assert.IsTrue(panel.UsesStackedOfflineLayout);
                var viewport = Field<Panel>(panel, "_specificViewport");
                var body = Field<Panel>(panel, "_specificBody");
                var cancel = Field<Button>(panel, "_specificCancel");
                var scroll = Field<FlatScrollHost>(panel, "_specificScrollHost");
                var rectangle = panel.RectangleCornersPanel;
                Assert.IsFalse(page.AutoScroll);
                Assert.AreSame(page, cancel.Parent);
                Assert.AreSame(viewport, scroll.Parent);
                Assert.AreSame(body, rectangle.Parent);
                Assert.AreEqual(DockStyle.Bottom, cancel.Dock);
                Assert.IsTrue(cancel.Enabled);
                Assert.AreEqual(rectangle.Height, body.Height);
                Assert.IsTrue(viewport.Bottom <= cancel.Top);

                // 仅改变显示能力，覆盖长短内容和隐藏页签的测量，不提交对象数据。
                var baseline = Field<ObjectCollection>(form, "_collection").Revision;
                panel.ConfigureSpecificEditing(false, false, false, true);
                Assert.AreEqual(panel.TextPanel.Height, body.Height);
                Assert.AreSame(body, panel.TextPanel.Parent);
                panel.SelectSection(ObjectPropertySections.Basic);
                panel.ConfigureSpecificEditing(false, true);
                Assert.AreEqual(panel.ArcPanel.Height, body.Height);
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Specific));
                scroll.UpdateScroll();
                Assert.AreSame(rectangle, panel.RectangleCornersPanel);
                Assert.AreEqual(baseline, Field<ObjectCollection>(form, "_collection").Revision);
                Assert.IsTrue(viewport.Bottom <= cancel.Top);

                panel.ConfigureSpecificEditing(false, false);
                Assert.AreEqual(1, body.Height);
                Assert.IsFalse(cancel.Enabled);
                panel.ConfigureSpecificEditing(true, false);
                Assert.AreEqual(rectangle.Height, body.Height);
                Assert.IsTrue(cancel.Enabled);
            }
        }

        /// <summary>实际工程连续属性区保留原编辑器、滚动顺序与草稿身份。</summary>
        [TestMethod]
        public void Editor_StackedPropertiesPreserveOriginalEditorsAndDraft()
        {
            using (var form = new ProjectEditorForm(message => false))
            {
                form.Show();
                var panel = Field<ObjectPropertiesPanel>(form, "propertiesPanel");
                var objects = Field<ObjectListCoordinator>(form, "_objects");
                var collection = Field<ObjectCollection>(form, "_collection");
                Assert.IsTrue(panel.UsesStackedOfflineLayout);
                var viewport = Field<Panel>(panel, "_stackViewport");
                var body = Field<TableLayoutPanel>(panel, "_stackBody");
                var position = Field<Panel>(panel, "_stackPosition");
                var transform = Field<Panel>(panel, "_stackTransform");
                var specific = Field<Panel>(panel, "_stackSpecific");
                var basic = Field<Panel>(panel, "_stackBasic");
                var scroll = Field<FlatScrollHost>(panel, "_stackScrollHost");
                Assert.IsFalse(viewport.Visible);
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Text));
                // 1、实际对象原编辑器连续排列，不再依赖页签互斥显示。
                body.PerformLayout();
                Assert.IsTrue(viewport.Visible);
                Assert.IsFalse(Field<PageTabControl>(panel, "_tabControl").Visible);
                Assert.IsTrue(position.Visible && transform.Visible && specific.Visible && basic.Visible);
                Assert.IsTrue(position.Bottom <= transform.Top && transform.Bottom <= specific.Top &&
                    specific.Bottom <= basic.Top);
                Assert.AreSame(panel.PositionPanel, Field<PositionAndDimensionsControl>(panel, "_position"));
                Assert.AreSame(Field<Panel>(panel, "_specificBody"), panel.TextPanel.Parent);
                Assert.IsTrue(panel.TextPanel.Visible);
                Assert.AreEqual("文字属性", Field<Label>(panel, "_stackSpecificTitle").Text);
                Assert.AreSame(viewport, scroll.Parent);
                // 文字当前只支持移动；入口能力与统一几何变换契约一致。
                Assert.IsTrue(Field<SecondaryButton>(panel,"_stackMove").Enabled);
                foreach(string commandName in new[]{"_stackRotate","_stackScale","_stackMirror","_stackSkew"})
                    Assert.IsFalse(Field<SecondaryButton>(panel,commandName).Enabled,commandName);
                // 2、定位其他分区不隐式提交或丢弃输入。
                var name = Field<TextBox>(panel, "_nameBox");
                var revision = collection.Revision;
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Basic));
                name.Text += " 待应用";
                Assert.IsTrue(form.HasPendingEdits);
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Specific));
                Assert.IsTrue(form.HasPendingEdits);
                Assert.AreEqual(revision, collection.Revision);
                Assert.IsTrue(objects.TrySelect(null, true));
                Assert.IsFalse(viewport.Visible);
                Assert.IsFalse(form.HasPendingEdits);
            }
        }

        /// <summary>工程侧栏紧凑排版保留原有输入、九宫格、操作行及独立属性栏默认布局。</summary>
        [TestMethod]
        public void Editor_CompactBasicAndPositionPreserveInputs()
        {
            using(var standard=new ObjectPropertiesPanel())
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var panel=Field<ObjectPropertiesPanel>(form,"propertiesPanel");
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                var body=Field<TableLayoutPanel>(panel,"_basicBody");
                var normal=Field<TableLayoutPanel>(standard,"_basicBody");
                var label=Field<Label>(panel,"_nameLabel");
                var name=Field<TextBox>(panel,"_nameBox");
                Assert.AreEqual(3,normal.RowCount);
                Assert.AreEqual(2,body.RowCount);
                Assert.AreEqual(body.GetRow(label),body.GetRow(name));
                Assert.AreEqual(1,body.GetColumn(name));
                var position=panel.PositionPanel;
                Assert.IsTrue(position.Height<standard.PositionPanel.Height);
                var table=Field<TableLayoutPanel>(position,"_table");
                var actions=Field<Panel>(position,"_actions");
                var anchor=Field<Control>(position,"_anchor");
                var side=Field<Panel>(position,"_side");
                var caption=Field<Label>(position,"_anchorCaption");
                position.PerformLayout();
                table.PerformLayout();
                Assert.IsTrue(actions.Bottom<=table.ClientSize.Height);
                Assert.IsTrue(caption.Bottom<=side.ClientSize.Height);
                Assert.AreEqual(Field<Control>(standard.PositionPanel,"_anchor").Size,anchor.Size);
                long revision=collection.Revision;
                name.Text+=" 草稿";
                Assert.IsTrue(form.HasPendingEdits);
                position.UseCompactLayout(); // 重复启用不改变输入或布局。
                Assert.IsTrue(name.Text.EndsWith(" 草稿"));
                Assert.AreEqual(revision,collection.Revision);
                Assert.IsTrue(objects.TrySelect(null,true));
                Assert.IsFalse(form.HasPendingEdits);
            }
        }

        /// <summary>基础图元紧凑模式保留输入实例，圆和椭圆切换同步测量专属区。</summary>
        [TestMethod]
        public void Editor_CompactPrimitiveEditorsPreserveControlsAndMeasure()
        {
            using(var standard=new ObjectPropertiesPanel())
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var panel=Field<ObjectPropertiesPanel>(form,"propertiesPanel");
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                var body=Field<Panel>(panel,"_specificBody");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                Assert.IsTrue(panel.RectangleCornersPanel.Height<standard.RectangleCornersPanel.Height);
                Assert.AreEqual(panel.RectangleCornersPanel.Height,body.Height);
                var preview=Field<Control>(panel.RectangleCornersPanel,"preview");
                Assert.AreEqual(Field<Control>(standard.RectangleCornersPanel,"preview").Size,preview.Size);
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Circle));
                var arc=panel.ArcPanel;
                var start=Field<TextBox>(arc,"_start");
                var rotation=Field<TextBox>(arc,"_rotation");
                var layout=Field<TableLayoutPanel>(arc,"_layout");
                int circleHeight=arc.Height;
                Assert.AreEqual(0f,layout.RowStyles[0].Height);
                Assert.AreEqual(0f,layout.RowStyles[2].Height);
                Assert.AreEqual(circleHeight,body.Height);
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Ellipse));
                Assert.AreSame(arc,panel.ArcPanel);
                Assert.AreSame(start,Field<TextBox>(arc,"_start"));
                Assert.AreSame(rotation,Field<TextBox>(arc,"_rotation"));
                Assert.IsTrue(arc.Height>circleHeight);
                Assert.AreEqual(arc.Height,body.Height);
                Assert.AreEqual(30f,layout.RowStyles[0].Height);
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Line));
                var primitive=panel.PrimitiveDetailsPanel;
                Assert.IsTrue(primitive.Height<standard.PrimitiveDetailsPanel.Height);
                Assert.AreEqual(primitive.Height,body.Height);
                var grid=Field<DataGridView>(primitive,"_grid");
                Assert.AreEqual(ScrollBars.Both,grid.ScrollBars);
                long revision=collection.Revision;
                primitive.UseCompactLayout();
                Assert.AreSame(grid,Field<DataGridView>(primitive,"_grid"));
                Assert.AreEqual(revision,collection.Revision);
            }
        }

        /// <summary>文字、条码和图片使用原编辑器实例及紧凑布局，保留内容和资源操作。</summary>
        [TestMethod]
        public void Editor_CompactContentEditorsPreserveInputsAndTabs()
        {
            using(var standard=new ObjectPropertiesPanel())
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var panel=Field<ObjectPropertiesPanel>(form,"propertiesPanel");
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                var body=Field<Panel>(panel,"_specificBody");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Text));
                var text=panel.TextPanel;
                Assert.IsTrue(text.Height<standard.TextPanel.Height);
                Assert.AreEqual(text.Height,body.Height);
                var content=Field<TextBox>(text,"_content");
                var font=Field<TableLayoutPanel>(text,"_fontLayout");
                Assert.AreEqual(30F,font.RowStyles[0].Height);
                Assert.AreEqual(Field<TableLayoutPanel>(standard.TextPanel,"_contentLayout").RowStyles[1].Height,
                    Field<TableLayoutPanel>(text,"_contentLayout").RowStyles[1].Height);
                long revision=collection.Revision;
                content.Text+=" 草稿";
                Assert.IsTrue(form.HasPendingEdits);
                text.UseCompactLayout();
                Assert.AreSame(content,Field<TextBox>(text,"_content"));
                Assert.IsTrue(content.Text.EndsWith(" 草稿"));
                Assert.AreEqual(revision,collection.Revision);
                Assert.IsTrue(objects.TrySelect(null,true));
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Barcode));
                var barcode=panel.BarcodePanel;
                Assert.IsTrue(barcode.Height<standard.BarcodePanel.Height);
                Assert.AreEqual(barcode.Height,body.Height);
                var encoding=Field<TableLayoutPanel>(barcode,"_encodingLayout");
                var symbology=Field<ComboBox>(barcode,"_symbology");
                symbology.SelectedItem=BarcodeSymbology.QrCode;
                Assert.AreEqual(30F,encoding.RowStyles[3].Height);
                Assert.AreEqual(0F,encoding.RowStyles[1].Height);
                Assert.IsTrue(objects.TrySelect(null,true));
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Image));
                var image=panel.ImagePanel;
                Assert.IsTrue(image.Height<standard.ImagePanel.Height);
                Assert.AreEqual(image.Height,body.Height);
                var resource=Field<TableLayoutPanel>(image,"_resourceLayout");
                var select=Field<Button>(image,"_select");
                var clear=Field<Button>(image,"_clear");
                Assert.AreEqual(resource.GetRow(select),resource.GetRow(clear));
                Assert.AreEqual(1,resource.GetColumn(clear));
                Assert.AreEqual(0F,resource.RowStyles[3].Height);
                Assert.AreEqual(160F,resource.RowStyles[1].Height);
                Assert.IsFalse(image.HasAssetDraft);
                revision=collection.Revision;
                image.UseCompactLayout();
                Assert.AreSame(select,Field<Button>(image,"_select"));
                Assert.AreEqual(revision,collection.Revision);
            }
        }

        /// <summary>连续分组折叠缩短滚动内容，保留草稿、独立取消及原输入实例。</summary>
        [TestMethod]
        public void Editor_StackedGroupsCollapseWithoutCommittingDraft()
        {
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var panel=Field<ObjectPropertiesPanel>(form,"propertiesPanel");
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Text));
                var position=Field<SectionPanel>(panel,"_positionSection");
                var transform=Field<SectionPanel>(panel,"_transformSection");
                var specific=Field<SectionPanel>(panel,"_specificSection");
                var body=Field<TableLayoutPanel>(panel,"_stackBody");
                var content=Field<TextBox>(panel.TextPanel,"_content");
                var cancel=Field<Button>(panel,"_specificCancel");
                string before=content.Text;
                long revision=collection.Revision;
                int expanded=body.Height;
                content.Text+=" 草稿";
                Assert.IsTrue(form.HasPendingEdits);
                // 折叠三组不提交、不替换控件，专属取消仍在外层操作区。
                position.Collapsed=true;
                transform.Collapsed=true;
                specific.Collapsed=true;
                Assert.IsTrue(body.Height<expanded);
                Assert.IsFalse(specific.ContentPanel.Visible);
                Assert.IsTrue(cancel.Visible);
                Assert.IsTrue(form.HasPendingEdits);
                Assert.AreEqual(revision,collection.Revision);
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Specific));
                Assert.IsFalse(specific.Collapsed);
                Assert.AreSame(content,Field<TextBox>(panel.TextPanel,"_content"));
                Assert.IsTrue(content.Text.EndsWith(" 草稿"));
                specific.Collapsed=true;
                cancel.PerformClick();
                Assert.AreEqual(before,content.Text);
                Assert.IsFalse(form.HasPendingEdits);
                Assert.AreEqual(revision,collection.Revision);
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.PositionAndSize));
                Assert.IsFalse(position.Collapsed);
                Assert.IsTrue(objects.TrySelect(null,true));
                Assert.IsFalse(position.Collapsed||transform.Collapsed||specific.Collapsed);
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                Assert.IsTrue(specific.ContentPanel.Visible);
            }
        }

        /// <summary>窄侧栏由外层横向滚动保护原输入，折叠后范围收缩，标题统一且不修改数据。</summary>
        [TestMethod]
        public void Editor_StackedResponsiveWidthAndTheme()
        {
            using(var host=new Form{ClientSize=new Size(300,440)})
            using(var panel=new ObjectPropertiesPanel{Dock=DockStyle.Fill})
            {
                host.Controls.Add(panel);
                panel.UseStackedOfflineLayout();
                panel.ConfigureOfflineBasicEditing(true);
                panel.Profile=ObjectPropertyProfiles.ForOffline(new TextObject());
                panel.ConfigureSpecificEditing(false,false,false,true);
                host.Show();
                host.PerformLayout();
                var scroll=Field<FlatScrollHost>(panel,"_stackScrollHost");
                var horizontal=Field<HorizontalScrollBar>(scroll,"_horizontal");
                var body=Field<TableLayoutPanel>(panel,"_stackBody");
                var position=Field<SectionPanel>(panel,"_positionSection");
                var transform=Field<SectionPanel>(panel,"_transformSection");
                var specific=Field<SectionPanel>(panel,"_specificSection");
                var basic=Field<SectionPanel>(panel,"_basicCard");
                scroll.UpdateScroll();
                Assert.IsTrue(body.MinimumSize.Width>=420);
                Assert.IsTrue(horizontal.Visible&&horizontal.MaximumValue>0);
                Assert.IsTrue(panel.TextPanel.Width>=420);
                foreach(var section in new[]{position,transform,specific,basic})
                {
                    Assert.AreEqual(FireflyTheme.GridHeaderBack,section.HeaderBackColor);
                    Assert.AreEqual(FireflyTheme.ContentBack,section.ContentBackColor);
                    Assert.AreEqual(FireflyTheme.Border,section.BorderColor);
                    Assert.AreEqual(FireflyTheme.SectionTitleFont,section.TitleFont);
                    section.Collapsed=true;
                }
                scroll.UpdateScroll();
                Assert.AreEqual(200,body.MinimumSize.Width);
                Assert.IsFalse(horizontal.Visible);
                Assert.AreEqual(0,horizontal.Value);
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Specific));
                scroll.UpdateScroll();
                Assert.IsTrue(horizontal.Visible);
                Assert.IsTrue(panel.TextPanel.Width>=420);
                // 展开空间充足时清空横向偏移，不替换原编辑器。
                var content=Field<TextBox>(panel.TextPanel,"_content");
                horizontal.Value=horizontal.MaximumValue;
                host.ClientSize=new Size(680,680);
                host.PerformLayout();
                scroll.UpdateScroll();
                Assert.IsFalse(horizontal.Visible);
                Assert.AreEqual(0,horizontal.Value);
                Assert.AreSame(content,Field<TextBox>(panel.TextPanel,"_content"));
            }
        }

        /// <summary>原生长页在可滚动方向优先保留滚轮；到边界后交回公共宿主。</summary>
        [TestMethod]
        public void Editor_NativeScrollPageKeepsWheelUntilBoundary()
        {
            using(var host=new Form{ClientSize=new Size(320,240)})
            using(var page=new Panel{Dock=DockStyle.Fill,AutoScroll=true,AutoScrollMinSize=new Size(1,900)})
            {
                host.Controls.Add(page);
                host.Show();
                page.PerformLayout();
                var check=typeof(FlatScrollHost).GetMethod("CanKeepNativeWheel",
                    BindingFlags.Static|BindingFlags.NonPublic);
                Func<int,bool> keeps=delta=>(bool)check.Invoke(null,new object[]{page,delta});
                Assert.IsTrue(page.VerticalScroll.Visible);
                Assert.IsFalse(keeps(120));
                Assert.IsTrue(keeps(-120));
                page.AutoScrollPosition=new Point(0,200);
                Assert.IsTrue(keeps(120));
                Assert.IsTrue(keeps(-120));
                page.AutoScrollPosition=new Point(0,900);
                Assert.IsTrue(keeps(120));
                Assert.IsFalse(keeps(-120));
            }
        }

        /// <summary>实际画布将视图和编辑命令分区；窄宽度下保留画布、按钮及原提示实例。</summary>
        [TestMethod]
        public void Editor_CanvasViewToolbarSeparatesCommandsAndWraps()
        {
            using(var host=new Form{ClientSize=new Size(720,520)})
            using(var canvas=new DrawingCanvasControl{Dock=DockStyle.Fill})
            {
                host.Controls.Add(canvas);
                host.Show();
                var layout=Field<TableLayoutPanel>(canvas,"_layout");
                var view=Field<ResponsiveToolPanel>(canvas,"_viewTools");
                var edit=Field<ResponsiveToolPanel>(canvas,"_tools");
                var surface=Field<Control>(canvas,"_surface");
                var display=Field<ResponsiveToolPanel>(canvas,"_displayTools");
                var hint=Field<Label>(canvas,"_hint");
                // 1、只迁移原控件，不重建操作，不改变屏幕显示值及编辑事件。
                Assert.AreEqual(0,layout.GetRow(view));
                Assert.AreEqual(3,layout.GetRow(edit));
                Assert.AreEqual(4,layout.GetRow(Field<TableLayoutPanel>(canvas,"_footer")));
                Assert.AreEqual(6,view.Controls.Count);
                Assert.AreEqual(4,edit.Controls.Count);
                foreach(string name in new[]{"_panView","_zoomIn","_zoomOut","_fit","_reset"})
                {
                    var button=Field<SecondaryButton>(canvas,name);
                    Assert.AreSame(view,button.Parent);
                    Assert.AreEqual(button.Text,view.GetToolHint(button));
                    Assert.IsFalse(button.ShowIconText);
                }
                Assert.AreSame(view,display.Parent);
                Assert.AreSame(edit,Field<PrimaryButton>(canvas,"_applyGesture").Parent);
                Assert.AreEqual(FireflyTheme.ContentBack,view.BackColor);
                // 2、直接切换宿主尺寸，让原生布局换行；历史显隐不影响顶部工具可用性。
                int wideHeight=view.Height;
                canvas.ShowHistoryTools=false;
                host.ClientSize=new Size(250,520);
                host.PerformLayout();
                layout.PerformLayout();
                view.PerformLayout();
                edit.PerformLayout();
                Assert.IsTrue(view.Height>=wideHeight);
                Assert.IsTrue(view.Bottom<=hint.Top);
                Assert.IsTrue(surface.Height>0);
                Assert.IsFalse(Field<SecondaryButton>(canvas,"_undoButton").Visible);
                foreach(Control child in view.Controls)
                    Assert.IsTrue(view.ClientRectangle.Contains(child.Bounds),child.Name);
                Assert.AreSame(view,Field<ResponsiveToolPanel>(canvas,"_viewTools"));
                Assert.AreSame(hint,Field<Label>(canvas,"_hint"));
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
            }
        }

        /// <summary>独立平移及中键平移只改变屏幕中心；保留原选择、绘制工具和对象版本。</summary>
        [TestMethod]
        public void Editor_CanvasPanModePreservesSelectionAndDraft()
        {
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                var id=objects.SelectedId;
                var view=Field<CanvasViewport>(canvas,"_view");
                var pan=Field<SecondaryButton>(canvas,"_panView");
                var gesture=Field<CanvasEditGesture>(canvas,"_gesture");
                var surface=Field<Control>(canvas,"_surface");
                // WinForms 基类存在同名鼠标事件方法；只调用本控件实际注册的处理器。
                Action<string,MouseEventArgs> mouse=(method,args)=>typeof(DrawingCanvasControl)
                    .GetMethod(method,BindingFlags.Instance|BindingFlags.NonPublic|BindingFlags.DeclaredOnly)
                    .Invoke(canvas,new object[]{surface,args});
                long revision=collection.Revision;
                Invoke(canvas,"SelectDrawingTool",CanvasEditTool.Line);
                view.Set(0,0,5);
                pan.PerformClick();
                Assert.IsTrue(canvas.IsPanMode&&pan.SelectedAppearance);
                mouse("OnMouseDown",new MouseEventArgs(MouseButtons.Left,1,20,20,0));
                mouse("OnMouseMove",new MouseEventArgs(MouseButtons.Left,0,70,45,0));
                mouse("OnMouseUp",new MouseEventArgs(MouseButtons.Left,1,70,45,0));
                Assert.AreEqual(-10d,view.CenterX,1e-9);
                Assert.AreEqual(5d,view.CenterY,1e-9);
                Assert.IsFalse(surface.Capture);
                Assert.AreEqual(CanvasEditTool.Line,canvas.ActiveDrawingTool);
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
                Assert.AreEqual(id,objects.SelectedId);
                pan.PerformClick();
                Assert.IsFalse(canvas.IsPanMode);
                mouse("OnMouseDown",new MouseEventArgs(MouseButtons.Middle,1,30,30,0));
                mouse("OnMouseMove",new MouseEventArgs(MouseButtons.Middle,0,40,20,0));
                mouse("OnMouseUp",new MouseEventArgs(MouseButtons.Middle,1,40,20,0));
                Assert.AreEqual(-12d,view.CenterX,1e-9);
                Assert.AreEqual(3d,view.CenterY,1e-9);
                // 待确认草稿期间平移按钮与其他视图入口均不得改变原视图。
                gesture.Begin(CanvasEditTool.Line,revision,null,new PlanarPoint(0,0));
                Assert.IsTrue(gesture.Finish(new PlanarPoint(2,2)));
                var pending=gesture.Pending;
                pan.PerformClick();
                Assert.IsFalse(canvas.IsPanMode);
                Assert.AreSame(pending,gesture.Pending);
                Assert.AreEqual(-12d,view.CenterX,1e-9);
                canvas.DiscardCanvasEdit();
                Assert.AreEqual(revision,collection.Revision);
                Assert.AreEqual(id,objects.SelectedId);
            }
        }

        /// <summary>极窄视口仍保留有效适配范围；缩放上限和下限不累积中心漂移。</summary>
        [TestMethod]
        public void Editor_CanvasViewportNarrowFitAndZoomLimits()
        {
            var view=new CanvasViewport();
            view.Fit(-20,-10,20,10,new Size(60,40));
            Assert.AreEqual(0.75d,view.Scale,1e-9);
            var point=new PointF(19,12);
            var size=new Size(600,400);
            foreach(double limit in new[]{CanvasViewport.MinimumScale,CanvasViewport.MaximumScale})
            {
                view.Set(1.25,-2.5,limit);
                for(int i=0;i<20;i++)view.Zoom(limit==CanvasViewport.MinimumScale?0.8:1.25,point,size);
                Assert.AreEqual(limit,view.Scale);
                Assert.AreEqual(1.25d,view.CenterX);
                Assert.AreEqual(-2.5d,view.CenterY);
            }
        }

        /// <summary>主次网格独立于坐标轴，辅助间距有界；文字边界拒绝重叠和裁切。</summary>
        [TestMethod]
        public void Editor_CanvasGridLevelsAndLabelBounds()
        {
            using(var canvas=new DrawingCanvasControl())
            using(var bitmap=new Bitmap(360,280))
            using(var graphics=Graphics.FromImage(bitmap))
            using(var brush=new SolidBrush(Color.White))
            {
                var view=Field<CanvasViewport>(canvas,"_view");
                var draw=typeof(DrawingCanvasControl).GetMethod("DrawGrid",BindingFlags.Instance|BindingFlags.NonPublic);
                view.Set(0,0,5);
                Assert.AreEqual(20d,view.GridStep());
                Assert.AreEqual(4d,view.MinorGridStep());
                foreach(bool enabled in new[]{false,true})
                {
                    canvas.SetDisplaySettings(enabled,false);
                    graphics.Clear(Color.Black);
                    draw.Invoke(canvas,new object[]{graphics,bitmap.Size});
                    bool major=false,minor=false;
                    for(int y=0;y<bitmap.Height;y++)
                    for(int x=0;x<bitmap.Width;x++)
                    {
                        int pixel=bitmap.GetPixel(x,y).ToArgb();
                        major|=pixel==Color.FromArgb(53,68,87).ToArgb();
                        minor|=pixel==Color.FromArgb(42,54,70).ToArgb();
                    }
                    Assert.AreEqual(enabled,major);
                    Assert.AreEqual(enabled,minor);
                }
                foreach(double scale in new[]{CanvasViewport.MinimumScale,0.1,1,5,CanvasViewport.MaximumScale})
                {
                    view.Set(0,0,scale);
                    Assert.IsTrue(view.GridStep()*scale>=65-1e-8);
                    Assert.IsTrue(view.MinorGridStep()==0||view.MinorGridStep()*scale>=12-1e-8);
                }
                var label=typeof(DrawingCanvasControl).GetMethod("TryDrawGridLabel",BindingFlags.Instance|BindingFlags.NonPublic);
                var occupied=new System.Collections.Generic.List<RectangleF>();
                Func<string,PointF,bool> add=(text,point)=>(bool)label.Invoke(canvas,
                    new object[]{graphics,bitmap.Size,text,brush,point,occupied});
                Assert.IsTrue(add("123456.789",new PointF(10,10)));
                Assert.IsFalse(add("0",new PointF(12,10)));
                Assert.IsFalse(add("123456.789",new PointF(355,270)));
                Assert.IsTrue(add("X",new PointF(10,80)));
                Assert.AreEqual(2,occupied.Count);
            }
        }

        /// <summary>鼠标坐标仅为离线显示，离开客户区或视图复位时清除，不改变原稿。</summary>
        [TestMethod]
        public void Editor_CanvasPointerCoordinatesClearOutsideView()
        {
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                var collection=Field<ObjectCollection>(form,"_collection");
                var surface=Field<Control>(canvas,"_surface");
                var position=Field<Label>(canvas,"_position");
                var view=Field<CanvasViewport>(canvas,"_view");
                long revision=collection.Revision;
                view.Set(0,0,5);
                var center=new Point(surface.ClientSize.Width/2,surface.ClientSize.Height/2);
                Invoke(canvas,"UpdatePointerCoordinates",center);
                Assert.IsTrue(position.Text.StartsWith("X: ")&&position.Text.EndsWith(" mm"));
                Assert.IsFalse(position.Text.Contains("—"));
                Assert.AreEqual(position.Text,position.AccessibleDescription);
                Invoke(canvas,"UpdatePointerCoordinates",new Point(-1,0));
                Assert.AreEqual("X: —   Y: — mm",position.Text);
                Invoke(canvas,"UpdatePointerCoordinates",center);
                Invoke(canvas,"ResetView");
                Assert.AreEqual("X: —   Y: — mm",position.Text);
                Assert.AreEqual(revision,collection.Revision);
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
            }
        }

        /// <summary>真实画布底部状态跟随新建草稿及快捷键；非法候选不触发提交事件。</summary>
        [TestMethod]
        public void Editor_CanvasEditStatusAndKeyboardGuard()
        {
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                var surface=Field<Control>(canvas,"_surface");
                var gesture=Field<CanvasEditGesture>(canvas,"_gesture");
                var status=Field<Label>(canvas,"_editStatus");
                var apply=Field<Button>(canvas,"_applyGesture");
                var cancel=Field<Button>(canvas,"_cancelGesture");
                var footer=Field<TableLayoutPanel>(canvas,"_footer");
                Action<Keys> key=code=>
                {
                    var args=new KeyEventArgs(code);
                    Invoke(canvas,"OnCanvasKeyDown",surface,args);
                    Assert.IsTrue(args.Handled&&args.SuppressKeyPress);
                };
                Assert.IsTrue(status.Text.Contains("空闲")&&status.Text.Contains("未选中对象"));
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                Assert.IsTrue(status.Text.Contains("矩形")&&status.Text.Contains("对象 1"));
                Assert.AreEqual(2,footer.GetColumnSpan(status));
                Assert.AreEqual(status.Text,status.AccessibleDescription);
                long revision=collection.Revision;
                // 1、零高度矩形虽有非零拖动位移，但不是合法新建候选。
                gesture.Begin(CanvasEditTool.Rectangle,revision,null,new PlanarPoint(0,0));
                Assert.IsTrue(gesture.Finish(new PlanarPoint(10,0)));
                Assert.IsFalse((bool)typeof(DrawingCanvasControl).GetMethod("RefreshPendingConfirmation",
                    BindingFlags.Instance|BindingFlags.NonPublic).Invoke(canvas,null));
                Assert.IsFalse(apply.Enabled);
                Assert.IsTrue(cancel.Enabled);
                Assert.IsTrue(status.Text.Contains("无效草稿"));
                int submitted=0;
                canvas.EditRequested+=(sender,args)=>submitted++;
                key(Keys.Enter);
                Assert.AreEqual(0,submitted);
                Assert.AreEqual(revision,collection.Revision);
                key(Keys.Escape);
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
                Assert.IsFalse(apply.Enabled||cancel.Enabled);
                Assert.IsTrue(status.Text.Contains("空闲"));
                // 2、合法新建与 Enter 共用正式提交路径；一次成功产生一次集合修订。
                gesture.Begin(CanvasEditTool.Point,revision,null,new PlanarPoint(2,3));
                Assert.IsTrue(gesture.Finish(new PlanarPoint(2,3)));
                Invoke(canvas,"RefreshPendingConfirmation");
                Assert.IsTrue(apply.Enabled&&cancel.Enabled);
                Assert.IsTrue(status.Text.Contains("待确认"));
                key(Keys.Enter);
                Assert.AreEqual(1,submitted);
                Assert.AreEqual(revision+1,collection.Revision);
                Assert.IsTrue(status.Text.Contains("点")&&status.Text.Contains("对象 2"));
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
                key(Keys.Control|Keys.Z);
                Assert.AreEqual(1,collection.Count);
                key(Keys.Control|Keys.Y);
                Assert.AreEqual(2,collection.Count);
                Assert.IsTrue(objects.TrySelect(null));
                Assert.IsTrue(status.Text.Contains("未选中对象"));
                Assert.AreEqual(status.Text,status.AccessibleDescription);
            }
        }

        /// <summary>画布草稿与列表、属性提交互斥；拒绝时保留身份、版本、原稿和输入。</summary>
        [TestMethod]
        public void Editor_CanvasListAndPropertiesMutualDraftGuard()
        {
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                var list=Field<ObjectListControl>(form,"objectList");
                var panel=Field<ObjectPropertiesPanel>(form,"propertiesPanel");
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Point));
                var first=objects.SelectedId.Value;
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                var selected=objects.SelectedId.Value;
                Assert.IsTrue(collection.TryGetVersion(selected,out var version));
                long revision=collection.Revision;
                string original=panel.ObjectName;
                var gesture=Field<CanvasEditGesture>(canvas,"_gesture");
                gesture.Begin(CanvasEditTool.Point,revision,null,new PlanarPoint(2,3));
                Assert.IsTrue(gesture.Finish(new PlanarPoint(2,3)));
                Invoke(canvas,"RefreshPendingConfirmation");
                var pending=gesture.Pending;
                // 1、列表和历史入口均不能以刷新正式场景的方式放弃画布草稿。
                Assert.IsFalse(objects.TrySelect(first));
                Assert.IsFalse(objects.TrySelect(null,true));
                Assert.IsFalse(objects.TryAdd(GeometryObjectType.Circle));
                Assert.IsFalse(objects.TryDuplicate());
                Assert.IsFalse(objects.TryMove(0));
                Assert.IsFalse(objects.TryToggleVisibility());
                Assert.IsFalse(objects.TryRemove(version,true));
                Assert.IsFalse(objects.TryUndo());
                Assert.IsFalse(objects.TryRefresh());
                Assert.IsFalse(objects.CanUseGeometricTransform(TransformKind.Move));
                Assert.AreEqual(selected,list.SelectedId.Value);
                Assert.AreEqual(selected,canvas.SelectedId.Value);
                Assert.AreEqual(selected,objects.Properties.ObjectId.Value);
                Assert.AreSame(pending,gesture.Pending);
                Assert.AreEqual(revision,collection.Revision);
                // 2、双草稿不能互相覆盖；属性可单独取消，再确认原画布草稿。
                panel.ObjectName="未确认名称";
                Invoke(objects.Properties,"OnBasicApply",null,EventArgs.Empty);
                Assert.AreEqual("未确认名称",panel.ObjectName);
                Assert.IsTrue(objects.Properties.HasPendingEdits);
                Assert.AreEqual(original,list.GetRows().Single(x=>x.Id==selected).Name);
                Invoke(canvas,"ApplyGesture");
                Assert.AreSame(pending,gesture.Pending);
                Assert.AreEqual(revision,collection.Revision);
                Assert.IsTrue(collection.IsCurrent(version));
                Invoke(objects.Properties,"OnBasicCancel",null,EventArgs.Empty);
                Assert.IsFalse(objects.Properties.HasPendingEdits);
                Assert.AreEqual(original,panel.ObjectName);
                Invoke(canvas,"ApplyGesture");
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
                Assert.AreEqual(revision+1,collection.Revision);
                Assert.AreEqual(3,collection.Count);
                Assert.AreEqual(objects.SelectedId,canvas.SelectedId);
                Assert.AreEqual(objects.SelectedId,list.SelectedId);
                Assert.AreEqual(objects.SelectedId,objects.Properties.ObjectId);
            }
        }

        /// <summary>隐藏、删除与历史恢复后，三方使用当前正式身份及修订号，不保留旧选中提示。</summary>
        [TestMethod]
        public void Editor_CanvasListSelectionVisibilityAndHistory()
        {
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                var list=Field<ObjectListControl>(form,"objectList");
                var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                var status=Field<Label>(canvas,"_editStatus");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                var a=objects.SelectedId.Value;
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Circle));
                var b=objects.SelectedId.Value;
                Action<Guid?> same=id=>
                {
                    Assert.AreEqual(id,objects.SelectedId);
                    Assert.AreEqual(id,list.SelectedId);
                    Assert.AreEqual(id,canvas.SelectedId);
                    Assert.AreEqual(id,objects.Properties.ObjectId);
                    Assert.AreEqual(collection.Revision,canvas.SceneRevision.Value);
                };
                // 1、从画布发起选择，再从列表协调入口切回；两处共享同一属性会话。
                Invoke(canvas,"RequestSelection",(Guid?)a);
                same(a);
                Assert.IsTrue(objects.TrySelect(b));
                same(b);
                Assert.IsTrue(objects.TryToggleVisibility());
                same(b);
                Assert.IsTrue(status.Text.Contains("（隐藏）"));
                Assert.IsFalse(objects.CanUseGeometricTransform(TransformKind.Move));
                Assert.IsTrue(objects.TryUndo());
                same(b);
                Assert.IsFalse(status.Text.Contains("（隐藏）"));
                Assert.IsTrue(collection.TryGetVersion(b,out var version));
                // 2、删除清空选择；撤销恢复原身份但重新分配版本，重做再次清空。
                Assert.IsTrue(objects.TryRemove(version,true));
                same(null);
                Assert.IsTrue(status.Text.Contains("未选中对象"));
                Assert.IsTrue(objects.TryUndo());
                same(b);
                Assert.IsFalse(collection.IsCurrent(version));
                Assert.IsTrue(objects.TryRedo());
                same(null);
                Assert.AreEqual(1,collection.Count);
                Assert.IsTrue(status.Text.Contains("对象 1"));
            }
        }

        /// <summary>二维画布、公共按钮及独立预览共享主题；草稿状态颜色不替代文字。</summary>
        [TestMethod]
        public void Editor_CanvasAndPreviewShareTheme()
        {
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                var status=Field<Label>(canvas,"_editStatus");
                Assert.AreEqual(FireflyTheme.Text,status.ForeColor);
                Assert.AreEqual(FireflyTheme.ReferenceCanvasBack,Field<Control>(canvas,"_surface").BackColor);
                foreach(string field in new[]{"_viewTools","_drawingRail","_tools"})
                {
                    var tools=Field<ResponsiveToolPanel>(canvas,field);
                    Assert.AreEqual(FireflyTheme.ContentBack,tools.BackColor);
                    Assert.IsTrue(tools.CompactIcons);
                }
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                var item=collection.GetSnapshot().Single();
                Assert.IsTrue(collection.TryGetVersion(item.Id,out var version));
                long revision=collection.Revision;
                var type=typeof(ProjectEditorForm).GetNestedType("ReferenceTransformDialog",BindingFlags.NonPublic);
                using(var dialog=(Form)Activator.CreateInstance(type,
                    new object[]{ObjectPlacementAdapter.Read(item),TransformKind.Move,revision,version,objects,false}))
                {
                    Assert.AreEqual(FireflyTheme.ReferenceCanvasBack,Field<Panel>(dialog,"_preview").BackColor);
                    Assert.AreEqual(FireflyTheme.UiFont,Field<Label>(dialog,"_status").Font);
                }
                // 使用原候选校验切换状态；禁止通过显示颜色改变原稿。
                var gesture=Field<CanvasEditGesture>(canvas,"_gesture");
                gesture.Begin(CanvasEditTool.Rectangle,revision,null,new PlanarPoint(0,0));
                Assert.IsTrue(gesture.Finish(new PlanarPoint(10,0)));
                Invoke(canvas,"RefreshPendingConfirmation");
                Assert.AreEqual(FireflyTheme.InputInvalidText,status.ForeColor);
                Assert.IsTrue(status.Text.Contains("无效草稿"));
                canvas.DiscardCanvasEdit();
                gesture.Begin(CanvasEditTool.Line,revision,null,new PlanarPoint(0,0));
                Assert.IsTrue(gesture.Finish(new PlanarPoint(10,10)));
                Invoke(canvas,"RefreshPendingConfirmation");
                Assert.AreEqual(FireflyTheme.ReferenceHintText,status.ForeColor);
                Assert.IsTrue(status.Text.Contains("待确认"));
                canvas.DiscardCanvasEdit();
                Assert.AreEqual(FireflyTheme.Text,status.ForeColor);
                Assert.AreEqual(revision,collection.Revision);
            }
        }

        /// <summary>对实际二维编辑容器执行宽度压力矩阵，检查三栏、画布工具及滚动保护，不修改对象。</summary>
        [TestMethod]
        public void Editor_ResponsiveMatrixKeepsCanvasAndDraft()
        {
            using(var session=FireflyLite.Model.Project.ProjectSession.CreateNew("响应矩阵"))
            using(var form=new ProjectEditorForm(session,message=>false))
            {
                form.Show();
                var root=Field<TableLayoutPanel>(form,"rootLayout");
                var editor=Field<TableLayoutPanel>(form,"editorLayout");
                var left=Field<SectionPanel>(form,"_objectSection");
                var center=Field<SectionPanel>(form,"_canvasSection");
                var right=Field<SectionPanel>(form,"_propertySection");
                var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                var panel=Field<ObjectPropertiesPanel>(form,"propertiesPanel");
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                var surface=Field<Control>(canvas,"_surface");
                var layout=Field<TableLayoutPanel>(canvas,"_layout");
                var view=Field<ResponsiveToolPanel>(canvas,"_viewTools");
                var edit=Field<ResponsiveToolPanel>(canvas,"_tools");
                var footer=Field<TableLayoutPanel>(canvas,"_footer");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Text));
                var selected=objects.SelectedId;
                long revision=collection.Revision;
                var original=session.Current;
                var content=Field<TextBox>(panel.TextPanel,"_content");
                content.Text+=" 响应布局草稿";
                string draft=content.Text;
                Assert.IsTrue(objects.Properties.HasPendingEdits);
                // 1、950 低于顶层窗体最小宽度；直接调整真实编辑容器，
                //    通过同一个 SizeChanged 路径测试，不伪造顶层窗口尺寸。
                root.SuspendLayout();
                try
                {
                    int previousCanvas=0;
                    foreach(int width in new[]{950,1100,1280,1360,1920})
                    {
                        editor.Size=new Size(width,560);
                        editor.PerformLayout();
                        canvas.PerformLayout();
                        layout.PerformLayout();
                        view.PerformLayout();
                        edit.PerformLayout();
                        var columns=editor.GetColumnWidths();
                        string context="内部宽度 "+width+"；DPI "+editor.DeviceDpi;
                        Assert.AreEqual(width,editor.Width,context);
                        Assert.IsTrue(left.Right<=center.Left&&center.Right<=right.Left,context);
                        foreach(var section in new[]{left,center,right})
                            Assert.IsTrue(editor.ClientRectangle.Contains(section.Bounds),context+" "+section.Name);
                        Assert.IsTrue(columns[2]>=previousCanvas,context+" 中央列不得随宽度增加而缩小");
                        previousCanvas=columns[2];
                        Assert.IsTrue(surface.Width>0&&surface.Height>0,context+" 画布有效空间");
                        Assert.IsTrue(view.Bottom<=edit.Top&&edit.Bottom<=footer.Top,context+" 工具与状态区不得覆盖");
                        foreach(var tools in new[]{view,edit})
                            foreach(Control child in tools.Controls)
                                if(child.Visible)Assert.IsTrue(tools.ClientRectangle.Contains(child.Bounds),
                                    context+" "+child.Name);
                        foreach(Control child in footer.Controls)
                            Assert.IsTrue(footer.ClientRectangle.Contains(child.Bounds),context+" "+child.Name);
                        // 2、不同宽度始终使用同一个属性输入及当前正式身份，不隐式提交草稿。
                        Assert.AreSame(content,Field<TextBox>(panel.TextPanel,"_content"));
                        Assert.AreEqual(draft,content.Text);
                        Assert.IsTrue(objects.Properties.HasPendingEdits);
                        Assert.AreEqual(revision,collection.Revision);
                        Assert.AreEqual(selected,canvas.SelectedId);
                    }
                }
                finally{root.ResumeLayout(true);}
                // 3、真实窗口恢复最小及常用客户区尺寸；桌面跟踪限制下仅断言实际边界。
                foreach(var size in new[]{new Size(1100,620),new Size(1280,720),new Size(1920,1080),new Size(1360,800)})
                {
                    form.ClientSize=size;
                    form.PerformLayout();
                    root.PerformLayout();
                    editor.PerformLayout();
                    Assert.IsTrue(editor.ClientRectangle.Contains(center.Bounds));
                    Assert.IsTrue(center.Width>100&&center.Height>80);
                    Assert.AreEqual(draft,content.Text);
                    Assert.AreEqual(revision,collection.Revision);
                }
                Assert.AreSame(original,session.Current);
                Assert.IsTrue(objects.Properties.HasPendingEdits);
            }
        }

        /// <summary>画布先释放时清理临时状态且不发送编辑通知；剩余宿主能够重新连接。</summary>
        [TestMethod]
        public void Editor_CanvasDisposeClearsLocalStateAndGuard()
        {
            using(var list=new ObjectListControl())
            using(var panel=new ObjectPropertiesPanel())
            using(var canvas=new DrawingCanvasControl())
            using(var objects=new ObjectListCoordinator(new ObjectCollection(),list,panel))
            using(var bridge=new CanvasSelectionCoordinator(canvas,objects))
            {
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                var original=objects.SelectedId;
                var gesture=Field<CanvasEditGesture>(canvas,"_gesture");
                long revision=canvas.SceneRevision.Value;
                gesture.Begin(CanvasEditTool.Line,revision,null,new PlanarPoint(0,0));
                Assert.IsTrue(gesture.Finish(new PlanarPoint(10,10)));
                Invoke(canvas,"RefreshPendingConfirmation");
                int changes=0,requests=0;
                canvas.EditDraftChanged+=(sender,args)=>changes++;
                canvas.EditRequested+=(sender,args)=>requests++;
                Assert.IsFalse(objects.TrySelect(null));
                // 1、销毁不走正式编辑或草稿通知路径；清除本地场景与手势引用。
                canvas.Dispose();
                canvas.Dispose();
                Assert.AreEqual(0,changes);
                Assert.AreEqual(0,requests);
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
                Assert.IsNull(canvas.SceneRevision);
                Assert.IsNull(canvas.SelectedId);
                Assert.IsTrue(Field<bool>(canvas,"_runtimeReleased"));
                Assert.AreEqual(original,objects.SelectedId);
                Assert.AreEqual(revision,objects.CaptureCanvasScene().Revision);
                // 2、Disposed 自动解除草稿保护；使用原对象协调器连接另一画布。
                Assert.IsTrue(objects.TrySelect(null));
                using(var next=new DrawingCanvasControl())
                using(var nextBridge=new CanvasSelectionCoordinator(next,objects))
                {
                    bridge.Dispose();
                    Assert.IsTrue(objects.TrySelect(original));
                    Assert.AreEqual(original,next.SelectedId);
                    Assert.AreEqual(revision,next.SceneRevision.Value);
                }
            }
        }

        /// <summary>五种公共参数页能够切换并生成独立参考预览，禁止提交原稿或副本。</summary>
        [TestMethod]
        public void Editor_ReferenceTransformPreviewNeverCommits()
        {
            using (var form = new ProjectEditorForm(message => false))
            {
                form.Show();
                var objects = Field<ObjectListCoordinator>(form, "_objects");
                var collection = Field<ObjectCollection>(form, "_collection");
                Assert.IsFalse(Field<SecondaryButton>(form, "_cmdmove").Enabled);
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                var baseline = ObjectPlacementAdapter.Read(collection.GetSnapshot().Single());
                long revision = collection.Revision;
                using (var preview = new GeometricTransformControl())
                {
                    preview.UseReferencePreview(baseline);
                    int submissions = 0;
                    preview.ApplyRequested += (s, e) => submissions++;
                    foreach (TransformKind kind in Enum.GetValues(typeof(TransformKind)))
                    {
                        preview.SelectKind(kind);
                        Assert.AreEqual(kind, preview.ActiveKind);
                        Assert.AreEqual(baseline.ObjectId, preview.ReadReferencePreview().ObjectId);
                        Assert.IsFalse(Field<PrimaryButton>(preview, "apply").Enabled);
                        Assert.IsFalse(Field<SecondaryButton>(preview, "applyToCopy").Enabled);
                    }
                    // 使用真实公共数值输入验证预览基于原快照，而非旧预览累积。
                    preview.SelectKind(TransformKind.Move);
                    var move = (MoveControl)preview.ActiveParameters;
                    var original = baseline.GetAnchor(6);
                    Field<DarkNumericUpDown>(move, "deltaXInput").Value = 12m;
                    Field<DarkNumericUpDown>(move, "deltaYInput").Value = -5m;
                    var changed = preview.ReadReferencePreview().GetFramePoints()[0];
                    Assert.AreEqual(original.X + 12, changed.X, 1e-8);
                    Assert.AreEqual(original.Y - 5, changed.Y, 1e-8);
                    Field<DarkNumericUpDown>(move, "deltaXInput").Value = 3m;
                    Assert.AreEqual(original.X + 3, preview.ReadReferencePreview().GetFramePoints()[0].X, 1e-8);
                    // 即使直接调用旧提交入口，独立预览也不能发出提交事件。
                    Invoke(preview, "Submit", TransformApplyTarget.Original);
                    Invoke(preview, "Submit", TransformApplyTarget.Copy);
                    Assert.AreEqual(0, submissions);
                }
                // 独立参数预览不改变正式对象修订、数量或属性草稿。
                Assert.AreEqual(revision, collection.Revision);
                Assert.AreEqual(1, collection.Count);
                Assert.IsFalse(form.HasPendingEdits);
                Assert.IsTrue(Field<SecondaryButton>(form, "_cmdmove").Enabled);
                Assert.IsTrue(objects.TrySelect(null, true));
                Assert.IsFalse(Field<SecondaryButton>(form, "_cmdmove").Enabled);
            }
        }

        /// <summary>正式原对象模式复用公共参数页及协调器，禁止副本和未接入操作。</summary>
        [TestMethod]
        public void Editor_GeometricOriginalModeSubmitsFrozenParameters()
        {
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                var item=collection.GetSnapshot().Single();
                Assert.IsTrue(collection.TryGetVersion(item.Id,out var version));
                long revision=collection.Revision;
                var baseline=ObjectPlacementAdapter.Read(item);
                using(var control=new GeometricTransformControl())
                {
                    Func<TransformParametersSnapshot,GeometricTransformRequest> build=p=>
                        new GeometricTransformRequest(revision,version,baseline,p,TransformApplyTarget.Original);
                    control.UseOriginalEditPreview(baseline,p=>objects.CanPreviewGeometricTransform(build(p),out _));
                    control.SelectKind(TransformKind.Move);
                    int accepted=0;
                    control.ApplyRequested+=(s,e)=>{if(objects.TryApplyGeometricTransform(build(e.Parameters)))accepted++;};
                    var move=(MoveControl)control.ActiveParameters;
                    // 数值控件的 Value 程序赋值按契约不发 ValueChanged；模拟实际文本输入。
                    Field<TextBox>(Field<DarkNumericUpDown>(move,"deltaXInput"),"_text").Text="12";
                    Assert.IsTrue(Field<PrimaryButton>(control,"apply").Enabled);
                    Assert.IsFalse(Field<SecondaryButton>(control,"applyToCopy").Enabled);
                    Invoke(control,"Submit",TransformApplyTarget.Copy);
                    Assert.AreEqual(revision,collection.Revision);
                    // 矩形镜像已接入；倾斜仍不能用轴对齐矩形伪装。
                    control.SelectKind(TransformKind.Skew);
                    Assert.AreEqual(TransformKind.Skew,control.ActiveKind);
                    Assert.IsFalse(Field<PrimaryButton>(control,"apply").Enabled,"切换到不支持页必须立即禁用应用");
                    control.SelectKind(TransformKind.Move);
                    Invoke(control,"Submit",TransformApplyTarget.Original);
                    Assert.AreEqual(1,accepted);
                    Assert.AreEqual(revision+1,collection.Revision);
                    Assert.AreEqual(baseline.MinX+12,ObjectPlacementAdapter.Read(collection.GetSnapshot().Single()).MinX,1e-8);
                    Invoke(control,"Submit",TransformApplyTarget.Original);
                    Assert.AreEqual(1,accepted);
                }
            }
        }

        /// <summary>实际参数窗口取消不提交；副本按钮一次提交并联动选择、属性和历史。</summary>
        [TestMethod]
        public void Editor_GeometricCopyDialogCancelAndCommit()
        {
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                var source=collection.GetSnapshot().Single();
                Assert.IsTrue(collection.TryGetVersion(source.Id,out var version));
                var baseline=ObjectPlacementAdapter.Read(source);
                long revision=collection.Revision;
                var dialogType=typeof(ProjectEditorForm).GetNestedType("ReferenceTransformDialog",BindingFlags.NonPublic);
                Func<Form> open=()=> (Form)Activator.CreateInstance(dialogType,
                    new object[]{baseline,TransformKind.Move,revision,version,objects,false});
                // 1、调整输入但直接关闭：没有集合变更，也不产生新历史。
                using(var dialog=open())
                {
                    var control=Field<GeometricTransformControl>(dialog,"_parameters");
                    var input=Field<DarkNumericUpDown>((MoveControl)control.ActiveParameters,"deltaXInput");
                    Field<TextBox>(input,"_text").Text="12";
                    Assert.IsTrue(Field<SecondaryButton>(control,"applyToCopy").Enabled);
                    dialog.Close();
                }
                Assert.AreEqual(revision,collection.Revision);
                Assert.AreEqual(1,collection.Count);
                // 2、重新打开同一基线，实际应用事件进入窗口和协调器，不替换为测试提交处理器。
                using(var dialog=open())
                {
                    var control=Field<GeometricTransformControl>(dialog,"_parameters");
                    var input=Field<DarkNumericUpDown>((MoveControl)control.ActiveParameters,"deltaXInput");
                    Field<TextBox>(input,"_text").Text="12";
                    Assert.IsTrue(Field<PrimaryButton>(control,"apply").Enabled);
                    Assert.IsTrue(Field<SecondaryButton>(control,"applyToCopy").Enabled);
                    Invoke(control,"Submit",TransformApplyTarget.Copy);
                }
                Assert.AreEqual(revision+1,collection.Revision);
                Assert.AreEqual(2,collection.Count);
                Assert.IsTrue(collection.IsCurrent(version));
                var copy=collection.GetSnapshot()[1];
                Assert.AreNotEqual(source.Id,copy.Id);
                Assert.AreEqual(copy.Id,objects.SelectedId.Value);
                Assert.AreEqual(baseline.MinX+12,ObjectPlacementAdapter.Read(copy).MinX,1e-8);
                Assert.IsTrue(objects.TryUndo());
                Assert.AreEqual(1,collection.Count);
                Assert.IsTrue(objects.TryRedo());
                Assert.AreEqual(copy.Id,objects.SelectedId.Value);
            }
        }

        /// <summary>两处入口共享对象能力；候选场景真实渲染且取消不产生正式修改。</summary>
        [TestMethod]
        public void Editor_GeometricEntryCapabilitiesAndCandidateRender()
        {
            using(var form=new ProjectEditorForm(message=>false))
            {
                form.Show();
                var objects=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                var panel=Field<ObjectPropertiesPanel>(form,"propertiesPanel");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                string[] top={"_cmdmove","_cmdrotate","_cmdscale","_cmdmirror","_cmdskew"};
                string[] side={"_stackMove","_stackRotate","_stackScale","_stackMirror","_stackSkew"};
                bool[] expected={true,false,true,true,false};
                for(int i=0;i<top.Length;i++)
                {
                    Assert.AreEqual(expected[i],Field<SecondaryButton>(form,top[i]).Enabled,top[i]);
                    Assert.AreEqual(expected[i],Field<SecondaryButton>(panel,side[i]).Enabled,side[i]);
                }
                var source=collection.GetSnapshot().Single();
                Assert.IsTrue(collection.TryGetVersion(source.Id,out var version));
                long revision=collection.Revision;
                var baseline=ObjectPlacementAdapter.Read(source);
                var request=new GeometricTransformRequest(revision,version,baseline,
                    TransformParametersSnapshot.Scale(200,50,6,false),TransformApplyTarget.Original);
                Assert.IsTrue(objects.TryGetGeometricPreview(request,out var candidate,out var error),error);
                var original=objects.CaptureGeometricSource(revision,version);
                Assert.AreEqual(source.Id,candidate.Items[0].Id);
                Assert.AreEqual(baseline.Width.Value*2,candidate.Items[0].Placement.Width.Value,1e-8);
                var view=new CanvasViewport();
                var renderer=CanvasSceneRenderer.CreateScreenPreview();
                using(var bitmap=new Bitmap(800,600))
                using(var graphics=Graphics.FromImage(bitmap))
                {
                    // 同一画布渲染器绘制候选和原稿，实际记录的边界比例与输入一致。
                    var a=new CanvasRenderFrame(original,view,bitmap.Size,null);
                    var b=new CanvasRenderFrame(candidate,view,bitmap.Size,null);
                    renderer.Draw(graphics,a,SystemFonts.DefaultFont);
                    renderer.Draw(graphics,b,SystemFonts.DefaultFont);
                    Assert.IsTrue(a.TryGetDisplayBounds(source.Id,out var before));
                    Assert.IsTrue(b.TryGetDisplayBounds(source.Id,out var after));
                    Assert.AreEqual(before.Width*2,after.Width,0.01);
                }
                Assert.AreEqual(revision,collection.Revision);
                Assert.IsTrue(collection.IsCurrent(version));
                var invalid=new GeometricTransformRequest(revision,version,baseline,
                    TransformParametersSnapshot.Skew(true,30,4),TransformApplyTarget.Original);
                Assert.IsFalse(objects.TryGetGeometricPreview(invalid,out candidate,out error));
                Assert.IsNull(candidate);
                Assert.IsTrue(objects.TrySelect(null));
                for(int i=0;i<top.Length;i++)
                {
                    Assert.IsFalse(Field<SecondaryButton>(form,top[i]).Enabled);
                    Assert.IsFalse(Field<SecondaryButton>(panel,side[i]).Enabled);
                }
            }
        }

        /// <summary>状态文字原文、空选择与校验错误反馈均独立于工程数据。</summary>
        [TestMethod]
        public void Editor_StatusFeedbackRetainsValidationAndFullText()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("状态验收"))
            using (var form = new ProjectEditorForm(session, message => false))
            {
                form.Show();
                var original = session.Current;
                var summary = Field<Label>(form, "sessionStatus");
                var action = Field<Label>(form, "actionStatus");
                var tips = Field<ToolTip>(form, "statusTips");
                var name = Field<TextBox>(form, "_projectNameInput");
                Assert.IsTrue(summary.Text.Contains("未选择对象"));
                Assert.IsTrue(summary.Text.Contains("尚未首次保存"));

                name.Text = "";
                Assert.AreEqual(FireflyTheme.InputInvalidText, action.ForeColor);
                Invoke(form, "UpdateStatus", new object[] { null });
                Assert.AreEqual(FireflyTheme.InputInvalidText, action.ForeColor);
                Assert.IsTrue(action.Text.Contains("不能为空"));
                name.Text = "状态验收";
                Assert.AreEqual(FireflyTheme.MutedText, action.ForeColor);

                string longMessage = "普通反馈：" + new string('字', 160);
                Invoke(form, "UpdateStatus", longMessage);
                Assert.AreEqual(longMessage, action.Text);
                Assert.AreEqual(longMessage, tips.GetToolTip(action));
                Assert.AreEqual(longMessage, action.AccessibleDescription);
                Assert.IsTrue(action.AutoEllipsis);
                Assert.AreEqual(tips.GetToolTip(summary), summary.Text);
                Assert.AreSame(original, session.Current);
                Assert.IsFalse(session.HasDraftChanges);
            }
        }

        /// <summary>实际基本信息输入与取消即时更新底栏，独立窗口的草稿和提示资源不串扰。</summary>
        [TestMethod]
        public void Editor_BasicDraftFeedbackAndWindowIsolation()
        {
            using (var first = new ProjectEditorForm(message => false))
            using (var second = new ProjectEditorForm(message => false))
            {
                first.Show();
                second.Show();
                var coordinator = Field<ObjectListCoordinator>(first, "_objects");
                var panel = Field<ObjectPropertiesPanel>(first, "propertiesPanel");
                var summary = Field<Label>(first, "sessionStatus");
                var action = Field<Label>(first, "actionStatus");
                var otherSummary = Field<Label>(second, "sessionStatus");
                var otherAction = Field<Label>(second, "actionStatus");
                string otherText = otherSummary.Text;
                string otherFeedback = otherAction.Text;
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Text));
                Assert.IsTrue(panel.SelectSection(ObjectPropertySections.Basic));
                var name = Field<TextBox>(panel, "_nameBox");
                string originalName = name.Text;
                long revision = coordinator.CaptureCanvasScene().Revision;
                var tips = Field<ToolTip>(first, "statusTips");
                Assert.AreNotSame(tips, Field<ToolTip>(second, "statusTips"));

                // 原生输入事件，不使用屏蔽通知的程序化 ObjectName 属性。
                name.Text = originalName + " 待应用";
                Assert.IsTrue(first.HasPendingEdits);
                Assert.IsTrue(summary.Text.Contains("存在未应用编辑"));
                Assert.AreEqual(FireflyTheme.ReferenceHintText, action.ForeColor);
                Assert.AreEqual(summary.Text, tips.GetToolTip(summary));
                Assert.AreEqual(otherText, otherSummary.Text);
                Assert.AreEqual(otherFeedback, otherAction.Text);
                Assert.IsFalse(second.HasPendingEdits);

                // 使用真实取消按钮；绑定器恢复原始输入后，窗口应立即移除待应用提示。
                Field<Button>(panel, "_basicCancelButton").PerformClick();
                Assert.AreEqual(originalName, name.Text);
                Assert.IsFalse(first.HasPendingEdits);
                Assert.IsFalse(summary.Text.Contains("存在未应用编辑"));
                Assert.AreEqual(revision, coordinator.CaptureCanvasScene().Revision);
                Assert.AreEqual(otherText, otherSummary.Text);
                Assert.AreEqual(otherFeedback, otherAction.Text);
            }
        }

        /// <summary>共享主题及页签内容保持一致；切换页签不产生工程草稿。</summary>
        [TestMethod]
        public void Editor_InfoTabsUseThemeAndKeepInputsReachable()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("主题验收"))
            using (var form = new ProjectEditorForm(session, message => false))
            {
                // 在真实显示状态下检查页签客户区，而不是未显示窗体的占位尺寸。
                form.Show();
                var tabs = Field<TabControl>(form, "_infoTabs");
                var info = Field<TableLayoutPanel>(form, "_projectInfoPanel");
                Field<SectionPanel>(form, "_informationSection").Collapsed = false;
                form.ClientSize = new Size(1100, 620);
                form.PerformLayout();
                Field<TableLayoutPanel>(form, "rootLayout").PerformLayout();
                Assert.AreEqual(FireflyTheme.WindowBack, form.BackColor);
                Assert.AreEqual(FireflyTheme.Text, form.ForeColor);
                Assert.AreEqual(FireflyTheme.UiFont, form.Font);
                Assert.AreEqual(FireflyTheme.PrimaryButton, Field<Button>(form, "_applyProjectButton").BackColor);
                Assert.AreEqual(FireflyTheme.PrimaryButton, Field<Button>(form, "_saveAsButton").BackColor);
                Assert.AreEqual(2, tabs.TabCount);
                // 1、在最小参考客户区检查工程信息输入及只读身份字段。
                tabs.SelectedIndex = 0;
                tabs.PerformLayout();
                tabs.TabPages[0].PerformLayout();
                info.PerformLayout();
                Assert.AreEqual(FireflyTheme.ContentBack, info.BackColor);
                var name = Field<TextBox>(form, "_projectNameInput");
                var description = Field<TextBox>(form, "_projectDescriptionInput");
                Assert.IsTrue(name.Width >= 100);
                Assert.IsTrue(description.Height >= 20,
                    "说明输入高度不足：" + description.Size + "；页签：" + tabs.Size +
                    "；内容页：" + tabs.TabPages[0].ClientSize + "；面板：" + info.ClientSize);
                Assert.IsTrue(info.ClientRectangle.Contains(description.Bounds));
                Assert.IsTrue(Field<TextBox>(form, "_projectIdInput").ReadOnly);
                Assert.IsTrue(Field<TextBox>(form, "_projectPathInput").ReadOnly);
                // 2、检查工件普通描述输入在所选页内有可用空间，页签切换不写入草稿。
                tabs.SelectedIndex = 1;
                tabs.PerformLayout();
                var fields = Field<TextBox[]>(form, "_workpieceInputs");
                var page = tabs.TabPages[1];
                page.PerformLayout();
                Assert.IsInstanceOfType(page.Controls[0], typeof(FlatScrollHost));
                var layout = Field<TableLayoutPanel>(form, "workpieceInfoPanel");
                layout.PerformLayout();
                foreach (var input in fields)
                {
                    Assert.AreEqual(FireflyTheme.PrimaryButton, input.BackColor);
                    Assert.IsTrue(input.Width >= 70 && input.Height > 0, input.Name);
                    Assert.IsTrue(layout.ClientRectangle.Contains(input.Bounds), input.Name);
                }
                Assert.IsFalse(form.HasEditorChanges);
                Assert.IsFalse(form.HasPendingEdits);
                Assert.IsFalse(session.HasDraftChanges);
            }
        }

        /// <summary>真实工程窗口使用公共折叠区、三栏分区及扁平滚动宿主，缩放不丢失输入。</summary>
        [TestMethod]
        public void Editor_CompactInformationUsesSharedSectionsAndScroll()
        {
            using (var session = FireflyLite.Model.Project.ProjectSession.CreateNew("紧凑布局"))
            using (var form = new ProjectEditorForm(session, message => false))
            {
                form.Show();
                var info = Field<SectionPanel>(form, "_informationSection");
                var root = Field<TableLayoutPanel>(form, "rootLayout");
                var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                var tabs = Field<PageTabControl>(form, "_infoTabs");
                var description = Field<TextBox>(form, "_projectDescriptionInput");
                var original = session.Current;

                // 1、默认折叠，实际窗口标题及三个公共分区可用。
                Assert.IsTrue(info.Collapsible && info.Collapsed);
                Assert.IsTrue(info.Title.Contains("紧凑布局"));
                Assert.AreSame(info.ContentPanel, tabs.Parent);
                Assert.AreEqual(FireflyTheme.SectionTitleFont, info.TitleFont);
                int collapsedHeight = canvas.Height;
                Assert.IsTrue(collapsedHeight > 120);

                // 2、展开并输入长描述，实际 Tab 页使用公共滚动宿主；禁止原生白色滚动条。
                info.Collapsed = false;
                tabs.SelectedIndex = 0;
                root.PerformLayout();
                Assert.IsTrue(canvas.Height < collapsedHeight);
                Assert.IsInstanceOfType(tabs.TabPages[0].Controls[0], typeof(FlatScrollHost));
                Assert.IsInstanceOfType(tabs.TabPages[1].Controls[0], typeof(FlatScrollHost));
                Assert.AreEqual(ScrollBars.None, description.ScrollBars);
                description.Text = string.Join(Environment.NewLine, new string[20].Select((_, i) => "普通描述 " + i));
                var scroll = Field<FlatScrollHost>(form, "_projectInfoScroll");
                scroll.UpdateScroll();
                var bar = (VerticalScrollBar)typeof(FlatScrollHost).GetField("_bar", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(scroll);
                Assert.IsTrue(bar.Visible, "长描述应显示公共纵向滚动条");
                Assert.IsTrue(bar.MaximumValue > 0);
                string draftText = description.Text;

                // 3、折叠及恢复不得替换输入实例、提交草稿或修改正式快照。
                info.Collapsed = true;
                Assert.IsTrue(canvas.Height >= collapsedHeight - 2);
                info.Collapsed = false;
                Assert.AreSame(description, Field<TextBox>(form, "_projectDescriptionInput"));
                Assert.AreEqual(draftText, description.Text);
                Assert.AreSame(original, session.Current);
                Assert.IsTrue(form.HasUnsavedWork);

                // 4、标题按钮实际边界完整位于公共标题栏中，避免 72 高按钮被 40 高标题裁切。
                var chrome = (Control)typeof(FireflyForm).GetField("titleButtonHost", BindingFlags.Instance | BindingFlags.NonPublic).GetValue(form);
                Assert.IsTrue(form.FitTitleButtonsToHeader);
                foreach (Control button in chrome.Controls)
                    if (button.Visible)
                    {
                        Assert.IsTrue(chrome.ClientRectangle.Contains(button.Bounds),
                            button.Name + " " + button.Bounds + " / " + chrome.ClientRectangle);
                        Assert.AreEqual(chrome.ClientSize.Height, button.Height);
                    }
                // 5、标题高度变化后仍完整显示，验证实际宿主而不是名义设计高度。
                form.TitleBarHeight += 8;
                form.PerformLayout();
                foreach (Control button in chrome.Controls)
                    if (button.Visible)
                        Assert.IsTrue(chrome.ClientRectangle.Contains(button.Bounds),
                            button.Name + " " + button.Bounds + " / " + chrome.ClientRectangle);
            }
        }

        /// <summary>对象添加及属性应用同步三个区域，正式修改保留未保存状态。</summary>
        [TestMethod]
        public void Editor_AddAndApplyUpdatesViews()
        {
            using (var form = new ProjectEditorForm(message => false))
            {
                var c = Field<ObjectListCoordinator>(form, "_objects");
                var list = Field<ObjectListControl>(form, "objectList");
                var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                var panel = Field<ObjectPropertiesPanel>(form, "propertiesPanel");
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Rectangle));
                Assert.AreEqual(c.SelectedId, canvas.SelectedId);
                Assert.AreEqual(c.SelectedId, list.SelectedId);
                panel.ObjectName = "新对象名称";
                Invoke(c.Properties, "OnBasicApply", null, EventArgs.Empty);
                Assert.AreEqual("新对象名称", list.GetRows()[0].Name);
                Assert.AreEqual(2L, canvas.SceneRevision.Value);
                Assert.IsTrue(form.HasUnsavedWork);
            }
        }

        [TestMethod]
        public void Editor_AbandonedImportReleasedAndCommittedVersionRetained()
        {
            using(var form=new ProjectEditorForm(message=>true))
            {
                var c=Field<ObjectListCoordinator>(form,"_objects");
                var store=Field<ImageAssetStore>(form,"_imageAssets");
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Image));
                var collection=Field<ObjectCollection>(form,"_collection");

                // 直接模拟已导入资源和一次性宿主请求，不打开系统对话框。
                Func<ImageAssetReference> stage=()=>
                {
                    var asset=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"a.png",ImageAssetFormat.Png);
                    Assert.AreEqual(ImagePreviewStatus.Ready,store.Register(asset,new byte[]{1,2,3}));
                    var request=new ImageAssetRequestEventArgs(
                        Field<ObjectEditSession>(c.Properties,"_session").BaseVersion);
                    c.Properties.GetType().GetField("_pendingAssetRequest",BindingFlags.Instance|BindingFlags.NonPublic)
                        .SetValue(c.Properties,request);
                    var method=form.GetType().GetMethod("StageImportedImage",BindingFlags.Instance|BindingFlags.NonPublic);
                    Assert.IsTrue((bool)method.Invoke(form,new object[]{request,asset}));
                    return asset;
                };
                var abandoned=stage();
                Invoke(c.Properties,"OnSpecificCancel",null,EventArgs.Empty);
                Assert.AreEqual(ImagePreviewStatus.AssetNotFound,store.TryOpen(abandoned,out var missing));
                Assert.IsNull(missing);
                Assert.AreEqual(0L,store.TotalBytes);

                var committed=stage();
                Invoke(c.Properties,"OnImageApply",null,EventArgs.Empty);
                Assert.AreEqual(committed.ResourceId,((ImageObject)collection.GetSnapshot()[0]).Asset.ResourceId);
                var replacement=stage();
                Invoke(c.Properties,"OnSpecificCancel",null,EventArgs.Empty);
                Assert.AreEqual(ImagePreviewStatus.AssetNotFound,store.TryOpen(replacement,out missing));
                Assert.AreEqual(ImagePreviewStatus.Ready,store.TryOpen(committed,out var stream));
                stream.Dispose();
                Assert.AreEqual(3L,store.TotalBytes);
            }
        }

        [TestMethod]
        public void Editor_StagedAssetReferencedOnlyByRedoIsNotRemoved()
        {
            using(var form=new ProjectEditorForm(message=>true))
            {
                var c=Field<ObjectListCoordinator>(form,"_objects");
                var items=Field<ObjectCollection>(form,"_collection");
                var store=Field<ImageAssetStore>(form,"_imageAssets");
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Image));
                var asset=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"a.png",ImageAssetFormat.Png);
                Assert.AreEqual(ImagePreviewStatus.Ready,store.Register(asset,new byte[]{1,2,3}));
                var request=new ImageAssetRequestEventArgs(Field<ObjectEditSession>(c.Properties,"_session").BaseVersion);
                c.Properties.GetType().GetField("_pendingAssetRequest",BindingFlags.Instance|BindingFlags.NonPublic)
                    .SetValue(c.Properties,request);
                Assert.IsTrue((bool)form.GetType().GetMethod("StageImportedImage",BindingFlags.Instance|BindingFlags.NonPublic)
                    .Invoke(form,new object[]{request,asset}));
                var edit=items.BeginEdit(c.SelectedId.Value);
                ((ImageObject)edit.Draft).ReplaceAsset(asset);
                Assert.IsTrue(items.TryApply(edit));
                Assert.IsTrue(items.TryUndo());
                Assert.IsTrue(c.TryRefresh(true));
                // 外部正式历史变更后重新装载属性，不得误报未提交比例锁输入。
                Assert.IsFalse(c.Properties.HasPendingEdits, c.Properties.PendingSections.ToString());
                Assert.AreEqual(ImagePreviewStatus.Ready,store.TryOpen(asset,out var retained));
                retained.Dispose();
                Assert.IsTrue(c.TryRedo());
                Assert.AreEqual(asset.ResourceId,((ImageObject)items.GetSnapshot()[0]).Asset.ResourceId);
            }
        }

        [TestMethod]
        public void Editor_HistoryRestoresImageAndPrunesAbandonedRedoBranch()
        {
            using(var form=new ProjectEditorForm(message=>true))
            {
                var coordinator=Field<ObjectListCoordinator>(form,"_objects");
                var collection=Field<ObjectCollection>(form,"_collection");
                var store=Field<ImageAssetStore>(form,"_imageAssets");
                var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Image));
                var id=coordinator.SelectedId.Value;
                var a=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"a.png",ImageAssetFormat.Png);
                var b=new ImageAssetReference(Guid.NewGuid(),Guid.NewGuid(),"b.png",ImageAssetFormat.Png);
                // 本测试只验证资源身份及历史生命周期，不声称验证图片解码。
                foreach(var asset in new[]{a,b})
                {
                    Assert.AreEqual(ImagePreviewStatus.Ready,store.Register(asset,new byte[]{1,2,3}));
                    var edit=collection.BeginEdit(id);
                    ((ImageObject)edit.Draft).ReplaceAsset(asset);
                    Assert.IsTrue(collection.TryApply(edit));
                    Assert.IsTrue(coordinator.TryRefresh(true));
                    // 正式图片资源变更不是属性草稿，历史请求应能继续处理。
                    Assert.IsFalse(coordinator.Properties.HasPendingEdits, coordinator.Properties.PendingSections.ToString());
                }
                Assert.AreEqual(6L,store.TotalBytes);
                Invoke(canvas,"RequestHistory",false);
                Assert.AreEqual(a.ResourceId,((ImageObject)collection.GetSnapshot()[0]).Asset.ResourceId);
                Assert.AreEqual(6L,store.TotalBytes);
                Assert.IsTrue(coordinator.CanRedo);
                Assert.AreEqual(collection.Revision,canvas.SceneRevision.Value);
                Assert.AreEqual(id,canvas.SelectedId.Value);
                Invoke(canvas,"RequestHistory",true);
                Assert.AreEqual(b.ResourceId,((ImageObject)collection.GetSnapshot()[0]).Asset.ResourceId);
                Assert.AreEqual(6L,store.TotalBytes);
                Invoke(canvas,"RequestHistory",false);
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Point));
                Assert.IsFalse(coordinator.CanRedo);
                Assert.AreEqual(ImagePreviewStatus.AssetNotFound,store.TryOpen(b,out var missing));
                Assert.IsNull(missing);
                Assert.AreEqual(ImagePreviewStatus.Ready,store.TryOpen(a,out var retained));
                retained.Dispose();
                Assert.AreEqual(3L,store.TotalBytes);
            }
        }

        [TestMethod]
        public void Editor_ViewAndToolChangesPreservePendingGesture()
        {
            using(var form=new ProjectEditorForm(message=>true))
            {
                var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                var gesture=Field<CanvasEditGesture>(canvas,"_gesture");
                // 改用实际固定绘制按钮，保持原草稿保护及切换断言。
                var line=Field<SecondaryButton>(canvas,"_drawline");
                var rectangle=Field<SecondaryButton>(canvas,"_drawrectangle");
                var view=Field<CanvasViewport>(canvas,"_view");
                Invoke(canvas,"SelectDrawingTool",CanvasEditTool.Line);
                Assert.IsTrue(line.SelectedAppearance);
                view.Set(4,5,8);
                gesture.Begin(CanvasEditTool.Line,canvas.SceneRevision.Value,null,new PlanarPoint(0,0));
                Assert.IsTrue(gesture.Finish(new PlanarPoint(1,1)));
                var pending=gesture.Pending;
                Assert.IsFalse(canvas.FitAll());
                Invoke(canvas,"ResetView");
                Invoke(canvas,"SelectDrawingTool",CanvasEditTool.Rectangle);
                Assert.AreEqual(CanvasEditTool.Line,canvas.ActiveDrawingTool);
                Assert.IsTrue(line.SelectedAppearance);
                Assert.IsFalse(rectangle.SelectedAppearance);
                Assert.AreEqual(8d,view.Scale);
                Assert.AreEqual(4d,view.CenterX);
                Assert.AreSame(pending,gesture.Pending);
                canvas.DiscardCanvasEdit();
                Invoke(canvas,"SelectDrawingTool",CanvasEditTool.Rectangle);
                Assert.AreEqual(CanvasEditTool.Rectangle,canvas.ActiveDrawingTool);
                Assert.IsTrue(rectangle.SelectedAppearance);
                Invoke(canvas,"ResetView");
                Assert.AreEqual(5d,view.Scale);
                Assert.AreEqual(0L,canvas.SceneRevision.Value);
            }
        }

        [TestMethod]
        public void Editor_ZeroDragRestoresCanvasControlsAndDraftStatus()
        {
            using(var form=new ProjectEditorForm(message=>true))
            {
                var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                var gesture=Field<CanvasEditGesture>(canvas,"_gesture");
                var cancel=Field<Button>(canvas,"_cancelGesture");
                var surface=Field<Control>(canvas,"_surface");
                int notifications=0;
                canvas.EditDraftChanged+=(s,e)=>notifications++;
                var point=new PlanarPoint(0,0);
                gesture.Begin(CanvasEditTool.Line,canvas.SceneRevision.Value,null,point);
                cancel.Enabled=true;
                Assert.IsFalse(gesture.Finish(point));
                Invoke(canvas,"CancelGesture");
                Assert.IsFalse(canvas.HasPendingCanvasEdit);
                Assert.IsFalse(cancel.Enabled);
                Assert.IsFalse(surface.Capture);
                Assert.AreEqual(1,notifications);
            }
        }

        [TestMethod]
        public void Editor_HistoryRequestDoesNotDiscardCanvasGesture()
        {
            using(var form=new ProjectEditorForm(message=>true))
            {
                var coordinator=Field<ObjectListCoordinator>(form,"_objects");
                var canvas=Field<DrawingCanvasControl>(form,"drawingCanvas");
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Point));
                var gesture=Field<CanvasEditGesture>(canvas,"_gesture");
                gesture.Begin(CanvasEditTool.Line,canvas.SceneRevision.Value,null,new PlanarPoint(0,0));
                Assert.IsTrue(gesture.Finish(new PlanarPoint(1,1)));
                Invoke(canvas,"RequestHistory",false);
                Assert.AreEqual(1L,canvas.SceneRevision.Value);
                Assert.IsTrue(canvas.HasPendingCanvasEdit);
                canvas.DiscardCanvasEdit();
                Invoke(canvas,"RequestHistory",false);
                Assert.AreEqual(2L,canvas.SceneRevision.Value);
                Assert.IsNull(canvas.SelectedId);
                Assert.IsTrue(coordinator.CanRedo);
            }
        }

        /// <summary>显式放弃属性输入需要确认，取消确认时保留草稿。</summary>
        [TestMethod]
        public void Editor_DiscardRequiresConfirmation()
        {
            bool allow = false;
            int calls = 0;
            using (var form = new ProjectEditorForm(message => { calls++; return allow; }))
            {
                var c = Field<ObjectListCoordinator>(form, "_objects");
                var panel = Field<ObjectPropertiesPanel>(form, "propertiesPanel");
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Text));
                string original = panel.ObjectName;
                panel.ObjectName = "未应用";
                Invoke(form, "OnDiscardDraft", null, EventArgs.Empty);
                Assert.AreEqual(1, calls);
                Assert.AreEqual("未应用", panel.ObjectName);
                Assert.IsTrue(c.Properties.HasPendingEdits);
                allow = true;
                Invoke(form, "OnDiscardDraft", null, EventArgs.Empty);
                Assert.AreEqual(2, calls);
                Assert.AreEqual(original, panel.ObjectName);
                Assert.IsFalse(c.Properties.HasPendingEdits);
                Assert.IsTrue(form.HasUnsavedWork);
                Assert.AreEqual(1L, c.CaptureCanvasScene().Revision);
            }
        }

        /// <summary>工具栏删除通过实际宿主确认，拒绝时不修改集合。</summary>
        [TestMethod]
        public void Editor_DeleteConfirmation()
        {
            bool allow = false;
            using (var form = new ProjectEditorForm(message => allow))
            {
                var c = Field<ObjectListCoordinator>(form, "_objects");
                var list = Field<ObjectListControl>(form, "objectList");
                var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Point));
                var args = new ObjectListActionEventArgs(ObjectListAction.Remove, c.SelectedId);
                Invoke(c, "OnActionRequested", list, args);
                Assert.AreEqual(1, list.ObjectCount);
                allow = true;
                Invoke(c, "OnActionRequested", list, args);
                Assert.AreEqual(0, list.ObjectCount);
                Assert.IsNull(c.SelectedId);
                Assert.IsNull(canvas.SelectedId);
                Assert.IsTrue(form.HasUnsavedWork);
            }
        }

        /// <summary>关闭空会话不询问；有修改时拒绝和接受确认分别生效。</summary>
        [TestMethod]
        public void Editor_CloseGuard()
        {
            bool allow = false;
            int calls = 0;
            using (var form = new ProjectEditorForm(message => { calls++; return allow; }))
            {
                var empty = new FormClosingEventArgs(CloseReason.UserClosing, false);
                Invoke(form, "OnFormClosing", empty);
                Assert.IsFalse(empty.Cancel);
                Assert.AreEqual(0, calls);
                var c = Field<ObjectListCoordinator>(form, "_objects");
                Assert.IsTrue(c.TryAdd(GeometryObjectType.Text));
                var denied = new FormClosingEventArgs(CloseReason.UserClosing, false);
                Invoke(form, "OnFormClosing", denied);
                Assert.IsTrue(denied.Cancel);
                Assert.AreEqual(1, calls);
                Assert.IsTrue(form.HasUnsavedWork);
                allow = true;
                var accepted = new FormClosingEventArgs(CloseReason.UserClosing, false);
                Invoke(form, "OnFormClosing", accepted);
                Assert.IsFalse(accepted.Cancel);
                Assert.AreEqual(2, calls);
            }
        }

        /// <summary>外部关闭订阅者发起嵌套关闭时，只处理最外层请求。</summary>
        [TestMethod]
        public void Editor_CloseGuardRejectsNestedRequest()
        {
            int events = 0;
            int confirmations = 0;
            using (var form = new ProjectEditorForm(message => { confirmations++; return false; }))
            {
                // 1、仅通过现有普通窗体关闭事件模拟嵌套请求，不运行主程序。
                FormClosingEventHandler handler = (sender, args) =>
                {
                    events++;
                    // 防止被测代码发生回归时测试无限递归。
                    if (events == 1)
                    {
                        var nested = new FormClosingEventArgs(CloseReason.UserClosing, false);
                        Invoke(form, "OnFormClosing", nested);
                        Assert.IsTrue(nested.Cancel);
                    }
                    args.Cancel = true;
                };
                form.FormClosing += handler;
                var first = new FormClosingEventArgs(CloseReason.UserClosing, false);
                Invoke(form, "OnFormClosing", first);
                Assert.IsTrue(first.Cancel);
                Assert.AreEqual(1, events);
                Assert.AreEqual(0, confirmations);
                Assert.IsFalse(form.IsDisposed);

                // 2、外部取消后重新请求关闭，不能被上一次的防重入标记阻止。
                form.FormClosing -= handler;
                var retry = new FormClosingEventArgs(CloseReason.UserClosing, false);
                Invoke(form, "OnFormClosing", retry);
                Assert.IsFalse(retry.Cancel);
                Assert.AreEqual(0, confirmations);
            }
        }

        /// <summary>外部关闭订阅者异常时保留取消状态，解除防重入标记并允许用户重新确认。</summary>
        [TestMethod]
        public void Editor_OwnerCloseSubscriberFailureKeepsDraftAndAllowsRetry()
        {
            int confirmations = 0;
            using (var form = new ProjectEditorForm(message => { confirmations++; return false; }))
            {
                var coordinator = Field<ObjectListCoordinator>(form, "_objects");
                Assert.IsTrue(coordinator.TryAdd(GeometryObjectType.Text));

                // 1、普通离线宿主关闭通知进入真实编辑窗体；外部订阅者异常不是放弃授权。
                FormClosingEventHandler failed = (sender, args) =>
                    throw new InvalidOperationException("模拟关闭订阅者异常");
                form.FormClosing += failed;
                var request = new FormClosingEventArgs(CloseReason.FormOwnerClosing, false);
                var error = Assert.ThrowsException<TargetInvocationException>(
                    () => Invoke(form, "OnFormClosing", request));
                Assert.IsInstanceOfType(error.InnerException, typeof(InvalidOperationException));
                Assert.IsTrue(request.Cancel);
                Assert.IsTrue(form.HasUnsavedWork);
                Assert.IsFalse(form.IsDisposed);
                Assert.AreEqual(0, confirmations);

                // 2、移除故障订阅者后重新请求，仍走真实未保存确认，不沿用上次异常或取消状态。
                form.FormClosing -= failed;
                var retry = new FormClosingEventArgs(CloseReason.FormOwnerClosing, false);
                Invoke(form, "OnFormClosing", retry);
                Assert.IsTrue(retry.Cancel);
                Assert.AreEqual(1, confirmations);
                Assert.IsTrue(form.HasUnsavedWork);
            }
        }

        /// <summary>关闭保护也包含尚未应用的输入与保守视觉草稿标记。</summary>
        [TestMethod]
        public void Editor_ConservativeUnsavedState()
        {
            using (var form = new ProjectEditorForm(message => false))
            {
                // 标记仅模拟现有视觉示例窗口曾打开，不启动子窗或真实流程。
                form.GetType().GetField("_visionOpened", BindingFlags.Instance | BindingFlags.NonPublic)
                    .SetValue(form, true);
                Assert.IsTrue(form.HasUnsavedWork);
                var e = new FormClosingEventArgs(CloseReason.UserClosing, false);
                Invoke(form, "OnFormClosing", e);
                Assert.IsTrue(e.Cancel);
            }
        }

        /// <summary>顶部复制不写历史，重复粘贴冻结快照并生成独立身份。</summary>
        [TestMethod]
        public void Editor_ClipboardSnapshotPasteAndHistory()
        {
            using (var form = new ProjectEditorForm(message => false))
            {
                form.Show();
                var objects = Field<ObjectListCoordinator>(form, "_objects");
                var collection = Field<ObjectCollection>(form, "_collection");
                var copy = Field<SecondaryButton>(form, "_cmdcopy");
                var paste = Field<SecondaryButton>(form, "_cmdpaste");
                var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                Assert.IsFalse(copy.Enabled || paste.Enabled);
                Assert.IsFalse(objects.TryPasteClipboard());

                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Rectangle));
                var source = objects.SelectedId.Value;
                long revision = collection.Revision;
                int undo = collection.UndoCount;
                Assert.IsTrue(copy.Enabled);
                copy.PerformClick();
                Assert.IsTrue(paste.Enabled);
                Assert.AreEqual(revision, collection.Revision);
                Assert.AreEqual(undo, collection.UndoCount);

                // 源对象后续变化不影响已冻结的快照；清除选择后仍可粘贴。
                Assert.IsTrue(objects.TryToggleVisibility());
                Assert.IsTrue(objects.TrySelect(null));
                Assert.IsFalse(copy.Enabled);
                Assert.IsTrue(paste.Enabled);
                paste.PerformClick();
                var first = objects.SelectedId.Value;
                paste.PerformClick();
                var second = objects.SelectedId.Value;
                Assert.AreNotEqual(source, first);
                Assert.AreNotEqual(first, second);
                Assert.AreNotEqual(source, second);
                Assert.AreEqual(3, collection.Count);
                Assert.IsFalse(collection.GetSnapshot().Single(x => x.Id == source).Visible);
                Assert.IsTrue(collection.GetSnapshot().Single(x => x.Id == first).Visible);
                Assert.IsTrue(collection.GetSnapshot().Single(x => x.Id == second).Visible);
                Assert.AreEqual(second, canvas.SelectedId.Value);

                Assert.IsTrue(objects.TryUndo());
                Assert.AreEqual(2, collection.Count);
                Assert.IsTrue(objects.TryRedo());
                Assert.AreEqual(second, objects.SelectedId.Value);
                Assert.AreEqual(second, canvas.SelectedId.Value);
                Assert.AreEqual(3, collection.Count);
            }
        }

        /// <summary>剪贴板命令拒绝画布草稿；关闭后不泄漏到其他窗口。</summary>
        [TestMethod]
        public void Editor_ClipboardDraftAndWindowIsolation()
        {
            var form = new ProjectEditorForm(message => false);
            var objects = Field<ObjectListCoordinator>(form, "_objects");
            try
            {
                form.Show();
                var canvas = Field<DrawingCanvasControl>(form, "drawingCanvas");
                var collection = Field<ObjectCollection>(form, "_collection");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Point));
                Assert.IsTrue(objects.TryCopySelection());
                long revision = collection.Revision;
                // 通过真实绘制入口触发 EditDraftChanged；直接改内部手势会绕过宿主草稿通知。
                var surface = Field<Control>(canvas, "_surface");
                Field<CanvasViewport>(canvas, "_view").Set(0, 0, 5);
                Invoke(canvas, "SelectDrawingTool", CanvasEditTool.Line);
                Action<string, MouseEventArgs> mouse = (method, args) => typeof(DrawingCanvasControl)
                    .GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.DeclaredOnly)
                    .Invoke(canvas, new object[] { surface, args });
                mouse("OnMouseDown", new MouseEventArgs(MouseButtons.Left, 1, 20, 20, 0));
                mouse("OnMouseMove", new MouseEventArgs(MouseButtons.Left, 0, 70, 45, 0));
                mouse("OnMouseUp", new MouseEventArgs(MouseButtons.Left, 1, 70, 45, 0));
                Assert.IsFalse(Field<SecondaryButton>(form, "_cmdcopy").Enabled);
                Assert.IsFalse(Field<SecondaryButton>(form, "_cmdpaste").Enabled);
                Assert.IsFalse(objects.TryCopySelection());
                Assert.IsFalse(objects.TryPasteClipboard());
                Assert.IsTrue(canvas.HasPendingCanvasEdit);
                Assert.AreEqual(revision, collection.Revision);

                using (var other = new ProjectEditorForm(message => false))
                {
                    var otherObjects = Field<ObjectListCoordinator>(other, "_objects");
                    Assert.IsFalse(otherObjects.CanPasteClipboard);
                    Assert.IsFalse(otherObjects.TryPasteClipboard());
                }
            }
            finally { form.Dispose(); }
            Assert.IsFalse(objects.CanPasteClipboard);
            Assert.IsFalse(objects.CanCopySelection);
            Assert.IsNull(objects.ClipboardImageAsset);
            Assert.ThrowsException<ObjectDisposedException>(() => objects.TryPasteClipboard());
        }

        /// <summary>图片快照持有准确资产版本，即使源编辑历史被剪除仍可粘贴。</summary>
        [TestMethod]
        public void Editor_ClipboardImageRetainsAbandonedRedoAsset()
        {
            using (var form = new ProjectEditorForm(message => false))
            {
                var objects = Field<ObjectListCoordinator>(form, "_objects");
                var collection = Field<ObjectCollection>(form, "_collection");
                var store = Field<ImageAssetStore>(form, "_imageAssets");
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Image));
                var id = objects.SelectedId.Value;
                var asset = new ImageAssetReference(Guid.NewGuid(), Guid.NewGuid(), "clipboard.png", ImageAssetFormat.Png);
                // 本例只验证资产生命周期，不把任意字节视为有效图片解码证据。
                Assert.AreEqual(ImagePreviewStatus.Ready, store.Register(asset, new byte[] { 1, 2, 3 }));
                var edit = collection.BeginEdit(id);
                ((ImageObject)edit.Draft).ReplaceAsset(asset);
                Assert.IsTrue(collection.TryApply(edit));
                Assert.IsTrue(objects.TryRefresh(true));
                Assert.IsTrue(objects.TryCopySelection());
                Assert.IsTrue(objects.TryUndo());
                Assert.IsTrue(objects.TryAdd(GeometryObjectType.Point));
                Assert.IsFalse(objects.CanRedo);
                Assert.AreEqual(ImagePreviewStatus.Ready, store.TryOpen(asset, out var retained));
                retained.Dispose();

                // 原始对象已不引用该版本；粘贴仍恢复冻结版本，且生成新身份。
                Assert.IsTrue(objects.TryPasteClipboard());
                var pasted = (ImageObject)collection.GetSnapshot().Single(x => x.Id == objects.SelectedId.Value);
                Assert.AreNotEqual(id, pasted.Id);
                Assert.AreEqual(asset.ResourceId, pasted.Asset.ResourceId);
                Assert.AreEqual(asset.ContentVersion, pasted.Asset.ContentVersion);
            }
        }

        /// <summary>释放窗口先解绑协调器，重复释放不再接受编辑。</summary>
        [TestMethod]
        public void Editor_DisposeReleasesCoordinator()
        {
            var form = new ProjectEditorForm(message => true);
            var c = Field<ObjectListCoordinator>(form, "_objects");
            form.Dispose();
            form.Dispose();
            // 状态查询与实际编辑命令区别处理：已关闭状态可读，但协调器不得继续编辑。
            Assert.IsFalse(form.HasUnsavedWork);
            Assert.IsFalse(form.HasPendingEdits);
            Assert.IsFalse(form.HasEditorChanges);
            Assert.ThrowsException<ObjectDisposedException>(() => c.TrySelect(null));
        }

        #endregion

        #region 私有方法

        /// <summary>读取设计器及协调器字段，避免扩大宿主公开可写接口。</summary>
        private static T Field<T>(object owner, string name) =>
            (T)owner.GetType().GetField(name, BindingFlags.Instance | BindingFlags.NonPublic).GetValue(owner);

        /// <summary>模拟窗体和控件事件；不替代真实消息循环测试。</summary>
        private static void Invoke(object owner, string method, params object[] args) =>
            owner.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(owner, args);

        #endregion
    }
}
