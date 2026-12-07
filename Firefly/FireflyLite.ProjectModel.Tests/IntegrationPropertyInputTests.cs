using System;
using System.Windows.Forms;
using FireflyLite.Application.UI.Controls;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.ProjectEditor;
using FireflyLite.Model.Project;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Integration
{
    /// <summary>验证公共输入状态及普通离线文档草稿的隔离契约，不启动主程序。</summary>
    [TestClass]
    public sealed class IntegrationPropertyInputTests
    {
        /// <summary>嵌套文本、禁用输入与只读说明具有不同的变化检测规则。</summary>
        [TestMethod]
        public void TextSnapshotDistinguishesEditableAndReadOnlyFields()
        {
            using (var root = new Panel())
            {
                var nested = new Panel();
                var input = new TextBox { Text = "初始名称" };
                var disabled = new TextBox { Text = "保留内容", Enabled = false };
                var note = new TextBox { Text = "只读说明", ReadOnly = true };
                root.Controls.Add(nested);
                nested.Controls.Add(input);
                nested.Controls.Add(disabled);
                nested.Controls.Add(note);
                var snapshot = new PropertyInputSnapshot(root);

                // 1、只读反馈文本不属于编辑输入，不能造成虚假修改。
                Assert.IsFalse(snapshot.IsChanged());
                note.Text = "更新说明";
                Assert.IsFalse(snapshot.IsChanged());

                // 2、普通输入及禁用但仍有含义的输入分别参与快照比较。
                input.Text = "新名称";
                Assert.IsTrue(snapshot.IsChanged());
                input.Text = "初始名称";
                Assert.IsFalse(snapshot.IsChanged());
                disabled.Text = "不同内容";
                Assert.IsTrue(snapshot.IsChanged());
                disabled.Text = "保留内容";
                Assert.IsFalse(snapshot.IsChanged());

                // 3、已释放的编辑器不能被当作完整、未变化的输入。
                nested.Dispose();
                Assert.IsTrue(snapshot.IsChanged());
            }
        }

        /// <summary>数字输入无效时保留已接受值；恢复文本后解除未提交状态。</summary>
        [TestMethod]
        public void NumericSnapshotRetainsInvalidTextUntilExplicitDiscard()
        {
            using (var number = new DarkNumericUpDown())
            {
                number.Value = 12m;
                var snapshot = new PropertyInputSnapshot(number);
                var input = (TextBox)number.Controls["_text"];
                Assert.IsNotNull(input);
                Assert.IsFalse(snapshot.IsChanged());

                // 1、无效文本不修改已接受的数字，状态查询也不得修复用户输入。
                input.Text = "invalid";
                Assert.IsTrue(number.HasInvalidText);
                Assert.AreEqual(12m, number.Value);
                Assert.IsTrue(snapshot.IsChanged());
                Assert.AreEqual("invalid", input.Text);
                Assert.IsFalse(number.TryAccept());
                Assert.AreEqual("invalid", input.Text);

                // 2、只有显式恢复输入后，才重新与原有快照一致。
                number.DiscardInvalidText();
                Assert.IsFalse(number.HasInvalidText);
                Assert.IsFalse(snapshot.IsChanged());
                // 3、缺失值与数字值独立比较，恢复原值后不产生虚假修改。
                number.Blank = true;
                Assert.IsTrue(snapshot.IsChanged());
                number.Blank = false;
                Assert.IsFalse(snapshot.IsChanged());
            }
        }

        /// <summary>组合选择、勾选和普通表格内容参与快照，恢复原值时状态恢复。</summary>
        [TestMethod]
        public void ChoiceAndTableSnapshotDetectsIndependentChanges()
        {
            using (var root = new Panel())
            {
                var combo = new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList };
                combo.Items.AddRange(new object[] { "甲", "乙" });
                combo.SelectedIndex = 0;
                var check = new CheckBox { Checked = true };
                var grid = new DataGridView { AllowUserToAddRows = false };
                grid.Columns.Add("name", "名称");
                grid.Columns.Add("note", "说明");
                grid.Rows.Add("第一项", "原说明");
                root.Controls.Add(combo);
                root.Controls.Add(check);
                root.Controls.Add(grid);
                var snapshot = new PropertyInputSnapshot(root);

                // 1、不同输入各自触发差异，恢复不需要重建快照。
                Assert.IsFalse(snapshot.IsChanged());
                combo.SelectedIndex = 1;
                Assert.IsTrue(snapshot.IsChanged());
                combo.SelectedIndex = 0;
                Assert.IsFalse(snapshot.IsChanged());
                check.Checked = false;
                Assert.IsTrue(snapshot.IsChanged());
                check.Checked = true;
                Assert.IsFalse(snapshot.IsChanged());

                // 2、表格单元格及行数改变均需被识别，不修改原有输入。
                grid.Rows[0].Cells[1].Value = "新说明";
                Assert.IsTrue(snapshot.IsChanged());
                Assert.AreEqual("新说明", grid.Rows[0].Cells[1].Value);
                grid.Rows[0].Cells[1].Value = "原说明";
                Assert.IsFalse(snapshot.IsChanged());
                grid.Rows.Add("第二项", "其他说明");
                Assert.IsTrue(snapshot.IsChanged());
                grid.Rows.RemoveAt(1);
                Assert.IsFalse(snapshot.IsChanged());
            }
        }

        /// <summary>动态页签及替换输入不能绕过原有草稿保护；纯提示不影响状态。</summary>
        [TestMethod]
        public void SnapshotDetectsDynamicInputMembershipChanges()
        {
            using (var root = new TabControl())
            using (var initial = new TabPage("初始页"))
            using (var dynamicPage = new TabPage("动态页"))
            using (var original = new TextBox { Text = "原内容" })
            using (var replacement = new TextBox { Text = "原内容" })
            {
                initial.Controls.Add(original);
                root.TabPages.Add(initial);
                var snapshot = new PropertyInputSnapshot(root);
                Assert.IsFalse(snapshot.IsChanged());

                // 1、添加只读提示页不会引入可编辑数据。
                dynamicPage.Controls.Add(new TextBox { ReadOnly = true, Text = "说明" });
                root.TabPages.Add(dynamicPage);
                Assert.IsFalse(snapshot.IsChanged());

                // 2、新挂载的实际输入必须阻止把旧基线视为完整。
                var extra = new TextBox { Text = "新输入" };
                dynamicPage.Controls.Add(extra);
                Assert.IsTrue(snapshot.IsChanged());
                root.TabPages.Remove(dynamicPage);
                Assert.IsFalse(snapshot.IsChanged());

                // 3、相同数量及文字的替换控件也具有不同身份。
                initial.Controls.Remove(original);
                initial.Controls.Add(replacement);
                Assert.IsTrue(snapshot.IsChanged());
                initial.Controls.Remove(replacement);
                initial.Controls.Add(original);
                Assert.IsFalse(snapshot.IsChanged());

                // 4、明确建立新基线后，新增页的输入正常参与值比较。
                root.TabPages.Add(dynamicPage);
                var accepted = new PropertyInputSnapshot(root);
                Assert.IsFalse(accepted.IsChanged());
                extra.Text = "修改";
                Assert.IsTrue(accepted.IsChanged());
                extra.Text = "新输入";
                Assert.IsFalse(accepted.IsChanged());
            }
        }

        /// <summary>普通文本视图契约测试替身，使用真实输入快照，不替代生产工程窗口。</summary>
        private sealed class NameInputView : IProjectEditorView, IDisposable
        {
            /// <summary>本测试视图独占的名称输入框。</summary>
            private readonly TextBox _input = new TextBox();
            /// <summary>最近明确接受的输入快照。</summary>
            private PropertyInputSnapshot _snapshot;
            /// <summary>最近装载的正式名称。</summary>
            private string _loadedName;
            /// <summary>窗口已明确接受的名称。</summary>
            private string _acceptedName;
            /// <summary>采集调用次数。</summary>
            public int CaptureCount { get; private set; }
            /// <summary>未接受的普通输入。</summary>
            public bool HasPendingEdits => _snapshot.IsChanged();
            /// <summary>已接受名称与正式名称之间的差异。</summary>
            public bool HasEditorChanges => !string.Equals(_loadedName, _acceptedName, StringComparison.Ordinal);

            /// <summary>加载正式名称并建立输入基线。</summary>
            /// <param name="project">当前正式工程快照。</param>
            public void LoadProject(FireflyProject project)
            {
                _loadedName = _acceptedName = project.Info.Name;
                _input.Text = _loadedName;
                _snapshot = new PropertyInputSnapshot(_input);
            }

            /// <summary>模拟普通名称输入，不改变正式工程。</summary>
            /// <param name="name">用户输入名称。</param>
            public void Edit(string name) { _input.Text = name; }

            /// <summary>模拟明确接受输入，仍不发布正式工程。</summary>
            public void Accept()
            {
                _acceptedName = _input.Text;
                _snapshot = new PropertyInputSnapshot(_input);
            }

            /// <summary>仅采集名称至活动工程草稿。</summary>
            /// <param name="draft">Presenter 所有的草稿。</param>
            public void CaptureDraft(ProjectEditDraft draft)
            {
                CaptureCount++;
                draft.Info = new ProjectInfo(draft.Info.Id, _acceptedName);
            }

            /// <summary>释放测试视图输入框。</summary>
            public void Dispose() { _input.Dispose(); }
        }

        /// <summary>实际输入快照与 Presenter 拦截契约联合验证，普通名称须明确接受再应用。</summary>
        [TestMethod]
        public void PresenterRejectsUnacceptedNameInputAndPreservesDocument()
        {
            using (var session = ProjectSession.CreateNew("原名称"))
            using (var view = new NameInputView())
            using (var presenter = new ProjectEditorPresenter(session, view))
            {
                var original = session.Current;
                presenter.BeginEdit();
                Assert.IsFalse(presenter.HasUnappliedWork);

                // 1、尚未接受的输入必须拦截整个文档应用，不调用采集。
                view.Edit("新名称");
                Assert.IsTrue(presenter.HasUnappliedWork);
                Assert.AreEqual(ProjectEditorApplyResult.PendingEdits, presenter.Apply(out var pending));
                Assert.IsNull(pending);
                Assert.AreEqual(0, view.CaptureCount);
                Assert.AreSame(original, session.Current);
                Assert.IsTrue(session.HasActiveDraft);

                // 2、接受仅修改窗口测试视图，之后由 Presenter 发布正式文档。
                view.Accept();
                Assert.IsFalse(view.HasPendingEdits);
                Assert.IsTrue(view.HasEditorChanges);
                Assert.AreSame(original, session.Current);
                Assert.AreEqual(ProjectEditorApplyResult.Applied, presenter.Apply(out var validation));
                Assert.IsFalse(validation.HasErrors);
                Assert.AreEqual(1, view.CaptureCount);
                Assert.AreEqual("新名称", session.Current.Info.Name);
                Assert.AreEqual(original.Info.Id, session.Current.Info.Id);
                Assert.IsFalse(session.HasActiveDraft);
                Assert.IsNull(session.FilePath);
            }
        }
    }
}
