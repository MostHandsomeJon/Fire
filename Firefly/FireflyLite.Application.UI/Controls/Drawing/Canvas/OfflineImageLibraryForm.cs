using System;
using System.Drawing;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>独立的普通图片资源管理窗口；不绑定工程编辑器、设备或加工流程。</summary>
    public sealed class OfflineImageLibraryForm : Form
    {
        private readonly OfflineImageLibrary _library=new OfflineImageLibrary();
        private readonly ListView _list=new ListView();
        private readonly TextBox _title=new TextBox();
        private readonly Label _summary=new Label();
        private readonly Label _status=new Label();
        private readonly Button _save=new Button(),_saveAs=new Button(),_add=new Button(),
            _remove=new Button(),_rename=new Button();
        private const string Filter="图片资源包 (*.fimg)|*.fimg";

        public OfflineImageLibraryForm()
        {
            Text="离线图片资源管理";
            StartPosition=FormStartPosition.CenterParent;
            MinimumSize=new Size(700,380);
            ClientSize=new Size(850,500);
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(8)};
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var tools=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
            AddButton(tools,new Button(),"新建",NewDocument);
            AddButton(tools,new Button(),"打开",OpenDocument);
            AddButton(tools,_save,"保存",()=>SaveDocument(false));
            AddButton(tools,_saveAs,"另存为",()=>SaveDocument(true));
            AddButton(tools,_add,"导入图片",ImportImage);
            AddButton(tools,_remove,"移除选中",RemoveImage);
            AddButton(tools,new Button(),"关闭",Close);
            var metadata=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
            metadata.Controls.Add(new Label{Text="文档名称",AutoSize=true,Margin=new Padding(3,8,3,3)});
            _title.Width=220;_title.MaxLength=255;
            metadata.Controls.Add(_title);
            AddButton(metadata,_rename,"应用名称",RenameDocument);
            _summary.AutoSize=true;_summary.Margin=new Padding(10,8,3,3);
            metadata.Controls.Add(_summary);

            _list.Dock=DockStyle.Fill;_list.View=View.Details;_list.FullRowSelect=true;
            _list.MultiSelect=false;_list.HideSelection=false;
            _list.Columns.Add("文件名称",230);_list.Columns.Add("格式",75);
            _list.Columns.Add("字节数",105);_list.Columns.Add("内容版本",260);
            _list.SelectedIndexChanged+=(s,e)=>UpdateButtons();
            _status.Dock=DockStyle.Fill;_status.AutoSize=true;_status.Padding=new Padding(4);
            root.Controls.Add(tools,0,0);root.Controls.Add(metadata,0,1);
            root.Controls.Add(_list,0,2);root.Controls.Add(_status,0,3);
            Controls.Add(root);
            _title.TextChanged+=(s,e)=>UpdateButtons();
            RefreshView("请新建或打开图片资源包。");
        }

        private static void AddButton(FlowLayoutPanel panel,Button button,string text,Action action)
        {
            button.Text=text;button.AutoSize=true;
            button.Click+=(s,e)=>action();
            panel.Controls.Add(button);
        }

        private OfflineImageResource SelectedResource =>
            _list.SelectedItems.Count==1?_list.SelectedItems[0].Tag as OfflineImageResource:null;

        private bool HasTitleDraft => _library.Session.Current!=null&&
            !StringComparer.Ordinal.Equals(_title.Text,_library.Session.Current.Info.Title);

        private void UpdateButtons()
        {
            bool active=_library.Session.Current!=null;
            _save.Enabled=_saveAs.Enabled=_add.Enabled=active;
            _remove.Enabled=active&&SelectedResource!=null;
            _title.Enabled=active;_rename.Enabled=active&&HasTitleDraft;
        }

        private void RefreshView(string message)
        {
            var current=_library.Session.Current;
            Text=current==null?"离线图片资源管理":
                current.Info.Title+(_library.Session.IsDirty?" *":"")+" - 离线图片资源管理";
            _title.Text=current?.Info.Title??string.Empty;
            _list.BeginUpdate();
            try
            {
                _list.Items.Clear();
                if(current!=null)
                    foreach(var resource in current.Resources)
                    {
                        var reference=resource.Reference;
                        var row=new ListViewItem(reference.FileName){Tag=resource};
                        row.SubItems.Add(reference.Format.ToString());
                        row.SubItems.Add(resource.ByteLength.ToString("N0"));
                        row.SubItems.Add(reference.ContentVersion.ToString("N"));
                        _list.Items.Add(row);
                    }
            }
            finally{_list.EndUpdate();}
            _summary.Text=current==null?"无文档":
                string.Format("{0} 项 · {1:N0} 字节 · {2}",current.Resources.Count,current.TotalBytes,
                    _library.Session.IsDirty?"未保存":"已保存");
            _status.Text=message;
            UpdateButtons();
        }

        private void RenameDocument()
        {
            if(!ApplyTitle())return;
            RefreshView("文档名称已更新。");
        }

        private bool ApplyTitle()
        {
            if(!HasTitleDraft)return true;
            try{_library.Rename(_title.Text);return true;}
            catch(ArgumentException){_status.Text="文档名称无效，请修改后再试。";return false;}
        }

        private bool CanLeave()
        {
            if(!_library.Session.IsDirty&&!HasTitleDraft)return true;
            var choice=MessageBox.Show(this,"存在未保存内容。是否保存？","图片文档",
                MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
            if(choice==DialogResult.Cancel)return false;
            return choice==DialogResult.No||SaveDocument(false);
        }

        private void NewDocument()
        {
            if(!CanLeave())return;
            _library.New("未命名图片文档",true);
            RefreshView("新文档已建立。");
        }

        private void OpenDocument()
        {
            using(var dialog=new OpenFileDialog{Filter=Filter,CheckFileExists=true,RestoreDirectory=true})
            {
                if(dialog.ShowDialog(this)!=DialogResult.OK||!CanLeave())return;
                var result=_library.Session.TryOpen(dialog.FileName,true);
                if(result==OfflineImageDocumentResult.Success)RefreshView(Describe(result));
                else _status.Text=Describe(result);
            }
        }

        private bool SaveDocument(bool saveAs)
        {
            if(_library.Session.Current==null)return false;
            if(!ApplyTitle())return false;
            string path=_library.Session.FilePath;
            if(saveAs||path==null)
            {
                using(var dialog=new SaveFileDialog{Filter=Filter,DefaultExt="fimg",AddExtension=true,
                    OverwritePrompt=false,RestoreDirectory=true})
                {
                    if(dialog.ShowDialog(this)!=DialogResult.OK)return false;
                    path=dialog.FileName;
                }
            }
            var result=_library.Session.TrySaveAs(path);
            if(result==OfflineImageDocumentResult.DestinationExists)
            {
                if(MessageBox.Show(this,"目标文件已存在，是否覆盖？","确认覆盖",
                    MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)
                {RefreshView("已取消覆盖。");return false;}
                result=_library.Session.TrySaveAs(path,true);
            }
            RefreshView(Describe(result));
            return result==OfflineImageDocumentResult.Success;
        }

        private void ImportImage()
        {
            if(!ApplyTitle())return;
            using(var dialog=new OpenFileDialog{Filter="普通图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.tga",
                CheckFileExists=true,Multiselect=false,RestoreDirectory=true})
            {
                if(dialog.ShowDialog(this)!=DialogResult.OK){RefreshView("已取消导入。");return;}
                var status=_library.Import(dialog.FileName,out var asset);
                RefreshView(status==ImagePreviewStatus.Ready?"图片已加入资源列表。":ImagePreviewService.Describe(status));
            }
        }

        private void RemoveImage()
        {
            var asset=SelectedResource?.Reference;
            if(asset==null||!ApplyTitle())return;
            if(MessageBox.Show(this,"是否从当前图片文档移除此资源？","移除资源",
                MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)
            {RefreshView("已取消移除。");return;}
            _library.Remove(asset.ResourceId,asset.ContentVersion);
            RefreshView("资源已移除。");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if(!e.Cancel&&!CanLeave())e.Cancel=true;
        }

        public static string Describe(OfflineImageDocumentResult result)
        {
            switch(result)
            {
                case OfflineImageDocumentResult.Success:return "文件操作成功。";
                case OfflineImageDocumentResult.NoDocument:return "当前没有图片文档。";
                case OfflineImageDocumentResult.SavePathRequired:return "请指定保存路径。";
                case OfflineImageDocumentResult.UnsavedChanges:return "请先处理未保存内容。";
                case OfflineImageDocumentResult.DestinationExists:return "目标文件已存在。";
                case OfflineImageDocumentResult.InvalidPath:return "文件路径无效。";
                case OfflineImageDocumentResult.FileNotFound:return "文件不存在。";
                case OfflineImageDocumentResult.DirectoryNotFound:return "目录不存在。";
                case OfflineImageDocumentResult.InvalidContent:return "资源包内容无效或损坏。";
                case OfflineImageDocumentResult.AccessDenied:return "文件访问被拒绝。";
                case OfflineImageDocumentResult.UnsupportedOperation:return "文件操作不受支持。";
                case OfflineImageDocumentResult.IoFailure:return "文件读写失败。";
                default:return "未知文件操作结果。";
            }
        }
    }
}
