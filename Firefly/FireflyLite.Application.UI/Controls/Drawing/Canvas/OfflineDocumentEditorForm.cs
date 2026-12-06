using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>独立普通文档编辑窗口。仅编辑文字说明及静态图片资源。</summary>
    public sealed class OfflineDocumentEditorForm : Form
    {
        private readonly OfflineDocumentEditor _editor=new OfflineDocumentEditor();
        private readonly TextBox _title=new TextBox{Dock=DockStyle.Fill,MaxLength=255};
        private readonly TextBox _notes=new TextBox{Dock=DockStyle.Fill,Multiline=true,ScrollBars=ScrollBars.Vertical,MaxLength=OfflineDocument.MaxNotesBytes};
        private readonly ListBox _images=new ListBox{Dock=DockStyle.Fill};
        private readonly PictureBox _preview=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=Color.WhiteSmoke};
        private readonly Label _details=new Label{Dock=DockStyle.Fill,AutoSize=true};
        private readonly Label _status=new Label{Dock=DockStyle.Fill,AutoSize=true};
        private readonly Label _state=new Label{Dock=DockStyle.Fill,AutoSize=true};
        private readonly Button _save=new Button(),_saveAs=new Button(),_apply=new Button(),_discard=new Button(),
            _import=new Button(),_remove=new Button(),_reload=new Button(),_revert=new Button();
        private bool _refreshing;
        private OfflineImageResource _previewed;
        private const string DocumentFilter="普通离线文档 (*.odoc)|*.odoc";

        private sealed class ResourceItem
        {
            public OfflineImageResource Resource { get; }
            public ResourceItem(OfflineImageResource resource){Resource=resource;}
            public override string ToString()=>Resource.Reference.FileName+"  ["+Resource.Reference.Format+"]";
        }

        public OfflineDocumentEditorForm()
        {
            MinimumSize=new Size(760,460);
            ClientSize=new Size(1080,680);
            StartPosition=FormStartPosition.CenterParent;
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(10)};
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var tools=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
            AddButton(tools,new Button(),"新建",NewDocument);
            AddButton(tools,new Button(),"打开",OpenDocument);
            AddButton(tools,new Button(),"导入旧资源包",ImportLegacy);
            AddButton(tools,_save,"保存",()=>SaveDocument(false));
            AddButton(tools,_saveAs,"另存为",()=>SaveDocument(true));
            AddButton(tools,_reload,"重新加载",()=>RestoreDocument(true));
            AddButton(tools,_revert,"恢复已保存",()=>RestoreDocument(false));
            AddButton(tools,new Button(),"关闭",Close);
            root.Controls.Add(tools,0,0);root.Controls.Add(_state,0,1);
            var content=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1};
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            var left=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(4)};
            left.RowStyles.Add(new RowStyle(SizeType.AutoSize));left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            left.RowStyles.Add(new RowStyle(SizeType.AutoSize));left.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            left.Controls.Add(new Label{Text="文档名称",AutoSize=true},0,0);left.Controls.Add(_title,0,1);
            left.Controls.Add(new Label{Text="文字说明（UTF-8 最大 64 KiB）",AutoSize=true},0,2);left.Controls.Add(_notes,0,3);
            var edits=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true};
            AddButton(edits,_apply,"应用草稿",()=>ShowResult(_editor.TryApplyDraft()));
            AddButton(edits,_discard,"放弃草稿",DiscardDraft);
            left.Controls.Add(edits,0,4);
            var right=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(4)};
            right.RowStyles.Add(new RowStyle(SizeType.AutoSize));right.RowStyles.Add(new RowStyle(SizeType.Percent,45));
            right.RowStyles.Add(new RowStyle(SizeType.Percent,55));right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var imageTools=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true};
            AddButton(imageTools,_import,"导入图片",ImportImages);
            AddButton(imageTools,_remove,"移除选中",RemoveImage);
            right.Controls.Add(imageTools,0,0);right.Controls.Add(_images,0,1);right.Controls.Add(_preview,0,2);
            right.Controls.Add(_details,0,3);
            content.Controls.Add(left,0,0);content.Controls.Add(right,1,0);
            root.Controls.Add(content,0,2);root.Controls.Add(_status,0,3);Controls.Add(root);
            _title.TextChanged+=(s,e)=>TextEdited();
            _notes.TextChanged+=(s,e)=>TextEdited();
            _images.SelectedIndexChanged+=(s,e)=>{if(!_refreshing){UpdateState();RefreshPreview();}};
            RefreshView("请新建或打开普通离线文档。");
        }

        private static void AddButton(FlowLayoutPanel host,Button button,string text,Action action)
        {
            button.Text=text;button.AutoSize=true;button.Click+=(s,e)=>action();host.Controls.Add(button);
        }

        private OfflineImageResource SelectedResource=>(_images.SelectedItem as ResourceItem)?.Resource;

        private void TextEdited()
        {
            if(_refreshing||!_editor.HasDocument)return;
            _editor.TryEditText(_title.Text,_notes.Text);
            UpdateState();
        }

        private void UpdateState()
        {
            bool active=_editor.HasDocument;
            _title.Enabled=_notes.Enabled=_images.Enabled=active;
            _save.Enabled=_saveAs.Enabled=_import.Enabled=active;
            _apply.Enabled=_discard.Enabled=active&&_editor.HasDraft;
            _remove.Enabled=active&&SelectedResource!=null;
            _reload.Enabled=_revert.Enabled=active&&_editor.FilePath!=null;
            Text="独立普通文档编辑器"+(_editor.IsDirty?" *":string.Empty);
            _state.Text=!active?"无文档":(_editor.IsDirty?"未保存":"已保存")+
                (_editor.HasDraft?" | 有编辑草稿":"")+" | "+_editor.DraftImages.Count+" 项图片";
        }

        private void RefreshView(string message)
        {
            var selected=SelectedResource;
            _refreshing=true;
            try
            {
                _title.Text=_editor.DraftTitle;_notes.Text=_editor.DraftNotes;
                _images.BeginUpdate();
                try
                {
                    _images.Items.Clear();
                    foreach(var resource in _editor.DraftImages)
                    {
                        int index=_images.Items.Add(new ResourceItem(resource));
                        if(ReferenceEquals(selected,resource))_images.SelectedIndex=index;
                    }
                }
                finally{_images.EndUpdate();}
            }
            finally{_refreshing=false;}
            _status.Text=message;UpdateState();RefreshPreview();
        }

        private void RefreshPreview()
        {
            var selected=SelectedResource;
            if(ReferenceEquals(selected,_previewed))return;
            ReleasePreview();
            if(selected==null)return;
            _previewed=selected;
            var result=OfflineImageThumbnail.Create(selected,OfflineImageThumbnail.MaxSide,out var bitmap,out var size);
            _preview.Image=bitmap;
            _details.Text=selected.Reference.FileName+" | "+selected.ByteLength+" bytes | "+
                (result==ImagePreviewStatus.Drawn?size.Width+" × "+size.Height:OfflineImageRaster.Describe(result));
        }

        private void ReleasePreview()
        {
            var previous=_preview.Image;_preview.Image=null;previous?.Dispose();
            _previewed=null;_details.Text=string.Empty;
        }

        private bool ShowResult(OfflineImageDocumentResult result)
        {
            if(result==OfflineImageDocumentResult.Success){RefreshView("操作成功。");return true;}
            _status.Text=result==OfflineImageDocumentResult.ExternalChange?
                "文件已被外部修改。草稿已保留，请另存为或确认重新加载。":
                result==OfflineImageDocumentResult.InvalidContent?"文档内容无效或损坏，请检查名称、文字长度及文件。":
                OfflineImageLibraryForm.Describe(result);
            UpdateState();return false;
        }

        private bool CanLeave()
        {
            if(!_editor.IsDirty)return true;
            var choice=MessageBox.Show(this,"文档存在未保存内容。是否保存？","未保存文档",
                MessageBoxButtons.YesNoCancel,MessageBoxIcon.Warning);
            if(choice==DialogResult.Cancel)return false;
            return choice==DialogResult.No||SaveDocument(false);
        }

        private void NewDocument()
        {
            if(CanLeave())ShowResult(_editor.TryNew("未命名文档",true));
        }

        private void OpenDocument()
        {
            using(var dialog=new OpenFileDialog{Filter=DocumentFilter,CheckFileExists=true})
                if(dialog.ShowDialog(this)==DialogResult.OK&&CanLeave())
                    ShowResult(_editor.TryOpen(dialog.FileName,true));
        }

        private void ImportLegacy()
        {
            using(var dialog=new OpenFileDialog{Filter="图片资源包 (*.fimg)|*.fimg",CheckFileExists=true})
                if(dialog.ShowDialog(this)==DialogResult.OK&&CanLeave())
                    ShowResult(_editor.TryImportImagePackage(dialog.FileName,true));
        }

        private bool SaveToPath(string path,bool overwrite)=>ShowResult(_editor.TrySaveAs(path,overwrite));

        private bool SaveDocument(bool saveAs)
        {
            if(!_editor.HasDocument)return false;
            if(!saveAs&&_editor.FilePath!=null)return SaveToPath(_editor.FilePath,true);
            using(var dialog=new SaveFileDialog{Filter=DocumentFilter,DefaultExt="odoc",AddExtension=true,OverwritePrompt=false})
            {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return false;
                bool exists=File.Exists(dialog.FileName);
                if(exists&&MessageBox.Show(this,"是否覆盖选定文件？","覆盖确认",MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning)!=DialogResult.Yes)return false;
                return SaveToPath(dialog.FileName,exists);
            }
        }

        private void RestoreDocument(bool reload)
        {
            if(_editor.IsDirty&&MessageBox.Show(this,"此操作将放弃当前未保存内容。是否继续？","恢复确认",
                MessageBoxButtons.YesNo,MessageBoxIcon.Warning)!=DialogResult.Yes)return;
            ShowResult(reload?_editor.TryReload(true):_editor.TryRevert(true));
        }

        private void DiscardDraft()
        {
            if(!_editor.HasDraft)return;
            if(MessageBox.Show(this,"是否放弃当前编辑草稿？已应用的内存内容不受影响。","草稿确认",
                MessageBoxButtons.YesNo,MessageBoxIcon.Question)==DialogResult.Yes)
                ShowResult(_editor.TryDiscardDraft());
        }

        private ImagePreviewStatus ImportPath(string path)
        {
            var result=_editor.ImportImage(path,out _);
            if(result==ImagePreviewStatus.Ready)RefreshView("图片已加入草稿。");
            else{_status.Text=OfflineImageRaster.Describe(result);UpdateState();}
            return result;
        }

        private void ImportImages()
        {
            using(var dialog=new OpenFileDialog{Filter="静态图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.tga",CheckFileExists=true})
                if(dialog.ShowDialog(this)==DialogResult.OK)ImportPath(dialog.FileName);
        }

        private void RemoveImage()
        {
            var resource=SelectedResource;
            if(resource==null)return;
            if(MessageBox.Show(this,"是否从当前草稿移除此图片？原始文件不会删除。","移除图片",
                MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)return;
            if(_editor.RemoveImage(resource.Reference.ResourceId,resource.Reference.ContentVersion))
                RefreshView("图片已从草稿移除。");
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if(!e.Cancel&&!CanLeave())e.Cancel=true;
        }

        protected override void Dispose(bool disposing)
        {
            if(disposing)ReleasePreview();
            base.Dispose(disposing);
        }
    }
}
