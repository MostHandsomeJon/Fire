using System;
using System.Collections.Generic;
using System.Linq;
using System.IO;
using System.Xml.Linq;
using FireflyLite.Application.Main.Presenters;
using FireflyLite.Application.Main.Services;
using FireflyLite.Application.Main.Views;
using FireflyLite.Model.Project;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Integration
{
    /// <summary>真实主界面 Presenter 的离线工程切换回归；不创建实际窗体。</summary>
    [TestClass]
    public sealed class IntegrationMainProjectSwitchTests
    {
        /// <summary>取消打开后保留原文件、摘要及编辑窗口身份。</summary>
        [TestMethod]
        public void OpenCancelledKeepsPreviousProject()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.OpenPath = f.Next;
                f.Windows.AllowClose = false;
                f.View.Open();
                Assert.AreEqual("old", f.View.Name);
                Assert.AreEqual(1, f.View.SummaryCount);
                Assert.AreEqual(0, f.Windows.SettingsCloseCount);
                f.View.Edit();
                Assert.AreEqual("old", f.Windows.LastEditorName);
                StringAssert.Contains(f.View.Log, "已取消");
            }
        }

        /// <summary>取消新建不创建新文件，也不覆盖已经存在的目标文件。</summary>
        [TestMethod]
        public void NewCancelledDoesNotCreateOrOverwrite()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.Windows.AllowClose = false;
                f.View.NewPath = f.Next;
                var bytes = File.ReadAllBytes(f.Next);
                f.View.New();
                CollectionAssert.AreEqual(bytes, File.ReadAllBytes(f.Next));
                f.View.NewPath = Path.Combine(f.DirectoryPath, "absent.firefly");
                f.View.New();
                Assert.IsFalse(File.Exists(f.View.NewPath));
                Assert.AreEqual("old", f.View.Name);
                Assert.AreEqual(1, f.View.SummaryCount);
            }
        }

        /// <summary>无效候选不关闭原窗口；确认后可正常重试切换。</summary>
        [TestMethod]
        public void InvalidCandidateAndRetryKeepCorrectState()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                var invalid = Path.Combine(f.DirectoryPath, "invalid.firefly");
                File.WriteAllText(invalid, "<Invalid/>");
                f.View.OpenPath = invalid;
                f.View.Open();
                Assert.AreEqual(0, f.Windows.CloseCount);
                Assert.AreEqual("old", f.View.Name);
                Assert.IsFalse(f.View.ProjectBusy);
                StringAssert.Contains(f.View.ProjectStatus, "工程已加载");
                StringAssert.Contains(f.View.ProjectStatus, f.View.Log);
                f.View.OpenPath = f.Next;
                f.View.Open();
                Assert.AreEqual(1, f.Windows.CloseCount);
                Assert.AreEqual("next", f.View.Name);
                Assert.AreEqual(2, f.View.SummaryCount);
                Assert.IsFalse(f.View.ProjectBusy);
                StringAssert.Contains(f.View.ProjectStatus, "已打开工程 next");
            }
        }

        /// <summary>关闭回调重入时不发生第二次切换；外层取消后允许再次新建。</summary>
        [TestMethod]
        public void ReentrantSwitchIsRejectedAndRetryWorks()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.NewPath = Path.Combine(f.DirectoryPath, "created.firefly");
                f.Windows.AllowClose = false;
                f.Windows.OnClose = () =>
                {
                    // 关闭确认期间主界面保持忙状态，并拒绝再次进入工程事务。
                    Assert.IsTrue(f.View.ProjectBusy);
                    f.View.New();
                };
                f.View.OpenPath = f.Next;
                f.View.Open();
                Assert.AreEqual(1, f.Windows.CloseCount);
                Assert.IsFalse(f.View.ProjectBusy);
                StringAssert.Contains(f.View.ProjectStatus, "已取消");
                Assert.IsFalse(File.Exists(f.View.NewPath));
                Assert.AreEqual("old", f.View.Name);

                f.Windows.OnClose = null;
                f.Windows.AllowClose = true;
                f.View.New();
                Assert.AreEqual(2, f.Windows.CloseCount);
                Assert.AreEqual("old", f.View.Name);
                Assert.AreEqual("新建工程", f.Windows.LastEditorName);
                Assert.IsFalse(f.View.ProjectBusy);
                Assert.IsTrue(f.View.NewCandidate);
                StringAssert.Contains(f.View.ProjectStatus, "新建工程待保存");
                StringAssert.Contains(f.View.ProjectStatus, "工程已加载");
                Assert.IsFalse(File.Exists(f.View.NewPath));
                var candidate = f.Windows.EditorSession;
                var draft = candidate.BeginDraft();
                draft.SetProjectInfo("created", "");
                Assert.IsTrue(candidate.TrySaveDraft(draft, f.View.NewPath, out var validation));
                f.Windows.CloseEditorForTest();
                Assert.AreEqual("created", f.View.Name);
                Assert.IsFalse(f.View.NewCandidate);
                Assert.IsFalse(f.View.ProjectBusy);
                StringAssert.Contains(f.View.ProjectStatus, "已保存新工程");
                using (var saved = ProjectSession.OpenSaved(f.View.NewPath))
                    Assert.AreEqual("created", saved.Current.Info.Name);
            }
        }

        /// <summary>新建写入失败时不切换正式工程或摘要。</summary>
        [TestMethod]
        public void FailedNewWriteKeepsFormalProject()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.NewPath = Path.Combine(f.DirectoryPath, "missing", "new.firefly");
                f.View.New();
                var candidate = f.Windows.EditorSession;
                var draft = candidate.BeginDraft();
                bool failed = false;
                try { candidate.TrySaveDraft(draft, f.View.NewPath, out var validation); }
                catch (IOException) { failed = true; }
                Assert.IsTrue(failed);
                Assert.IsTrue(candidate.HasActiveDraft);
                Assert.IsNull(candidate.FilePath);
                candidate.DiscardDraft(draft);
                f.Windows.CloseEditorForTest();
                Assert.AreEqual("old", f.View.Name);
                Assert.AreEqual(1, f.View.SummaryCount);
                Assert.AreEqual(0, f.Windows.SettingsCloseCount);
                f.View.Edit();
                Assert.AreEqual("old", f.Windows.LastEditorName);
            }
        }

        /// <summary>打开归档后编辑器收到同一会话，切换时旧会话才释放。</summary>
        [TestMethod]
        public void EditorReceivesActualSessionAndOldSessionIsDisposed()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.Edit();
                var old = f.Windows.EditorSession;
                Assert.AreEqual(f.Old, old.FilePath);
                f.View.Edit();
                Assert.AreSame(old, f.Windows.EditorSession);
                f.View.OpenPath = f.Next;
                f.View.Open();
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = old.Current; });
                f.View.Edit();
                Assert.AreEqual(f.Next, f.Windows.EditorSession.FilePath);
            }
        }

        /// <summary>应用后刷新正式摘要；未保存时禁止切换，保存后可以重新打开。</summary>
        [TestMethod]
        public void AppliedDocumentRefreshesAndDirtySessionBlocksSwitch()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.Edit();
                var session = f.Windows.EditorSession;
                var draft = session.BeginDraft();
                draft.SetProjectInfo("renamed", "offline");
                Assert.IsTrue(session.TryApplyDraft(draft, out var validation));
                f.Windows.CloseEditorForTest();
                Assert.AreEqual("renamed", f.View.Name);
                f.View.OpenPath = f.Next;
                f.View.Open();
                Assert.AreEqual("renamed", f.View.Name);
                Assert.AreEqual(0, f.Windows.CloseCount);
                f.View.Save();
                Assert.IsFalse(session.IsDirty);
                using (var reopened = ProjectSession.OpenSaved(f.Old))
                    Assert.AreEqual("renamed", reopened.Current.Info.Name);
                f.View.Open();
                Assert.AreEqual("next", f.View.Name);
            }
        }

        /// <summary>活动草稿阻止保存；旧文件不包含未应用信息。</summary>
        [TestMethod]
        public void ActiveDraftCannotBeSavedImplicitly()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.Edit();
                var session = f.Windows.EditorSession;
                var draft = session.BeginDraft();
                draft.SetProjectInfo("pending", "");
                var bytes = File.ReadAllBytes(f.Old);
                f.View.Save();
                CollectionAssert.AreEqual(bytes, File.ReadAllBytes(f.Old));
                Assert.IsTrue(session.HasActiveDraft);
                Assert.IsTrue(session.DiscardDraft(draft));
            }
        }

        /// <summary>旧 XML 与已存在的目标不被自动转换或覆盖。</summary>
        [TestMethod]
        public void LegacyFileAndExistingNewTargetArePreserved()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                var legacy = Path.Combine(f.DirectoryPath, "legacy.firefly");
                File.WriteAllText(legacy, "<FireflyProject/>");
                f.View.OpenPath = legacy;
                f.View.Open();
                Assert.AreEqual(0, f.Windows.CloseCount);
                var bytes = File.ReadAllBytes(f.Next);
                f.View.NewPath = f.Next;
                f.View.New();
                var candidate = f.Windows.EditorSession;
                var draft = candidate.BeginDraft();
                bool failed = false;
                try { candidate.TrySaveDraft(draft, f.Next, out var validation); }
                catch (IOException) { failed = true; }
                catch (InvalidOperationException) { failed = true; }
                Assert.IsTrue(failed);
                Assert.IsTrue(candidate.HasActiveDraft);
                candidate.DiscardDraft(draft);
                f.Windows.CloseEditorForTest();
                CollectionAssert.AreEqual(bytes, File.ReadAllBytes(f.Next));
                Assert.AreEqual("old", f.View.Name);
            }
        }

        /// <summary>视图先释放时延迟结束会话，等待编辑草稿释放通知。</summary>
        [TestMethod]
        public void ViewDisposalWaitsForActiveEditorDraft()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.Edit();
                var session = f.Windows.EditorSession;
                var draft = session.BeginDraft();
                f.View.DisposeView();
                Assert.IsTrue(session.HasActiveDraft);
                Assert.IsTrue(session.DiscardDraft(draft));
                f.Windows.CloseEditorForTest();
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = session.Current; });
            }
        }

        /// <summary>直接保存草稿失败不发布快照；重试成功才更新文件及正式数据。</summary>
        [TestMethod]
        public void DraftSaveFailurePreservesSnapshotAndRetryCommits()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.Edit();
                var session = f.Windows.EditorSession;
                var original = session.Current;
                var draft = session.BeginDraft();
                draft.SetProjectInfo("new name", "");
                bool failed = false;
                try { session.TrySaveDraft(draft, Path.Combine(f.DirectoryPath, "missing", "x.firefly"), out var invalid); }
                catch (IOException) { failed = true; }
                Assert.IsTrue(failed);
                Assert.AreSame(original, session.Current);
                Assert.IsFalse(session.IsDirty);
                Assert.IsTrue(session.HasActiveDraft);
                Assert.IsTrue(session.TrySaveDraft(draft, null, out var validation));
                Assert.IsFalse(session.HasActiveDraft);
                Assert.IsFalse(session.IsDirty);
                using (var opened = ProjectSession.OpenSaved(f.Old))
                    Assert.AreEqual("new name", opened.Current.Info.Name);
            }
        }

        /// <summary>另存成功后保留源文件，正式会话指向新归档。</summary>
        [TestMethod]
        public void DraftSaveAsPreservesOriginalFile()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.Edit();
                var session = f.Windows.EditorSession;
                var before = File.ReadAllBytes(f.Old);
                var draft = session.BeginDraft();
                draft.SetProjectInfo("copy", "");
                string target = Path.Combine(f.DirectoryPath, "copy.firefly");
                Assert.IsTrue(session.TrySaveDraft(draft, target, out var validation));
                Assert.AreEqual(target, session.FilePath);
                CollectionAssert.AreEqual(before, File.ReadAllBytes(f.Old));
                using (var opened = ProjectSession.OpenSaved(target))
                    Assert.AreEqual("copy", opened.Current.Info.Name);
            }
        }

        /// <summary>首次保存即接管新工程，不必等待编辑窗关闭。</summary>
        [TestMethod]
        public void FirstSavePromotesNewSessionBeforeEditorCloses()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.New();
                var candidate = f.Windows.EditorSession;
                var draft = candidate.BeginDraft();
                draft.SetProjectInfo("created", "");
                var path = Path.Combine(f.DirectoryPath, "created.firefly");
                Assert.IsTrue(candidate.TrySaveDraft(draft, path, out var validation));
                var continuation = candidate.BeginDraft();
                f.Windows.NotifySaved();
                Assert.AreEqual("created", f.View.Name);
                Assert.AreSame(candidate, f.Windows.EditorSession);
                Assert.IsTrue(candidate.HasActiveDraft);
                continuation.SetProjectInfo("unsaved", "");
                Assert.IsTrue(candidate.DiscardDraft(continuation));
                f.Windows.CloseEditorForTest();
                Assert.AreEqual("created", f.View.Name);
                f.View.Edit();
                Assert.AreSame(candidate, f.Windows.EditorSession);
            }
        }

        /// <summary>已有工程保存时立即刷新主界面，不关闭编辑窗口。</summary>
        [TestMethod]
        public void SavedEditorRefreshesSummaryBeforeClose()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.Edit();
                var session = f.Windows.EditorSession;
                var draft = session.BeginDraft();
                draft.SetProjectInfo("renamed", "");
                Assert.IsTrue(session.TrySaveDraft(draft, null, out var validation));
                var continuation = session.BeginDraft();
                f.Windows.NotifySaved();
                Assert.AreEqual("renamed", f.View.Name);
                Assert.AreSame(session, f.Windows.EditorSession);
                Assert.IsTrue(session.HasActiveDraft);
                Assert.IsTrue(session.DiscardDraft(continuation));
            }
        }

        /// <summary>关闭确认期间保存目标工程后，打开必须读取新的归档快照。</summary>
        [TestMethod]
        public void OpenReloadsArchiveSavedDuringClose()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.Edit();
                var session = f.Windows.EditorSession;
                var draft = session.BeginDraft();
                draft.SetProjectInfo("latest", "");
                f.Windows.OnClose = () =>
                {
                    Assert.IsTrue(session.TrySaveDraft(draft, null, out var validation));
                    f.Windows.NotifySaved();
                };
                f.View.OpenPath = f.Old;
                f.View.Open();
                Assert.AreEqual("latest", f.View.Name);
                Assert.AreEqual(1, f.Windows.CloseCount);
            }
        }

        /// <summary>成功浏览登记两个工程，下拉切换不再次浏览，摘要与正式选中项一致。</summary>
        [TestMethod]
        public void ProjectChoicesSwitchWithoutBrowsingAgain()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.OpenPath = f.Next;
                f.View.Open();
                Assert.AreEqual(2, f.View.Choices.Count);
                int browseCount = f.View.BrowseCount;
                f.View.Select(f.Old);
                Assert.AreEqual("old", f.View.Name);
                Assert.AreEqual(f.Old, f.View.SelectedProjectPath);
                Assert.AreEqual(browseCount, f.View.BrowseCount);
                f.View.Select(f.Old);
                Assert.AreEqual(browseCount, f.View.BrowseCount);
                Assert.AreEqual(2, f.View.Choices.Count);
            }
        }

        /// <summary>取消切换及文件失效时保留正式工程和选中项，不错误登记失败文件。</summary>
        [TestMethod]
        public void ProjectChoicesRestoreSelectionOnCancelOrMissingFile()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.OpenPath = f.Next;
                f.View.Open();
                f.Windows.AllowClose = false;
                f.View.Select(f.Old);
                Assert.AreEqual("next", f.View.Name);
                Assert.AreEqual(f.Next, f.View.SelectedProjectPath);
                f.Windows.AllowClose = true;
                // 2、归档缺失时不能关闭当前窗口；保留索引以允许恢复后重试。
                int closeCount = f.Windows.CloseCount;
                File.Delete(f.Old);
                f.View.Select(f.Old);
                Assert.AreEqual("next", f.View.Name);
                Assert.AreEqual(f.Next, f.View.SelectedProjectPath);
                Assert.AreEqual(2, f.View.Choices.Count);
                Assert.AreEqual(closeCount, f.Windows.CloseCount);
                StringAssert.Contains(f.View.Log, "不存在或已移动");
                // 3、损坏文件同样不得替换正式会话或关闭窗口。
                File.WriteAllText(f.Old, "invalid archive");
                f.View.Select(f.Old);
                Assert.AreEqual("next", f.View.Name);
                Assert.AreEqual(f.Next, f.View.SelectedProjectPath);
                Assert.AreEqual(2, f.View.Choices.Count);
                Assert.AreEqual(closeCount, f.Windows.CloseCount);
                StringAssert.Contains(f.View.Log, "工程");
                // 4、恢复同一路径的有效归档后可重新选择，不需要重复浏览。
                File.Delete(f.Old);
                using (var restored = ProjectSession.CreateNew("restored")) restored.SaveAs(f.Old);
                f.View.Select(f.Old);
                Assert.AreEqual("restored", f.View.Name);
                Assert.AreEqual(f.Old, f.View.SelectedProjectPath);
                Assert.AreEqual(2, f.View.Choices.Count);
            }
        }

        /// <summary>同名文件独立登记；另存后保留原文件条目并选中新路径。</summary>
        [TestMethod]
        public void ProjectChoicesKeepSameNameAndSaveAsPathsDistinct()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                using (var duplicate = ProjectSession.CreateNew("old"))
                    duplicate.SaveAs(Path.Combine(f.DirectoryPath, "duplicate.firefly"));
                var duplicatePath = Path.Combine(f.DirectoryPath, "duplicate.firefly");
                f.View.OpenPath = duplicatePath;
                f.View.Open();
                Assert.AreEqual(2, f.View.Choices.Count(x => x.Value == "old"));
                f.View.Edit();
                var session = f.Windows.EditorSession;
                var draft = session.BeginDraft();
                draft.SetProjectInfo("copy", "");
                var target = Path.Combine(f.DirectoryPath, "copy.firefly");
                Assert.IsTrue(session.TrySaveDraft(draft, target, out var validation));
                f.Windows.NotifySaved();
                Assert.AreEqual(target, f.View.SelectedProjectPath);
                Assert.AreEqual(3, f.View.Choices.Count);
                Assert.IsTrue(f.View.Choices.Any(x => x.Key == duplicatePath && x.Value == "old"));
                Assert.IsTrue(f.View.Choices.Any(x => x.Key == target && x.Value == "copy"));
            }
        }

        /// <summary>跨进程式重建 Presenter 后恢复列表，不自动打开工程或选择当前项。</summary>
        [TestMethod]
        public void ProjectIndexRestoresChoicesWithoutOpeningArchive()
        {
            using (var f = new Fixture())
            {
                var index = Path.Combine(f.DirectoryPath, "index.xml");
                var first = new TestView { OpenPath = f.Old };
                new MainPresenter(first, new TestWindows(), index).Start();
                first.Open();
                first.OpenPath = f.Next;
                first.Open();
                first.DisposeView();
                Assert.IsTrue(File.Exists(index));

                var restored = new TestView();
                var windows = new TestWindows();
                new MainPresenter(restored, windows, index).Start();
                Assert.AreEqual(2, restored.Choices.Count);
                Assert.IsNull(restored.SelectedProjectPath);
                Assert.IsNull(restored.Name);
                Assert.AreEqual(0, restored.BrowseCount);
                Assert.IsNull(windows.EditorSession);
                restored.Select(f.Old);
                Assert.AreEqual("old", restored.Name);
                restored.DisposeView();
            }
        }

        /// <summary>损坏索引保持原字节；浏览成功不覆盖索引，工程仍正常使用。</summary>
        [TestMethod]
        public void CorruptProjectIndexDoesNotBlockDocumentOrOverwriteFile()
        {
            using (var f = new Fixture())
            {
                string index = Path.Combine(f.DirectoryPath, "index.xml");
                File.WriteAllText(index, "<invalid>");
                var before = File.ReadAllBytes(index);
                var view = new TestView { OpenPath = f.Old };
                new MainPresenter(view, new TestWindows(), index).Start();
                Assert.AreEqual(0, view.Choices.Count);
                view.Open();
                Assert.AreEqual("old", view.Name);
                Assert.AreEqual(1, view.Choices.Count);
                CollectionAssert.AreEqual(before, File.ReadAllBytes(index));
                StringAssert.Contains(view.Log, "索引");
                view.DisposeView();
            }
        }

        /// <summary>索引写入失败独立于工程读取，当前正式工程与内存列表仍然有效。</summary>
        [TestMethod]
        public void ProjectIndexWriteFailureKeepsOpenedProject()
        {
            using (var f = new Fixture())
            {
                // 父路径是普通文件，不能创建索引目录；不依赖管理员权限。
                var blocker = Path.Combine(f.DirectoryPath, "blocker");
                File.WriteAllText(blocker, "keep");
                var view = new TestView { OpenPath = f.Old };
                new MainPresenter(view, new TestWindows(), Path.Combine(blocker, "index.xml")).Start();
                view.Open();
                Assert.AreEqual("old", view.Name);
                Assert.AreEqual(f.Old, view.SelectedProjectPath);
                Assert.AreEqual("keep", File.ReadAllText(blocker));
                StringAssert.Contains(view.Log, "索引");
                view.DisposeView();
            }
        }

        /// <summary>索引写入障碍解除后，同路径同名工程再次打开也能恢复索引持久化。</summary>
        [TestMethod]
        public void ProjectIndexRetriesUnchangedProjectAfterWriteFailure()
        {
            using (var f = new Fixture())
            {
                var index = Path.Combine(f.DirectoryPath, "retry-index.xml");
                var view = new TestView { OpenPath = f.Old };
                var windows = new TestWindows();
                new MainPresenter(view, windows, index).Start();
                try
                {
                    // 1、启动时索引不存在；随后以目录占据目标位置，稳定制造写入失败。
                    Directory.CreateDirectory(index);
                    view.Open();
                    Assert.AreEqual("old", view.Name);
                    Assert.AreEqual(f.Old, view.SelectedProjectPath);
                    Assert.AreEqual(1, view.Choices.Count);
                    StringAssert.Contains(view.Log, "工程索引未保存");

                    // 2、解除障碍后再次打开相同归档，不依赖工程名称或路径发生变化。
                    Directory.Delete(index);
                    view.Open();
                    Assert.IsTrue(File.Exists(index));
                    Assert.AreEqual("old", view.Name);
                    Assert.AreEqual(f.Old, view.SelectedProjectPath);
                    Assert.IsFalse(view.Log.Contains("工程索引未保存"));
                }
                finally { view.DisposeView(); }

                // 3、重新初始化 Presenter，确认磁盘索引可以恢复，而不会自动打开工程。
                var restored = new TestView();
                new MainPresenter(restored, new TestWindows(), index).Start();
                try
                {
                    Assert.AreEqual(1, restored.Choices.Count);
                    Assert.AreEqual(f.Old, restored.Choices[0].Key);
                    Assert.IsNull(restored.SelectedProjectPath);
                    restored.Select(f.Old);
                    Assert.AreEqual("old", restored.Name);
                }
                finally { restored.DisposeView(); }
            }
        }

        /// <summary>切换候选在关闭确认期间失效时保留正式会话，并在文件恢复后支持重试。</summary>
        [TestMethod]
        public void CandidateDisappearingDuringCloseKeepsFormalSession()
        {
            using (var f = new Fixture())
            {
                // 1、先登记两个工程，再回到原工程并打开其编辑窗口。
                f.OpenInitial();
                f.View.OpenPath = f.Next;
                f.View.Open();
                f.View.Select(f.Old);
                f.View.Edit();
                var original = f.Windows.EditorSession;
                var originalBytes = File.ReadAllBytes(f.Old);

                // 2、第一次候选校验已通过，但关闭确认期间目标文件失效。
                f.Windows.OnClose = () => File.Delete(f.Next);
                f.View.Select(f.Next);
                Assert.AreEqual("old", f.View.Name);
                Assert.AreEqual(f.Old, f.View.SelectedProjectPath);
                Assert.AreEqual(2, f.View.Choices.Count);
                Assert.IsFalse(f.View.ProjectBusy);
                StringAssert.Contains(f.View.ProjectStatus, "不存在或已移动");
                Assert.IsNull(f.Windows.EditorSession);
                CollectionAssert.AreEqual(originalBytes, File.ReadAllBytes(f.Old));

                // 3、旧窗口已经正常释放，但正式会话仍可重新编辑。
                f.Windows.OnClose = null;
                f.View.Edit();
                Assert.AreSame(original, f.Windows.EditorSession);
                using (var recovered = ProjectSession.CreateNew("recovered")) recovered.SaveAs(f.Next);

                // 4、恢复候选后再次选择，不需要重新登记或浏览。
                f.View.Select(f.Next);
                Assert.AreEqual("recovered", f.View.Name);
                Assert.AreEqual(f.Next, f.View.SelectedProjectPath);
                Assert.IsFalse(f.View.ProjectBusy);
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = original.Current; });
            }
        }

        /// <summary>系统设置不要求存在工程，普通工程切换不关闭独立设置窗口。</summary>
        [TestMethod]
        public void SystemSettingsIndependentOfProjectSelection()
        {
            using (var f = new Fixture())
            {
                f.View.Settings();
                Assert.AreEqual(1, f.Windows.SettingsOpenCount);
                Assert.IsNull(f.View.Name);
                f.OpenInitial();
                f.View.Settings();
                Assert.AreEqual(2, f.Windows.SettingsOpenCount);
                f.View.OpenPath = f.Next;
                f.View.Open();
                Assert.AreEqual("next", f.View.Name);
                Assert.AreEqual(0, f.Windows.SettingsCloseCount);
                f.View.Settings();
                Assert.AreEqual(3, f.Windows.SettingsOpenCount);
            }
        }

        /// <summary>系统设置打开失败不修改活动工程草稿、正式快照或归档。</summary>
        [TestMethod]
        public void SystemSettingsFailurePreservesProjectDraftAndArchive()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.Edit();
                var session = f.Windows.EditorSession;
                var original = session.Current;
                var draft = session.BeginDraft();
                draft.SetProjectInfo("未保存名称", "");
                var bytes = File.ReadAllBytes(f.Old);
                f.Windows.SettingsFailure = new InvalidOperationException("测试窗口异常");
                f.View.Settings();
                StringAssert.Contains(f.View.Log, "系统设置窗口打开失败");
                Assert.AreSame(original, session.Current);
                Assert.IsTrue(session.HasActiveDraft);
                Assert.IsTrue(draft.HasChanges);
                Assert.AreEqual("old", f.View.Name);
                CollectionAssert.AreEqual(bytes, File.ReadAllBytes(f.Old));
                Assert.IsTrue(session.DiscardDraft(draft));
            }
        }

        /// <summary>同一会话重新打开编辑窗口后，上一窗口的迟到保存和重复关闭通知均无效。</summary>
        [TestMethod]
        public void StaleEditorCallbacksCannotAffectReopenedSameSession()
        {
            using (var f = new Fixture())
            {
                // 1、重复激活保持原窗口回调，不创建第二个编辑身份。
                f.OpenInitial();
                f.View.Edit();
                var session = f.Windows.EditorSession;
                var staleSaved = f.Windows.SavedCallback;
                var staleClosed = f.Windows.ClosedCallback;
                f.View.Edit();
                Assert.AreSame(staleSaved, f.Windows.SavedCallback);
                Assert.AreSame(staleClosed, f.Windows.ClosedCallback);
                f.Windows.CloseEditorForTest();

                // 2、重新打开同一正式会话；旧窗口回调不得刷新摘要或结束新窗口身份。
                f.View.Edit();
                Assert.AreSame(session, f.Windows.EditorSession);
                Assert.AreNotSame(staleSaved, f.Windows.SavedCallback);
                int summaryCount = f.View.SummaryCount;
                string feedback = f.View.ProjectStatus;
                staleSaved();
                staleClosed();
                Assert.AreEqual(summaryCount, f.View.SummaryCount);
                Assert.AreEqual(feedback, f.View.ProjectStatus);

                // 3、当前窗口的真实保存通知仍能发布新的正式归档。
                var draft = session.BeginDraft();
                draft.SetProjectInfo("current", "");
                Assert.IsTrue(session.TrySaveDraft(draft, null, out var validation));
                f.Windows.NotifySaved();
                Assert.AreEqual("current", f.View.Name);
            }
        }

        /// <summary>已放弃的新建候选和切换后已释放的旧正式会话，均不能通过迟到回调访问宿主。</summary>
        [TestMethod]
        public void StaleCallbacksForDisposedSessionsAreIgnored()
        {
            using (var f = new Fixture())
            {
                // 1、放弃尚未首次保存的候选，随后重新编辑原正式会话。
                f.OpenInitial();
                f.View.New();
                var abandoned = f.Windows.EditorSession;
                var abandonedSaved = f.Windows.SavedCallback;
                var abandonedClosed = f.Windows.ClosedCallback;
                f.Windows.CloseEditorForTest();
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = abandoned.Current; });
                f.View.Edit();
                var previous = f.Windows.EditorSession;
                var previousSaved = f.Windows.SavedCallback;
                var previousClosed = f.Windows.ClosedCallback;

                // 2、切换工程释放旧正式会话，再打开新正式工程的编辑窗。
                f.View.OpenPath = f.Next;
                f.View.Open();
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = previous.Current; });
                f.View.Edit();
                var current = f.Windows.EditorSession;
                int summaryCount = f.View.SummaryCount;
                string feedback = f.View.ProjectStatus;

                // 3、失效回调不得访问已释放对象，也不得覆盖正式摘要、选择或状态。
                abandonedSaved();
                abandonedClosed();
                previousSaved();
                previousClosed();
                Assert.AreSame(current, f.Windows.EditorSession);
                Assert.AreEqual("next", f.View.Name);
                Assert.AreEqual(f.Next, f.View.SelectedProjectPath);
                Assert.AreEqual(summaryCount, f.View.SummaryCount);
                Assert.AreEqual(feedback, f.View.ProjectStatus);
            }
        }

        /// <summary>窗口仍借用会话但没有活动草稿时，主视图释放也必须等待窗口完成释放。</summary>
        [TestMethod]
        public void ViewDisposalWaitsForEditorWithoutActiveDraft()
        {
            using (var f = new Fixture())
            {
                // 1、模拟保存结束且没有继续草稿的活动窗口。
                f.OpenInitial();
                f.View.Edit();
                var session = f.Windows.EditorSession;
                Assert.IsFalse(session.HasActiveDraft);
                var saved = f.Windows.SavedCallback;
                var closed = f.Windows.ClosedCallback;

                // 2、主视图先释放时保留被窗口借用的会话，不再刷新已释放的视图。
                int summaryCount = f.View.SummaryCount;
                f.View.DisposeView();
                Assert.AreEqual("old", session.Current.Info.Name);
                saved();
                Assert.AreEqual(summaryCount, f.View.SummaryCount);

                // 3、窗口释放后才结束会话；重复通知不得再次访问已释放资源。
                f.Windows.CloseEditorForTest();
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = session.Current; });
                closed();
                saved();
                Assert.AreEqual(summaryCount, f.View.SummaryCount);
            }
        }

        /// <summary>主视图先释放时，未首次保存的候选仍由编辑窗口释放回调完成清理。</summary>
        [TestMethod]
        public void ViewDisposalKeepsNewCandidateUntilEditorCloses()
        {
            using (var f = new Fixture())
            {
                // 1、原正式工程与新建候选是独立会话。
                f.OpenInitial();
                f.View.Edit();
                var formal = f.Windows.EditorSession;
                f.View.New();
                var candidate = f.Windows.EditorSession;
                var draft = candidate.BeginDraft();
                draft.SetProjectInfo("pending", "");
                var saved = f.Windows.SavedCallback;
                var closed = f.Windows.ClosedCallback;

                // 2、主视图释放后，无窗口借用的原正式工程立即清理，候选仍可结束自己的草稿。
                f.View.DisposeView();
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = formal.Current; });
                Assert.IsTrue(candidate.HasActiveDraft);
                Assert.IsTrue(candidate.DiscardDraft(draft));

                // 3、候选窗口释放后结束独立会话；迟到回调不影响磁盘或主视图。
                f.Windows.CloseEditorForTest();
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = candidate.Current; });
                saved();
                closed();
                Assert.AreEqual(2, Directory.GetFiles(f.DirectoryPath, "*.firefly").Length);
            }
        }

        /// <summary>正式编辑窗口打开期间主视图释放，随后打开失败时补齐无借用者会话的清理。</summary>
        [TestMethod]
        public void ViewDisposalDuringFailedFormalEditorOpenReleasesSession()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                ProjectSession attempted = null;
                Action lateClosed = null;
                Action lateSaved = null;
                int summaries = f.View.SummaryCount;

                // 1、模拟窗口尚未成功建立，主视图先收到释放通知。
                f.Windows.BeforeNewEditor = (session, closed, saved) =>
                {
                    attempted = session;
                    lateClosed = closed;
                    lateSaved = saved;
                    f.View.DisposeView();
                    // 临时窗口身份尚有效时，不得提前释放正在构造窗口所借用的会话。
                    Assert.AreEqual("old", session.Current.Info.Name);
                    throw new InvalidOperationException("模拟正式编辑窗口创建失败");
                };

                // 2、打开失败撤销临时借用身份；不再等待不存在的窗口关闭通知。
                f.View.Edit();
                Assert.IsNotNull(attempted);
                Assert.IsNull(f.Windows.EditorSession);
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = attempted.Current; });

                // 3、失效通知与重复释放不再访问会话或刷新主视图。
                lateClosed();
                lateSaved();
                f.View.DisposeView();
                Assert.AreEqual(summaries, f.View.SummaryCount);
                using (var saved = ProjectSession.OpenSaved(f.Old))
                    Assert.AreEqual("old", saved.Current.Info.Name);
            }
        }

        /// <summary>未首次保存候选打开期间主视图释放，打开失败时同时清理无借用者会话。</summary>
        [TestMethod]
        public void ViewDisposalDuringFailedCandidateOpenReleasesBothSessions()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.Edit();
                var formal = f.Windows.EditorSession;
                ProjectSession candidate = null;
                Action lateClosed = null;
                Action lateSaved = null;

                // 1、正常关闭旧编辑窗口后，新候选构造过程模拟主视图释放。
                f.Windows.BeforeNewEditor = (session, closed, saved) =>
                {
                    candidate = session;
                    lateClosed = closed;
                    lateSaved = saved;
                    f.View.DisposeView();
                    Assert.ThrowsException<ObjectDisposedException>(() => { var unused = formal.Current; });
                    Assert.IsNull(candidate.FilePath);
                    throw new InvalidOperationException("模拟候选编辑窗口创建失败");
                };

                // 2、候选打开失败后不产生工程文件；正式会话和新候选都已释放。
                f.View.New();
                Assert.IsNotNull(candidate);
                Assert.IsNull(f.Windows.EditorSession);
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = candidate.Current; });
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = formal.Current; });
                lateClosed();
                lateSaved();
                f.View.DisposeView();
                Assert.AreEqual(2, Directory.GetFiles(f.DirectoryPath, "*.firefly").Length);
            }
        }

        /// <summary>没有活动窗口借用时，视图最终释放负责结束会话及遗留草稿。</summary>
        [TestMethod]
        public void ViewDisposalWithoutBorrowerClosesOrphanedDraft()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                f.View.Edit();
                var formal = f.Windows.EditorSession;
                var draft = formal.BeginDraft();
                draft.SetProjectInfo("未提交内容", "");

                // 1、模拟已失去窗口借用身份但仍存在遗留草稿的异常状态。
                // 该状态不代表正常关闭可以绕过用户确认，仅用于最终释放回归。
                f.Windows.CloseEditorForTest();
                Assert.IsTrue(formal.HasActiveDraft);
                Assert.IsFalse(draft.IsClosed);

                // 2、宿主已无借用者，不等待第二次窗口通知；会话负责关闭遗留草稿。
                f.View.DisposeView();
                Assert.IsTrue(draft.IsClosed);
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = formal.Current; });
                using (var saved = ProjectSession.OpenSaved(f.Old))
                    Assert.AreEqual("old", saved.Current.Info.Name);
            }
        }

        /// <summary>窗口创建失败但主视图仍有效时保留正式会话，允许再次打开。</summary>
        [TestMethod]
        public void FailedEditorOpenWithLiveViewKeepsSessionForRetry()
        {
            using (var f = new Fixture())
            {
                f.OpenInitial();
                ProjectSession attempted = null;
                f.Windows.BeforeNewEditor = (session, closed, saved) =>
                {
                    attempted = session;
                    throw new InvalidOperationException("模拟窗口创建失败");
                };

                // 1、普通打开失败不能释放仍由有效主视图拥有的正式工程。
                f.View.Edit();
                Assert.IsNotNull(attempted);
                Assert.IsNull(f.Windows.EditorSession);
                Assert.AreEqual("old", attempted.Current.Info.Name);
                StringAssert.Contains(f.View.Log, "工程编辑窗口打开失败");

                // 2、解除故障后重新打开同一正式会话，并沿用既有释放契约。
                f.Windows.BeforeNewEditor = null;
                f.View.Edit();
                Assert.AreSame(attempted, f.Windows.EditorSession);
                f.Windows.CloseEditorForTest();
                f.View.DisposeView();
                Assert.ThrowsException<ObjectDisposedException>(() => { var unused = attempted.Current; });
            }
        }

        /// <summary>独立临时目录及被动视图，隔离每个测试的磁盘文件。</summary>
        private sealed class Fixture : IDisposable
        {
            public readonly string DirectoryPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString("N"));
            public readonly TestView View = new TestView();
            public readonly TestWindows Windows = new TestWindows();
            public string Old => Path.Combine(DirectoryPath, "old.firefly");
            public string Next => Path.Combine(DirectoryPath, "next.firefly");

            /// <summary>创建两个真实的新格式普通工程候选并绑定实际 Presenter。</summary>
            public Fixture()
            {
                Directory.CreateDirectory(DirectoryPath);
                using (var old = ProjectSession.CreateNew("old")) old.SaveAs(Old);
                using (var next = ProjectSession.CreateNew("next")) next.SaveAs(Next);
                new MainPresenter(View, Windows, null).Start();
            }

            /// <summary>建立初始正式工程并清零窗口调用计数。</summary>
            public void OpenInitial()
            {
                View.OpenPath = Old;
                View.Open();
                Assert.AreEqual("old", View.Name);
                Windows.CloseCount = 0;
                Windows.SettingsCloseCount = 0;
            }

            /// <summary>清理本测试创建的临时文件。</summary>
            public void Dispose()
            {
                Windows.CloseEditorForTest();
                View.DisposeView();
                Directory.Delete(DirectoryPath, true);
            }
        }

        /// <summary>模拟窗口服务的明确关闭结果及回调，不创建窗体。</summary>
        private sealed class TestWindows : IWindowService
        {
            public bool AllowClose = true;
            public int CloseCount;
            public int SettingsCloseCount;
            public int SettingsOpenCount;
            public Exception SettingsFailure;
            public string LastEditorName;
            public Action OnClose;

            /// <summary>在新窗口取得借用前模拟构造异常及同步释放通知。</summary>
            public Action<ProjectSession, Action, Action> BeforeNewEditor;

            public ProjectSession EditorSession;
            private Action _closed;
            private Action _saved;
            /// <summary>允许专项测试保存旧窗口的释放通知并验证迟到回调。</summary>
            public Action ClosedCallback => _closed;
            /// <summary>允许专项测试保存旧窗口的归档通知并验证迟到回调。</summary>
            public Action SavedCallback => _saved;

            /// <summary>模拟窗口持有会话及一次释放通知，不启动窗体。</summary>
            public void ShowProjectEditor(ProjectSession session, Action closed, Action saved = null)
            {
                LastEditorName = session.Current.Info.Name;
                // 与真实窗口服务一致，同一窗口重复激活不替换已订阅的回调。
                if (ReferenceEquals(EditorSession, session)) return;
                // 构造失败不登记活动窗口，符合 IWindowService 的新窗口失败契约。
                BeforeNewEditor?.Invoke(session, closed, saved);
                EditorSession = session;
                _closed = closed;
                _saved = saved;
            }
            /// <summary>模拟归档提交后、窗口仍打开时通知主界面。</summary>
            public void NotifySaved() => _saved?.Invoke();
            /// <summary>模拟编辑窗已释放，并通知宿主。</summary>
            public void CloseEditorForTest()
            {
                EditorSession = null;
                var closed = _closed;
                _closed = null;
                _saved = null;
                closed?.Invoke();
            }
            public bool CloseProjectEditor()
            {
                CloseCount++;
                // 先模拟关闭确认时的同步重入，再返回用户决定。
                OnClose?.Invoke();
                if (AllowClose) CloseEditorForTest();
                return AllowClose;
            }
            public void ShowSettings()
            {
                SettingsOpenCount++;
                if (SettingsFailure != null) throw SettingsFailure;
            }
            public void CloseSettings() => SettingsCloseCount++;
        }

        /// <summary>被动视图测试替身，只记录工程事件和摘要。</summary>
        private sealed class TestView : IMainView
        {
            public string OpenPath, NewPath, Name, Log;
            public string ProjectStatus;
            public bool ProjectBusy, NewCandidate;
            public string SelectedProjectPath { get; set; }
            public IReadOnlyList<KeyValuePair<string, string>> Choices = new KeyValuePair<string, string>[0];
            public int BrowseCount;
            public int SummaryCount;
            public event EventHandler NewProjectRequested;
            public event EventHandler OpenProjectRequested;
            public event EventHandler SelectProjectRequested;
            public event EventHandler EditProjectRequested;
            public event EventHandler SaveProjectRequested;
            public event EventHandler ObjectSettingsRequested { add { } remove { } }
            public event EventHandler SettingsRequested;
            public event EventHandler ConnectRequested { add { } remove { } }
            public event EventHandler TeachRequested { add { } remove { } }
            public event EventHandler StartMarkRequested { add { } remove { } }
            public event EventHandler StopMarkRequested { add { } remove { } }
            public event EventHandler CancelSelectionRequested { add { } remove { } }
            public string ConnectionStatus { set { } }
            public string WorkpieceInfo { set { } }
            public string LogText { set { Log = value; } }
            public string ChooseNewProjectPath() => NewPath;
            public string ChooseOpenProjectPath() { BrowseCount++; return OpenPath; }
            public void SetProjectChoices(IReadOnlyList<KeyValuePair<string, string>> projects, string currentPath)
            {
                Choices = projects.ToArray();
                SelectedProjectPath = currentPath;
            }
            public void Select(string path)
            {
                SelectedProjectPath = path;
                SelectProjectRequested?.Invoke(this, EventArgs.Empty);
            }
            public void SetProject(string name, string material, string color, string size, int count)
            {
                Name = name;
                SummaryCount++;
            }
            /// <summary>记录正式 Presenter 发布的工程状态与入口联动标志。</summary>
            public void SetProjectStatus(string message, bool isBusy, bool hasNewCandidate)
            {
                ProjectStatus = message;
                ProjectBusy = isBusy;
                NewCandidate = hasNewCandidate;
            }
            public void Open() => OpenProjectRequested?.Invoke(this, EventArgs.Empty);
            public void New() => NewProjectRequested?.Invoke(this, EventArgs.Empty);
            public void Settings() => SettingsRequested?.Invoke(this, EventArgs.Empty);
            public void Edit() => EditProjectRequested?.Invoke(this, EventArgs.Empty);
            public void RunOnUi(Action action) => action();
            private EventHandler _disposed;
            public void BindDisposed(EventHandler handler) => _disposed += handler;
            public void DisposeView() => _disposed?.Invoke(this, EventArgs.Empty);
            public void Save() => SaveProjectRequested?.Invoke(this, EventArgs.Empty);
            public void ShowBusy(string message) { }
            public void HideBusy() { }
        }
    }
}
