using System;
using System.Drawing;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Objects;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Application.UI.ControlStyle;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>独立的普通图片资源管理窗口；不绑定工程编辑器、设备或加工流程。</summary>
    public sealed class OfflineImageLibraryForm : Form
    {
        private readonly OfflineImageLibrary _library=new OfflineImageLibrary();
        private readonly ListView _list=new DetailListView();
        private readonly TextBox _title=new InputTextBox();
        private readonly TextBox _search=new InputTextBox();
        private readonly FlatCheckBox _skipDuplicates=new FlatCheckBox{Text="跳过重复内容",Checked=true,AutoSize=true};
        private readonly Label _summary=new BodyLabel();
        private readonly Label _status=new MutedLabel();
        private readonly ProgressBar _progress=new TaskProgressBar{Width=160,Minimum=0,Visible=false};
        private readonly Button _cancelImport=new SecondaryButton{Visible=false};
        private readonly Timer _importTimer=new Timer{Interval=30};
        private readonly Timer _previewTimer=new Timer{Interval=80};
        private OfflineImageSort _sort=OfflineImageSort.Name;
        private bool _descending;
        private static readonly string[] ColumnNames={"文件名称","格式","字节数","内容版本"};
        private static readonly OfflineImageSort[] ColumnSorts={OfflineImageSort.Name,OfflineImageSort.Format,
            OfflineImageSort.ByteLength,OfflineImageSort.ContentVersion};
        private OfflineImageImportBatch _batch;
        private bool _disposing;
        private bool IsImporting => _batch!=null;
        private readonly PictureBox _preview=new PictureBox();
        private readonly TextBox _details=new InputTextBox();
        private bool _refreshing;
        private Guid? _displayedDocument;
        private OfflineImageResource _previewed;
        private readonly Button _new=new SecondaryButton(),_open=new SecondaryButton(),_close=new SecondaryButton(),
            _clearSearch=new SecondaryButton(),_save=new PrimaryButton(),_saveAs=new SecondaryButton(),_add=new SecondaryButton(),
            _remove=new SecondaryButton(),_rename=new SecondaryButton();
        private const string Filter="图片资源包 (*.fimg)|*.fimg";

        /// <summary>初始化独立图片资源窗口及主题。</summary>
        public OfflineImageLibraryForm()
        {
            // 1、直接复用应用主题，不单独维护窗口配色与字体。
            FireflyTheme.Apply(this);
            BackColor=FireflyTheme.WindowBack;
            AutoScaleMode=AutoScaleMode.Dpi;
            _skipDuplicates.Font=FireflyTheme.UiFont;
            Text="离线图片资源管理";
            StartPosition=FormStartPosition.CenterParent;
            MinimumSize=new Size(700,380);
            ClientSize=new Size(1050,560);
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(8),BackColor=FireflyTheme.ContentBack};
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            // 2、构建文件工具栏和搜索区域，批次状态由原有定时器管理。
            var tools=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
            AddButton(tools,_new,"新建",NewDocument);
            AddButton(tools,_open,"打开",OpenDocument);
            AddButton(tools,_save,"保存",()=>SaveDocument(false));
            AddButton(tools,_saveAs,"另存为",()=>SaveDocument(true));
            AddButton(tools,_add,"导入图片",ImportImage);
            AddButton(tools,_remove,"移除选中",RemoveImage);
            AddButton(tools,_close,"关闭",Close);
            tools.Controls.Add(_progress);
            AddButton(tools,_cancelImport,"取消导入",CancelImport);
            _importTimer.Tick+=OnImportTick;
            var metadata=new FlowLayoutPanel{Dock=DockStyle.Fill,AutoSize=true,WrapContents=true};
            metadata.Controls.Add(new BodyLabel{Text="文档名称",AutoSize=true,Margin=new Padding(3,8,3,3)});
            _title.Width=220;_title.MaxLength=255;
            metadata.Controls.Add(_title);
            AddButton(metadata,_rename,"应用名称",RenameDocument);
            _summary.AutoSize=true;_summary.Margin=new Padding(10,8,3,3);
            metadata.Controls.Add(_summary);
            metadata.Controls.Add(new BodyLabel{Text="搜索",AutoSize=true,Margin=new Padding(3,8,3,3)});
            _search.Width=180;_search.MaxLength=255;metadata.Controls.Add(_search);
            AddButton(metadata,_clearSearch,"清空搜索",()=>_search.Clear());
            metadata.Controls.Add(_skipDuplicates);

            // 3、详情列表、预览和状态栏沿用现有控件，不改变资源选择行为。
            _list.Dock=DockStyle.Fill;_list.View=View.Details;_list.FullRowSelect=true;
            _list.MultiSelect=true;_list.HideSelection=false;
            _list.Columns.Add(ColumnNames[0],230);_list.Columns.Add(ColumnNames[1],75);
            _list.Columns.Add(ColumnNames[2],105);_list.Columns.Add(ColumnNames[3],260);
            _list.ColumnClick+=(s,e)=>SortByColumn(e.Column);
            _previewTimer.Tick+=OnPreviewTick;
            UpdateSortHeaders();
            _list.SelectedIndexChanged+=(s,e)=>
            {
                if(_refreshing||_disposing)return;
                UpdateButtons();
                QueuePreview();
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
            detailsPanel.Controls.Add(new BodyLabel{Text="图片预览与资源详情",AutoSize=true},0,0);
            _preview.Dock=DockStyle.Fill;_preview.SizeMode=PictureBoxSizeMode.Zoom;
            _preview.BackColor=FireflyTheme.ContentBack;_preview.BorderStyle=BorderStyle.FixedSingle;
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

        /// <summary>创建公共按钮并绑定回调。</summary>
        /// <param name="panel">承载按钮的布局容器。</param>
        /// <param name="button">需要配置的公共按钮。</param>
        /// <param name="text">显示文字。</param>
        /// <param name="action">点击时执行的回调。</param>
        private static void AddButton(FlowLayoutPanel panel,Button button,string text,Action action)
        {
            // 测量公共字体下的中文文字宽度，避免固定宽度截断。
            button.Text=text;button.AutoSize=false;
            button.Size=new Size(Math.Max(72,TextRenderer.MeasureText(text,button.Font).Width+24),28);
            button.Click+=(s,e)=>action();
            panel.Controls.Add(button);
        }

        private OfflineImageResource SelectedResource =>
            _list.SelectedItems.Count==1?_list.SelectedItems[0].Tag as OfflineImageResource:null;

        private bool HasTitleDraft => _library.Session.Current!=null&&
            !StringComparer.Ordinal.Equals(_title.Text,_library.Session.Current.Info.Title);

        /// <summary>根据批次和文档状态更新控件可用性。</summary>
        private void UpdateButtons()
        {
            bool idle=!IsImporting;
            bool active=_library.Session.Current!=null&&idle;
            _new.Enabled=_open.Enabled=_close.Enabled=idle;
            _save.Enabled=_saveAs.Enabled=_add.Enabled=active;
            _remove.Enabled=active&&_list.SelectedItems.Count>0;
            _search.Enabled=_skipDuplicates.Enabled=_clearSearch.Enabled=active;
            _title.Enabled=active;_rename.Enabled=active&&HasTitleDraft;
            _list.Enabled=idle;
            _cancelImport.Visible=IsImporting;
            _cancelImport.Enabled=IsImporting;
            _progress.Visible=IsImporting;
        }

        /// <summary>切换列排序规则。</summary>
        /// <param name="index">列表列索引。</param>
        private void SortByColumn(int index)
        {
            if(IsImporting||index<0||index>=ColumnSorts.Length)return;
            var next=ColumnSorts[index];
            _descending=next==_sort&&!_descending;
            _sort=next;
            UpdateSortHeaders();
            RefreshView("资源排序已更新。",true);
        }

        /// <summary>刷新列头排序标记。</summary>
        private void UpdateSortHeaders()
        {
            for(int i=0;i<ColumnNames.Length;i++)
                _list.Columns[i].Text=ColumnNames[i]+(ColumnSorts[i]==_sort?(_descending?" ↓":" ↑"):"");
        }

        /// <summary>生成资源身份与内容版本组合键。</summary>
        /// <param name="reference">资源引用。</param>
        /// <returns>资源身份与内容版本组合键。</returns>
        private static Tuple<Guid,Guid> Key(ImageAssetReference reference)=>
            Tuple.Create(reference.ResourceId,reference.ContentVersion);

        /// <summary>刷新列表并保留有效选择、名称草稿及滚动位置。</summary>
        /// <param name="message">状态栏反馈文字。</param>
        /// <param name="preserveTitleDraft">是否保留同文档的未应用名称。</param>
        /// <param name="preferred">优先恢复选择的资源引用。</param>
        private void RefreshView(string message,bool preserveTitleDraft=false,ImageAssetReference preferred=null)
        {
            // 记录文档身份，仅同一文档可恢复选择和名称草稿。
            var current=_library.Session.Current;
            bool sameDocument=current!=null&&_displayedDocument==current.Info.DocumentId;
            var selected=new HashSet<Tuple<Guid,Guid>>();
            if(sameDocument)
                foreach(ListViewItem row in _list.SelectedItems)
                    selected.Add(Key(((OfflineImageResource)row.Tag).Reference));
            if(preferred!=null){selected.Clear();selected.Add(Key(preferred));}
            Tuple<Guid,Guid> top=null;
            if(sameDocument&&preferred==null&&_list.IsHandleCreated&&_list.Items.Count>0&&
                _list.TopItem?.Tag is OfflineImageResource topResource)
                top=Key(topResource.Reference);
            _previewTimer.Stop();
            bool keepTitle=preserveTitleDraft&&sameDocument&&HasTitleDraft;
            _refreshing=true;
            // 暂停列表绘制，重建期间屏蔽事件。
            _list.BeginUpdate();
            try
            {
                if(!keepTitle)_title.Text=current?.Info.Title??string.Empty;
                if(!sameDocument||preferred!=null)_search.Clear();
                var rows=new List<ListViewItem>();
                ListViewItem topRow=null,focusRow=null;
                if(current!=null)
                    foreach(var resource in _library.Search(_search.Text,_sort,_descending))
                    {
                        var reference=resource.Reference;
                        var row=new ListViewItem(reference.FileName){Tag=resource};
                        row.SubItems.Add(reference.Format.ToString());
                        row.SubItems.Add(resource.ByteLength.ToString("N0"));
                        row.SubItems.Add(reference.ContentVersion.ToString("N"));
                        rows.Add(row);
                        if(top!=null&&top.Equals(Key(reference)))topRow=row;
                    }
                _list.Items.Clear();
                _list.Items.AddRange(rows.ToArray());
                foreach(var row in rows)
                    if(selected.Contains(Key(((OfflineImageResource)row.Tag).Reference)))
                    {
                        row.Selected=true;
                        if(focusRow==null)focusRow=row;
                    }
                if(focusRow!=null)focusRow.Focused=true;
                if(_list.IsHandleCreated)
                {
                    if(preferred!=null&&focusRow!=null)focusRow.EnsureVisible();
                    else if(topRow!=null)_list.TopItem=topRow;
                }
            }
            finally{_list.EndUpdate();_refreshing=false;}
            _displayedDocument=current?.Info.DocumentId;
            _status.Text=message;
            UpdateButtons();
            UpdateSummary();
            RefreshPreview();
        }

        /// <summary>更新资源计数及未保存标记。</summary>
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

        /// <summary>合并高频选择变化的预览请求。</summary>
        private void QueuePreview()
        {
            // 先停止上次预览请求，再判断是否需要重新解码。
            _previewTimer.Stop();
            var resource=SelectedResource;
            if(resource==null){RefreshPreview();return;}
            if(ReferenceEquals(resource,_previewed))return;
            ReleasePreview();
            _details.Text="正在更新图片预览。";
            _previewTimer.Start();
        }

        /// <summary>处理延迟预览请求。</summary>
        /// <param name="sender">事件发送者。</param>
        /// <param name="e">事件参数。</param>
        private void OnPreviewTick(object sender,EventArgs e)
        {
            _previewTimer.Stop();
            if(!_disposing&&!IsImporting)RefreshPreview();
        }

        /// <summary>生成单选静态缩略图和详情。</summary>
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
                status==ImagePreviewStatus.Drawn?"静态图片预览":OfflineImageRaster.Describe(status)
            });
        }

        /// <summary>解除引用并释放旧缩略图。</summary>
        private void ReleasePreview()
        {
            var image=_preview.Image;
            _preview.Image=null;
            image?.Dispose();
            _previewed=null;
        }

        /// <summary>停止定时器并释放窗口资源。</summary>
        /// <param name="disposing">是否释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            if(disposing&&!_disposing)
            {
                // 先停止定时器，避免窗口关闭后回调已释放控件。
                _disposing=true;
                _importTimer.Stop();
                _importTimer.Tick-=OnImportTick;
                _importTimer.Dispose();
                _previewTimer.Stop();
                _previewTimer.Tick-=OnPreviewTick;
                _previewTimer.Dispose();
                _batch?.Cancel();_batch=null;
                ReleasePreview();
            }
            base.Dispose(disposing);
        }

        /// <summary>应用名称草稿。</summary>
        private void RenameDocument()
        {
            if(IsImporting||!ApplyTitle())return;
            RefreshView("文档名称已更新。");
        }

        /// <summary>校验并应用文档名称。</summary>
        /// <returns>名称有效或无需更新时返回 true。</returns>
        private bool ApplyTitle()
        {
            if(!HasTitleDraft)return true;
            try{_library.Rename(_title.Text);return true;}
            catch(ArgumentException){_status.Text="文档名称无效，请修改后再试。";return false;}
        }

        /// <summary>检查批次及未保存状态。</summary>
        /// <returns>允许离开时返回 true。</returns>
        private bool CanLeave()
        {
            if(IsImporting){_status.Text="请先完成或取消导入。";return false;}
            if(!_library.Session.IsDirty&&!HasTitleDraft)return true;
            var choice=MessageBox.Show(this,"存在未保存内容。是否保存？","图片文档",
                MessageBoxButtons.YesNoCancel,MessageBoxIcon.Question);
            if(choice==DialogResult.Cancel)return false;
            return choice==DialogResult.No||SaveDocument(false);
        }

        /// <summary>新建图片文档。</summary>
        private void NewDocument()
        {
            if(!CanLeave())return;
            _library.New("未命名图片文档",true);
            RefreshView("新文档已建立。");
        }

        /// <summary>打开图片资源包。</summary>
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

        /// <summary>执行保存或另存为交互。</summary>
        /// <param name="saveAs">是否强制选择另存为路径。</param>
        /// <returns>实际保存成功时返回 true。</returns>
        private bool SaveDocument(bool saveAs)
        {
            if(IsImporting||_library.Session.Current==null)return false;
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
            var result=_library.TrySaveAs(path,_title.Text,overwrite);
            if(result==OfflineImageDocumentResult.Success)RefreshView(Describe(result));
            else
            {
                _status.Text=result==OfflineImageDocumentResult.InvalidContent?
                    "文档名称或内容无效，未保存。":Describe(result);
                UpdateButtons();
                UpdateSummary();
            }
            return result==OfflineImageDocumentResult.Success;
        }

        /// <summary>选择普通静态图片。</summary>
        private void ImportImage()
        {
            if(IsImporting||_library.Session.Current==null)return;
            using(var dialog=new OpenFileDialog{Filter="普通图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.tga",
                CheckFileExists=true,Multiselect=true,RestoreDirectory=true})
            {
                if(dialog.ShowDialog(this)!=DialogResult.OK){_status.Text="已取消导入。";return;}
                if(dialog.FileNames.Length>OfflineImageLibrary.MaxBatchFiles)
                {_status.Text="一次最多导入128个文件。";return;}
                StartImport(dialog.FileNames);
            }
        }

        /// <summary>建立批次并启动逐文件导入。</summary>
        /// <param name="paths">待导入的文件路径。</param>
        private void StartImport(string[] paths)
        {
            if(IsImporting||_library.Session.Current==null)return;
            _batch=_library.BeginImportBatch(paths,_skipDuplicates.Checked);
            if(_batch.IsFinished){FinishImport();return;}
            _previewTimer.Stop();
            _progress.Maximum=_batch.Total;_progress.Value=0;
            _status.Text="准备导入 0 / "+_batch.Total+" 项。";
            UpdateButtons();
            _importTimer.Start();
        }

        /// <summary>推进单个文件并处理批次结束。</summary>
        /// <param name="sender">事件发送者。</param>
        /// <param name="e">事件参数。</param>
        private void OnImportTick(object sender,EventArgs e)
        {
            if(_disposing||!IsImporting)return;
            _importTimer.Stop();
            try
            {
                if(!_batch.IsFinished)_batch.Step();
                _progress.Value=_batch.Processed;
                _status.Text="已处理 "+_batch.Processed+" / "+_batch.Total+" 项。";
                if(_batch.IsFinished)FinishImport();
            }
            catch
            {
                // 意外异常不吞掉；先结束批次并恢复界面，防止定时器反复触发。
                if(_batch!=null)
                {
                    _batch.Cancel();_batch=null;
                    RefreshView("导入意外终止；已加入的资源保留。",true);
                }
                throw;
            }
            finally
            {
                if(!_disposing&&IsImporting)_importTimer.Start();
            }
        }

        /// <summary>取消余下批次，保留成功项。</summary>
        private void CancelImport()
        {
            if(!IsImporting)return;
            _batch.Cancel();
            FinishImport();
        }

        /// <summary>结束批次并显示结果。</summary>
        private void FinishImport()
        {
            _importTimer.Stop();
            var batch=_batch;
            _batch=null;
            // 只统计已处理文件，未处理项不计失败。
            var results=batch.Results;
            int added=results.Count(r=>r.Status==ImagePreviewStatus.Ready&&!r.IsDuplicate);
            int duplicates=results.Count(r=>r.IsDuplicate);
            int failed=results.Count-added-duplicates;
            string prefix=batch.IsCancelled?"已取消；":batch.IsStale?"文档已变化，导入停止；":"";
            string summary=prefix+string.Format("新增 {0} 项，跳过重复 {1} 项，失败 {2} 项，未处理 {3} 项。",
                added,duplicates,failed,batch.Total-batch.Processed);
            var last=batch.IsStale?null:results.LastOrDefault(r=>r.Status==ImagePreviewStatus.Ready&&!r.IsDuplicate);
            RefreshView(summary,true,last?.Asset);
            if(failed>0||duplicates>0)
            {
                var details=results.Where(r=>r.IsDuplicate||r.Status!=ImagePreviewStatus.Ready)
                    .Select(r=>r.FileName+"："+(r.IsDuplicate?"重复内容，已跳过":OfflineImageRaster.Describe(r.Status)));
                using(var report=new Form{Text="批量导入结果",StartPosition=FormStartPosition.CenterParent,
                    ClientSize=new Size(520,320),MinimizeBox=false,MaximizeBox=false})
                {
                    FireflyTheme.Apply(report);
                    report.BackColor=FireflyTheme.WindowBack;
                    var body=new InputTextBox{Dock=DockStyle.Fill,Multiline=true,ReadOnly=true,ScrollBars=ScrollBars.Vertical,
                        Text=summary+Environment.NewLine+string.Join(Environment.NewLine,details)};
                    var ok=new SecondaryButton{Text="关闭",Dock=DockStyle.Bottom,DialogResult=DialogResult.OK};
                    report.Controls.Add(body);report.Controls.Add(ok);
                    report.AcceptButton=ok;report.CancelButton=ok;
                    report.ShowDialog(this);
                }
            }
        }

        /// <summary>确认并移除选中资源。</summary>
        private void RemoveImage()
        {
            if(IsImporting)return;
            var assets=_list.SelectedItems.Cast<ListViewItem>()
                .Select(row=>((OfflineImageResource)row.Tag).Reference).ToArray();
            if(assets.Length==0)return;
            if(MessageBox.Show(this,"是否从当前图片文档移除选中的 "+assets.Length+" 项资源？","移除资源",
                MessageBoxButtons.YesNo,MessageBoxIcon.Question)!=DialogResult.Yes)
            {_status.Text="已取消移除。";return;}
            int removed=_library.RemoveBatch(assets);
            RefreshView("已移除 "+removed+" 项资源。",true);
        }

        /// <summary>选择所有当前可见资源。</summary>
        private void SelectVisibleResources()
        {
            if(IsImporting)return;
            _refreshing=true;
            _list.BeginUpdate();
            try{foreach(ListViewItem row in _list.Items)row.Selected=true;}
            finally{_list.EndUpdate();_refreshing=false;}
            UpdateButtons();QueuePreview();
        }

        /// <summary>按批次和焦点分派快捷键。</summary>
        /// <param name="msg">当前 Windows 消息。</param>
        /// <param name="keyData">按键及修饰键。</param>
        /// <returns>已处理时返回 true，否则返回基类结果。</returns>
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
        {
            // 批次运行中阻止会更改文档的快捷键，只允许取消。
            if(IsImporting)
            {
                if(keyData==Keys.Escape){CancelImport();return true;}
                if(keyData==(Keys.Control|Keys.N)||keyData==(Keys.Control|Keys.O)||
                    keyData==(Keys.Control|Keys.S)||keyData==(Keys.Control|Keys.Shift|Keys.S)||
                    keyData==(Keys.Control|Keys.I)||keyData==(Keys.Control|Keys.F)||
                    keyData==(Keys.Control|Keys.A)||keyData==Keys.Delete)return true;
                return base.ProcessCmdKey(ref msg,keyData);
            }
            switch(keyData)
            {
                case Keys.Control|Keys.N: NewDocument();return true;
                case Keys.Control|Keys.O: OpenDocument();return true;
                case Keys.Control|Keys.S: SaveDocument(false);return true;
                case Keys.Control|Keys.Shift|Keys.S: SaveDocument(true);return true;
                case Keys.Control|Keys.I: ImportImage();return true;
                case Keys.Control|Keys.F:
                    if(_search.Enabled){_search.Focus();_search.SelectAll();}
                    return true;
                case Keys.Control|Keys.A:
                    if(_list.Focused){SelectVisibleResources();return true;}
                    break;
                case Keys.Delete:
                    if(_list.Focused){RemoveImage();return true;}
                    break;
            }
            return base.ProcessCmdKey(ref msg,keyData);
        }

        /// <summary>关闭前确认未保存内容。</summary>
        /// <param name="e">事件参数。</param>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if(!e.Cancel&&!CanLeave())e.Cancel=true;
        }

        /// <summary>转换文件操作状态为中文提示。</summary>
        /// <param name="result">文件操作结果。</param>
        /// <returns>对应中文状态提示。</returns>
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
                case OfflineImageDocumentResult.ExternalChange:return "文件已被外部修改。";
                default:return "未知文件操作结果。";
            }
        }
    }
}
