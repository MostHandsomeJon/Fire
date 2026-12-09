using System;
using System.Drawing;
using System.IO;
using System.Text;
using System.Windows.Forms;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Application.UI.Theming;

namespace FireflyLite.Application.Settings
{
    /// <summary>系统设置中的普通 JSON 文本查看区域，仅显示本地文件，不解释或执行配置。</summary>
    internal sealed class SettingsTextPreview : UserControl
    {
        #region 字段

        /// <summary>普通文本文件预览的字节上限。</summary>
        private const int MaxBytes = 256 * 1024;

        /// <summary>当前预览文件名称或空状态说明。</summary>
        private readonly MutedLabel _status;

        /// <summary>只读原文；不绑定设备、算子或工程模型。</summary>
        private readonly TextBox _text;

        #endregion

        #region 构造与普通浏览

        /// <summary>初始化独立的只读文本预览，复用现有公共控件和主题。</summary>
        internal SettingsTextPreview()
        {
            Dock = DockStyle.Fill;
            BackColor = FireflyTheme.ContentBack;
            Font = FireflyTheme.UiFont;
            var layout = new TableLayoutPanel
            {
                Dock = DockStyle.Fill, ColumnCount = 1, RowCount = 3,
                BackColor = FireflyTheme.ContentBack, Padding = new Padding(10)
            };
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
            layout.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var toolbar = new FlowLayoutPanel
            {
                Dock = DockStyle.Fill, AutoSize = true, WrapContents = true
            };
            var open = new SecondaryButton { Text = "打开 JSON（只读）", AutoSize = true };
            open.Name = "openJson";
            open.AccessibleName = open.Text;
            open.Click += OpenFile;
            toolbar.Controls.Add(open);
            var clear = new SecondaryButton { Text = "清空预览", AutoSize = true };
            clear.AccessibleName = clear.Text;
            clear.Click += (sender, args) => ClearPreview();
            toolbar.Controls.Add(clear);

            _text = new TextBox
            {
                Name = "jsonText", Dock = DockStyle.Fill, Multiline = true,
                ReadOnly = true, WordWrap = false, ScrollBars = ScrollBars.Both,
                BackColor = FireflyTheme.ContentBack, ForeColor = FireflyTheme.Text,
                AccessibleName = "JSON 文件原文", Font = FireflyTheme.UiFont
            };
            _status = new MutedLabel
            {
                Name = "jsonStatus", Dock = DockStyle.Fill,
                UseMnemonic = false, Text = "未打开文件；仅浏览文本，不导入或执行配置。"
            };
            layout.Controls.Add(toolbar, 0, 0);
            layout.Controls.Add(_text, 0, 1);
            layout.Controls.Add(_status, 0, 2);
            Controls.Add(layout);
        }

        /// <summary>由用户显式选择普通 JSON 文本，取消时保留现有预览。</summary>
        /// <param name="sender">打开按钮。</param>
        /// <param name="e">点击事件。</param>
        private void OpenFile(object sender, EventArgs e)
        {
            using (var dialog = new OpenFileDialog
            {
                Filter = "JSON 文件 (*.json)|*.json",
                CheckFileExists = true, Multiselect = false, RestoreDirectory = true
            })
            {
                if (dialog.ShowDialog(this) != DialogResult.OK) return;
                TryPreviewFile(dialog.FileName);
            }
        }

        /// <summary>读取有限长度的 UTF-8 原文，不解析 JSON、不加载程序集、不修改文件。</summary>
        /// <param name="path">用户明确选择的普通文本文件。</param>
        /// <returns>成功替换预览为 true，失败保留旧原文为 false。</returns>
        internal bool TryPreviewFile(string path)
        {
            try
            {
                if (!string.Equals(Path.GetExtension(path), ".json", StringComparison.OrdinalIgnoreCase))
                    throw new InvalidDataException("仅支持 JSON 扩展名的普通文本。");
                string candidate;
                // 1、在同一只读流内检查长度并读取，避免无界分配或修改原文件。
                using (var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.Read))
                {
                    if (stream.Length <= 0 || stream.Length > MaxBytes)
                        throw new InvalidDataException("文件为空或超过 256 KiB 预览上限。");
                    var bytes = new byte[(int)stream.Length];
                    int offset = 0;
                    while (offset < bytes.Length)
                    {
                        int count = stream.Read(bytes, offset, bytes.Length - offset);
                        if (count == 0) throw new EndOfStreamException();
                        offset += count;
                    }
                    if (stream.ReadByte() != -1) throw new InvalidDataException("文件读取期间发生变化。");
                    // 2、严格解码 UTF-8；BOM 仅为编码标记，不显示在文本开头。
                    candidate = new UTF8Encoding(false, true).GetString(bytes);
                    if (candidate.Length > 0 && candidate[0] == '\uFEFF') candidate = candidate.Substring(1);
                    if (string.IsNullOrWhiteSpace(candidate)) throw new InvalidDataException("文件没有可显示的内容。");
                }
                // 3、完整读取成功后才替换可见内容，不生成任何业务数据。
                _text.Text = candidate;
                _status.Text = Path.GetFileName(path) + " · 只读原文（未验证 JSON 语法）";
                return true;
            }
            catch (Exception ex) when (ex is IOException || ex is InvalidDataException || ex is UnauthorizedAccessException ||
                ex is ArgumentException || ex is NotSupportedException || ex is System.Security.SecurityException)
            {
                _status.Text = "读取失败；保留原预览。仅支持有限长度的 UTF-8 JSON 文本。";
                return false;
            }
        }

        /// <summary>只清除当前显示区，不修改文件或其他页签。</summary>
        private void ClearPreview()
        {
            _text.Clear();
            _status.Text = "未打开文件；仅浏览文本，不导入或执行配置。";
        }

        #endregion
    }
}
