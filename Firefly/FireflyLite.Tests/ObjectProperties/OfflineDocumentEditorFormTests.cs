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


        /// <summary>验证文件快捷键复用保存入口，并保留普通文本编辑按键。</summary>
        [TestMethod]
        public void WindowShortcutsUseExistingActionsAndProtectTextKeys()
        {
            InDirectory(dir=>RunSta(form=>
            {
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

        /// <summary>验证窗口重复释放不重复访问已释放的预览控件。</summary>
        [TestMethod]
        public void WindowDisposeCanBeRepeated()
        {
            RunSta(form=>
            {
                // 通过公共 Dispose 入口连续释放，测试宿主重复清理时的行为。
                form.Dispose();
                form.Dispose();
                Assert.IsTrue(form.IsDisposed);
            });
        }

        /// <summary>验证长反馈不会扩大布局列宽，并保留完整提示供查看。</summary>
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
                    // 2、记录长提示写入前的编辑区边界。
                    var notesBefore=notes.Bounds;
                    var previewBefore=preview.Bounds;
                    string longText=new string('界',255);
                    details.Text=longText;
                    status.Text=longText+"；文件操作失败。";
                    form.PerformLayout();
                    // 3、固定高度与省略号防止长反馈撑开列宽；完整文本仍可查询。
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
