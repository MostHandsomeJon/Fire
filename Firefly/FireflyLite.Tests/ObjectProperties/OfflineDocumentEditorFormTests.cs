using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Reflection;
using System.Runtime.ExceptionServices;
using System.Threading;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Application.UI.ControlStyle;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class OfflineDocumentEditorFormTests
    {
        [TestMethod]
        public void WindowStartsDisabledAndBindsTextDraft()
        {
            RunSta(form=>
            {
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                var title=Field<TextBox>(form,"_title");
                Assert.IsFalse(title.Enabled);
                Assert.IsFalse(Field<Button>(form,"_save").Enabled);
                editor.TryNew("Original");
                Call(form,"RefreshView","new");
                Assert.IsTrue(title.Enabled);
                Assert.AreEqual("Original",title.Text);
                title.Text="Edited";
                Field<TextBox>(form,"_notes").Text="notes";
                Assert.AreEqual("Edited",editor.DraftTitle);
                Assert.AreEqual("notes",editor.DraftNotes);
                Assert.AreEqual("Original",editor.Current.Title);
                Assert.IsTrue(Field<Button>(form,"_apply").Enabled);
                Assert.IsTrue(form.Text.EndsWith("*",StringComparison.Ordinal));
                Call(form,"ShowResult",editor.TryApplyDraft());
                Assert.AreEqual("Edited",editor.Current.Title);
                Assert.IsFalse(Field<Button>(form,"_apply").Enabled);
            });
        }

        [TestMethod]
        public void WindowSaveFailurePreservesFieldsAndSuccessResetsState()
        {
            InDirectory(dir=>RunSta(form=>
            {
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                editor.TryNew("Original");Call(form,"RefreshView","new");
                string path=Path.Combine(dir,"sample.odoc");
                Assert.AreEqual(true,Call(form,"SaveToPath",path,false));
                var title=Field<TextBox>(form,"_title");
                title.Text="Draft";
                Assert.AreEqual(false,Call(form,"SaveToPath",path,false));
                Assert.AreEqual("Draft",title.Text);
                Assert.AreEqual("Original",editor.Current.Title);
                Assert.IsTrue(editor.IsDirty);
                Assert.AreEqual(true,Call(form,"SaveToPath",path,true));
                Assert.AreEqual("Draft",OfflineDocumentFile.Open(path).Title);
                Assert.IsFalse(editor.IsDirty);
                Assert.IsFalse(Field<Button>(form,"_apply").Enabled);
            }));
        }

        [TestMethod]
        public void WindowImportPreviewAndDiscardReleaseSelection()
        {
            InDirectory(dir=>RunSta(form=>
            {
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                editor.TryNew("Original");Call(form,"RefreshView","new");
                string png=Path.Combine(dir,"image.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(png,ImageFormat.Png);
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",png));
                var list=Field<ListBox>(form,"_images");
                Assert.AreEqual(1,list.Items.Count);
                list.SelectedIndex=0;
                Call(form,"RefreshPreview");
                Assert.IsNotNull(Field<PictureBox>(form,"_preview").Image);
                Assert.AreEqual(0,editor.Current.Images.Resources.Count);
                Call(form,"ShowResult",editor.TryDiscardDraft());
                Assert.AreEqual(0,list.Items.Count);
                Assert.IsNull(Field<PictureBox>(form,"_preview").Image);
                Assert.IsFalse(Field<Button>(form,"_remove").Enabled);
            }));
        }

        /// <summary>确认窗口直接使用应用现有主题和公共控件，防止后续退回系统默认样式。</summary>
        [TestMethod]
        public void WindowReusesFireflyThemeAndSharedControls()
        {
            RunSta(form=>
            {
                Assert.AreEqual(FireflyTheme.WindowBack,form.BackColor);
                Assert.AreEqual(FireflyTheme.UiFont.Name,form.Font.Name);
                Assert.AreEqual(FireflyTheme.Text,form.ForeColor);
                Assert.IsInstanceOfType(Field<TextBox>(form,"_title"),typeof(InputTextBox));
                Assert.IsInstanceOfType(Field<TextBox>(form,"_notes"),typeof(InputTextBox));
                Assert.IsInstanceOfType(Field<ListBox>(form,"_images"),typeof(ItemListBox));
                Assert.IsInstanceOfType(Field<Button>(form,"_save"),typeof(PrimaryButton));
                Assert.IsInstanceOfType(Field<Button>(form,"_saveAs"),typeof(SecondaryButton));
                Assert.AreEqual(FireflyTheme.ContentBack,Field<TextBox>(form,"_notes").BackColor);
                Assert.AreEqual(FireflyTheme.ContentBack,Field<PictureBox>(form,"_preview").BackColor);
                // 辅助访问名称明确表达控件职责，不依赖相邻标签或默认控件名称。
                Assert.AreEqual("文档名称",Field<TextBox>(form,"_title").AccessibleName);
                Assert.AreEqual("文字说明",Field<TextBox>(form,"_notes").AccessibleName);
                Assert.AreEqual("图片资源列表",Field<ListBox>(form,"_images").AccessibleName);
                Assert.AreEqual("当前文档路径",Field<TextBox>(form,"_filePath").AccessibleName);
            });
        }

        /// <summary>检查早期图片资源窗口是否直接复用公共主题及控件。</summary>
        [TestMethod]
        public void LibraryWindowReusesFireflyThemeAndSharedControls()
        {
            RunSta(unused=>
            {
                using(var form=new OfflineImageLibraryForm())
                {
                    // 1、检查实际窗体背景及公共字体。
                    Assert.AreEqual(FireflyTheme.WindowBack,form.BackColor);
                    Assert.AreEqual(FireflyTheme.UiFont.Name,form.Font.Name);
                    // 2、检查实际控件类型，而非只比较颜色常量。
                    foreach(var pair in new[]{
                        Tuple.Create("_title",typeof(InputTextBox)),
                        Tuple.Create("_list",typeof(DetailListView)),
                        Tuple.Create("_save",typeof(PrimaryButton)),
                        Tuple.Create("_skipDuplicates",typeof(FlatCheckBox)),
                        Tuple.Create("_progress",typeof(TaskProgressBar))})
                    {
                        var control=typeof(OfflineImageLibraryForm).GetField(pair.Item1,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);
                        Assert.IsInstanceOfType(control,pair.Item2);
                    }
                }
            });
        }


        /// <summary>验证原生文件选择器配置、文件快捷键、文字编辑按键及未保存确认分支的状态保护。</summary>
        [TestMethod]
        public void WindowShortcutsUseExistingActionsAndProtectTextKeys()
        {
            InDirectory(dir=>RunSta(form=>
            {
                // 0、检查生产代码实际创建的原生对话框配置，不弹出真实对话框。
                //    三种读取入口必须使用不同过滤条件、单文件模式和统一的目录恢复设置。
                VerifyFileDialogOptions();

                // 1、无文档时保存快捷键应被消费，但不打开文件对话框。
                Assert.AreEqual(true,Call(form,"TryHandleShortcut",Keys.Control|Keys.S));
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                Assert.IsFalse(editor.HasDocument);
                editor.TryNew("Original");Call(form,"RefreshView","new");
                string path=Path.Combine(dir,"sample.odoc");
                Assert.AreEqual(true,Call(form,"SaveToPath",path,false));
                // 2、应用只更新内存；保存快捷键才写入当前路径。
                Field<TextBox>(form,"_title").Text="Edited";
                Assert.AreEqual(true,Call(form,"TryHandleShortcut",Keys.Control|Keys.Enter));
                Assert.AreEqual("Edited",editor.Current.Title);
                Assert.AreEqual("Original",OfflineDocumentFile.Open(path).Title);
                Assert.AreEqual(true,Call(form,"TryHandleShortcut",Keys.Control|Keys.S));
                Assert.AreEqual("Edited",OfflineDocumentFile.Open(path).Title);
                Assert.IsFalse(editor.IsDirty);
                // 3、文本选择和删除按键不得被全局窗口命令吞掉。
                Assert.AreEqual(false,Call(form,"TryHandleShortcut",Keys.Control|Keys.A));
                Assert.AreEqual(false,Call(form,"TryHandleShortcut",Keys.Delete));
                Assert.AreEqual(false,Call(form,"TryHandleShortcut",Keys.Control|Keys.Z));
                Assert.AreEqual(false,Call(form,"TryHandleShortcut",Keys.Control|Keys.Y));

                // 3a、通过原生 EDIT 替换消息产生真实可撤销的普通文字编辑。
                //     未应用草稿时撤销至保存基线，草稿标记和字节计数应一并恢复。
                //     不通过 SendKeys 或输入法模拟，也不假定原生控件提供多级重做。
                var notes=Field<TextBox>(form,"_notes");
                var feedback=Field<Label>(form,"_textFeedback");
                var state=Field<Label>(form,"_state");
                var apply=Field<Button>(form,"_apply");
                var discard=Field<Button>(form,"_discard");
                byte[] savedBytes=File.ReadAllBytes(path);
                notes.SelectAll();
                SendEditMessage(notes.Handle,0x00C2,new IntPtr(1),"普通说明");
                Assert.AreEqual("普通说明",notes.Text);
                Assert.AreEqual(notes.Text,editor.DraftNotes);
                Assert.IsTrue(notes.CanUndo);
                Assert.IsTrue(editor.HasDraft);
                Assert.IsTrue(editor.IsDirty);
                Assert.IsTrue(apply.Enabled);
                Assert.IsTrue(discard.Enabled);
                StringAssert.Contains(state.Text,"有编辑草稿");
                Assert.IsTrue(feedback.Text.StartsWith("12 / ",StringComparison.Ordinal));

                // 3b、执行实际原生撤销，检查界面、草稿、正式快照和磁盘四者一致。
                notes.Undo();
                Assert.AreEqual(string.Empty,notes.Text);
                Assert.AreEqual(string.Empty,editor.DraftNotes);
                Assert.AreEqual(string.Empty,editor.Current.Notes);
                Assert.IsFalse(editor.HasDraft);
                Assert.IsFalse(editor.IsDirty);
                Assert.IsFalse(apply.Enabled);
                Assert.IsFalse(discard.Enabled);
                StringAssert.StartsWith(state.Text,"已保存");
                Assert.IsTrue(feedback.Text.StartsWith("0 / ",StringComparison.Ordinal));
                Assert.IsFalse(form.Text.EndsWith("*",StringComparison.Ordinal));
                CollectionAssert.AreEqual(savedBytes,File.ReadAllBytes(path));

                // 3c、应用与撤销不是同一概念：应用仅发布内存快照，原生撤销仍是文字编辑。
                //     撤销已应用的文字形成新的草稿，不能自动撤回正式快照或写入磁盘。
                notes.ClearUndo();
                notes.SelectAll();
                SendEditMessage(notes.Handle,0x00C2,new IntPtr(1),"第二份说明");
                Assert.IsTrue(notes.CanUndo);
                Assert.AreEqual(true,Call(form,"TryHandleShortcut",Keys.Control|Keys.Enter));
                Assert.AreEqual("第二份说明",editor.Current.Notes);
                Assert.IsFalse(editor.HasDraft);
                Assert.IsTrue(editor.IsDirty);
                Assert.IsTrue(notes.CanUndo);
                notes.Undo();
                Assert.AreEqual(string.Empty,notes.Text);
                Assert.AreEqual(string.Empty,editor.DraftNotes);
                Assert.AreEqual("第二份说明",editor.Current.Notes);
                Assert.IsTrue(editor.HasDraft);
                Assert.IsTrue(editor.IsDirty);
                Assert.IsTrue(apply.Enabled);
                Assert.IsTrue(discard.Enabled);
                CollectionAssert.AreEqual(savedBytes,File.ReadAllBytes(path));

                // 3d、放弃草稿恢复已应用文字；替换文本必须清除旧原生撤销历史。
                //     再恢复已保存基线，确认后续独立的未保存确认测试仍使用原始文件。
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryDiscardDraft()));
                Assert.AreEqual("第二份说明",notes.Text);
                Assert.IsFalse(notes.CanUndo);
                Assert.IsFalse(editor.HasDraft);
                Assert.IsTrue(editor.IsDirty);
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryReload(true)));
                Assert.AreEqual(string.Empty,notes.Text);
                Assert.IsFalse(notes.CanUndo);
                Assert.IsFalse(editor.IsDirty);
                CollectionAssert.AreEqual(savedBytes,File.ReadAllBytes(path));

                // 4、存在未保存内容时，取消、关闭或未知确认结果必须拒绝离开。
                //    使用已有保存路径，避免测试弹出真实文件选择窗口。
                var title=Field<TextBox>(form,"_title");
                title.Text="Pending";
                var current=editor.Current;
                foreach(var choice in new[]{DialogResult.Cancel,DialogResult.None,DialogResult.Abort})
                {
                    Assert.AreEqual(false,Call(form,"ResolveLeaveChoice",choice));
                    Assert.AreSame(current,editor.Current);
                    Assert.AreEqual("Pending",editor.DraftTitle);
                    Assert.AreEqual("Edited",OfflineDocumentFile.Open(path).Title);
                    Assert.IsTrue(editor.IsDirty);
                }

                // 5、明确放弃只授权下一步离开，不提前清除草稿；
                //    若后续打开文件失败，原会话仍能继续编辑。
                Assert.AreEqual(true,Call(form,"ResolveLeaveChoice",DialogResult.No));
                Assert.AreSame(current,editor.Current);
                Assert.AreEqual("Pending",editor.DraftTitle);
                Assert.AreEqual(false,Call(form,"ShowResult",editor.TryOpen(Path.Combine(dir,"missing.odoc"),true)));
                Assert.AreSame(current,editor.Current);
                Assert.AreEqual("Pending",editor.DraftTitle);
                Assert.AreEqual(path,editor.FilePath);

                // 6、明确保存时，只有实际写入成功才允许离开。
                //    无效名称应保留草稿和磁盘基线；修正后通过同一入口保存。
                title.Text=string.Empty;
                Assert.AreEqual(false,Call(form,"ResolveLeaveChoice",DialogResult.Yes));
                Assert.AreSame(current,editor.Current);
                Assert.AreEqual(string.Empty,editor.DraftTitle);
                Assert.AreEqual("Edited",OfflineDocumentFile.Open(path).Title);
                Assert.IsTrue(editor.IsDirty);

                title.Text="Final";
                Assert.AreEqual(true,Call(form,"ResolveLeaveChoice",DialogResult.Yes));
                Assert.AreEqual("Final",OfflineDocumentFile.Open(path).Title);
                Assert.AreEqual("Final",editor.Current.Title);
                Assert.IsFalse(editor.IsDirty);
            }));
        }

        /// <summary>验证多字节文字长度反馈及无效输入保留。</summary>
        [TestMethod]
        public void WindowReportsUtf8LimitWithoutDiscardingDraft()
        {
            RunSta(form=>
            {
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                editor.TryNew("Original");Call(form,"RefreshView","new");
                var notes=Field<TextBox>(form,"_notes");
                var feedback=Field<Label>(form,"_textFeedback");
                // 1、中文三个 UTF-8 字节，不能按 UTF-16 字符数计算。
                notes.Text="界";
                Assert.IsTrue(feedback.Text.StartsWith("3 / ",StringComparison.Ordinal));
                // 2、超出字节上限仍保留用户草稿，正式快照不受影响。
                notes.Text=new string('界',OfflineDocument.MaxNotesBytes/3+1);
                Assert.IsTrue(feedback.Text.Contains("超出上限"));
                Assert.AreEqual(notes.Text,editor.DraftNotes);
                Assert.AreEqual(string.Empty,editor.Current.Notes);
                Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,editor.TryApplyDraft());
                // 3、修正文字后继续检查名称，而不是清除其他草稿内容。
                notes.Text="正常";
                Field<TextBox>(form,"_title").Text="";
                Assert.IsTrue(feedback.Text.Contains("名称无效"));
                Assert.AreEqual("正常",editor.DraftNotes);
                Field<TextBox>(form,"_title").Text="Original";
                Assert.IsFalse(feedback.Text.Contains("无效"));
            });
        }

        /// <summary>验证带有已保存资源及未保存草稿的窗口重复释放，清理会话及预览而不写入磁盘。</summary>
        [TestMethod]
        public void WindowDisposeCanBeRepeated()
        {
            InDirectory(dir=>RunSta(form=>
            {
                // 1、准备已保存的普通图片文档，并继续产生未保存的文字与图片草稿。
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                editor.TryNew("Original");Call(form,"RefreshView","new");
                string first=Path.Combine(dir,"first.png");
                string second=Path.Combine(dir,"second.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(first,ImageFormat.Png);
                using(var bitmap=new Bitmap(5,7))bitmap.Save(second,ImageFormat.Png);
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",first));
                string path=Path.Combine(dir,"sample.odoc");
                Assert.AreEqual(true,Call(form,"SaveToPath",path,false));
                Field<TextBox>(form,"_notes").Text="unsaved";
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",second));
                var preview=Field<PictureBox>(form,"_preview");
                Assert.IsNotNull(preview.Image);
                Assert.IsTrue(editor.IsDirty);
                Assert.AreEqual(2,editor.DraftImages.Count);

                // 1a、同一窗口内连续切换及取消选择，单独覆盖长于单次交互的资源生命周期。
                //      保留真实草稿、正式快照及磁盘基线，不通过反复导入增加资源数量。
                var list=Field<ListBox>(form,"_images");
                var details=Field<Label>(form,"_details");
                var notes=Field<TextBox>(form,"_notes");
                var tip=Field<ToolTip>(form,"_feedbackTip");
                var current=editor.Current;
                // 资源集合按 EntryName（含随机资源 ID）排序，不保证导入顺序。
                // 固定预期以实际文件身份为依据，不能用列表索引推断图片尺寸。
                var firstListedResource=editor.DraftImages[0];
                var secondListedResource=editor.DraftImages[1];
                CollectionAssert.AreEquivalent(new[]{"first.png","second.png"},
                    new[]{firstListedResource.Reference.FileName,secondListedResource.Reference.FileName});
                byte[] savedBytes=File.ReadAllBytes(path);
                byte[] firstBytes=File.ReadAllBytes(first);
                byte[] secondBytes=File.ReadAllBytes(second);
                notes.Select(1,3);
                const int selectionCycles=32;
                for(int cycle=0;cycle<selectionCycles;cycle++)
                {
                    // 每轮先取消选择，确认不残留旧预览或历史资源说明。
                    list.SelectedIndex=-1;
                    Assert.IsNull(preview.Image);
                    Assert.AreEqual("尚未选择图片资源。",details.Text);
                    Assert.AreEqual(details.Text,preview.AccessibleDescription);
                    Assert.AreEqual(details.Text,tip.GetToolTip(details));

                    // 依次选择两个已存在的静态资源，检查预览尺寸和身份。
                    for(int index=0;index<2;index++)
                    {
                        list.SelectedIndex=index;
                        var resource=editor.DraftImages[index];
                        Assert.AreSame(index==0?firstListedResource:secondListedResource,resource);
                        string name=resource.Reference.FileName;
                        Assert.IsTrue(name=="first.png"||name=="second.png","未知图片身份");
                        Assert.IsNotNull(preview.Image);
                        // 两张原始测试图片尺寸不同，按文件身份核对预览而非随机排序位置。
                        Assert.AreEqual(name=="first.png"?2:5,preview.Image.Width);
                        Assert.AreEqual(name=="first.png"?3:7,preview.Image.Height);
                        StringAssert.Contains(details.Text,name);
                        Assert.AreEqual(details.Text,preview.AccessibleDescription);
                        Assert.AreEqual(details.Text,tip.GetToolTip(details));
                        // 同一不可变资源的重复刷新不得重新生成位图。
                        var shown=preview.Image;
                        Call(form,"RefreshPreview");
                        Assert.AreSame(shown,preview.Image);
                    }

                    // 每轮保持未保存文字、选区、正式文档和资源数量不变。
                    Assert.AreSame(current,editor.Current);
                    Assert.AreEqual(2,list.Items.Count);
                    Assert.AreEqual(2,editor.DraftImages.Count);
                    Assert.AreEqual("unsaved",editor.DraftNotes);
                    Assert.AreEqual("unsaved",notes.Text);
                    Assert.AreEqual(1,notes.SelectionStart);
                    Assert.AreEqual(3,notes.SelectionLength);
                    Assert.IsTrue(editor.IsDirty);
                }
                // 1b、逐字节比较三个实际临时文件，确认纯显示操作未写入磁盘。
                CollectionAssert.AreEqual(savedBytes,File.ReadAllBytes(path));
                CollectionAssert.AreEqual(firstBytes,File.ReadAllBytes(first));
                CollectionAssert.AreEqual(secondBytes,File.ReadAllBytes(second));

                // 2、模拟宿主最终释放窗口，继续保留窗体及编辑服务引用以检查清理结果。
                //    Dispose 不替代正常关闭时的用户确认，不应弹窗或自动写入文件。
                form.Dispose();
                form.Dispose();
                Assert.IsTrue(form.IsDisposed);
                Assert.IsNull(preview.Image);
                Assert.IsFalse(editor.HasDocument);
                Assert.IsNull(editor.Current);
                Assert.IsNull(editor.FilePath);
                Assert.AreEqual(0,editor.DraftImages.Count);
                Assert.AreEqual(string.Empty,editor.DraftNotes);
                Assert.IsFalse(editor.IsDirty);

                // 3、磁盘仅包含最后成功保存的内容，外部原始图片均仍存在。
                var saved=OfflineDocumentFile.Open(path);
                Assert.AreEqual(string.Empty,saved.Notes);
                Assert.AreEqual(1,saved.Images.Resources.Count);
                Assert.IsTrue(File.Exists(first));
                Assert.IsTrue(File.Exists(second));

                // 4、继续在同一 STA 线程重复创建和释放独立窗口。
                //    使用同一已保存文件，避免将不断增加的磁盘样本误计为窗口资源增长。
                MeasureRepeatedWindowLifecycle(path,second);
            }));
        }

        /// <summary>验证不同客户区尺寸下公共背景、操作行换行、按钮字体尺寸及长反馈布局保护；不模拟系统 DPI。</summary>
        [TestMethod]
        public void WindowLongFeedbackPreservesBoundedLayout()
        {
            RunSta(form=>
            {
                // 1、按两种窗口客户区尺寸执行实际 WinForms 布局；不模拟系统 DPI。
                var notes=Field<TextBox>(form,"_notes");
                var preview=Field<PictureBox>(form,"_preview");
                var details=Field<Label>(form,"_details");
                var status=Field<Label>(form,"_status");
                var tip=Field<ToolTip>(form,"_feedbackTip");
                foreach(var size in new[]{new Size(1080,680),new Size(780,500)})
                {
                    form.ClientSize=size;
                    form.PerformLayout();
                    // 2、递归检查实际控件树，确保各层布局使用公共主题，操作按钮完整保留。
                    int actionRows=0;
                    int actionButtons=0;
                    VerifyThemeLayout(form,ref actionRows,ref actionButtons);
                    Assert.AreEqual(3,actionRows,"工具栏、文字操作区和图片操作区应使用统一布局。");
                    Assert.AreEqual(13,actionButtons,"窗口缩放不能丢失操作按钮。");
                    // 3、记录长提示写入前的编辑区边界。
                    var notesBefore=notes.Bounds;
                    var previewBefore=preview.Bounds;
                    string longText=new string('界',255);
                    details.Text=longText;
                    status.Text=longText+"；文件操作失败。";
                    form.PerformLayout();
                    // 4、固定高度与省略号防止长反馈撑开列宽；完整文本仍可查询。
                    Assert.IsFalse(details.AutoSize);
                    Assert.IsTrue(details.AutoEllipsis);
                    Assert.IsTrue(status.AutoEllipsis);
                    Assert.AreEqual(details.Text,tip.GetToolTip(details));
                    Assert.AreEqual(status.Text,tip.GetToolTip(status));
                    Assert.AreEqual(notesBefore,notes.Bounds);
                    Assert.AreEqual(previewBefore,preview.Bounds);
                    Assert.IsTrue(notes.Width>0&&notes.Height>0);
                    Assert.IsTrue(preview.Width>0&&preview.Height>0);
                    details.Text=string.Empty;
                    status.Text=string.Empty;
                }
            });
        }

        /// <summary>验证路径框和完整悬停提示同步，只展示成功保存的路径，失败或关闭时不残留错误路径。</summary>
        [TestMethod]
        public void WindowShowsOnlyCommittedFilePath()
        {
            InDirectory(dir=>RunSta(form=>
            {
                // 1、空白窗口无路径，新建文档显示尚未保存。
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                var field=Field<TextBox>(form,"_filePath");
                var tip=Field<ToolTip>(form,"_feedbackTip");
                Assert.IsTrue(field.ReadOnly);
                Assert.IsInstanceOfType(field,typeof(InputTextBox));
                Assert.AreEqual(string.Empty,field.Text);
                Assert.IsTrue(string.IsNullOrEmpty(tip.GetToolTip(field)));
                editor.TryNew("Original");Call(form,"RefreshView","new");
                Assert.IsTrue(field.Text.Contains("尚未指定路径"));
                Assert.AreEqual(field.Text,tip.GetToolTip(field));
                // 2、保存较长名称的普通文档，验证提示保留完整路径而非截断后的显示文本。
                string path=Path.Combine(dir,new string('a',80)+".odoc");
                Assert.AreEqual(true,Call(form,"SaveToPath",path,false));
                Assert.AreEqual(path,field.Text);
                Assert.AreEqual(path,tip.GetToolTip(field));
                // 3、失败的另存为保留现有路径与提示，不能展示未成功保存的候选路径。
                Assert.AreEqual(false,Call(form,"SaveToPath",Path.Combine(dir,"missing","new.odoc"),false));
                Assert.AreEqual(path,field.Text);
                Assert.AreEqual(path,tip.GetToolTip(field));
                // 4、关闭文档后同步清理路径及提示，不残留前一文档信息。
                Call(form,"ShowResult",editor.TryClose(true));
                Assert.AreEqual(string.Empty,field.Text);
                Assert.IsTrue(string.IsNullOrEmpty(tip.GetToolTip(field)));
            }));
        }

        /// <summary>验证同一文档重载时按资源身份恢复选择，切换文档时清除选择与预览。</summary>
        [TestMethod]
        public void WindowPreservesSelectionAcrossReloadOnlyForSameDocument()
        {
            InDirectory(dir=>RunSta(form=>
            {
                // 1、准备普通图片文档，并保存以便重新读取独立资源对象。
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                editor.TryNew("Original");Call(form,"RefreshView","new");
                string png=Path.Combine(dir,"image.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(png,ImageFormat.Png);
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",png));
                string path=Path.Combine(dir,"sample.odoc");
                Assert.AreEqual(true,Call(form,"SaveToPath",path,false));
                var list=Field<ListBox>(form,"_images");
                list.SelectedIndex=0;
                var before=editor.DraftImages[0];
                // 2、重新加载产生新资源实例，但稳定身份相同，选择和预览应恢复。
                Call(form,"ShowResult",editor.TryReload(true));
                Assert.AreNotSame(before,editor.DraftImages[0]);
                Assert.AreEqual(0,list.SelectedIndex);
                Assert.IsNotNull(Field<PictureBox>(form,"_preview").Image);
                // 3、切换至新文档后清空选择和旧位图。
                Call(form,"ShowResult",editor.TryNew("Other",true));
                Assert.AreEqual(-1,list.SelectedIndex);
                Assert.IsNull(Field<PictureBox>(form,"_preview").Image);
            }));
        }

        /// <summary>验证同文档保留文字编辑状态，跨文档即使文字相同也清除选区及原生撤销记录。</summary>
        [TestMethod]
        public void WindowUnchangedTextRefreshPreservesSelection()
        {
            RunSta(form=>
            {
                // 1、建立文档并输入文本，选择其中一段。
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                editor.TryNew("Original");Call(form,"RefreshView","new");
                var notes=Field<TextBox>(form,"_notes");
                notes.Text="abcdef";
                notes.Select(2,3);
                // 2、应用草稿仅改变会话基线，控件文本不变，不应重置选区。
                Call(form,"ShowResult",editor.TryApplyDraft());
                Assert.AreEqual(2,notes.SelectionStart);
                Assert.AreEqual(3,notes.SelectionLength);
                // 3、使用 Windows EDIT 控件的真实替换消息创建可撤销记录，
                //    不依赖剪贴板、实际键盘焦点或 SendKeys 的消息循环时序。
                var title=Field<TextBox>(form,"_title");
                title.SelectAll();
                SendEditMessage(title.Handle,0x00C2,new IntPtr(1),"Other");
                Assert.AreEqual("Other",title.Text);
                Assert.IsTrue(title.CanUndo,"测试前置条件：原生输入框必须存在撤销记录。");
                title.Select(1,2);
                Call(form,"ShowResult",editor.TryApplyDraft());
                Assert.AreEqual(1,title.SelectionStart);
                Assert.AreEqual(2,title.SelectionLength);
                Assert.IsTrue(title.CanUndo,"同文档无变化刷新不应清除原生撤销记录。");

                // 4、新文档名称恰好与旧文档一致，必须清除旧选区和撤销记录，
                //    而不能依赖 Text 重新赋值产生的隐式清理。
                Call(form,"ShowResult",editor.TryNew("Other",true));
                Assert.AreEqual("Other",title.Text);
                Assert.AreEqual(0,title.SelectionStart);
                Assert.AreEqual(0,title.SelectionLength);
                Assert.IsFalse(title.CanUndo);
                Assert.AreEqual(string.Empty,notes.Text);
                Assert.AreEqual(0,notes.SelectionLength);

                // 5、原生整段赋值与清空应同步当前草稿，不依赖普通 TextChanged 通知。
                //    此处仅验证原生消息路径，不模拟真实输入法或 UI Automation。
                var feedback=Field<Label>(form,"_textFeedback");
                var apply=Field<Button>(form,"_apply");
                var current=editor.Current;
                Assert.AreNotEqual(IntPtr.Zero,SendEditMessage(notes.Handle,0x000C,IntPtr.Zero,"测试文字"));
                Assert.AreEqual("测试文字",notes.Text);
                Assert.AreEqual(notes.Text,editor.DraftNotes);
                Assert.IsTrue(feedback.Text.StartsWith("12 / ",StringComparison.Ordinal));
                Assert.IsTrue(apply.Enabled);
                Assert.AreNotEqual(IntPtr.Zero,SendEditMessage(notes.Handle,0x000C,IntPtr.Zero,string.Empty));
                Assert.AreEqual(string.Empty,notes.Text);
                Assert.AreEqual(string.Empty,editor.DraftNotes);
                Assert.IsTrue(feedback.Text.StartsWith("0 / ",StringComparison.Ordinal));
                Assert.IsFalse(editor.HasDraft);
                Assert.IsFalse(apply.Enabled);
                Assert.AreSame(current,editor.Current);

                // 6、先应用非空说明，再用原生消息创建不同草稿。
                //    放弃时由正式快照恢复文字，程序化刷新不可产生新的草稿。
                const string applied="已应用说明";
                Assert.AreNotEqual(IntPtr.Zero,SendEditMessage(notes.Handle,0x000C,IntPtr.Zero,applied));
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryApplyDraft()));
                Assert.AreEqual(applied,editor.Current.Notes);
                current=editor.Current;
                Assert.AreNotEqual(IntPtr.Zero,SendEditMessage(notes.Handle,0x000C,IntPtr.Zero,"未应用说明"));
                Assert.AreEqual("未应用说明",editor.DraftNotes);
                Assert.AreEqual(applied,editor.Current.Notes);
                Assert.IsTrue(editor.HasDraft);
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryDiscardDraft()));
                Assert.AreSame(current,editor.Current);
                Assert.AreEqual(applied,notes.Text);
                Assert.AreEqual(applied,editor.DraftNotes);
                Assert.IsFalse(editor.HasDraft);
                Assert.IsFalse(apply.Enabled);
                Assert.IsFalse(notes.CanUndo);
                Assert.IsTrue(feedback.Text.StartsWith("15 / ",StringComparison.Ordinal));

                // 7、切换至同名新文档，检查显示身份变化及旧文字隔离。
                //    再次原生赋值只能更新新文档草稿，旧不可变快照仍保留原文。
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryNew("Other",true)));
                Assert.AreNotEqual(current.DocumentId,editor.Current.DocumentId);
                Assert.AreEqual(string.Empty,notes.Text);
                Assert.AreEqual(string.Empty,editor.DraftNotes);
                Assert.IsFalse(editor.HasDraft);
                Assert.IsFalse(notes.CanUndo);
                Assert.IsTrue(feedback.Text.StartsWith("0 / ",StringComparison.Ordinal));
                Assert.AreNotEqual(IntPtr.Zero,SendEditMessage(notes.Handle,0x000C,IntPtr.Zero,"新文档"));
                Assert.AreEqual("新文档",editor.DraftNotes);
                Assert.AreEqual(string.Empty,editor.Current.Notes);
                Assert.AreEqual(applied,current.Notes);
                Assert.IsTrue(editor.HasDraft);

                // 8、关闭会话后无可写草稿。再次新建必须清理历史输入及状态反馈。
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryClose(true)));
                Assert.IsFalse(editor.HasDocument);
                Assert.AreEqual(string.Empty,notes.Text);
                Assert.AreEqual(string.Empty,feedback.Text);
                Assert.IsFalse(apply.Enabled);
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryNew("Fresh")));
                Assert.AreEqual(string.Empty,notes.Text);
                Assert.AreEqual(string.Empty,editor.DraftNotes);
                Assert.IsFalse(editor.HasDraft);
                Assert.IsTrue(feedback.Text.StartsWith("0 / ",StringComparison.Ordinal));
            });
        }

        /// <summary>验证文件检查、独占文件锁、异常反馈、草稿保护及冲突恢复的连续交互；文件检查保持只读。</summary>
        [TestMethod]
        public void WindowFileCheckPreservesDraftAndSelectionOnExternalChange()
        {
            InDirectory(dir=>RunSta(form=>
            {
                // 1、建立普通文档，未保存之前不允许触发工具栏文件检查。
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                var check=Field<Button>(form,"_checkFile");
                var status=Field<Label>(form,"_status");
                Assert.IsInstanceOfType(check,typeof(SecondaryButton));
                Assert.IsFalse(check.Enabled);
                editor.TryNew("Original");Call(form,"RefreshView","new");
                Assert.IsFalse(check.Enabled);
                // 保存一张静态图片作为磁盘基线，之后的图片变更只进入草稿。
                string firstImage=Path.Combine(dir,"first.png");
                string secondImage=Path.Combine(dir,"second.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(firstImage,ImageFormat.Png);
                using(var bitmap=new Bitmap(5,7))bitmap.Save(secondImage,ImageFormat.Png);
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",firstImage));
                string path=Path.Combine(dir,"sample.odoc");
                Assert.AreEqual(true,Call(form,"SaveToPath",path,false));
                Assert.IsTrue(check.Enabled);

                // 2、检查无外部变化时只报告磁盘基线，不将未保存文字草稿误报为已保存。
                var notes=Field<TextBox>(form,"_notes");
                notes.Text="abcdef";notes.Select(2,3);
                // 成功导入必须保留原文字选区，同时把预览切换至新资源。
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",secondImage));
                var list=Field<ListBox>(form,"_images");
                var preview=Field<PictureBox>(form,"_preview");
                Assert.AreEqual(2,list.Items.Count);
                // 资源快照可能按稳定身份排序，不能假定新图片一定处于第二个位置。
                Assert.IsTrue(list.SelectedIndex>=0,"导入成功后应选中本次资源。");
                Assert.AreEqual("second.png",editor.DraftImages[list.SelectedIndex].Reference.FileName);
                Assert.AreEqual(5,preview.Image.Width);
                Assert.AreEqual(7,preview.Image.Height);
                Assert.AreEqual(2,notes.SelectionStart);
                Assert.AreEqual(3,notes.SelectionLength);
                var selected=list.SelectedItem;
                var displayed=preview.Image;
                var reference=editor.DraftImages[list.SelectedIndex].Reference;
                var current=editor.Current;
                Assert.AreEqual(1,current.Images.Resources.Count);
                Assert.AreEqual(OfflineImageDocumentResult.Success,Call(form,"CheckSavedFile"));
                Assert.IsTrue(status.Text.Contains("尚未保存"));
                Assert.IsTrue(editor.HasDraft);
                Assert.AreSame(current,editor.Current);
                Assert.AreEqual(2,notes.SelectionStart);
                Assert.AreEqual(3,notes.SelectionLength);

                Assert.AreSame(selected,list.SelectedItem);
                Assert.AreSame(displayed,preview.Image);

                // 3、真实 Windows 文件共享限制：独占打开正式文件后，检查、保存及重载均应失败。
                //    不使用模拟异常，且不将一般读写失败误报成已经确认的外部内容修改。
                var tip=Field<ToolTip>(form,"_feedbackTip");
                using(var locked=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.None))
                {
                    Assert.AreEqual(OfflineImageDocumentResult.IoFailure,Call(form,"CheckSavedFile"));
                    Assert.IsTrue(status.Text.Contains("文件读写失败"));
                    Assert.IsTrue(status.Text.Contains("是否被占用"));
                    Assert.IsTrue(status.Text.Contains("当前内容已保留"));
                    Assert.AreEqual(status.Text,tip.GetToolTip(status));
                    Assert.AreEqual(false,Call(form,"SaveToPath",path,true));
                    Assert.IsTrue(status.Text.Contains("文件读写失败"));
                    var reload=editor.TryReload(true);
                    Assert.AreEqual(OfflineImageDocumentResult.IoFailure,reload);
                    Assert.AreEqual(false,Call(form,"ShowResult",reload));
                    Assert.AreSame(current,editor.Current);
                    Assert.AreSame(selected,list.SelectedItem);
                    Assert.AreSame(displayed,preview.Image);
                    Assert.AreEqual("abcdef",editor.DraftNotes);
                    Assert.AreEqual(2,editor.DraftImages.Count);
                    Assert.AreEqual(2,notes.SelectionStart);
                    Assert.AreEqual(3,notes.SelectionLength);
                    Assert.AreEqual(path,Field<TextBox>(form,"_filePath").Text);
                    Assert.IsTrue(editor.IsDirty);
                }

                // 4、锁解除后重新检查磁盘基线，保留草稿；失败操作不得写入正式文件。
                Assert.AreEqual(OfflineImageDocumentResult.Success,Call(form,"CheckSavedFile"));
                Assert.IsTrue(status.Text.Contains("尚未保存"));
                Assert.AreEqual(string.Empty,OfflineDocumentFile.Open(path).Notes);
                Assert.AreEqual(1,OfflineDocumentFile.Open(path).Images.Resources.Count);
                Assert.AreSame(displayed,preview.Image);

                // 5、由另一个普通文档会话改写同一路径；检查与保存均不得覆盖外部内容。
                var external=new OfflineDocumentEditor();
                Assert.AreEqual(OfflineImageDocumentResult.Success,external.TryOpen(path));
                external.TryEditText("External","external notes");
                Assert.AreEqual(OfflineImageDocumentResult.Success,external.TrySave(true));
                Assert.AreEqual(OfflineImageDocumentResult.ExternalChange,Call(form,"CheckSavedFile"));
                Assert.IsTrue(status.Text.Contains("当前内容已保留"));
                Assert.AreEqual(false,Call(form,"SaveToPath",path,true));
                Assert.AreEqual("External",OfflineDocumentFile.Open(path).Title);
                Assert.AreSame(current,editor.Current);
                Assert.AreEqual("abcdef",editor.DraftNotes);
                Assert.AreEqual(path,Field<TextBox>(form,"_filePath").Text);
                Assert.AreEqual(2,notes.SelectionStart);
                Assert.AreEqual(3,notes.SelectionLength);

                // 冲突反馈不能重建列表或重新解码预览，也不能把图片草稿提前应用。
                Assert.AreSame(selected,list.SelectedItem);
                Assert.AreSame(displayed,preview.Image);
                Assert.AreEqual(2,editor.DraftImages.Count);
                Assert.AreEqual(1,editor.Current.Images.Resources.Count);

                // 6、另存为成功后切换至新保存基线，重新检查应恢复正常。
                string second=Path.Combine(dir,"second.odoc");
                Assert.AreEqual(true,Call(form,"SaveToPath",second,false));
                Assert.AreEqual(OfflineImageDocumentResult.Success,Call(form,"CheckSavedFile"));
                Assert.IsFalse(editor.IsDirty);
                Assert.AreEqual("abcdef",OfflineDocumentFile.Open(second).Notes);
                Assert.AreEqual("External",OfflineDocumentFile.Open(path).Title);
                Assert.AreEqual(1,OfflineDocumentFile.Open(path).Images.Resources.Count);
                Assert.AreEqual(2,OfflineDocumentFile.Open(second).Images.Resources.Count);
                Assert.AreEqual(second,Field<TextBox>(form,"_filePath").Text);
                Assert.AreEqual(2,notes.SelectionStart);
                Assert.AreEqual(3,notes.SelectionLength);

                // 7、重新读取同一文档后，按稳定资源身份恢复图片选择而非旧对象引用。
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryReload(true)));
                Assert.IsTrue(list.SelectedIndex>=0,"重载后必须恢复原图片身份。");
                var restored=editor.DraftImages[list.SelectedIndex];
                Assert.AreEqual(reference.ResourceId,restored.Reference.ResourceId);
                Assert.AreEqual(reference.ContentVersion,restored.Reference.ContentVersion);
                Assert.AreEqual(5,preview.Image.Width);
                Assert.AreEqual(7,preview.Image.Height);

                // 8、移除仅修改草稿；放弃后恢复保存基线，最后关闭清除全部显示状态。
                Assert.AreEqual(true,Call(form,"RemoveConfirmedResource",restored));
                Assert.AreEqual(0,list.SelectedIndex);
                Assert.AreEqual(2,preview.Image.Width);
                Assert.AreEqual(1,editor.DraftImages.Count);
                Assert.AreEqual(2,editor.Current.Images.Resources.Count);
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryDiscardDraft()));
                Assert.AreEqual(2,list.Items.Count);
                Assert.IsFalse(editor.IsDirty);
                Assert.IsTrue(File.Exists(firstImage));
                Assert.IsTrue(File.Exists(secondImage));
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryClose(true)));
                Assert.AreEqual(0,list.Items.Count);
                Assert.IsNull(preview.Image);
                Assert.IsFalse(check.Enabled);
                Assert.AreEqual(string.Empty,Field<TextBox>(form,"_filePath").Text);
            }));
        }

        /// <summary>验证图片资源身份、真实导入异常及失败后的预览和草稿一致性。</summary>
        [TestMethod]
        public void WindowImportSelectsExactResourceAndFailurePreservesPreview()
        {
            InDirectory(dir=>RunSta(form=>
            {
                // 1、建立两张同名但不同目录的普通静态图片，验证不能依靠文件名定位。
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                editor.TryNew("Original");Call(form,"RefreshView","new");
                string first=Path.Combine(dir,"image.png");
                string sub=Path.Combine(dir,"other");Directory.CreateDirectory(sub);
                string second=Path.Combine(sub,"image.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(first,ImageFormat.Png);
                using(var bitmap=new Bitmap(5,7))bitmap.Save(second,ImageFormat.Png);
                var list=Field<ListBox>(form,"_images");
                var preview=Field<PictureBox>(form,"_preview");

                // 2、首次及后续成功导入均选中本次生成的资源，预览尺寸与实际图片对应。
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",first));
                Assert.AreEqual(2,preview.Image.Width);
                Assert.AreEqual(3,preview.Image.Height);
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",second));
                Assert.AreEqual(5,preview.Image.Width);
                Assert.AreEqual(7,preview.Image.Height);
                Assert.AreEqual(2,list.Items.Count);
                var selected=list.SelectedItem;
                var displayed=preview.Image;

                // 3、建立真实失败样本：空图片、扩展名与实际格式不符的图片、未支持格式及缺失文件。
                //    空文件和格式不符具有确定的状态，不依赖 GDI+ 对任意损坏字节的异常分类。
                string empty=Path.Combine(dir,"empty.png");
                string mismatch=Path.Combine(dir,"mismatch.jpg");
                string unsupported=Path.Combine(dir,"unsupported.txt");
                File.WriteAllBytes(empty,new byte[0]);
                File.Copy(first,mismatch);
                File.WriteAllText(unsupported,"ordinary text");
                var notes=Field<TextBox>(form,"_notes");
                var status=Field<Label>(form,"_status");
                var tip=Field<ToolTip>(form,"_feedbackTip");
                notes.Text="abcdef";notes.Select(1,3);
                var current=editor.Current;
                var resource=editor.DraftImages[list.SelectedIndex];
                var cases=new[]
                {
                    Tuple.Create(Path.Combine(dir,"missing.png"),ImagePreviewStatus.Failed,"图片文件读取失败"),
                    Tuple.Create(empty,ImagePreviewStatus.InvalidContent,"图片内容无效"),
                    Tuple.Create(mismatch,ImagePreviewStatus.FormatMismatch,"图片资源格式不一致"),
                    Tuple.Create(unsupported,ImagePreviewStatus.AdapterUnavailable,"当前图片格式不受支持")
                };

                // 4、每次失败均验证实际状态及完整反馈，并保持已有资源身份、正式文档和文字选区。
                foreach(var item in cases)
                {
                    Assert.AreEqual(item.Item2,Call(form,"ImportPath",item.Item1));
                    Assert.IsTrue(status.Text.Contains(item.Item3));
                    Assert.IsTrue(status.Text.Contains("当前内容已保留"));
                    Assert.AreEqual(status.Text,tip.GetToolTip(status));
                    Assert.AreSame(selected,list.SelectedItem);
                    Assert.AreSame(displayed,preview.Image);
                    Assert.AreSame(resource,editor.DraftImages[list.SelectedIndex]);
                    Assert.AreSame(current,editor.Current);
                    Assert.AreEqual(2,editor.DraftImages.Count);
                    Assert.AreEqual("abcdef",editor.DraftNotes);
                    Assert.AreEqual(1,notes.SelectionStart);
                    Assert.AreEqual(3,notes.SelectionLength);
                }

                // 5、真实文件独占锁下拒绝导入，不新增资源；解除锁后可再次导入原文件。
                using(var locked=new FileStream(first,FileMode.Open,FileAccess.Read,FileShare.None))
                {
                    Assert.AreEqual(ImagePreviewStatus.Failed,Call(form,"ImportPath",first));
                    Assert.IsTrue(status.Text.Contains("是否被占用"));
                    Assert.AreSame(selected,list.SelectedItem);
                    Assert.AreSame(displayed,preview.Image);
                    Assert.AreEqual(2,editor.DraftImages.Count);
                }
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",first));
                Assert.AreEqual(3,editor.DraftImages.Count);
                Assert.AreEqual(2,preview.Image.Width);
                Assert.AreEqual(3,preview.Image.Height);
                Assert.AreNotEqual(resource.Reference.ResourceId,editor.DraftImages[list.SelectedIndex].Reference.ResourceId);
                Assert.AreEqual(0,editor.Current.Images.Resources.Count);
                Assert.AreEqual("abcdef",editor.DraftNotes);
                Assert.AreEqual(1,notes.SelectionStart);
                Assert.AreEqual(3,notes.SelectionLength);

                // 6、复用真实桌面 M02 的固定普通文字和图片尺寸，补足成功导入后的
                //    多行内容、UTF-8 反馈及资源显示组合断言。这里通过 TextBox.Text
                //    触发托管事件，不代表实际输入法、剪贴板或 UI Automation 已通过。
                const string documentName="M02 验收文档";
                const string sampleNotes="第一行字\r\n第二行字";
                var title=Field<TextBox>(form,"_title");
                var feedback=Field<Label>(form,"_textFeedback");
                var details=Field<Label>(form,"_details");
                title.Text=documentName;

                // 6a、多行 EDIT 通过 WM_SETTEXT 赋值时可能不产生 EN_CHANGE。
                //     通过真实原生窗口消息覆盖该路径，不手动调用 TextEdited，
                //     不把消息测试冒充实际 UI Automation、键盘或输入法测试。
                Assert.AreNotEqual(IntPtr.Zero,SendEditMessage(notes.Handle,0x000C,IntPtr.Zero,"测试文字"));
                Assert.AreEqual("测试文字",notes.Text);
                Assert.AreEqual("测试文字",editor.DraftNotes);
                Assert.IsTrue(feedback.Text.StartsWith("12 / ",StringComparison.Ordinal));
                Assert.IsTrue(editor.HasDraft);

                // 6b、同一控件再次接受原生多行赋值，验证草稿实时同步后才导入图片。
                Assert.AreNotEqual(IntPtr.Zero,SendEditMessage(notes.Handle,0x000C,IntPtr.Zero,sampleNotes));
                Assert.AreEqual(sampleNotes,notes.Text);
                notes.Select(1,2);
                Assert.AreEqual(sampleNotes,editor.DraftNotes);
                Assert.IsTrue(feedback.Text.StartsWith("26 / ",StringComparison.Ordinal));

                // 7、生成独立的普通测试 PNG，检查本次选中的资源及真实尺寸。
                //    只比较本次实际生成的字节数，不假定其他电脑生成的 PNG 长度相同。
                string samplePath=Path.Combine(dir,"m02-test.png");
                using(var bitmap=new Bitmap(160,90))bitmap.Save(samplePath,ImageFormat.Png);
                long sampleLength=new FileInfo(samplePath).Length;
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",samplePath));
                Assert.AreEqual(4,list.Items.Count);
                Assert.AreEqual(documentName,title.Text);
                Assert.AreEqual(sampleNotes,notes.Text);
                Assert.AreEqual(sampleNotes,editor.DraftNotes);
                Assert.AreEqual(1,notes.SelectionStart);
                Assert.AreEqual(2,notes.SelectionLength);
                Assert.IsTrue(feedback.Text.StartsWith("26 / ",StringComparison.Ordinal));
                Assert.AreEqual(160,preview.Image.Width);
                Assert.AreEqual(90,preview.Image.Height);
                var expectedResource=editor.DraftImages[list.SelectedIndex];
                var expectedId=expectedResource.Reference.ResourceId;
                Assert.AreEqual("m02-test.png",expectedResource.Reference.FileName);
                Assert.AreEqual(sampleLength,(long)expectedResource.ByteLength);
                StringAssert.Contains(details.Text,"m02-test.png");

                // 8、应用草稿不写盘；成功保存才更新文件路径及干净状态。
                //    保留原有文档名称、说明和全部静态图片资源。
                string savedPath=Path.Combine(dir,"m02-roundtrip.odoc");
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryApplyDraft()));
                Assert.IsFalse(editor.HasDraft);
                Assert.IsTrue(editor.IsDirty);
                Assert.IsFalse(File.Exists(savedPath));
                Assert.AreEqual(sampleNotes,editor.Current.Notes);
                Assert.AreEqual(4,editor.Current.Images.Resources.Count);
                Assert.AreEqual(true,Call(form,"SaveToPath",savedPath,false));
                Assert.IsTrue(File.Exists(savedPath));
                Assert.IsFalse(editor.IsDirty);
                Assert.AreEqual(savedPath,Field<TextBox>(form,"_filePath").Text);

                // 9、关闭当前编辑会话再打开磁盘文件，不要求恢复旧窗口的临时选择。
                //    按稳定资源身份手动选择对应行，验证内容和预览从保存文件恢复。
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryClose(true)));
                Assert.AreEqual(0,list.Items.Count);
                Assert.IsNull(preview.Image);
                Assert.AreEqual(true,Call(form,"ShowResult",editor.TryOpen(savedPath)));
                Assert.AreEqual(documentName,title.Text);
                Assert.AreEqual(sampleNotes,notes.Text);
                Assert.AreEqual(sampleNotes,editor.DraftNotes);
                Assert.IsTrue(feedback.Text.StartsWith("26 / ",StringComparison.Ordinal));
                Assert.IsFalse(editor.IsDirty);
                Assert.AreEqual(4,list.Items.Count);
                Assert.AreEqual(-1,list.SelectedIndex);
                int sampleIndex=-1;
                for(int index=0;index<editor.DraftImages.Count;index++)
                {
                    if(editor.DraftImages[index].Reference.ResourceId==expectedId)
                    {
                        sampleIndex=index;
                        break;
                    }
                }
                Assert.IsTrue(sampleIndex>=0,"重开后应保留指定静态图片的稳定身份。");
                list.SelectedIndex=sampleIndex;
                Assert.IsNotNull(preview.Image);
                Assert.AreEqual(160,preview.Image.Width);
                Assert.AreEqual(90,preview.Image.Height);
                Assert.AreEqual(sampleLength,(long)editor.DraftImages[sampleIndex].ByteLength);
                StringAssert.Contains(details.Text,"m02-test.png");
                Assert.AreEqual(savedPath,Field<TextBox>(form,"_filePath").Text);
            }));
        }

        /// <summary>验证已经确认的草稿移除按显示顺序选择相邻资源，最后一项清空预览。</summary>
        [TestMethod]
        public void WindowConfirmedRemovalSelectsNeighborAndRetainsOriginalFiles()
        {
            InDirectory(dir=>RunSta(form=>
            {
                // 1、构造三个独立静态资源，正式文档保持空图片集合。
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                editor.TryNew("Original");Call(form,"RefreshView","new");
                for(int i=0;i<3;i++)
                {
                    string path=Path.Combine(dir,"image"+i+".png");
                    using(var bitmap=new Bitmap(2+i,3))bitmap.Save(path,ImageFormat.Png);
                    Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",path));
                }
                var list=Field<ListBox>(form,"_images");
                var preview=Field<PictureBox>(form,"_preview");

                // 2、选中中间项；确认后移除应优先选择其原下一项。
                list.SelectedIndex=1;
                var resources=editor.DraftImages;
                var removed=resources[1];
                var next=resources[2];
                Assert.AreEqual(true,Call(form,"RemoveConfirmedResource",removed));
                Assert.AreEqual(2,list.Items.Count);
                Assert.AreEqual(1,list.SelectedIndex);
                Assert.AreSame(next,editor.DraftImages[list.SelectedIndex]);

                // 3、重复传入失效资源必须拒绝；移除末尾项后应选择上一项。
                Assert.AreEqual(false,Call(form,"RemoveConfirmedResource",removed));
                Assert.AreEqual(true,Call(form,"RemoveConfirmedResource",next));
                Assert.AreEqual(0,list.SelectedIndex);
                Assert.IsNotNull(preview.Image);
                Assert.AreEqual(true,Call(form,"RemoveConfirmedResource",editor.DraftImages[0]));
                Assert.AreEqual(-1,list.SelectedIndex);
                Assert.IsNull(preview.Image);
                Assert.IsFalse(Field<Button>(form,"_remove").Enabled);

                // 4、移除只作用于草稿引用，原始文件和正式文档均不受影响。
                Assert.AreEqual(0,editor.Current.Images.Resources.Count);
                for(int i=0;i<3;i++)Assert.IsTrue(File.Exists(Path.Combine(dir,"image"+i+".png")));
            }));
        }

        /// <summary>发送 Windows 原生文本框编辑消息，仅用于 STA 回归中的真实撤销缓冲区验证。</summary>
        /// <param name="handle">已创建的输入控件句柄。</param>
        /// <param name="message">Windows EDIT 控件消息编号。</param>
        /// <param name="wParam">消息参数；EM_REPLACESEL 使用非零值允许撤销。</param>
        /// <param name="text">本次替换的普通文字。</param>
        /// <returns>原生消息返回值。</returns>
        [System.Runtime.InteropServices.DllImport("user32.dll", EntryPoint="SendMessageW",
            CharSet=System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern IntPtr SendEditMessage(IntPtr handle,uint message,IntPtr wParam,string text);

        /// <summary>递归检查普通文档窗口的布局容器背景、公共按钮类型及初始字体尺寸。</summary>
        /// <param name="parent">当前待检查的控件树节点。</param>
        /// <param name="actionRows">已发现的公共操作行数量。</param>
        /// <param name="actionButtons">已发现的公共操作按钮数量。</param>
        private static void VerifyThemeLayout(Control parent,ref int actionRows,ref int actionButtons)
        {
            // 1、检查实际布局容器的有效背景，而非重新定义颜色常量。
            if(parent is TableLayoutPanel||parent is FlowLayoutPanel)
                Assert.AreEqual(FireflyTheme.ContentBack,parent.BackColor,parent.GetType().Name);

            // 2、每个操作行均允许换行并随内容调整高度；检查所有实际按钮。
            if(parent is FlowLayoutPanel row)
            {
                actionRows++;
                Assert.IsTrue(row.AutoSize);
                Assert.IsTrue(row.WrapContents);
                foreach(Control child in row.Controls)
                {
                    Assert.IsTrue(child is PrimaryButton||child is SecondaryButton);
                    var button=(Button)child;
                    actionButtons++;
                    Assert.AreEqual(FireflyTheme.UiFont.Name,button.Font.Name);
                    Size measured=TextRenderer.MeasureText(button.Text,button.Font);
                    // 仅断言文字容纳空间，不把特定像素尺寸当作所有 DPI 的标准。
                    Assert.IsTrue(button.Width>=measured.Width,button.Text+" 宽度不足。");
                    Assert.IsTrue(button.Height>=measured.Height,button.Text+" 高度不足。");
                }
            }

            // 3、递归检查全部子容器；不读取文件、不改变窗口或文档状态。
            foreach(Control child in parent.Controls)
                VerifyThemeLayout(child,ref actionRows,ref actionButtons);
        }

        /// <summary>测量重复打开、导入、切换预览与释放窗口的短周期资源表现。</summary>
        /// <param name="documentPath">已经保存的普通文档路径，只读取不覆盖。</param>
        /// <param name="imagePath">用于生成未保存图片草稿的原始图片路径。</param>
        private static void MeasureRepeatedWindowLifecycle(string documentPath,string imagePath)
        {
            // 1、记录进程级内存样本。共享测试进程包含其他测试、JIT 和系统缓存，
            //    不强制 GC，不将内存差值直接解释为窗口泄漏或验收通过阈值。
            const int iterations=24;
            using(var process=System.Diagnostics.Process.GetCurrentProcess())
            {
                process.Refresh();
                long before=process.PrivateMemorySize64;
                long workingBefore=process.WorkingSet64;
                var elapsed=System.Diagnostics.Stopwatch.StartNew();

                // 2、逐次创建真实 WinForms 窗口并重建会话、生成及切换预览。
                //    每次独立释放后检查明确拥有的引用已清理，不依赖 GC 时序。
                for(int i=0;i<iterations;i++)
                {
                    using(var window=new OfflineDocumentEditorForm())
                    {
                        var editor=Field<OfflineDocumentEditor>(window,"_editor");
                        Assert.AreEqual(true,Call(window,"ShowResult",editor.TryOpen(documentPath)));
                        Assert.AreEqual(ImagePreviewStatus.Ready,Call(window,"ImportPath",imagePath));
                        var list=Field<ListBox>(window,"_images");
                        var preview=Field<PictureBox>(window,"_preview");
                        Assert.AreEqual(2,list.Items.Count);
                        for(int j=0;j<4;j++)
                        {
                            list.SelectedIndex=j%2;
                            Assert.IsNotNull(preview.Image);
                            // 按当前选中资源名称核对预览实际尺寸，避免依赖资源排序。
                            string name=editor.DraftImages[list.SelectedIndex].Reference.FileName;
                            Assert.IsTrue(name=="first.png"||name=="second.png");
                            Assert.AreEqual(name=="first.png"?2:5,preview.Image.Width);
                            Assert.AreEqual(name=="first.png"?3:7,preview.Image.Height);
                        }

                        // 3、创建未保存文字，随后显式释放；不弹出对话框或写入磁盘。
                        Field<TextBox>(window,"_notes").Text="cycle "+i;
                        Assert.IsTrue(editor.IsDirty);
                        window.Dispose();
                        Assert.IsTrue(window.IsDisposed);
                        Assert.IsNull(preview.Image);
                        Assert.IsFalse(editor.HasDocument);
                        Assert.IsNull(editor.Current);
                        Assert.AreEqual(0,editor.DraftImages.Count);
                    }
                }

                // 4、输出实际耗时及进程级内存观测值供 CI 日志/TRX 核对。
                //    该短周期程序化测试不等于实际桌面的长时间运行验收。
                elapsed.Stop();
                process.Refresh();
                Console.WriteLine("WINDOW_LIFECYCLE_SAMPLE Iterations={0} ElapsedMs={1} PrivateBefore={2} PrivateAfter={3} WorkingSetBefore={4} WorkingSetAfter={5}",
                    iterations,elapsed.ElapsedMilliseconds,before,process.PrivateMemorySize64,
                    workingBefore,process.WorkingSet64);
            }

            // 5、确认所有窗口释放均未改写已保存的正式内容或删除原始图片。
            var saved=OfflineDocumentFile.Open(documentPath);
            Assert.AreEqual(string.Empty,saved.Notes);
            Assert.AreEqual(1,saved.Images.Resources.Count);
            Assert.IsTrue(File.Exists(imagePath));
        }

        /// <summary>核对独立普通文档工具栏和反馈区域的辅助访问及完整提示。</summary>
        [TestMethod]
        public void Presentation_ToolbarAndFeedbackAccessibility()
        {
            RunSta(form=>
            {
                // 1、仅检查空白普通文档窗口的显示配置，不执行任何文件或资源操作。
                var root=(TableLayoutPanel)form.Controls[0];
                var content=(TableLayoutPanel)root.GetControlFromPosition(0,3);
                var left=(TableLayoutPanel)content.GetControlFromPosition(0,1);
                var right=(TableLayoutPanel)content.GetControlFromPosition(1,1);
                var rows=new[]{(FlowLayoutPanel)root.GetControlFromPosition(0,0),
                    (FlowLayoutPanel)left.GetControlFromPosition(0,5),
                    (FlowLayoutPanel)right.GetControlFromPosition(0,0)};
                // 两列分组标题只是只读说明，不能新增可聚焦操作入口或独占字体。
                var headers=new[]{(Label)content.GetControlFromPosition(0,0),
                    (Label)content.GetControlFromPosition(1,0)};
                var headerNames=new[]{"文档内容","图片资源"};
                for(int i=0;i<headers.Length;i++)
                {
                    var header=headers[i];
                    Assert.IsInstanceOfType(header,typeof(BodyLabel));
                    Assert.AreEqual(headerNames[i],header.Text);
                    Assert.AreEqual(header.Text,header.AccessibleName);
                    Assert.AreEqual(AccessibleRole.StaticText,header.AccessibleRole);
                    Assert.IsFalse(header.TabStop);
                    Assert.IsTrue(header.AutoEllipsis);
                    Assert.AreEqual(FireflyTheme.GridHeaderBack,header.BackColor);
                    Assert.AreEqual(FireflyTheme.GridHeaderText,header.ForeColor);
                    Assert.AreEqual(FireflyTheme.UiFont.Name,header.Font.Name);
                }
                Assert.AreEqual(FireflyTheme.Text,Field<Label>(form,"_status").ForeColor);
                var rowNames=new[]{"文档工具栏","文字编辑工具栏","图片资源工具栏"};
                var counts=new[]{9,2,2};
                for(int i=0;i<rows.Length;i++)
                {
                    Assert.AreEqual(rowNames[i],rows[i].AccessibleName);
                    Assert.AreEqual(FireflyTheme.ContentBack,rows[i].BackColor);
                    Assert.IsTrue(rows[i].AutoSize);
                    Assert.IsTrue(rows[i].WrapContents);
                    Assert.AreEqual(counts[i],rows[i].Controls.Count);
                    foreach(Button button in rows[i].Controls)
                    {
                        Assert.AreEqual(button.Text,button.AccessibleName);
                        Assert.AreEqual(FireflyTheme.UiFont.Name,button.Font.Name);
                    }
                }

                // 1a、验证同级导航索引、布局容器和静态说明均不成为额外焦点。
                //      此处只核对真实控件配置，不以静态断言代替桌面 Tab/Shift+Tab 操作。
                var pathRow=(TableLayoutPanel)root.GetControlFromPosition(0,2);
                foreach(var container in new Control[]{root,rows[0],pathRow,content,left,rows[1],right,rows[2]})
                    Assert.IsFalse(container.TabStop,container.GetType().Name);
                Assert.AreEqual(0,rows[0].TabIndex);
                Assert.AreEqual(2,pathRow.TabIndex);
                Assert.AreEqual(3,content.TabIndex);
                Assert.AreEqual(2,left.TabIndex);
                Assert.AreEqual(3,right.TabIndex);
                foreach(var row in rows)
                {
                    for(int index=0;index<row.Controls.Count;index++)
                    {
                        Assert.AreEqual(index,row.Controls[index].TabIndex);
                        Assert.IsTrue(row.Controls[index].TabStop);
                    }
                }
                var titleInput=Field<TextBox>(form,"_title");
                var notesInput=Field<TextBox>(form,"_notes");
                var imageList=Field<ListBox>(form,"_images");
                var pathInput=Field<TextBox>(form,"_filePath");
                Assert.AreEqual(1,pathInput.TabIndex);
                Assert.AreEqual(1,titleInput.TabIndex);
                Assert.AreEqual(3,notesInput.TabIndex);
                Assert.AreEqual(5,rows[1].TabIndex);
                Assert.AreEqual(0,rows[2].TabIndex);
                Assert.AreEqual(1,imageList.TabIndex);
                foreach(var input in new Control[]{pathInput,titleInput,notesInput,imageList})
                    Assert.IsTrue(input.TabStop);
                Assert.IsTrue(pathInput.ReadOnly);
                Assert.IsFalse(notesInput.AcceptsTab);
                Assert.IsFalse(Field<PictureBox>(form,"_preview").TabStop);
                foreach(var label in new[]{pathRow.GetControlFromPosition(0,0),
                    left.GetControlFromPosition(0,0),left.GetControlFromPosition(0,2)})
                    Assert.IsFalse(label.TabStop);

                // 1b、改变窗口宽度后仍保持显式导航顺序；不改变内容、命令或当前文档。
                form.ClientSize=new Size(780,500);
                form.PerformLayout();
                Assert.AreEqual(1,titleInput.TabIndex);
                Assert.AreEqual(3,notesInput.TabIndex);
                Assert.AreEqual(1,imageList.TabIndex);
                Assert.IsFalse(titleInput.Enabled);
                Assert.IsFalse(notesInput.Enabled);
                Assert.IsFalse(imageList.Enabled);

                // 2、核对四类反馈的只读显示配置及初始文字说明。
                var feedback=new[]{Field<Label>(form,"_state"),Field<Label>(form,"_status"),
                    Field<Label>(form,"_details"),Field<Label>(form,"_textFeedback")};
                var names=new[]{"文档状态","文档操作反馈","图片详情","文字说明反馈"};
                var tip=Field<ToolTip>(form,"_feedbackTip");
                var path=Field<TextBox>(form,"_filePath");
                for(int i=0;i<feedback.Length;i++)
                {
                    Assert.AreEqual(names[i],feedback[i].AccessibleName);
                    Assert.IsFalse(feedback[i].TabStop);
                    Assert.IsFalse(feedback[i].AutoSize);
                    Assert.IsTrue(feedback[i].AutoEllipsis);
                    Assert.AreEqual(feedback[i].Text,tip.GetToolTip(feedback[i]));
                    Assert.AreEqual(feedback[i].Text,feedback[i].AccessibleDescription);
                }
                Assert.IsTrue(path.ReadOnly);
                Assert.AreEqual(path.Text,path.AccessibleDescription);

                // 3、直接写入人工显示样本，验证完整提示及清空，不读取磁盘。
                //    不将这些人工文字解释为真实文件状态或图片预览结果。
                foreach(Control control in new Control[]{feedback[0],feedback[1],feedback[2],feedback[3],path})
                {
                    string sample="人工显示样本："+new string('字',120);
                    control.Text=sample;
                    Assert.AreEqual(sample,tip.GetToolTip(control));
                    Assert.AreEqual(sample,control.AccessibleDescription);
                    control.Text=string.Empty;
                    Assert.AreEqual(string.Empty,tip.GetToolTip(control));
                    Assert.AreEqual(string.Empty,control.AccessibleDescription);
                }

                // 4、重复释放窗口只验证显示生命周期边界，不代替长期内存测试。
                form.Dispose();
                form.Dispose();
                Assert.IsTrue(form.IsDisposed);
                Assert.IsTrue(TextRenderer.MeasureText("普通说明",FireflyTheme.UiFont).Width>0);
            });
        }

        /// <summary>验证普通文档反馈注册范围、完整原文同步及独立窗口提示隔离。</summary>
        [TestMethod]
        public void Presentation_FeedbackRegistrationAndWindowIsolation()
        {
            RunSta(first=>
            {
                using(var second=new OfflineDocumentEditorForm())
                {
                    // 1、核对生产代码统一登记的五个显示控件，不连接文件或资源操作。
                    var fields=new[]{"_state","_status","_details","_textFeedback","_filePath"};
                    var controls=(Control[])Call(first,"GetFeedbackControls");
                    Assert.AreEqual(fields.Length,controls.Length);
                    for(int i=0;i<fields.Length;i++)
                        Assert.AreSame(Field<Control>(first,fields[i]),controls[i]);

                    // 2、使用人工说明文本验证完整原文、换行及空格保留。
                    var firstTip=Field<ToolTip>(first,"_feedbackTip");
                    var secondTip=Field<ToolTip>(second,"_feedbackTip");
                    Assert.AreNotSame(firstTip,secondTip);
                    var firstStatus=Field<Label>(first,"_status");
                    var secondStatus=Field<Label>(second,"_status");
                    string sample="  人工说明"+Environment.NewLine+new string('字',120)+"  ";
                    firstStatus.Text=sample;
                    Assert.AreEqual(sample,firstTip.GetToolTip(firstStatus));
                    Assert.AreEqual(sample,firstStatus.AccessibleDescription);

                    // 3、其他窗口及可编辑字段不是本窗口登记的反馈目标。
                    secondStatus.Text="独立状态";
                    var notes=Field<TextBox>(first,"_notes");
                    Call(first,"FeedbackTextChanged",secondStatus,EventArgs.Empty);
                    Call(first,"FeedbackTextChanged",notes,EventArgs.Empty);
                    Assert.AreEqual(string.Empty,firstTip.GetToolTip(secondStatus));
                    Assert.AreEqual(string.Empty,firstTip.GetToolTip(notes));
                    Assert.AreEqual("独立状态",secondTip.GetToolTip(secondStatus));

                    // 4、清空本窗口单项反馈，不影响其他登记项或另一窗口。
                    var details=Field<Label>(first,"_details");
                    details.Text="其他说明";
                    firstStatus.Text=string.Empty;
                    Assert.AreEqual(string.Empty,firstTip.GetToolTip(firstStatus));
                    Assert.AreEqual(string.Empty,firstStatus.AccessibleDescription);
                    Assert.AreEqual(details.Text,firstTip.GetToolTip(details));
                    Assert.AreEqual(secondStatus.Text,secondTip.GetToolTip(secondStatus));

                    // 5、释放后模拟迟到的显示回调；仅确认不会访问已释放的提示组件。
                    first.Dispose();
                    Call(first,"FeedbackTextChanged",firstStatus,EventArgs.Empty);
                    secondStatus.Text="另一窗口仍有效";
                    Assert.AreEqual(secondStatus.Text,secondTip.GetToolTip(secondStatus));
                    Assert.AreEqual(secondStatus.Text,secondStatus.AccessibleDescription);
                    Assert.IsTrue(TextRenderer.MeasureText("普通说明",FireflyTheme.UiFont).Width>0);
                }
            });
        }

        /// <summary>验证独立普通文档空白、无图片及无选择时的明确显示与提示。</summary>
        [TestMethod]
        public void Presentation_EmptyDocumentAndImageSelection()
        {
            InDirectory(dir=>RunSta(form=>
            {
                // 1、空白窗口应给出明确说明，预览区居中提示复用详情原文，不创建占位图。
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                var details=Field<Label>(form,"_details");
                var tip=Field<ToolTip>(form,"_feedbackTip");
                var preview=Field<PictureBox>(form,"_preview");
                var list=Field<ListBox>(form,"_images");
                Assert.AreEqual("静态图片预览",preview.AccessibleName);
                Assert.AreEqual("尚未打开文档。",details.Text);
                Assert.AreEqual(details.Text,tip.GetToolTip(details));
                Assert.AreEqual(details.Text,details.AccessibleDescription);
                Assert.AreEqual(details.Text,Call(form,"GetEmptyPreviewCaption"));
                Assert.AreEqual(details.Text,preview.AccessibleDescription);
                Assert.IsNull(preview.Image);

                // 2、新建空普通文档时，两次空引用比较也不能跳过新的显示说明。
                editor.TryNew("普通文档");
                Call(form,"RefreshView","new");
                Assert.AreEqual("当前文档暂无图片资源。",details.Text);
                Assert.AreEqual(details.Text,tip.GetToolTip(details));
                Assert.AreEqual(details.Text,details.AccessibleDescription);
                Assert.AreEqual(details.Text,Call(form,"GetEmptyPreviewCaption"));
                Assert.AreEqual(details.Text,preview.AccessibleDescription);
                Assert.AreEqual(0,list.Items.Count);
                Assert.IsNull(preview.Image);

                // 2a、使用独立绘制目标调用空状态绘制，不将测试图赋予 PictureBox。
                //     测试正常及极窄客户区，确保尺寸不足时安全跳过，不修改文档资源。
                var oldDock=preview.Dock;
                preview.Dock=DockStyle.None;
                try
                {
                    foreach(var dimensions in new[]{new Size(220,100),new Size(4,4)})
                    {
                        preview.Size=dimensions;
                        using(var target=new Bitmap(220,100))
                        using(var graphics=Graphics.FromImage(target))
                        using(var args=new PaintEventArgs(graphics,new Rectangle(Point.Empty,target.Size)))
                        {
                            Call(form,"PaintEmptyPreview",preview,args);
                        }
                        Assert.AreEqual(details.Text,Call(form,"GetEmptyPreviewCaption"));
                        Assert.IsNull(preview.Image);
                        Assert.AreEqual(0,editor.DraftImages.Count);
                    }
                }
                finally{preview.Dock=oldDock;}

                // 3、使用临时静态图片验证真实选择与取消选择的显示切换。
                //    取消选择仅改变显示，不移除资源、不写入原始图片。
                string png=Path.Combine(dir,"sample.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(png,ImageFormat.Png);
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",png));
                Assert.IsNotNull(preview.Image);
                Assert.IsTrue(details.Text.Contains("sample.png"));
                Assert.AreEqual(string.Empty,Call(form,"GetEmptyPreviewCaption"));
                Assert.AreEqual(details.Text,preview.AccessibleDescription);
                var resource=editor.DraftImages[0];
                list.SelectedIndex=-1;
                Assert.AreEqual("尚未选择图片资源。",details.Text);
                Assert.AreEqual(details.Text,tip.GetToolTip(details));
                Assert.AreEqual(details.Text,details.AccessibleDescription);
                Assert.AreEqual(details.Text,Call(form,"GetEmptyPreviewCaption"));
                Assert.AreEqual(details.Text,preview.AccessibleDescription);
                Assert.IsNull(preview.Image);
                Assert.AreEqual(1,list.Items.Count);
                Assert.AreSame(resource,editor.DraftImages[0]);
                Assert.IsTrue(File.Exists(png));

                // 4、再次选择恢复静态图片详情；关闭文档后仅呈现无文档说明。
                list.SelectedIndex=0;
                Assert.IsNotNull(preview.Image);
                Assert.IsTrue(details.Text.Contains("sample.png"));
                Assert.AreEqual(string.Empty,Call(form,"GetEmptyPreviewCaption"));
                Assert.AreEqual(details.Text,preview.AccessibleDescription);
                Call(form,"ShowResult",editor.TryClose(true));
                Assert.AreEqual("尚未打开文档。",details.Text);
                Assert.AreEqual(details.Text,tip.GetToolTip(details));
                Assert.AreEqual(details.Text,details.AccessibleDescription);
                Assert.AreEqual(details.Text,Call(form,"GetEmptyPreviewCaption"));
                Assert.AreEqual(details.Text,preview.AccessibleDescription);
                Assert.AreEqual(0,list.Items.Count);
                Assert.IsNull(preview.Image);
                Assert.AreEqual(string.Empty,Field<TextBox>(form,"_filePath").Text);
                Assert.IsTrue(File.Exists(png));
            }));
        }

        /// <summary>核对普通文档反馈字体度量、工具栏布局及长文字显示边界。</summary>
        [TestMethod]
        public void Presentation_FontMetricsAndResponsiveLayout()
        {
            RunSta(form=>
            {
                // 1、检查实际窗口的公共字体、DPI 模式和操作区自动收缩配置。
                //    不修改系统 DPI，也不执行任何文件操作。
                Assert.AreEqual(AutoScaleMode.Dpi,form.AutoScaleMode);
                Assert.AreEqual(FireflyTheme.UiFont.Name,form.Font.Name);
                var root=(TableLayoutPanel)form.Controls[0];
                var content=(TableLayoutPanel)root.GetControlFromPosition(0,3);
                var left=(TableLayoutPanel)content.GetControlFromPosition(0,1);
                var right=(TableLayoutPanel)content.GetControlFromPosition(1,1);
                var rows=new[]{(FlowLayoutPanel)root.GetControlFromPosition(0,0),
                    (FlowLayoutPanel)left.GetControlFromPosition(0,5),
                    (FlowLayoutPanel)right.GetControlFromPosition(0,0)};
                foreach(var row in rows)
                {
                    Assert.IsTrue(row.AutoSize);
                    Assert.IsTrue(row.WrapContents);
                    Assert.AreEqual(AutoSizeMode.GrowAndShrink,row.AutoSizeMode);
                }

                // 2、两种窗口尺寸下检查原有控件数量及文字容纳空间。
                var status=Field<Label>(form,"_status");
                var notes=Field<TextBox>(form,"_notes");
                var preview=Field<PictureBox>(form,"_preview");
                var tip=Field<ToolTip>(form,"_feedbackTip");
                foreach(var size in new[]{new Size(1080,680),new Size(780,500)})
                {
                    form.ClientSize=size;
                    form.PerformLayout();
                    int actionRows=0,actionButtons=0;
                    VerifyThemeLayout(form,ref actionRows,ref actionButtons);
                    Assert.AreEqual(3,actionRows);
                    Assert.AreEqual(13,actionButtons);
                    var notesBounds=notes.Bounds;
                    var previewBounds=preview.Bounds;
                    string sample="人工反馈"+Environment.NewLine+new string('字',120);
                    status.Text=sample;
                    form.PerformLayout();
                    Assert.AreEqual(notesBounds,notes.Bounds);
                    Assert.AreEqual(previewBounds,preview.Bounds);
                    Assert.AreEqual(sample,tip.GetToolTip(status));
                    Assert.AreEqual(sample,status.AccessibleDescription);
                    Assert.IsTrue(notes.Width>0&&notes.Height>0);
                    Assert.IsTrue(preview.Width>0&&preview.Height>0);
                    // 两个标题在实际布局中应有正的显示尺寸，且不占用编辑内容行。
                    foreach(int column in new[]{0,1})
                    {
                        var header=(Label)content.GetControlFromPosition(column,0);
                        var body=(TableLayoutPanel)content.GetControlFromPosition(column,1);
                        Assert.IsTrue(header.Width>0&&header.Height>0);
                        Assert.IsTrue(header.Bottom<=body.Top,"分组标题不能遮挡内容区。");
                    }
                    status.Text=string.Empty;
                }

                // 3、通过实际布局方法检查较大字体的初始行高，而不是模拟系统 DPI。
                //    临时字体与标签仅由测试拥有，绝不释放应用共享字体。
                var method=typeof(OfflineDocumentEditorForm).GetMethod("ConfigureFeedbackLabelLayout",
                    BindingFlags.Static|BindingFlags.NonPublic);
                Assert.IsNotNull(method);
                using(var font=new Font(FireflyTheme.UiFont.FontFamily,18F))
                using(var label=new Label{Font=font,Text="人工说明"})
                {
                    method.Invoke(null,new object[]{label});
                    int expected=Math.Max(24,TextRenderer.MeasureText("国Ag",font).Height+6);
                    Assert.AreEqual(expected,label.Height);
                    Assert.IsFalse(label.AutoSize);
                    Assert.IsTrue(label.AutoEllipsis);
                    Assert.AreEqual(ContentAlignment.MiddleLeft,label.TextAlign);
                    label.Text=new string('字',120);
                    method.Invoke(null,new object[]{label});
                    Assert.AreEqual(expected,label.Height);
                }
                // 真实桌面缩放与跨显示器绘制仍需独立人工验收。
            });
        }

        /// <summary>核对普通显示控件的辅助访问角色及独占提示组件的释放边界。</summary>
        [TestMethod]
        public void Presentation_AccessibleRolesAndFeedbackOwnership()
        {
            RunSta(first=>
            {
                using(var second=new OfflineDocumentEditorForm())
                {
                    // 1、普通反馈标签和静态图片预览仅显示信息，不占用键盘焦点。
                    var labels=new[]{Field<Label>(first,"_state"),Field<Label>(first,"_status"),
                        Field<Label>(first,"_details"),Field<Label>(first,"_textFeedback")};
                    foreach(var label in labels)
                    {
                        Assert.AreEqual(AccessibleRole.StaticText,label.AccessibleRole);
                        Assert.IsFalse(label.TabStop);
                    }
                    var preview=Field<PictureBox>(first,"_preview");
                    Assert.AreEqual(AccessibleRole.Graphic,preview.AccessibleRole);
                    Assert.IsFalse(preview.TabStop);
                    var path=Field<TextBox>(first,"_filePath");
                    Assert.IsTrue(path.ReadOnly);

                    // 2、两窗口各自拥有提示组件；人工文字仅用于辅助访问同步核对。
                    var firstTip=Field<ToolTip>(first,"_feedbackTip");
                    var secondTip=Field<ToolTip>(second,"_feedbackTip");
                    Assert.IsNotNull(firstTip);
                    Assert.IsNotNull(secondTip);
                    Assert.AreNotSame(firstTip,secondTip);
                    var controls=(Control[])Call(first,"GetFeedbackControls");
                    foreach(var control in controls)
                    {
                        control.Text="人工说明 "+control.AccessibleName;
                        Assert.AreEqual(control.Text,control.AccessibleDescription);
                    }

                    // 3、调用真实解绑方法，核对清理发生在控件释放之前。
                    //    不改变显示原文，解绑后的文字变化不能重新登记辅助访问说明。
                    Call(first,"DetachFeedbackPresentation");
                    foreach(var control in controls)
                    {
                        Assert.AreEqual(string.Empty,control.AccessibleDescription);
                        control.Text="解绑后人工文字";
                        Assert.AreEqual(string.Empty,control.AccessibleDescription);
                    }

                    // 4、最终释放清除所有权引用，重复调用及迟到反馈回调保持安全。
                    first.Dispose();
                    first.Dispose();
                    Assert.IsTrue(first.IsDisposed);
                    Assert.IsNull(Field<ToolTip>(first,"_feedbackTip"));
                    Call(first,"FeedbackTextChanged",labels[1],EventArgs.Empty);

                    // 5、释放第一窗口不影响第二窗口的普通提示或应用共享字体。
                    var status=Field<Label>(second,"_status");
                    status.Text="独立窗口显示样本";
                    Assert.AreSame(secondTip,Field<ToolTip>(second,"_feedbackTip"));
                    Assert.AreEqual(status.Text,secondTip.GetToolTip(status));
                    Assert.AreEqual(status.Text,status.AccessibleDescription);
                    second.Dispose();
                    Assert.IsNull(Field<ToolTip>(second,"_feedbackTip"));
                    Assert.IsTrue(TextRenderer.MeasureText("普通说明",FireflyTheme.UiFont).Width>0);
                }
            });
        }

        /// <summary>核对普通文档结果分类文字与当前会话保留说明的一致性。</summary>
        [TestMethod]
        public void Presentation_DocumentFailureMessagesStayConsistent()
        {
            RunSta(form=>
            {
                // 1、使用人工结果枚举检查显示映射，不执行实际文件操作或制造文件故障。
                var cases=new[]{
                    Tuple.Create(OfflineImageDocumentResult.NoDocument,"当前没有普通文档"),
                    Tuple.Create(OfflineImageDocumentResult.SavePathRequired,"尚未指定保存路径"),
                    Tuple.Create(OfflineImageDocumentResult.UnsavedChanges,"当前文档存在未保存内容"),
                    Tuple.Create(OfflineImageDocumentResult.DestinationExists,"目标文件已存在"),
                    Tuple.Create(OfflineImageDocumentResult.InvalidPath,"文件路径无效"),
                    Tuple.Create(OfflineImageDocumentResult.FileNotFound,"文件不存在"),
                    Tuple.Create(OfflineImageDocumentResult.DirectoryNotFound,"目录不存在"),
                    Tuple.Create(OfflineImageDocumentResult.InvalidContent,"文档内容无效或损坏"),
                    Tuple.Create(OfflineImageDocumentResult.AccessDenied,"文件访问被拒绝"),
                    Tuple.Create(OfflineImageDocumentResult.UnsupportedOperation,"当前普通文档不支持此操作"),
                    Tuple.Create(OfflineImageDocumentResult.IoFailure,"文件读写失败"),
                    Tuple.Create(OfflineImageDocumentResult.ExternalChange,"磁盘文件已修改、移除或损坏"),
                    Tuple.Create((OfflineImageDocumentResult)(-1),"未知文件操作结果")
                };
                var messages=new string[cases.Length];
                for(int i=0;i<cases.Length;i++)
                {
                    messages[i]=(string)Call(form,"DescribeFailure",cases[i].Item1);
                    StringAssert.Contains(messages[i],cases[i].Item2);
                    Assert.IsFalse(messages[i].Contains("当前内容已保留"));
                }
                Assert.AreEqual("文件操作成功。",Call(form,"DescribeFailure",OfflineImageDocumentResult.Success));

                // 2、新建普通内存文档后，仅检查同一分类的保留说明，不执行磁盘读写。
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                editor.TryNew("普通文档");Call(form,"RefreshView","new");
                var current=editor.Current;
                for(int i=0;i<cases.Length;i++)
                    Assert.AreEqual(messages[i]+" 当前内容已保留。",Call(form,"DescribeFailure",cases[i].Item1));
                Assert.AreEqual("文件操作成功。",Call(form,"DescribeFailure",OfflineImageDocumentResult.Success));
                Assert.AreSame(current,editor.Current);
                Assert.IsNull(editor.FilePath);

                // 3、人工显示反馈必须与完整提示和辅助访问保持一致；不把样本当作真实错误。
                var status=Field<Label>(form,"_status");
                var tip=Field<ToolTip>(form,"_feedbackTip");
                status.Text=(string)Call(form,"DescribeFailure",OfflineImageDocumentResult.AccessDenied);
                Assert.AreEqual(status.Text,tip.GetToolTip(status));
                Assert.AreEqual(status.Text,status.AccessibleDescription);
                Assert.AreSame(current,editor.Current);
            });
        }

        /// <summary>验证普通文档实际文件失败后的操作说明、文本选区、资源选择及路径显示。</summary>
        [TestMethod]
        public void Presentation_FileFailurePreservesEditorDisplay()
        {
            InDirectory(dir=>RunSta(form=>
            {
                // 1、准备独立普通文档和临时静态图片，并建立已保存路径。
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                editor.TryNew("普通文档");Call(form,"RefreshView","new");
                string png=Path.Combine(dir,"sample.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(png,ImageFormat.Png);
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",png));
                string path=Path.Combine(dir,"sample.odoc");
                Assert.AreEqual(true,Call(form,"SaveToPath",path,false));
                var notes=Field<TextBox>(form,"_notes");
                notes.Text="abcdef";notes.Select(1,3);
                var list=Field<ListBox>(form,"_images");
                var preview=Field<PictureBox>(form,"_preview");
                var status=Field<Label>(form,"_status");
                var tip=Field<ToolTip>(form,"_feedbackTip");
                var pathBox=Field<TextBox>(form,"_filePath");
                var current=editor.Current;
                var selected=list.SelectedItem;
                var image=preview.Image;
                Assert.IsNotNull(selected);
                Assert.IsNotNull(image);

                // 2、实际打开缺失文件失败；通过生产显示入口呈现结果，不打开系统对话框。
                var failedOpen=editor.TryOpen(Path.Combine(dir,"missing.odoc"),true);
                Assert.AreEqual(OfflineImageDocumentResult.FileNotFound,failedOpen);
                Assert.AreEqual(false,Call(form,"ShowFileResult",failedOpen,"打开文档"));
                StringAssert.StartsWith(status.Text,"打开文档失败：");
                StringAssert.Contains(status.Text,"文件不存在");
                Assert.AreEqual(status.Text,tip.GetToolTip(status));
                Assert.AreEqual(status.Text,status.AccessibleDescription);

                // 3、实际另存为现有文件失败，不允许覆盖；确认反馈已替换而不是累积。
                Assert.AreEqual(false,Call(form,"SaveToPath",path,false));
                StringAssert.StartsWith(status.Text,"保存文档失败：");
                StringAssert.Contains(status.Text,"目标文件已存在");
                StringAssert.Contains(status.Text,"当前内容已保留");
                Assert.IsFalse(status.Text.Contains("打开文档失败"));
                Assert.AreEqual(status.Text,tip.GetToolTip(status));
                Assert.AreEqual(status.Text,status.AccessibleDescription);

                // 4、失败后保留原有正式文档、草稿、文字选区和静态图片显示。
                Assert.AreSame(current,editor.Current);
                Assert.AreEqual("abcdef",notes.Text);
                Assert.AreEqual(1,notes.SelectionStart);
                Assert.AreEqual(3,notes.SelectionLength);
                Assert.AreSame(selected,list.SelectedItem);
                Assert.AreSame(image,preview.Image);
                Assert.AreEqual(path,editor.FilePath);
                Assert.AreEqual(path,pathBox.Text);
                Assert.AreEqual(path,tip.GetToolTip(pathBox));
                Assert.IsTrue(editor.IsDirty);
                Assert.IsTrue(File.Exists(png));

                // 5、后续明确保存到新的临时文件，成功后旧失败提示不再保留。
                string second=Path.Combine(dir,"second.odoc");
                Assert.AreEqual(true,Call(form,"SaveToPath",second,false));
                Assert.AreEqual("操作成功。",status.Text);
                Assert.AreEqual(status.Text,tip.GetToolTip(status));
                Assert.AreEqual(status.Text,status.AccessibleDescription);
                Assert.AreEqual(second,pathBox.Text);
                Assert.IsFalse(editor.IsDirty);
            }));
        }

        /// <summary>核对普通静态图片导入异常与预览异常的独立显示语义。</summary>
        [TestMethod]
        public void Presentation_ImageImportAndPreviewFeedbackStayDistinct()
        {
            InDirectory(dir=>RunSta(form=>
            {
                // 1、无文档时的导入结果仅说明会话缺失，不读取图片或虚构保留内容。
                var status=Field<Label>(form,"_status");
                var details=Field<Label>(form,"_details");
                var tip=Field<ToolTip>(form,"_feedbackTip");
                Assert.AreEqual(ImagePreviewStatus.NoAsset,Call(form,"ImportPath",Path.Combine(dir,"sample.png")));
                StringAssert.Contains(status.Text,"尚未打开文档");
                Assert.IsFalse(status.Text.Contains("当前内容已保留"));
                Assert.AreEqual(status.Text,tip.GetToolTip(status));

                // 2、人工预览状态只验证显示映射，不伪造实际图片解码或绘制结果。
                var describe=typeof(OfflineDocumentEditorForm).GetMethod("DescribeImagePreviewResult",
                    BindingFlags.Static|BindingFlags.NonPublic);
                Assert.IsNotNull(describe);
                Assert.AreEqual("2 × 3",describe.Invoke(null,new object[]{ImagePreviewStatus.Drawn,new Size(2,3)}));
                Assert.AreEqual("静态图片尚未绘制。",describe.Invoke(null,new object[]{ImagePreviewStatus.Ready,Size.Empty}));
                Assert.AreEqual("静态图片预览失败。",describe.Invoke(null,new object[]{ImagePreviewStatus.Failed,Size.Empty}));
                var previewMessage=(string)describe.Invoke(null,new object[]{ImagePreviewStatus.InvalidContent,Size.Empty});
                StringAssert.StartsWith(previewMessage,"静态图片未显示：");
                Assert.IsFalse(previewMessage.Contains("导入"));
                StringAssert.Contains((string)Call(form,"DescribeImageImportFailure",ImagePreviewStatus.Drawn),"图片导入未完成");
                StringAssert.Contains((string)Call(form,"DescribeImageImportFailure",(ImagePreviewStatus)(-1)),"图片导入未完成");

                // 3、实际导入一张普通静态图片；随后导入空文件失败。
                //    保留旧图片详情、预览引用和选择，不用错误提示替换已显示的资源信息。
                var editor=Field<OfflineDocumentEditor>(form,"_editor");
                editor.TryNew("普通文档");Call(form,"RefreshView","new");
                string png=Path.Combine(dir,"sample.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(png,ImageFormat.Png);
                Assert.AreEqual(ImagePreviewStatus.Ready,Call(form,"ImportPath",png));
                var preview=Field<PictureBox>(form,"_preview");
                var list=Field<ListBox>(form,"_images");
                var image=preview.Image;
                var selected=list.SelectedItem;
                string prior=details.Text;
                Assert.IsNotNull(image);
                string empty=Path.Combine(dir,"empty.png");
                File.WriteAllBytes(empty,new byte[0]);
                Assert.AreEqual(ImagePreviewStatus.InvalidContent,Call(form,"ImportPath",empty));
                StringAssert.Contains(status.Text,"图片内容无效");
                StringAssert.Contains(status.Text,"当前内容已保留");
                Assert.AreEqual(status.Text,tip.GetToolTip(status));
                Assert.AreEqual(status.Text,status.AccessibleDescription);
                Assert.AreEqual(prior,details.Text);
                Assert.AreEqual(prior,tip.GetToolTip(details));
                Assert.AreSame(image,preview.Image);
                Assert.AreSame(selected,list.SelectedItem);
                Assert.AreEqual(1,list.Items.Count);
                Assert.IsTrue(File.Exists(png));
            }));
        }

        /// <summary>验证多个独立普通文档窗口的异常显示隔离及重复释放后的提示清理。</summary>
        [TestMethod]
        public void Presentation_FailedWindowsDetachAndDisposeIndependently()
        {
            InDirectory(dir=>RunSta(first=>
            {
                using(var second=new OfflineDocumentEditorForm())
                {
                    // 1、分别建立独立的普通文字文档，不共享会话或显示组件。
                    var firstEditor=Field<OfflineDocumentEditor>(first,"_editor");
                    var secondEditor=Field<OfflineDocumentEditor>(second,"_editor");
                    firstEditor.TryNew("普通文档一");Call(first,"RefreshView","new");
                    secondEditor.TryNew("普通文档二");Call(second,"RefreshView","new");
                    var firstStatus=Field<Label>(first,"_status");
                    var secondStatus=Field<Label>(second,"_status");
                    var firstTip=Field<ToolTip>(first,"_feedbackTip");
                    var secondTip=Field<ToolTip>(second,"_feedbackTip");
                    Assert.AreNotSame(firstTip,secondTip);
                    Assert.AreNotSame(firstEditor.Current,secondEditor.Current);

                    // 2、分别触发真实的普通文件读取失败和空静态图片导入失败。
                    //    所有样本均位于测试临时目录，不访问用户文档。
                    var missing=firstEditor.TryOpen(Path.Combine(dir,"missing.odoc"),true);
                    Assert.AreEqual(OfflineImageDocumentResult.FileNotFound,missing);
                    Assert.AreEqual(false,Call(first,"ShowFileResult",missing,"打开文档"));
                    string empty=Path.Combine(dir,"empty.png");
                    File.WriteAllBytes(empty,new byte[0]);
                    Assert.AreEqual(ImagePreviewStatus.InvalidContent,Call(second,"ImportPath",empty));
                    string firstMessage=firstStatus.Text,secondMessage=secondStatus.Text;
                    StringAssert.Contains(firstMessage,"打开文档失败");
                    StringAssert.Contains(secondMessage,"图片内容无效");
                    Assert.AreEqual(firstMessage,firstTip.GetToolTip(firstStatus));
                    Assert.AreEqual(secondMessage,secondTip.GetToolTip(secondStatus));

                    // 3、解绑第一个窗口的五类反馈，旧提示与辅助访问说明必须清空。
                    //    显示原文不改变；重复解绑也不会触碰另一窗口的提示。
                    var controls=(Control[])Call(first,"GetFeedbackControls");
                    Call(first,"DetachFeedbackPresentation");
                    Call(first,"DetachFeedbackPresentation");
                    Assert.AreEqual(firstMessage,firstStatus.Text);
                    foreach(var control in controls)
                    {
                        Assert.AreEqual(string.Empty,firstTip.GetToolTip(control));
                        Assert.AreEqual(string.Empty,control.AccessibleDescription);
                        control.Text="解绑后人工显示";
                        Assert.AreEqual(string.Empty,firstTip.GetToolTip(control));
                        Assert.AreEqual(string.Empty,control.AccessibleDescription);
                    }
                    Assert.AreEqual(secondMessage,secondTip.GetToolTip(secondStatus));

                    // 4、重复释放首个窗口，剩余窗口的文档、反馈及独占组件仍可用。
                    first.Dispose();
                    first.Dispose();
                    Assert.IsTrue(first.IsDisposed);
                    Assert.IsNull(Field<ToolTip>(first,"_feedbackTip"));
                    Assert.IsFalse(firstEditor.HasDocument);
                    Assert.IsFalse(second.IsDisposed);
                    Assert.IsTrue(secondEditor.HasDocument);
                    Assert.AreSame(secondTip,Field<ToolTip>(second,"_feedbackTip"));
                    Assert.AreEqual(secondMessage,secondTip.GetToolTip(secondStatus));
                    Assert.AreEqual(secondMessage,secondStatus.AccessibleDescription);
                    secondStatus.Text="独立窗口后续说明";
                    Assert.AreEqual(secondStatus.Text,secondTip.GetToolTip(secondStatus));

                    // 5、最终关闭第二窗口并确认公共字体仍有效。
                    //    该短周期断言不代表长期内存或真实桌面关闭验收。
                    second.Dispose();
                    second.Dispose();
                    Assert.IsTrue(second.IsDisposed);
                    Assert.IsNull(Field<ToolTip>(second,"_feedbackTip"));
                    Assert.IsFalse(secondEditor.HasDocument);
                    Assert.IsTrue(TextRenderer.MeasureText("普通说明",FireflyTheme.UiFont).Width>0);
                }
            }));
        }

        /// <summary>核对普通文档窗口的原生文件选择器配置，不打开系统对话框。</summary>
        private static void VerifyFileDialogOptions()
        {
            // 1、通过生产窗口的实际工厂创建选择器，避免测试另外构造一套设置。
            var type=typeof(OfflineDocumentEditorForm);
            const BindingFlags flags=BindingFlags.Static|BindingFlags.NonPublic;
            var openFactory=type.GetMethod("CreateOpenDialog",flags);
            var saveFactory=type.GetMethod("CreateSaveDialog",flags);
            Assert.IsNotNull(openFactory);
            Assert.IsNotNull(saveFactory);

            // 2、逐一读取生产过滤条件，并确认文件类型没有被统一配置覆盖。
            var names=new[]{"DocumentFilter","LegacyImageFilter","StaticImageFilter"};
            var expected=new[]{"普通离线文档 (*.odoc)|*.odoc","图片资源包 (*.fimg)|*.fimg",
                "静态图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.tga"};
            for(int i=0;i<names.Length;i++)
            {
                var field=type.GetField(names[i],flags);
                Assert.IsNotNull(field);
                string filter=(string)field.GetRawConstantValue();
                Assert.AreEqual(expected[i],filter);
                using(var dialog=(OpenFileDialog)openFactory.Invoke(null,new object[]{filter}))
                {
                    Assert.AreEqual(filter,dialog.Filter);
                    Assert.IsTrue(dialog.CheckFileExists);
                    Assert.IsTrue(dialog.CheckPathExists);
                    Assert.IsFalse(dialog.Multiselect);
                    Assert.IsTrue(dialog.RestoreDirectory);
                }
            }

            // 3、另存为可创建新文件，默认扩展名保持 odoc，覆盖确认仍由业务入口处理。
            //    这里只检查选项，真实系统对话框及进程工作目录行为仍需人工验收。
            using(var dialog=(SaveFileDialog)saveFactory.Invoke(null,null))
            {
                Assert.AreEqual(expected[0],dialog.Filter);
                Assert.AreEqual("odoc",dialog.DefaultExt);
                Assert.IsTrue(dialog.AddExtension);
                Assert.IsTrue(dialog.CheckPathExists);
                Assert.IsFalse(dialog.CheckFileExists);
                Assert.IsTrue(dialog.RestoreDirectory);
                Assert.IsFalse(dialog.OverwritePrompt);
            }
        }

        private static T Field<T>(OfflineDocumentEditorForm form,string name)=>
            (T)typeof(OfflineDocumentEditorForm).GetField(name,BindingFlags.Instance|BindingFlags.NonPublic).GetValue(form);
        private static object Call(OfflineDocumentEditorForm form,string name,params object[] args)=>
            typeof(OfflineDocumentEditorForm).GetMethod(name,BindingFlags.Instance|BindingFlags.NonPublic).Invoke(form,args);
        private static void RunSta(Action<OfflineDocumentEditorForm> action)
        {
            Exception failure=null;
            var thread=new Thread(()=>
            {
                try{using(var form=new OfflineDocumentEditorForm())action(form);}
                catch(Exception ex){failure=ex;}
            }){IsBackground=true};
            thread.SetApartmentState(ApartmentState.STA);thread.Start();
            Assert.IsTrue(thread.Join(15000),"窗口测试超时。");
            if(failure!=null)ExceptionDispatchInfo.Capture(failure).Throw();
        }
        private static void InDirectory(Action<string> action)
        {
            string dir=Path.Combine(Path.GetTempPath(),"ordinary-editor-form-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try{action(dir);}finally{Directory.Delete(dir,true);}
        }
    }
}
