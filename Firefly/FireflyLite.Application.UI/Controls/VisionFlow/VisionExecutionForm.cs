using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows.Forms;
using FireflyLite.Model.Vision;
using FireflyLite.Vision.Execution;

namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    /// <summary>独立标量示例的离线调试窗，不执行当前工程或任何真实设备操作。</summary>
    public sealed partial class VisionExecutionForm : Form
    {
        #region 字段与属性

        /// <summary>当前示例的取消源；非空表示运行尚未结束。</summary>
        private CancellationTokenSource _cancellation;

        #endregion

        #region 构造函数

        /// <summary>初始化设计器布局与离线调试事件。</summary>
        public VisionExecutionForm()
        {
            InitializeComponent();
            runButton.Click += OnRun;
            cancelButton.Click += delegate { _cancellation?.Cancel(); };
        }

        #endregion

        #region 私有方法

        /// <summary>运行独立示例，异步等待结果后在 UI 线程更新报告。</summary>
        /// <param name="sender">运行按钮。</param>
        /// <param name="e">点击事件。</param>
        private async void OnRun(object sender, EventArgs e)
        {
            // 1、清空历史展示，防止误读上一轮结果。
            if (_cancellation != null) return;
            _cancellation = new CancellationTokenSource();
            runButton.Enabled = false;
            cancelButton.Enabled = true;
            results.Items.Clear();
            outputBox.Clear();
            statusLabel.Text = "正在运行独立模拟示例。";

            try
            {
                // 2、每轮创建独立示例，不读取当前工程、相机或设备。
                VisionWorkflow workflow;
                var runner = OfflineScalarExamples.Create(out workflow);
                var report = await runner.RunDetailedAsync(workflow, _cancellation.Token);

                // 3、只展示本轮报告；失败和取消没有最终输出。
                foreach (var node in report.Nodes)
                {
                    var row = new ListViewItem(node.Name ?? "");
                    row.SubItems.Add(node.State.ToString());
                    row.SubItems.Add(node.Duration.TotalMilliseconds.ToString("F2", CultureInfo.InvariantCulture));
                    row.SubItems.Add(node.Message);
                    results.Items.Add(row);
                }
                outputBox.Lines = report.Outputs.Select(p => p.Key + " = " +
                    Convert.ToString(p.Value.Data, CultureInfo.InvariantCulture)).ToArray();
                statusLabel.Text = report.State + " | " + report.RunId + " | " + report.Message;
            }
            catch (OperationCanceledException)
            {
                statusLabel.Text = "示例已取消。";
            }
            catch (Exception ex)
            {
                statusLabel.Text = ex.Message;
            }
            finally
            {
                // 4、运行结束才释放取消源并恢复按钮。
                _cancellation.Dispose();
                _cancellation = null;
                runButton.Enabled = true;
                cancelButton.Enabled = false;
            }
        }

        #endregion

        #region 交互方法

        /// <summary>运行尚未结束时请求协作取消并阻止关闭，避免异步更新已释放的控件。</summary>
        /// <param name="e">窗口关闭事件。</param>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if (_cancellation != null)
            {
                _cancellation.Cancel();
                e.Cancel = true;
                statusLabel.Text = "取消请求已发送；运行结束后可关闭。";
            }
        }

        #endregion
    }
}
