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

        /// <summary>空值与只读是独立限制；任一状态成立时都不能恢复文本输入。</summary>
        [TestMethod]
        public void NumericBlankAndReadOnlyRemainIndependent()
        {
            using (var number = new DarkNumericUpDown())
            {
                number.Value = 12m;
                var input = (TextBox)number.Controls["_text"];
                Assert.IsNotNull(input);
                int changes = 0;
                number.ValueChanged += (sender, args) => changes++;

                // 1、先进入空值状态，再切换只读；占位符及输入限制都不能被覆盖。
                number.Blank = true;
                number.ReadOnly = true;
                number.ReadOnly = false;
                Assert.IsTrue(number.Blank);
                Assert.AreEqual("—", input.Text);
                Assert.IsTrue(input.ReadOnly);
                Assert.IsFalse(input.TabStop);
                Assert.AreEqual(12m, number.Value);

                // 2、恢复有效值时，宿主仍要求只读则继续禁止编辑。
                number.ReadOnly = true;
                number.Value = 18m;
                Assert.IsFalse(number.Blank);
                Assert.IsTrue(input.ReadOnly);
                Assert.IsFalse(input.TabStop);
                Assert.AreEqual(18m, number.Value);

                // 3、全部限制解除后才恢复输入；程序赋值和状态变化不发布用户修改事件。
                number.ReadOnly = false;
                Assert.IsFalse(input.ReadOnly);
                Assert.IsTrue(input.TabStop);
                number.Blank = true;
                number.Blank = false;
                Assert.IsFalse(input.ReadOnly);
                Assert.IsTrue(input.TabStop);
                Assert.IsFalse(number.HasInvalidText);
                Assert.AreEqual(18m, number.Value);
                Assert.AreEqual(0, changes);
            }
        }

        /// <summary>放大字体不裁切数字输入；不可编辑状态禁止步进鼠标反馈。</summary>
        [TestMethod]
        public void NumericLayoutAndSpinFeedbackRespectFontAndAccess()
        {
            using (var largerFont = new System.Drawing.Font(
                FireflyLite.Application.UI.Theming.FireflyTheme.UiFont.FontFamily, 18f))
            using (var number = new DarkNumericUpDown())
            {
                var input = (TextBox)number.Controls["_text"];
                Assert.IsNotNull(input);
                number.Value = 12m;
                int changes = 0;
                number.ValueChanged += (sender, eventArgs) => changes++;

                // 1、字号放大后，最小高度及布局均容纳真实文字高度。
                number.Font = largerFont;
                number.Height = 24;
                number.PerformLayout();
                Assert.IsTrue(number.MinimumSize.Height >= input.PreferredHeight + 8);
                Assert.IsTrue(input.Top >= 0);
                Assert.IsTrue(input.Bottom <= number.ClientSize.Height,
                    "放大字体后数字文本超出控件。");
                Assert.AreEqual(largerFont.Size, input.Font.Size);

                // 2、读取真实自绘按钮的命中区域，调用现有鼠标处理逻辑。
                //    不依赖截图颜色或系统鼠标位置。
                var flags = System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic;
                var up = (System.Drawing.Rectangle)typeof(DarkNumericUpDown).GetMethod("UpBounds", flags)
                    .Invoke(number, null);
                var press = typeof(DarkNumericUpDown).GetMethod("OnMouseDown", flags);
                var pressed = typeof(DarkNumericUpDown).GetField("_pressedSpin", flags);
                var args = new MouseEventArgs(MouseButtons.Left, 1, up.Left + up.Width / 2,
                    up.Top + up.Height / 2, 0);
                number.Blank = true;
                press.Invoke(number, new object[] { args });
                Assert.AreEqual(0, (int)pressed.GetValue(number));
                Assert.AreEqual(12m, number.Value);
                number.Blank = false;
                number.ReadOnly = true;
                press.Invoke(number, new object[] { args });
                Assert.AreEqual(0, (int)pressed.GetValue(number));
                number.ReadOnly = false;
                number.Enabled = false;
                press.Invoke(number, new object[] { args });
                Assert.AreEqual(0, (int)pressed.GetValue(number));
                Assert.AreEqual(0, changes);

                // 3、全部限制解除后，原有步进交互仍有效。
                number.Enabled = true;
                press.Invoke(number, new object[] { args });
                Assert.AreEqual(1, (int)pressed.GetValue(number));
                Assert.AreEqual(12m + number.Increment, number.Value);
                Assert.AreEqual(1, changes);
                number.Blank = true;
                Assert.AreEqual(0, (int)pressed.GetValue(number));
            }
        }

        /// <summary>活动表格单元格的待应用状态不得通过查询被接受或取消。</summary>
        [TestMethod]
        public void SnapshotPreservesActiveGridEditUntilExplicitResolution()
        {
            // WinForms 编辑控件必须在 STA 线程完成创建、编辑与释放。
            Exception failure = null;
            var thread = new System.Threading.Thread(() =>
            {
                try
                {
                    using (var host = new Form { ShowInTaskbar = false, Width = 480, Height = 300 })
                    using (var grid = new DataGridView { AllowUserToAddRows = false, Dock = DockStyle.Fill,
                        EditMode = DataGridViewEditMode.EditProgrammatically })
                    {
                        try
                        {
                            grid.Columns.Add("name", "名称");
                            grid.Rows.Add("原内容");
                            host.Controls.Add(grid);
                            // 创建真实窗口及编辑控件所需的布局和句柄，不启动正式软件。
                            host.Show();
                            host.PerformLayout();
                            grid.Focus();
                            grid.CurrentCell = grid.Rows[0].Cells[0];
                            var snapshot = new PropertyInputSnapshot(grid);
                            Assert.IsFalse(snapshot.IsChanged(), "阶段0：刚建立基线时不得存在待处理输入。编辑状态=" + grid.IsCurrentCellInEditMode);

                            // 1、进入单元格编辑即视为待处理，查询不得结束原生编辑。
                            Assert.IsTrue(grid.BeginEdit(false), "阶段1：首次进入单元格编辑失败。");
                            var editor = grid.EditingControl as TextBox;
                            Assert.IsNotNull(editor);
                            editor.Text = "未提交内容";
                            Assert.IsTrue(snapshot.IsChanged(), "阶段1：活动编辑未被识别。");
                            Assert.IsTrue(grid.IsCurrentCellInEditMode, "阶段1：快照查询不应结束活动编辑。");
                            Assert.AreEqual("原内容", grid.CurrentCell.Value);
                            Assert.AreEqual("未提交内容", editor.Text);

                            // 2、CancelEdit 取消单元格修改，但原生控件可能仍保留编辑会话。
                            //    先核对原值，再显式离开单元格；不得把取消变成提交。
                            var cell = grid.CurrentCell;
                            Assert.IsTrue(grid.CancelEdit(), "阶段2：取消编辑失败。");
                            Assert.AreEqual("原内容", cell.Value, "阶段2：取消操作修改了原始单元格。");
                            grid.CurrentCell = null;
                            Assert.IsFalse(grid.IsCurrentCellInEditMode, "阶段2：离开单元格后仍处于编辑模式。");
                            Assert.AreEqual("原内容", cell.Value, "阶段2：离开单元格时错误提交了已取消的输入。");
                            Assert.IsFalse(snapshot.IsChanged(), "阶段2：取消后仍有输入变化。");

                            // 3、重新选择并明确结束编辑后，新单元格值仍是未应用的属性草稿。
                            grid.CurrentCell = cell;
                            Assert.IsTrue(grid.BeginEdit(false), "阶段3：再次进入单元格编辑失败。");
                            ((TextBox)grid.EditingControl).Text = "新内容";
                            Assert.IsTrue(grid.EndEdit(), "阶段3：结束编辑失败。");
                            Assert.AreEqual("新内容", grid.CurrentCell.Value);
                            Assert.IsTrue(snapshot.IsChanged(), "阶段3：结束单元格编辑后应保留属性草稿。");
                            Assert.IsFalse(new PropertyInputSnapshot(grid).IsChanged(), "阶段3：新快照仍报告待处理输入，编辑状态=" + grid.IsCurrentCellInEditMode);
                        }
                        catch (Exception ex)
                        {
                            // 先保存原始断言或编辑异常，避免释放异常覆盖真正失败原因。
                            failure = ex;
                        }
                        finally
                        {
                            // 释放列集合前结束原生编辑，防止残留编辑控件被重新定位。
                            if (grid.IsCurrentCellInEditMode) grid.CancelEdit();
                            grid.CurrentCell = null;
                            host.Controls.Remove(grid);
                            host.Close();
                        }
                    }
                }
                catch (Exception ex)
                {
                    // 保留先前断言异常；清理失败本身也不能被忽略。
                    failure = failure == null ? ex : new AggregateException(failure, ex);
                }
            });
            thread.SetApartmentState(System.Threading.ApartmentState.STA);
            thread.Start();
            thread.Join();

            // 将 STA 线程上的真实断言失败传回测试运行器，不吞掉异常。
            if (failure != null)
                System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(failure).Throw();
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
