using System;
using System.Drawing;
using System.Linq;
using FireflyLite.Model.Objects;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>独立的普通图片资源管理窗口；不绑定工程编辑器、设备或加工流程。</summary>
    public sealed class OfflineImageLibraryForm : Form
    {
        private readonly OfflineImageLibrary _library=new OfflineImageLibrary();
        private readonly ListView _list=new ListView();
        private readonly TextBox _title=new TextBox();
        private readonly TextBox _search=new TextBox();
        private readonly CheckBox _skipDuplicates=new CheckBox{Text="跳过重复内容",Checked=true,AutoSize=true};
        private readonly Label _summary=new Label();
        private readonly Label _status=new Label();
        private readonly PictureBox _preview=new PictureBox();
        private readonly TextBox _details=new TextBox();
        private bool _refreshing;
        private Guid? _displayedDocument;
        private OfflineImageResource _previewed;
        private readonly Button _save=new Button(),_saveAs=new Button(),_add=new Button(),
            _remove=new Button(),_rename=new Button();
        private const string Filter="图片资源包 (*.fimg)|*.fimg";

        public OfflineImageLibraryForm()
        {
            Text="离线图片资源管理";
            StartPosition=FormStartPosition.CenterParent;
            MinimumSize=new Size(700,380);
            ClientSize=new Size(1050,560);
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
            metadata.Controls.Add(new Label{Text="搜索",AutoSize=true,Margin=new Padding(3,8,3,3)});
            _search.Width=180;_search.MaxLength=255;metadata.Controls.Add(_search);
            AddButton(metadata,new Button(),"清空搜索",()=>_search.Clear());
            metadata.Controls.Add(_skipDuplicates);

            _list.Dock=DockStyle.Fill;_list.View=View.Details;_list.FullRowSelect=true;
            _list.MultiSelect=true;_list.HideSelection=false;
            _list.Columns.Add("文件名称",230);_list.Columns.Add("格式",75);
            _list.Columns.Add("字节数",105);_list.Columns.Add("内容版本",260);
            _list.SelectedIndexChanged+=(s,e)=>
            {
                if(_refreshing)return;
                UpdateButtons();
                RefreshPreview();
            };
            _status.Dock=DockStyle.Fill;_status.AutoSize=true;_status.Padding=new Padding(4);
            root.Controls.Add(tools,0,0);root.Controls.Add(metadata,0,1);
            var content=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,65));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,35));
            var detailsPanel=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=3,Padding=new Padding(8,0,0,0)};
            detailsPanel.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            detailsPanel.RowStyles.Add(new RowStyle(SizeType.Percent,60));
            detailsPanel.RowStyles.Add(new RowStyle(SizeType.Percent,40));
            detailsPanel.Controls.Add(new Label{Text="图片预览与资源详情",AutoSize=true},0,0);
            _preview.Dock=DockStyle.Fill;_preview.SizeMode=PictureBoxSizeMode.Zoom;
            _preview.BackColor=Color.WhiteSmoke;_preview.BorderStyle=BorderStyle.FixedSingle;
            _details.Dock=DockStyle.Fill;_details.Multiline=true;_details.ReadOnly=true;
            _details.ScrollBars=ScrollBars.Vertical;_details.WordWrap=true;
            detailsPanel.Controls.Add(_preview,0,1);detailsPanel.Controls.Add(_details,0,2);
            content.Controls.Add(_list,0,0);content.Controls.Add(detailsPanel,1,0);
            root.Controls.Add(content,0,2);root.Controls.Add(_status,0,3);
            Controls.Add(root);
            _title.TextChanged+=(s,e)=>{if(!_refreshing){UpdateButtons();UpdateSummary();}};
            _search.TextChanged+=(s,e)=>{if(!_refreshing)RefreshView("搜索结果已更新。",true);};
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
            _remove.Enabled=active&&_list.SelectedItems.Count>0;
            _search.Enabled=active;_skipDuplicates.Enabled=active;
            _title.Enabled=active;_rename.Enabled=active&&HasTitleDraft;
        }

        private void RefreshView(string message,bool preserveTitleDraft=false,ImageAssetReference preferred=null)
        {
            var current=_library.Session.Current;
            bool sameDocument=current!=null&&_displayedDocument==current.Info.DocumentId;
            var selected=sameDocument?_list.SelectedItems.Cast<ListViewItem>()
                .Select(row=>((OfflineImageResource)row.Tag).Reference).ToArray():
                new ImageAssetReference[0];
            if(preferred!=null)selected=new[]{preferred};
            bool keepTitle=preserveTitleDraft&&sameDocument&&HasTitleDraft;
            _refreshing=true;
            _list.BeginUpdate();
            try
            {
                if(!keepTitle)_title.Text=current?.Info.Title??string.Empty;
                if(!sameDocument||preferred!=null)_search.Clear();
                _list.Items.Clear();
                if(current!=null)
                    foreach(var resource in _library.Search(_search.Text))
                    {
                        var reference=resource.Reference;
                        var row=new ListViewItem(reference.FileName){Tag=resource};
                        row.SubItems.Add(reference.Format.ToString());
                        row.SubItems.Add(resource.ByteLength.ToString("N0"));
                        row.SubItems.Add(reference.ContentVersion.ToString("N"));
                        _list.Items.Add(row);
                        if(selected.Any(a=>reference.ResourceId==a.ResourceId&&reference.ContentVersion==a.ContentVersion))
                        {row.Selected=true;row.Focused=true;}
                    }
            }
            finally{_list.EndUpdate();_refreshing=false;}
            _displayedDocument=current?.Info.DocumentId;
            _status.Text=message;
            UpdateButtons();
            UpdateSummary();
            RefreshPreview();
        }

        private void UpdateSummary()
        {
            var current=_library.Session.Current;
            bool dirty=_library.Session.IsDirty||HasTitleDraft;
            Text=current==null?"离线图片资源管理":
                current.Info.Title+(dirty?" *":"")+" - 离线图片资源管理";
            _summary.Text=current==null?"无文档":
                string.Format("显示 {0}/{1} 项 · {2:N0} 字节 · {3}",_list.Items.Count,current.Resources.Count,current.TotalBytes,
                    dirty?"未保存":"已保存");
        }

        private void RefreshPreview()
        {
            var resource=SelectedResource;
            if(ReferenceEquals(resource,_previewed)&&resource!=null)return;
            ReleasePreview();
            if(resource==null){_details.Text=_list.SelectedItems.Count>1?"已选择多项，请单选查看图片预览。":"请选择图片资源。";return;}
            _previewed=resource;
            var r=resource.Reference;
            var status=OfflineImageThumbnail.Create(resource,OfflineImageThumbnail.MaxSide,
                out var bitmap,out var size);
            _preview.Image=bitmap;
            _details.Text=string.Join(Environment.NewLine,new[]{
                "名称："+r.FileName,
                "格式："+r.Format,
                "原始像素："+(size.IsEmpty?"未知":size.Width+" × "+size.Height),
                "字节数："+resource.ByteLength.ToString("N0"),
                "资源 ID："+r.ResourceId.ToString("N"),
                "内容版本："+r.ContentVersion.ToString("N"),
                "SHA-256："+resource.Sha256,
                status==ImagePreviewStatus.Drawn?"静态图片预览":ImagePreviewService.Describe(status)
            });
        }

        private void ReleasePreview()
        {
            var image=_preview.Image;
            _preview.Image=null;
            image?.Dispose();
            _previewed=null;
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing)ReleasePreview();
            base.Dispose(disposing);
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
            bool overwrite=false;
            if(System.IO.File.Exists(path))
            {
                if(MessageBox.Show(this,"目标文件已存在，是否覆盖？","确认覆盖",
                    MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)
                {_status.Text="已取消覆盖。";return false;}
                overwrite=true;
            }
            if(!ApplyTitle())return false;
            var result=_library.Session.TrySaveAs(path,overwrite);
            RefreshView(Describe(result));
            return result==OfflineImageDocumentResult.Success;
        }

        private void ImportImage()
        {
            using(var dialog=new OpenFileDialog{Filter="普通图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.tga",
                CheckFileExists=true,Multiselect=true,RestoreDirectory=true})
            {
                if(dialog.ShowDialog(this)!=DialogResult.OK){_status.Text="已取消导入。";return;}
                if(dialog.FileNames.Length>OfflineImageLibrary.MaxBatchFiles)
                {_status.Text="一次最多导入128个文件。";return;}
                var results=_library.ImportBatch(dialog.FileNames,_skipDuplicates.Checked);
                int added=results.Count(r=>r.Status==ImagePreviewStatus.Ready&&!r.IsDuplicate);
                int duplicates=results.Count(r=>r.IsDuplicate);
                int failed=results.Count-added-duplicates;
                string summary=string.Format("新增 {0} 项，跳过重复 {1} 项，失败 {2} 项。",added,duplicates,failed);
                var last=results.LastOrDefault(r=>r.Status==ImagePreviewStatus.Ready&&!r.IsDuplicate);
                RefreshView(summary,true,last?.Asset);
                if(failed>0||duplicates>0)
                {
                    var details=results.Where(r=>r.IsDuplicate||r.Status!=ImagePreviewStatus.Ready)
                        .Select(r=>r.FileName+"："+(r.IsDuplicate?"重复内容，已跳过":ImagePreviewService.Describe(r.Status)));
                    MessageBox.Show(this,summary+Environment.NewLine+string.Join(Environment.NewLine,details),
                        "批量导入结果",MessageBoxButtons.OK,MessageBoxIcon.Information);
                }
            }
        }

        private void RemoveImage()
        {
            var assets=_list.SelectedItems.Cast<ListViewItem>()
                .Select(row=>((OfflineImageResource)row.Tag).Reference).ToArray();
            if(assets.Length==0)return;
            if(MessageBox.Show(this,"是否从当前图片文档移除选中的 "+assets.Length+" 项资源？","移除资源",
                MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)
            {_status.Text="已取消移除。";return;}
            int removed=_library.RemoveBatch(assets);
            RefreshView("已移除 "+removed+" 项资源。",true);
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
