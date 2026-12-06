using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;
using FireflyLite.Vision.Workflow;

namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    /// <summary>
    /// 命名流程输出配置窗。只管理文档中的输出引用，不执行算子或读取实际运行结果。
    /// </summary>
    public sealed partial class OperatorOutputSelector : Form
    {
        #region 字段与属性

        /// <summary>当前编辑文档。</summary>
        private VisionWorkflow _workflow;

        /// <summary>统一编辑服务。</summary>
        private WorkflowEditor _editor;

        /// <summary>候选输出引用，与来源下拉框索引一致。</summary>
        private readonly List<VisionPortReference> _ports = new List<VisionPortReference>();

        /// <summary>已配置的命名输出，与输出列表索引一致。</summary>
        private readonly List<string> _names = new List<string>();

        /// <summary>本次窗口会话是否实际修改过输出。</summary>
        public bool HasChanges { get; private set; }

        #endregion

        #region 构造函数

        /// <summary>设计器构造函数，不加载工程数据。</summary>
        public OperatorOutputSelector()
        {
            InitializeComponent();
            applyButton.Click += delegate { ApplyOutput(); };
            removeButton.Click += delegate { RemoveOutput(); };
            closeButton.Click += delegate { Close(); };
            outputList.SelectedIndexChanged += delegate { ShowSelectedOutput(); };
        }

        /// <summary>加载当前流程及启用节点的可用输出端口。</summary>
        /// <param name="workflow">当前流程文档。</param>
        /// <param name="registry">算子定义注册器。</param>
        public OperatorOutputSelector(VisionWorkflow workflow, OperatorRegistry registry) : this()
        {
            _workflow = workflow ?? throw new ArgumentNullException(nameof(workflow));
            _editor = new WorkflowEditor(registry);

            // 1、枚举全部启用节点的输出端口，而非默认选择最后一个节点。
            foreach (VisionOperatorNode node in workflow.Nodes.Where(n => n.IsEnabled))
            {
                OperatorDefinition definition;
                if (!registry.TryGet(node.OperatorTypeId, out definition))
                {
                    continue;
                }

                foreach (VisionPortDefinition port in definition.Outputs)
                {
                    _ports.Add(new VisionPortReference { NodeId = node.Id, PortKey = port.Key });
                    sourceBox.Items.Add(node.Name + " [" + node.Id.ToString("N").Substring(0, 8) +
                        "] / " + port.Name + " [" + port.DataType + "]");
                }
            }

            // 2、显示已有配置，不自动新增或覆盖输出。
            applyButton.Enabled = _ports.Count > 0;
            if (_ports.Count > 0)
            {
                sourceBox.SelectedIndex = 0;
            }
            RefreshOutputs();
        }

        #endregion

        #region 私有方法

        /// <summary>刷新命名输出列表及引用关系。</summary>
        private void RefreshOutputs()
        {
            outputList.Items.Clear();
            _names.Clear();
            foreach (var pair in _workflow.Outputs.OrderBy(p => p.Key, StringComparer.Ordinal))
            {
                _names.Add(pair.Key);
                VisionOperatorNode node = _workflow.Nodes.Single(n => n.Id == pair.Value.NodeId);
                outputList.Items.Add(pair.Key + " ← " + node.Name + "." + pair.Value.PortKey);
            }
            removeButton.Enabled = false;
        }

        /// <summary>选择已有输出时回显名称及端口，方便显式替换。</summary>
        private void ShowSelectedOutput()
        {
            int index = outputList.SelectedIndex;
            removeButton.Enabled = index >= 0;
            if (index < 0 || _workflow == null)
            {
                return;
            }

            nameBox.Text = _names[index];
            VisionPortReference reference = _workflow.Outputs[_names[index]];
            sourceBox.SelectedIndex = _ports.FindIndex(p => p.NodeId == reference.NodeId && p.PortKey == reference.PortKey);
        }

        /// <summary>通过编辑服务提交命名输出；替换前明确确认。</summary>
        private void ApplyOutput()
        {
            if (_editor == null || sourceBox.SelectedIndex < 0)
            {
                return;
            }

            string name = nameBox.Text.Trim();
            VisionPortReference port = _ports[sourceBox.SelectedIndex];
            VisionPortReference old;
            // 1、同名不同引用属于替换，不能静默覆盖原输出。
            if (_workflow.Outputs.TryGetValue(name, out old) &&
                (old.NodeId != port.NodeId || old.PortKey != port.PortKey) &&
                MessageBox.Show(this, "替换已有同名输出？", "输出配置",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
            {
                return;
            }

            try
            {
                // 2、最终校验及回滚由服务负责，窗口不直接写入 Outputs。
                bool changed = _editor.SetOutput(_workflow, name, port.NodeId, port.PortKey);
                HasChanges |= changed;
                RefreshOutputs();
                statusLabel.Text = changed ? "输出已应用。" : "输出未变化。";
            }
            catch (ArgumentException ex)
            {
                statusLabel.Text = ex.Message;
            }
            catch (InvalidOperationException ex)
            {
                statusLabel.Text = ex.Message;
            }
        }

        /// <summary>删除选中的命名引用，不影响节点及连接。</summary>
        private void RemoveOutput()
        {
            if (_editor == null || outputList.SelectedIndex < 0)
            {
                return;
            }

            try
            {
                HasChanges |= _editor.RemoveOutput(_workflow, _names[outputList.SelectedIndex]);
                RefreshOutputs();
                statusLabel.Text = "输出引用已删除。";
            }
            catch (InvalidOperationException ex)
            {
                statusLabel.Text = ex.Message;
            }
        }

        #endregion
    }
}
