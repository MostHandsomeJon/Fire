using System;
using System.Drawing;
using System.Diagnostics;
using System.Globalization;
using System.Drawing.Imaging;
using System.IO;
using FireflyLite.Application.UI.Controls;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.ObjectProperties
{
    [TestClass]
    public sealed class OfflineDocumentEditorTests
    {
        [TestMethod]
        public void TextDraftApplyAndDiscardAreSeparateFromSavedState()
        {
            var editor=new OfflineDocumentEditor();
            Assert.AreEqual(OfflineImageDocumentResult.NoDocument,editor.TryApplyDraft());
            Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TryNew("Original"));
            var original=editor.Current;
            editor.TryEditText("Draft","notes");
            Assert.IsTrue(editor.HasDraft);
            Assert.AreSame(original,editor.Current);
            Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TryDiscardDraft());
            Assert.IsFalse(editor.HasDraft);
            editor.TryEditText("Changed","text");
            Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TryApplyDraft());
            Assert.AreEqual("Changed",editor.Current.Title);
            Assert.AreEqual("text",editor.Current.Notes);
            Assert.AreEqual(original.DocumentId,editor.Current.DocumentId);
            Assert.IsFalse(editor.HasDraft);
            Assert.IsTrue(editor.IsDirty);
        }

        [TestMethod]
        public void InvalidDraftDoesNotPublishOrLoseInput()
        {
            var editor=new OfflineDocumentEditor();editor.TryNew("Original");
            var current=editor.Current;
            editor.TryEditText("", "draft");
            Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,editor.TryApplyDraft());
            Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,editor.TrySaveAs("unused.odoc"));
            Assert.AreSame(current,editor.Current);
            Assert.AreEqual("draft",editor.DraftNotes);
            Assert.AreEqual("",editor.DraftTitle);
            editor.TryEditText("Valid",new string('a',OfflineDocument.MaxNotesBytes+1));
            Assert.AreEqual(OfflineImageDocumentResult.InvalidContent,editor.TryApplyDraft());
            Assert.IsTrue(editor.HasDraft);
        }

        [TestMethod]
        public void ImageDraftAndTextSaveTogether()
        {
            InDirectory(dir=>
            {
                var editor=new OfflineDocumentEditor();editor.TryNew("Original");
                string png=Path.Combine(dir,"photo.png");
                using(var bitmap=new Bitmap(2,3))bitmap.Save(png,ImageFormat.Png);
                Assert.AreEqual(ImagePreviewStatus.Ready,editor.ImportImage(png,out var asset));
                Assert.AreEqual(1,editor.DraftImages.Count);
                Assert.AreEqual(0,editor.Current.Images.Resources.Count);
                editor.TryEditText("Album","description");
                string path=Path.Combine(dir,"sample.odoc");
                Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TrySaveAs(path));
                Assert.IsFalse(editor.HasDraft);
                Assert.IsFalse(editor.IsDirty);
                Assert.IsTrue(editor.Current.HasSameContent(OfflineDocumentFile.Open(path)));
                Assert.AreEqual(1,editor.Current.Images.Resources.Count);
                Assert.IsTrue(editor.RemoveImage(asset.ResourceId,asset.ContentVersion));
                Assert.AreEqual(0,editor.DraftImages.Count);
                Assert.AreEqual(1,editor.Current.Images.Resources.Count);
                editor.TryDiscardDraft();
                Assert.AreEqual(1,editor.DraftImages.Count);
                Assert.IsFalse(editor.IsDirty);
            });
        }

        [TestMethod]
        public void FailedSaveAndOpenKeepDraftAndOriginalPath()
        {
            InDirectory(dir=>
            {
                var editor=new OfflineDocumentEditor();editor.TryNew("Original");
                string path=Path.Combine(dir,"sample.odoc");
                editor.TrySaveAs(path);
                var original=editor.Current;
                editor.TryEditText("Draft","text");
                Assert.AreEqual(OfflineImageDocumentResult.DestinationExists,editor.TrySave());
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,editor.TryClose());
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,editor.TryNew("Other"));
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,editor.TryOpen(path));
                Assert.AreEqual(OfflineImageDocumentResult.FileNotFound,
                    editor.TryOpen(Path.Combine(dir,"missing.odoc"),true));
                Assert.AreSame(original,editor.Current);
                Assert.AreEqual("Draft",editor.DraftTitle);
                Assert.AreEqual(path,editor.FilePath);
                Assert.IsTrue(editor.IsDirty);
                Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TrySave(true));
                Assert.IsFalse(editor.IsDirty);
                Assert.AreEqual("Draft",OfflineDocumentFile.Open(path).Title);
            });
        }

        [TestMethod]
        public void ExternalConflictPreservesDraftUntilExplicitReload()
        {
            InDirectory(dir=>
            {
                var editor=new OfflineDocumentEditor();editor.TryNew("Original");
                string path=Path.Combine(dir,"sample.odoc");
                editor.TrySaveAs(path);
                var original=editor.Current;
                editor.TryEditText("Draft","local");
                var external=new OfflineDocument(original.Images,"external");
                OfflineDocumentFile.Save(path,external,true);
                Assert.AreEqual(OfflineImageDocumentResult.ExternalChange,editor.TrySave(true));
                Assert.AreSame(original,editor.Current);
                Assert.AreEqual("local",editor.DraftNotes);
                Assert.AreEqual(OfflineImageDocumentResult.UnsavedChanges,editor.TryReload());
                Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TryReload(true));
                Assert.AreEqual("external",editor.DraftNotes);
                Assert.IsFalse(editor.IsDirty);
            });
        }

        /// <summary>
        /// 测量普通文档在不同图片容量下的导入、草稿应用、保存、打开及缩略图耗时。
        /// 只断言数据正确性；记录实际性能，不以尚未约定的时间指标作为通过标准。
        /// </summary>
        [TestMethod]
        [Timeout(120000)]
        public void DocumentCapacityRoundTripsAndRecordsMeasurements()
        {
            InDirectory(dir=>
            {
                // 1、生成固定尺寸的普通 BMP 样本，不读取用户文件。
                //    BMP 使用未压缩像素，避免纯色 PNG 压缩后样本容量过小。
                string sample=Path.Combine(dir,"capacity.bmp");
                using(var bitmap=new Bitmap(768,768,PixelFormat.Format24bppRgb))
                {
                    using(var graphics=Graphics.FromImage(bitmap))
                    {
                        graphics.Clear(Color.LightSteelBlue);
                        graphics.FillRectangle(Brushes.SlateGray,32,32,384,384);
                    }
                    bitmap.Save(sample,ImageFormat.Bmp);
                }
                long singleBytes=new FileInfo(sample).Length;
                string notes=new string('界',20000); // 严格 UTF-8 下为 60,000 字节。
                TestContext.WriteLine("CAPACITY_SAMPLE image=768x768 format=BMP bytes="+singleBytes+
                    " notes_utf8="+System.Text.Encoding.UTF8.GetByteCount(notes));

                // 2、独立会话测量三个容量档次。重复导入同一文件得到不同资源身份，
                //    以实际登记的原始字节计量，不把唯一文件大小误作总资源大小。
                foreach(int count in new[]{1,8,16})
                {
                    MeasureDocumentCapacity(dir,sample,singleBytes,notes,count);
                }
            });
        }

        /// <summary>由 MSTest 注入的测试上下文，用于将测量值写入实际 TRX 报告。</summary>
        public TestContext TestContext { get; set; }

        /// <summary>测量一档独立普通文档容量，并验证保存前后数据内容完全一致。</summary>
        /// <param name="dir">本测试独占的临时目录。</param>
        /// <param name="sample">已生成的普通 BMP 样本路径。</param>
        /// <param name="singleBytes">每张样本的原始文件字节数。</param>
        /// <param name="notes">固定的文字说明样本。</param>
        /// <param name="count">本档独立图片资源数量。</param>
        private void MeasureDocumentCapacity(string dir,string sample,long singleBytes,string notes,int count)
        {
            var editor=new OfflineDocumentEditor();
            var reopened=new OfflineDocumentEditor();
            string path=Path.Combine(dir,"capacity-"+count+".odoc");
            Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TryNew("普通容量样本"));
            Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TryEditText("普通容量样本",notes));

            // 1、计时范围仅覆盖真实服务调用。单独记录各阶段，便于定位瓶颈。
            //    不计入样本生成时间，不进行强制 GC 或人为改变文件缓存。
            var timer=Stopwatch.StartNew();
            for(int i=0;i<count;i++)
                Assert.AreEqual(ImagePreviewStatus.Ready,editor.ImportImage(sample,out _));
            double importMs=timer.Elapsed.TotalMilliseconds;
            Assert.AreEqual(count,editor.DraftImages.Count);

            timer.Restart();
            Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TryApplyDraft());
            double applyMs=timer.Elapsed.TotalMilliseconds;
            Assert.AreEqual(singleBytes*count,editor.Current.Images.TotalBytes);

            timer.Restart();
            Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TrySaveAs(path));
            double saveMs=timer.Elapsed.TotalMilliseconds;
            Assert.IsFalse(editor.IsDirty);

            timer.Restart();
            Assert.AreEqual(OfflineImageDocumentResult.Success,reopened.TryOpen(path));
            double openMs=timer.Elapsed.TotalMilliseconds;
            Assert.IsTrue(editor.Current.HasSameContent(reopened.Current));
            Assert.AreEqual(notes,reopened.Current.Notes);
            Assert.AreEqual(count,reopened.DraftImages.Count);

            // 2、逐项生成并立即释放缩略图，记录整个资源列表的预览生成时间。
            //    此处测量的是缩略图服务，不代表真实窗口渲染帧率或输入延迟。
            timer.Restart();
            foreach(var resource in reopened.DraftImages)
            {
                var status=OfflineImageThumbnail.Create(resource,OfflineImageThumbnail.MaxSide,
                    out var thumbnail,out var originalSize);
                using(thumbnail)
                {
                    Assert.AreEqual(ImagePreviewStatus.Drawn,status);
                    Assert.IsNotNull(thumbnail);
                    Assert.AreEqual(new Size(768,768),originalSize);
                    Assert.AreEqual(new Size(512,512),thumbnail.Size);
                }
            }
            double previewMs=timer.Elapsed.TotalMilliseconds;

            // 3、记录测试进程观察值，而非单个文档的独占内存。
            //    PeakWorkingSet64 是进程生命周期峰值；GC 值是不强制回收的当前估算。
            using(var process=Process.GetCurrentProcess())
            {
                process.Refresh();
                TestContext.WriteLine(string.Format(CultureInfo.InvariantCulture,
                    "CAPACITY_RESULT images={0} resource_bytes={1} document_bytes={2} import_ms={3:F2} apply_ms={4:F2} save_ms={5:F2} open_ms={6:F2} preview_all_ms={7:F2} process_working_set_bytes={8} process_lifetime_peak_working_set_bytes={9} managed_estimate_bytes={10}",
                    count,singleBytes*count,new FileInfo(path).Length,importMs,applyMs,saveMs,openMs,
                    previewMs,process.WorkingSet64,process.PeakWorkingSet64,GC.GetTotalMemory(false)));
            }

            // 4、关闭两份独立会话。外层临时目录 finally 负责清理本次生成的文件。
            Assert.AreEqual(OfflineImageDocumentResult.Success,reopened.TryClose());
            Assert.AreEqual(OfflineImageDocumentResult.Success,editor.TryClose());
        }

        private static void InDirectory(Action<string> action)
        {
            string dir=Path.Combine(Path.GetTempPath(),"ordinary-document-editor-"+Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(dir);
            try{action(dir);}finally{Directory.Delete(dir,true);}
        }
    }
}
