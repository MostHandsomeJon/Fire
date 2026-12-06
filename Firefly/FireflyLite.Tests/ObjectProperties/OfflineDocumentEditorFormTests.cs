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
