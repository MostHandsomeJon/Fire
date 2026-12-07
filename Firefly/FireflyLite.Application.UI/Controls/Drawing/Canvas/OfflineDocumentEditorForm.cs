using System;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Application.UI.ControlStyle;
using FireflyLite.Model.Objects;

namespace FireflyLite.Application.UI.Controls
{
    /// <summary>独立普通文档编辑窗口。仅编辑文字说明及静态图片资源。</summary>
    public sealed class OfflineDocumentEditorForm : Form
    {
        /// <summary>窗口唯一编辑服务；所有文件操作和草稿状态均由该服务维护。</summary>
        private readonly OfflineDocumentEditor _editor=new OfflineDocumentEditor();
        /// <summary>普通文档名称输入框；辅助访问名称不依赖相邻标签顺序。</summary>
        private readonly TextBox _title=new InputTextBox{Dock=DockStyle.Fill,MaxLength=255,AccessibleName="文档名称"};
        /// <summary>普通文字说明输入框；草稿及字节上限仍由编辑服务校验。</summary>
        private readonly NativeNotesTextBox _notes=new NativeNotesTextBox{Dock=DockStyle.Fill,Multiline=true,AcceptsTab=false,ScrollBars=ScrollBars.Vertical,MaxLength=OfflineDocument.MaxNotesBytes,AccessibleName="文字说明"};
        /// <summary>静态图片资源列表；仅显示当前文档草稿中的资源。</summary>
        private readonly ListBox _images=new ItemListBox{Dock=DockStyle.Fill,AccessibleName="图片资源列表"};
        /// <summary>静态图片显示区域；无位图时绘制居中提示，并保留下方完整只读说明。</summary>
        private readonly PictureBox _preview=new PictureBox{Dock=DockStyle.Fill,SizeMode=PictureBoxSizeMode.Zoom,BackColor=FireflyTheme.ContentBack,BorderStyle=BorderStyle.FixedSingle,AccessibleName="静态图片预览",AccessibleRole=AccessibleRole.Graphic,TabStop=false};
        /// <summary>图片详情，长文件名只在当前列宽内显示，完整信息保留在工具提示中。</summary>
        private readonly Label _details=new MutedLabel{Dock=DockStyle.Fill,AutoSize=false,AutoEllipsis=true,Height=24,AccessibleName="图片详情",TabStop=false};
        /// <summary>底部操作反馈，固定为一行，避免长错误消息挤压编辑区域。</summary>
        private readonly Label _status=new MutedLabel{Dock=DockStyle.Fill,AutoSize=false,AutoEllipsis=true,Height=24,AccessibleName="文档操作反馈",TabStop=false,ForeColor=FireflyTheme.Text};
        /// <summary>当前普通文档状态的只读显示，不维护独立会话状态。</summary>
        private readonly Label _state=new BodyLabel{Dock=DockStyle.Fill,AutoSize=false,AutoEllipsis=true,Height=24,AccessibleName="文档状态",TabStop=false};
        /// <summary>窗口独占的完整文本提示；最终释放时清空引用。</summary>
        private ToolTip _feedbackTip=new ToolTip();
        /// <summary>只读文件路径反馈；显示已成功打开或保存的路径，不允许直接编辑会话路径。</summary>
        private readonly TextBox _filePath=new InputTextBox{Dock=DockStyle.Fill,ReadOnly=true,AccessibleName="当前文档路径"};
        /// <summary>上次显示的文档身份；仅同一文档允许恢复图片选择及文字选区。</summary>
        private Guid? _displayedDocument;
        /// <summary>文字草稿的实时 UTF-8 长度及校验反馈；不参与正式文档保存。</summary>
        private readonly Label _textFeedback=new MutedLabel{Dock=DockStyle.Fill,AutoSize=false,AutoEllipsis=true,Height=24,AccessibleName="文字说明反馈",TabStop=false};
        /// <summary>防止重复释放位图以及窗口释放后继续处理预览事件。</summary>
        private bool _disposing;
        private readonly Button _save=new PrimaryButton(),_saveAs=new SecondaryButton(),_apply=new PrimaryButton(),_discard=new SecondaryButton(),
            _import=new SecondaryButton(),_remove=new SecondaryButton(),_reload=new SecondaryButton(),_revert=new SecondaryButton();
        /// <summary>程序化刷新时屏蔽事件回写。</summary>
        private bool _refreshing;
        /// <summary>当前缩略图对应的资源。</summary>
        private OfflineImageResource _previewed;
        /// <summary>显式检查当前已保存文件；不自动保存或重新加载草稿。</summary>
        private readonly Button _checkFile=new SecondaryButton();
        /// <summary>普通文档、旧图片资源包及静态图片的原生文件选择器过滤条件。</summary>
        private const string DocumentFilter="普通离线文档 (*.odoc)|*.odoc";
        private const string LegacyImageFilter="图片资源包 (*.fimg)|*.fimg";
        private const string StaticImageFilter="静态图片|*.png;*.jpg;*.jpeg;*.bmp;*.gif;*.tif;*.tiff;*.tga";

        /// <summary>仅供独立普通文档使用的多行输入框，补充原生整段赋值后的显示同步通知。</summary>
        private sealed class NativeNotesTextBox : InputTextBox
        {
            /// <summary>Windows 整段设置控件文字的原生消息。</summary>
            private const int WmSetText=0x000C;
            /// <summary>原生整段赋值成功后的通知，不替代正常 TextChanged。</summary>
            public event EventHandler NativeTextAssigned;

            /// <summary>保留原生文字编辑行为，并在整段赋值完成后通知独立窗口。</summary>
            /// <param name="m">当前 Windows 控件消息。</param>
            protected override void WndProc(ref Message m)
            {
                // 1、必须先交给基类处理，保留原有输入法、选择及撤销行为。
                bool assigning=m.Msg==WmSetText;
                base.WndProc(ref m);
                // 2、多行 EDIT 的 WM_SETTEXT 不保证发送 EN_CHANGE（Microsoft Win32 文档）。
                //    成功后补充通知；关闭期间不再发布，其他消息完全保持原有处理。
                if(assigning&&m.Result!=IntPtr.Zero&&IsHandleCreated&&!IsDisposed&&!Disposing)
                    NativeTextAssigned?.Invoke(this,EventArgs.Empty);
            }
        }

        private sealed class ResourceItem
        {
            public OfflineImageResource Resource { get; }
            /// <summary>建立资源列表显示项。</summary>
            /// <param name="resource">当前不可变图片资源。</param>
            public ResourceItem(OfflineImageResource resource){Resource=resource;}
            /// <summary>返回资源显示文字。</summary>
            /// <returns>资源显示名称及格式。</returns>
            public override string ToString()=>Resource.Reference.FileName+"  ["+Resource.Reference.Format+"]";
        }

        /// <summary>构建独立普通文档窗口、套用公共主题并绑定编辑事件。</summary>
        public OfflineDocumentEditorForm()
        {
            // 1、沿用应用的统一字体和背景；不在独立窗体重新定义配色。
            FireflyTheme.Apply(this);
            BackColor=FireflyTheme.WindowBack;
            AutoScaleMode=AutoScaleMode.Dpi;
            MinimumSize=new Size(760,460);
            ClientSize=new Size(1080,680);
            StartPosition=FormStartPosition.CenterParent;
            // 2、划分工具栏、状态行、编辑内容和底部反馈。容器沿用公共内容区背景。
            var root=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=5,Padding=new Padding(10),BackColor=FireflyTheme.ContentBack};
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            root.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            root.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var tools=CreateActionRow();
            tools.AccessibleName="文档工具栏";
            AddButton(tools,new SecondaryButton(),"新建",NewDocument);
            AddButton(tools,new SecondaryButton(),"打开",OpenDocument);
            AddButton(tools,new SecondaryButton(),"导入旧资源包",ImportLegacy);
            AddButton(tools,_save,"保存",()=>SaveDocument(false));
            AddButton(tools,_saveAs,"另存为",()=>SaveDocument(true));
            AddButton(tools,_checkFile,"检查文件",()=>CheckSavedFile());
            AddButton(tools,_reload,"重新加载",()=>RestoreDocument(true));
            AddButton(tools,_revert,"恢复已保存",()=>RestoreDocument(false));
            AddButton(tools,new SecondaryButton(),"关闭",Close);
            root.Controls.Add(tools,0,0);root.Controls.Add(_state,0,1);
            // 路径使用单行只读公共输入框：长路径可水平滚动、选择和复制，不撑高编辑区。
            var pathRow=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=1,AutoSize=true,BackColor=FireflyTheme.ContentBack};
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.AutoSize));
            pathRow.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,100));
            pathRow.Controls.Add(new BodyLabel{Text="文档路径",AutoSize=true,Anchor=AnchorStyles.Left},0,0);
            pathRow.Controls.Add(_filePath,1,0);
            root.Controls.Add(pathRow,0,2);
            // 3、左侧编辑文字，右侧维护静态图片列表及预览；不直接读写文件。
            var content=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=2,RowCount=2,BackColor=FireflyTheme.ContentBack};
            // 分组标题独占自动高度行，两个内容列仍使用原有比例及内部布局。
            content.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            content.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            content.Controls.Add(CreateSectionHeader("文档内容"),0,0);
            content.Controls.Add(CreateSectionHeader("图片资源"),1,0);
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent,50));
            var left=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=6,Padding=new Padding(4),BackColor=FireflyTheme.ContentBack};
            left.RowStyles.Add(new RowStyle(SizeType.AutoSize));left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            left.RowStyles.Add(new RowStyle(SizeType.AutoSize));left.RowStyles.Add(new RowStyle(SizeType.Percent,100));
            left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            left.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            left.Controls.Add(new BodyLabel{Text="文档名称",AutoSize=true},0,0);left.Controls.Add(_title,0,1);
            left.Controls.Add(new BodyLabel{Text="文字说明（UTF-8 最大 64 KiB）",AutoSize=true},0,2);left.Controls.Add(_notes,0,3);
            var edits=CreateActionRow();
            edits.AccessibleName="文字编辑工具栏";
            AddButton(edits,_apply,"应用草稿",()=>ShowResult(_editor.TryApplyDraft()));
            AddButton(edits,_discard,"放弃草稿",DiscardDraft);
            left.Controls.Add(_textFeedback,0,4);
            left.Controls.Add(edits,0,5);
            var right=new TableLayoutPanel{Dock=DockStyle.Fill,ColumnCount=1,RowCount=4,Padding=new Padding(4),BackColor=FireflyTheme.ContentBack};
            right.RowStyles.Add(new RowStyle(SizeType.AutoSize));right.RowStyles.Add(new RowStyle(SizeType.Percent,45));
            right.RowStyles.Add(new RowStyle(SizeType.Percent,55));right.RowStyles.Add(new RowStyle(SizeType.AutoSize));
            var imageTools=CreateActionRow();
            imageTools.AccessibleName="图片资源工具栏";
            AddButton(imageTools,_import,"导入图片",ImportImages);
            AddButton(imageTools,_remove,"移除选中",RemoveImage);
            right.Controls.Add(imageTools,0,0);right.Controls.Add(_images,0,1);right.Controls.Add(_preview,0,2);
            right.Controls.Add(_details,0,3);
            content.Controls.Add(left,0,1);content.Controls.Add(right,1,1);
            root.Controls.Add(content,0,3);root.Controls.Add(_status,0,4);Controls.Add(root);
            // 依据视觉分组明确设置键盘导航顺序，不依赖控件插入顺序。
            ConfigureTabNavigation(root,tools,pathRow,content,left,edits,right,imageTools);
            // 4、集中初始化普通显示反馈，绑定与解绑使用同一组控件。
            InitializeFeedbackPresentation();
            // 预览区直接绘制空白提示，不增加覆盖控件或占位图片。
            _preview.Paint+=PaintEmptyPreview;
            _preview.SizeChanged+=InvalidatePreviewPresentation;
            _details.TextChanged+=InvalidatePreviewPresentation;
            // 5、所有文本及选择事件都只更新编辑服务和当前窗口状态。
            _title.TextChanged+=(s,e)=>TextEdited();
            _notes.TextChanged+=(s,e)=>TextEdited();
            // 仅补充独立多行文字框的原生整段赋值路径，正常输入仍使用 TextChanged。
            _notes.NativeTextAssigned+=NotesNativeTextAssigned;
            _images.SelectedIndexChanged+=(s,e)=>{if(!_refreshing&&!_disposing){UpdateState();RefreshPreview();}};
            RefreshView("请新建或打开普通离线文档。");
        }

        /// <summary>配置独立普通文档的分组键盘导航，保留 WinForms 原生焦点处理。</summary>
        /// <param name="root">窗口根布局。</param>
        /// <param name="tools">文档工具栏。</param>
        /// <param name="pathRow">可复制的只读路径所在行。</param>
        /// <param name="content">左右内容分组容器。</param>
        /// <param name="left">普通文字编辑区域。</param>
        /// <param name="edits">文字草稿操作行。</param>
        /// <param name="right">静态图片显示区域。</param>
        /// <param name="imageTools">静态图片工具栏。</param>
        private void ConfigureTabNavigation(TableLayoutPanel root,FlowLayoutPanel tools,
            TableLayoutPanel pathRow,TableLayoutPanel content,TableLayoutPanel left,
            FlowLayoutPanel edits,TableLayoutPanel right,FlowLayoutPanel imageTools)
        {
            // 1、只读标题和布局容器本身不占用 Tab 停靠位置。
            //    容器仍保留子控件，WinForms 负责进入子组及跳过禁用控件。
            foreach(var container in new Control[]{root,tools,pathRow,content,left,edits,right,imageTools})
                container.TabStop=false;
            foreach(var label in new[]{pathRow.GetControlFromPosition(0,0),
                content.GetControlFromPosition(0,0),content.GetControlFromPosition(1,0),
                left.GetControlFromPosition(0,0),left.GetControlFromPosition(0,2),
                _state,_status,_textFeedback,_details,_preview})
                label.TabStop=false;

            // 2、固定各父容器内部索引；先文档命令，再路径、左侧文字和右侧资源。
            //    静态标签也使用明确的索引，避免同级索引冲突影响顺序。
            SetTabSequence(tools,_state,pathRow,content,_status);
            SetTabSequence(pathRow.GetControlFromPosition(0,0),_filePath);
            SetTabSequence(content.GetControlFromPosition(0,0),
                content.GetControlFromPosition(1,0),left,right);
            SetTabSequence(left.GetControlFromPosition(0,0),_title,
                left.GetControlFromPosition(0,2),_notes,_textFeedback,edits);
            SetTabSequence(imageTools,_images,_preview,_details);

            // 3、保留只读路径的选择复制能力，以及原生多行文字和列表键盘操作。
            //    不主动抢占焦点，不更改任何快捷键或未保存状态。
            foreach(var control in new Control[]{_filePath,_title,_notes,_images})
                control.TabStop=true;
        }

        /// <summary>按指定的同级控件顺序设置唯一 TabIndex。</summary>
        /// <param name="controls">属于同一父容器的显示或输入控件。</param>
        private static void SetTabSequence(params Control[] controls)
        {
            // 仅设置导航元数据，不触发选择、编辑或文件操作。
            for(int index=0;index<controls.Length;index++)
                controls[index].TabIndex=index;
        }

        /// <summary>创建普通编辑区的只读分组标题，复用现有公共字体和配色。</summary>
        /// <param name="caption">分组标题原文。</param>
        /// <returns>由窗体布局容器拥有的只读标签。</returns>
        private static Label CreateSectionHeader(string caption)
        {
            // 1、只增加视觉分组，不包装或替换实际输入控件，不改变操作入口。
            var header=new BodyLabel{Text=caption,Dock=DockStyle.Fill,AutoSize=false,
                BackColor=FireflyTheme.GridHeaderBack,ForeColor=FireflyTheme.GridHeaderText,
                AccessibleName=caption,AccessibleRole=AccessibleRole.StaticText,TabStop=false,
                Margin=new Padding(4,2,4,2),Padding=new Padding(6,0,6,0)};
            // 2、使用现有字体度量规则限制标题行高，窄窗口下保留原布局及文字省略行为。
            ConfigureFeedbackLabelLayout(header);
            return header;
        }

        /// <summary>获取当前窗口的五个只读反馈控件；不包含普通可编辑文字。</summary>
        /// <returns>仅含显示反馈控件的临时数组，不转移控件所有权。</returns>
        private Control[] GetFeedbackControls()
        {
            // 统一反馈注册范围，避免初始化、事件过滤及释放分别维护不同清单。
            return new Control[]{_state,_status,_details,_textFeedback,_filePath};
        }

        /// <summary>初始化普通反馈显示及完整文字提示。</summary>
        private void InitializeFeedbackPresentation()
        {
            // 1、四类标签采用相同的显示对齐方式；只读路径保持原有单行输入样式。
            // 2、每个控件绑定一次文字事件，并立即同步初始显示文字。
            foreach(var control in GetFeedbackControls())
            {
                if(control is Label label)ConfigureFeedbackLabelLayout(label);
                control.TextChanged+=FeedbackTextChanged;
                FeedbackTextChanged(control,EventArgs.Empty);
            }
        }

        /// <summary>按公共字体度量配置单行反馈区域，保持文字长度与布局尺寸解耦。</summary>
        /// <param name="label">当前窗口登记的普通只读反馈标签。</param>
        private static void ConfigureFeedbackLabelLayout(Label label)
        {
            // 1、保留公共字体及原有颜色；只配置单行显示及对齐方式。
            label.AutoSize=false;
            label.AutoEllipsis=true;
            label.TextAlign=ContentAlignment.MiddleLeft;
            // 明确普通反馈标签是只读文字，辅助访问不将其识别为操作按钮。
            label.AccessibleRole=AccessibleRole.StaticText;
            label.TabStop=false;

            // 2、初始高度以公共字体实际行高为依据，保留原有 24 px 基础高度。
            //    使用固定短样本而非当前反馈内容，避免长消息或换行扩大布局。
            //    后续系统 DPI 缩放仍交给 WinForms，不重复手动乘缩放系数。
            int lineHeight=TextRenderer.MeasureText("国Ag",label.Font).Height;
            label.Height=Math.Max(24,lineHeight+6);
        }

        /// <summary>解除本窗口的普通反馈事件并清除辅助访问说明。</summary>
        private void DetachFeedbackPresentation()
        {
            // 1、按初始化的同一清单解除监听，不触碰普通文本编辑事件。
            //    先解绑再清理，避免关闭过程中重新登记历史说明。
            foreach(var control in GetFeedbackControls())
            {
                control.TextChanged-=FeedbackTextChanged;
                // 2、仅清理仍有效的显示控件，避免解绑后留下历史悬停提示。
                //    原有显示文字保持不变；其他窗口拥有自己的提示组件。
                if(control.IsDisposed)continue;
                _feedbackTip?.SetToolTip(control,string.Empty);
                control.AccessibleDescription=string.Empty;
            }
        }

        /// <summary>释放当前窗口独占的反馈提示组件，并清除所有权引用。</summary>
        private void ReleaseFeedbackTip()
        {
            // 1、先转移至局部变量并清除字段，使重复释放不再访问旧组件。
            var ownedTip=_feedbackTip;
            _feedbackTip=null;
            // 2、提示组件负责释放自己的原生资源；共享字体不属于本窗口。
            ownedTip?.Dispose();
        }

        /// <summary>同步状态标签及只读路径的完整文字到悬停提示和辅助访问说明，不改变当前文档或布局尺寸。</summary>
        /// <param name="sender">发生文字变化的已绑定状态标签或只读路径框。</param>
        /// <param name="e">文本变化事件参数。</param>
        private void FeedbackTextChanged(object sender,EventArgs e)
        {
            // 1、释放阶段禁止再访问窗口拥有的 ToolTip。
            if(_disposing||IsDisposed||Disposing||_feedbackTip==null)return;

            // 2、仅接受当前窗口登记的反馈控件，拒绝其他窗口及普通编辑控件。
            //    关闭或释放的显示控件也不再接收提示更新。
            if(!(sender is Control control)||control.IsDisposed||!GetFeedbackControls().Any(item=>ReferenceEquals(item,control)))return;

            // 3、从同一份原文同步两个显示通道，保留换行和空格。
            //    空字符串会清除对应提示，其他反馈控件保持不变。
            string text=control.Text;
            _feedbackTip.SetToolTip(control,text);
            control.AccessibleDescription=text;
        }

        /// <summary>创建普通文档窗口的公共操作行，统一内容区背景及换行布局。</summary>
        /// <returns>可随内容高度调整、允许按钮换行的布局容器。</returns>
        private static FlowLayoutPanel CreateActionRow()
        {
            // 1、工具栏、文字操作区、图片操作区使用同一种布局策略，
            //    背景直接引用公共主题，避免嵌套容器因宿主变化回退到系统灰色。
            // 2、宽度由父容器分配，允许按钮在窄窗口内换行；
            //    自动高度随行数调整，不使用固定的一行工具栏高度。
            return new FlowLayoutPanel
            {
                Dock=DockStyle.Fill,
                AutoSize=true,
                AutoSizeMode=AutoSizeMode.GrowAndShrink,
                WrapContents=true,
                BackColor=FireflyTheme.ContentBack
            };
        }

        /// <summary>创建操作按钮并绑定指定回调，尺寸随公共字体测量结果调整。</summary>
        /// <param name="host">承载按钮的布局容器。</param>
        /// <param name="button">需要配置的公共按钮。</param>
        /// <param name="text">按钮显示文字。</param>
        /// <param name="action">按钮点击回调。</param>
        private static void AddButton(FlowLayoutPanel host,Button button,string text,Action action)
        {
            // 1、沿用公共按钮自身的字体、绘制及交互状态，不覆盖主题样式。
            button.Text=text;
            // 操作按钮的辅助访问名称沿用可见文字，不改变按钮命令及焦点顺序。
            button.AccessibleName=text;
            // 按操作行中显示顺序固定索引，原生禁用状态仍决定是否可获得焦点。
            button.TabIndex=host.Controls.Count;
            button.TabStop=true;
            button.AutoSize=false;

            // 2、按实际公共字体测量文字宽高，保留原有 72×28 最小尺寸。
            //    避免只测宽度而在字体回退或较高字体度量时垂直裁切文字。
            //    这里是初始尺寸计算，后续窗口缩放仍由 WinForms 负责。
            Size measured=TextRenderer.MeasureText(text,button.Font);
            button.Size=new Size(Math.Max(72,measured.Width+24),Math.Max(28,measured.Height+8));

            // 3、绑定既有业务入口后加入操作行，布局容器统一处理排列及换行。
            button.Click+=(s,e)=>action();
            host.Controls.Add(button);
        }

        private OfflineImageResource SelectedResource=>(_images.SelectedItem as ResourceItem)?.Resource;

        /// <summary>将文本输入同步到草稿；程序化刷新时禁止回写。</summary>
        private void TextEdited()
        {
            // 1、刷新期间 TextChanged 由程序触发，不能覆盖草稿；无文档时直接返回。
            if(_refreshing||_disposing||!_editor.HasDocument)return;
            // 2、只同步输入到草稿，不发布正式快照、不触发保存。
            _editor.TryEditText(_title.Text,_notes.Text);
            UpdateState();
        }

        /// <summary>同步未产生普通文字变化通知的原生赋值，避免后续刷新覆盖已显示文字。</summary>
        /// <param name="sender">本窗口独占的多行文字输入框。</param>
        /// <param name="e">原生赋值完成通知参数。</param>
        private void NotesNativeTextAssigned(object sender,EventArgs e)
        {
            // 1、只接受当前文档已经完成显示的输入控件；切换、刷新、关闭时不回写。
            if(!ReferenceEquals(sender,_notes)||_refreshing||_disposing||!_editor.HasDocument||
                _editor.Current?.DocumentId!=_displayedDocument)return;
            // 2、正常 TextChanged 已经同步时不重复更新。仅在原生文字与草稿
            //    确实不同时复用原有同步入口，不在这里提交草稿、保存或读写资源。
            if(!StringComparer.Ordinal.Equals(_notes.Text,_editor.DraftNotes))
                TextEdited();
        }

        /// <summary>根据会话状态及资源选择统一计算控件可用性和未保存提示。</summary>
        private void UpdateState()
        {
            // 1、无文档时禁用全部内容编辑和文件保存入口。
            bool active=_editor.HasDocument;
            _title.Enabled=_notes.Enabled=_images.Enabled=active;
            _save.Enabled=_saveAs.Enabled=_import.Enabled=active;
            // 2、应用/放弃只针对草稿，恢复类操作要求存在保存路径。
            _apply.Enabled=_discard.Enabled=active&&_editor.HasDraft;
            _remove.Enabled=active&&SelectedResource!=null;
            _reload.Enabled=_revert.Enabled=_checkFile.Enabled=active&&_editor.FilePath!=null;
            // 3、未保存状态由编辑服务统一提供，界面不维护额外的脏标记。
            Text="独立普通文档编辑器"+(_editor.IsDirty?" *":string.Empty);
            UpdateTextFeedback();
            // 文件路径仅由成功的会话操作改变，失败保存或打开不显示候选路径。
            _filePath.Enabled=active;
            string pathText=!active?string.Empty:_editor.FilePath??"未保存（尚未指定路径）";
            if(!StringComparer.Ordinal.Equals(_filePath.Text,pathText))_filePath.Text=pathText;
            _state.Text=!active?"无文档":(_editor.IsDirty?"未保存":"已保存")+
                (_editor.HasDraft?" | 有编辑草稿":"")+" | "+_editor.DraftImages.Count+" 项图片";
        }


        /// <summary>实时显示文字说明的 UTF-8 字节数和名称有效性，不提交或修改草稿。</summary>
        private void UpdateTextFeedback()
        {
            // 1、无文档时清空反馈，避免将前一文档的提示带入空白窗口。
            if(!_editor.HasDocument)
            {
                _textFeedback.Text=string.Empty;
                return;
            }
            // 2、复用文件契约的严格 UTF-8 编码；字符数不能代替字节数。
            try
            {
                int bytes=OfflineDocument.Utf8.GetByteCount(_editor.DraftNotes);
                string count=bytes.ToString("N0")+" / "+OfflineDocument.MaxNotesBytes.ToString("N0")+" 字节";
                if(bytes>OfflineDocument.MaxNotesBytes)
                {
                    _textFeedback.Text=count+"；文字说明超出上限。";
                    return;
                }
                // 3、沿用文档名称契约进行轻量预检；非法输入仍保留，允许操作人修正。
                try
                {
                    new OfflineImageDocumentInfo(_editor.Current.DocumentId,_editor.DraftTitle);
                    OfflineDocument.Utf8.GetByteCount(_editor.DraftTitle);
                    _textFeedback.Text=count;
                }
                catch(ArgumentException)
                {
                    _textFeedback.Text=count+"；文档名称无效。";
                }
            }
            catch(System.Text.EncoderFallbackException)
            {
                _textFeedback.Text="文字说明包含无效的 UTF-8 字符。";
            }
        }

        /// <summary>同步当前草稿及资源列表；同一文档刷新时保留有效文字选区及图片身份。</summary>
        /// <param name="message">状态栏反馈文字。</param>
        private void RefreshView(string message)
        {
            RefreshViewCore(message,null);
        }

        /// <summary>刷新草稿、列表和预览，优先选择本次明确指定的图片资源。</summary>
        /// <param name="message">状态栏反馈文字。</param>
        /// <param name="preferred">本次操作成功后希望选中的资源引用；为空时恢复同文档旧选择。</param>
        private void RefreshViewCore(string message,ImageAssetReference preferred)
        {
            // 1、记录刷新前的文档及资源身份。同一文档从磁盘重新加载时会生成新的资源对象，
            //    因此不能只比较对象引用；切换文档则必须丢弃旧选择。
            Guid? currentId=_editor.Current?.DocumentId;
            bool sameDocument=currentId.HasValue&&currentId==_displayedDocument;
            var selected=sameDocument?SelectedResource?.Reference:null;
            // 明确的新选择仅来自本次成功的资源操作，优先于旧选择；跨文档仍不继承旧选择。
            var desired=preferred??selected;
            _refreshing=true;
            try
            {
                // 2、文本没有变化时不重新赋值，保留用户的光标、选区及原生编辑状态。
                //    内容实际替换或切换文档时，将选区重置到新内容起点。
                SyncText(_title,_editor.DraftTitle,sameDocument);
                SyncText(_notes,_editor.DraftNotes,sameDocument);

                // 3、重建资源列表期间屏蔽选择事件；用身份与内容版本匹配旧选择，
                //    不使用显示文件名或索引，避免选择其他同名资源。
                _images.BeginUpdate();
                try
                {
                    _images.Items.Clear();
                    foreach(var resource in _editor.DraftImages)
                    {
                        int index=_images.Items.Add(new ResourceItem(resource));
                        if(desired!=null&&
                            desired.ResourceId==resource.Reference.ResourceId&&
                            desired.ContentVersion==resource.Reference.ContentVersion)
                            _images.SelectedIndex=index;
                    }
                }
                finally{_images.EndUpdate();}
            }
            finally{_refreshing=false;}

            // 4、统一更新状态、路径和预览；重新读取的新资源对象仍会触发预览重新生成，
            //    不复用可能过时的位图。更新显示身份只在刷新完成后执行。
            _displayedDocument=currentId;
            _status.Text=message;
            UpdateState();
            RefreshPreview();
        }

        /// <summary>按需同步文本控件：同一文档的无变化刷新保留编辑状态，切换或替换内容时清理原生撤销历史。</summary>
        /// <param name="control">需要同步的公共文本输入框。</param>
        /// <param name="value">当前草稿中的文本。</param>
        /// <param name="sameDocument">是否仍显示同一文档。</param>
        private static void SyncText(TextBox control,string value,bool sameDocument)
        {
            // 1、同一文档且值未变时不触碰控件，保留选区和编辑状态。
            bool unchanged=StringComparer.Ordinal.Equals(control.Text,value);
            if(sameDocument&&unchanged)return;

            // 2、实际内容变更时才赋值；跨文档或替换内容后清除旧选区。
            if(!unchanged)control.Text=value;
            control.Select(0,0);

            // 3、不同文档可能恰好具有相同文字，此时不会重新赋值 Text，
            //    但原生输入框仍可能保存前一文档的撤销记录。显式清理，
            //    防止 Ctrl+Z 将旧内容带入当前草稿；同文档且内容不变已在上方返回。
            //    不为清空不存在的撤销记录而额外创建控件句柄。
            if(control.IsHandleCreated)control.ClearUndo();
        }

        /// <summary>取得预览区的居中只读提示；有真实位图时不绘制任何文字。</summary>
        /// <returns>当前空白原因或简短失败提示；正常预览时返回空字符串。</returns>
        private string GetEmptyPreviewCaption()
        {
            // 1、仅使用当前显示数据，不读取文件、不创建位图、不改变选择。
            if(_preview.Image!=null)return string.Empty;
            // 2、没有资源时复用现有空白说明；有资源但无位图时提示查看详情。
            //    不把解码失败与尚未选中混淆，也不在窄区域重复长文件名。
            if(_previewed!=null)return "图片暂未显示，请查看下方详情。";
            return _details.Text;
        }

        /// <summary>在没有实际图片时绘制当前空白原因，保留 PictureBox 原有绘制和辅助访问角色。</summary>
        /// <param name="sender">当前窗口的图片预览控件。</param>
        /// <param name="e">WinForms 提供的绘制上下文，由系统负责释放。</param>
        private void PaintEmptyPreview(object sender,PaintEventArgs e)
        {
            // 1、释放期间不继续访问控件；真实位图显示时不覆盖图片像素。
            if(_disposing||_preview.IsDisposed||!ReferenceEquals(sender,_preview))return;
            string caption=GetEmptyPreviewCaption();
            if(string.IsNullOrEmpty(caption))return;
            // 2、限制文字在客户区内，缩窄窗口时允许换行，不改变布局和位图尺寸。
            var bounds=Rectangle.Inflate(_preview.ClientRectangle,-8,-8);
            if(bounds.Width<=0||bounds.Height<=0)return;
            TextRenderer.DrawText(e.Graphics,caption,_preview.Font,bounds,FireflyTheme.Text,
                TextFormatFlags.HorizontalCenter|TextFormatFlags.VerticalCenter|TextFormatFlags.WordBreak|
                TextFormatFlags.EndEllipsis|TextFormatFlags.NoPrefix);
        }

        /// <summary>根据详情或预览尺寸变化请求重绘，并同步预览区辅助访问说明。</summary>
        /// <param name="sender">发生变化的详情标签或预览控件。</param>
        /// <param name="e">原生控件变化事件参数。</param>
        private void InvalidatePreviewPresentation(object sender,EventArgs e)
        {
            // 只更新显示反馈，不触发图片读取或列表选择事件。
            if(_disposing||_preview.IsDisposed)return;
            _preview.AccessibleDescription=_details.Text;
            _preview.Invalidate();
        }

        /// <summary>仅为新选择创建静态缩略图，释放前一次预览。</summary>
        private void RefreshPreview()
        {
            var selected=SelectedResource;
            // 1、没有选择时也要刷新空白说明，避免同为空引用时跳过显示更新。
            //    仅更新普通图片显示信息，不改变列表选择或文档内容。
            if(selected==null&&_previewed==null)
            {
                UpdateEmptyPreviewPresentation();
                return;
            }
            // 同一不可变资源不重复解码；切换时先清除旧图片引用。
            if(ReferenceEquals(selected,_previewed))return;
            ReleasePreview();
            if(selected==null)
            {
                UpdateEmptyPreviewPresentation();
                return;
            }
            _previewed=selected;
            // 2、解码受限的静态缩略图；原始资源字节保持不变。
            var result=OfflineImageThumbnail.Create(selected,OfflineImageThumbnail.MaxSide,out var bitmap,out var size);
            _preview.Image=bitmap;
            _details.Text=selected.Reference.FileName+" | "+selected.ByteLength+" bytes | "+
                DescribeImagePreviewResult(result,size);
        }

        /// <summary>生成当前静态图片的预览说明，与文件导入结果明确区分。</summary>
        /// <param name="result">现有静态缩略图服务返回的状态。</param>
        /// <param name="size">服务返回的原始图片尺寸。</param>
        /// <returns>仅用于图片详情区域的显示说明。</returns>
        private static string DescribeImagePreviewResult(ImagePreviewStatus result,Size size)
        {
            // 1、仅绘制完成时展示实际尺寸；预检通过不代表已经显示图片。
            if(result==ImagePreviewStatus.Drawn)return size.Width+" × "+size.Height;
            if(result==ImagePreviewStatus.Ready)return "静态图片尚未绘制。";

            // 2、预览失败只说明显示结果，不推断原始文件损坏或资源已经丢失。
            //    使用现有静态图片状态描述，不修改解码、资源选择或文档内容。
            if(result==ImagePreviewStatus.Failed)return "静态图片预览失败。";
            return "静态图片未显示："+OfflineImageRaster.Describe(result)+"。";
        }

        /// <summary>显示当前没有图片选择的原因，不改变文档、图片或选择状态。</summary>
        private void UpdateEmptyPreviewPresentation()
        {
            // 1、区分无文档、空资源列表、已有资源但未选择三个普通显示场景。
            //    只使用现有会话状态和列表数量，不读取文件或创建占位图片。
            if(!_editor.HasDocument)
                _details.Text="尚未打开文档。";
            else if(_images.Items.Count==0)
                _details.Text="当前文档暂无图片资源。";
            else
                _details.Text="尚未选择图片资源。";

            // 2、沿用已登记的反馈控件同步完整提示和辅助访问说明；
            //    不创建额外组件，不将空白状态误认为实际图片预览结果。
        }

        /// <summary>解除 PictureBox 引用并释放由窗口拥有的位图。</summary>
        private void ReleasePreview()
        {
            // 先从控件摘除位图，再释放，防止控件仍引用已释放对象。
            var previous=_preview.Image;_preview.Image=null;previous?.Dispose();
            _previewed=null;_details.Text=string.Empty;
        }

        /// <summary>显示文件操作结果；成功刷新，失败保留用户输入。</summary>
        /// <param name="result">文件或会话操作结果。</param>
        /// <returns>操作成功时返回 true。</returns>
        private bool ShowResult(OfflineImageDocumentResult result)
        {
            // 成功才刷新编辑内容；失败只刷新反馈和可用状态，保留所有输入。
            if(result==OfflineImageDocumentResult.Success){RefreshView("操作成功。");return true;}
            _status.Text=DescribeFailure(result);
            UpdateState();return false;
        }

        /// <summary>呈现已完成的普通文件操作结果，失败时明确操作名称并保留编辑区域。</summary>
        /// <param name="result">原有文件服务返回的结果。</param>
        /// <param name="operation">窗口预先定义的操作显示名称，不包含文件路径。</param>
        /// <returns>文件操作成功时返回 true。</returns>
        private bool ShowFileResult(OfflineImageDocumentResult result,string operation)
        {
            // 1、成功沿用已有刷新逻辑，不重复加载文件或发布新状态。
            if(result==OfflineImageDocumentResult.Success)return ShowResult(result);

            // 2、失败只更新显示反馈及原有可用状态；不重建文本、列表或预览。
            //    操作名称与结果分类分别呈现，避免多个文件操作共用提示时难以区分。
            _status.Text=operation+"失败："+DescribeFailure(result);
            UpdateState();
            return false;
        }

        /// <summary>为普通文档操作生成失败提示，区分已知错误类型并提供非破坏性的恢复建议。</summary>
        /// <param name="result">当前失败的文件或会话操作结果。</param>
        /// <returns>当前窗口可展示的中文错误信息及恢复建议。</returns>
        private string DescribeFailure(OfflineImageDocumentResult result)
        {
            // 1、根据服务返回的稳定结果分类，不通过异常文本猜测失败原因。
            //    IoFailure 可能由文件占用或其他读写问题引起，不能直接断定文件被锁定。
            string message;
            switch(result)
            {
                case OfflineImageDocumentResult.ExternalChange:
                    message="磁盘文件已修改、移除或损坏；请另存为或确认重新加载。";
                    break;
                case OfflineImageDocumentResult.IoFailure:
                    message="文件读写失败；请检查文件是否被占用或存储是否可用，再重试或另存为。";
                    break;
                case OfflineImageDocumentResult.AccessDenied:
                    message="文件访问被拒绝；请检查访问权限，或选择有权限的目录。";
                    break;
                case OfflineImageDocumentResult.DirectoryNotFound:
                    message="目录不存在；请选择有效目录后重试。";
                    break;
                case OfflineImageDocumentResult.FileNotFound:
                    message="文件不存在；请检查路径或重新选择文件。";
                    break;
                case OfflineImageDocumentResult.DestinationExists:
                    message="目标文件已存在；请重新选择路径或明确确认覆盖。";
                    break;
                case OfflineImageDocumentResult.InvalidContent:
                    message="文档内容无效或损坏，请检查名称、文字长度及文件。";
                    break;
                case OfflineImageDocumentResult.InvalidPath:
                    message="文件路径无效；请重新选择文件或保存路径。";
                    break;
                case OfflineImageDocumentResult.NoDocument:
                    message="当前没有普通文档。";
                    break;
                case OfflineImageDocumentResult.SavePathRequired:
                    message="尚未指定保存路径；请先选择保存位置。";
                    break;
                case OfflineImageDocumentResult.UnsavedChanges:
                    message="当前文档存在未保存内容；请先处理未保存修改。";
                    break;
                case OfflineImageDocumentResult.UnsupportedOperation:
                    message="当前普通文档不支持此操作。";
                    break;
                case OfflineImageDocumentResult.Success:
                    // 成功结果不追加失败后的内容保留说明。
                    return "文件操作成功。";
                default:
                    // 未知结果不推断具体原因，不暴露内部异常信息。
                    message="未知文件操作结果；请检查当前操作后重试。";
                    break;
            }

            // 2、仅存在当前会话时说明内容保留；没有文档时不虚构草稿或保存状态。
            //    失败反馈不主动重读、重试、覆盖文件或清除草稿。
            return AppendRetainedContentNotice(message);
        }

        /// <summary>仅在现有普通文档会话存在时追加失败后的内容保留说明。</summary>
        /// <param name="message">已经分类的显示文字，不包含内部异常或路径。</param>
        /// <returns>面向当前窗口的完整失败反馈。</returns>
        private string AppendRetainedContentNotice(string message)
        {
            // 文件与图片导入失败共用相同说明；只读取当前会话是否存在。
            // 不改变文档、草稿、文件路径或任何操作结果。
            return _editor.HasDocument?message+" 当前内容已保留。":message;
        }

        /// <summary>主动核对磁盘文件与最后一次成功保存或打开的基线是否一致。</summary>
        /// <returns>文件检查结果；成功仅表示磁盘基线一致，不代表当前草稿已保存。</returns>
        private OfflineImageDocumentResult CheckSavedFile()
        {
            // 1、复用会话的只读文件检查，不重复实现摘要校验或文件冲突规则。
            //    检查由用户显式触发，避免每次文字编辑都读取整个文档文件。
            var result=_editor.CheckExternalChange();

            // 2、分别反馈磁盘一致性和草稿状态。即使文件没有外部变化，
            //    用户仍可能有未保存草稿，不能使用通用的“操作成功”替代保存结果。
            switch(result)
            {
                case OfflineImageDocumentResult.Success:
                    _status.Text=_editor.IsDirty
                        ?"磁盘文件与保存基线一致；当前修改尚未保存。"
                        :"磁盘文件与保存基线一致。";
                    break;
                case OfflineImageDocumentResult.SavePathRequired:
                    _status.Text="尚未保存，暂无可检查的文件。";
                    break;
                default:
                    // 只读检查与保存、打开等失败使用同一错误语义及恢复提示。
                    _status.Text=DescribeFailure(result);
                    break;
            }

            // 3、只刷新状态与按钮，不重建文本及图片列表，保留选区和已有缩略图。
            //    此检查只反映读取时刻的磁盘状态，正式保存仍会重新检查冲突。
            UpdateState();
            return result;
        }

        /// <summary>处理未保存提示；取消或保存失败时阻止离开。</summary>
        /// <returns>允许离开当前文档时返回 true。</returns>
        private bool CanLeave()
        {
            // 1、无修改时直接允许离开，不弹出不必要的确认窗口。
            if(!_editor.IsDirty)return true;

            // 2、存在修改时必须由用户明确决定。默认焦点落在“取消”，
            //    避免误按 Enter 时触发保存或离开，继续使用 Windows 原生对话框。
            var choice=MessageBox.Show(this,"文档存在未保存内容。是否保存？","未保存文档",
                MessageBoxButtons.YesNoCancel,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button3);
            return ResolveLeaveChoice(choice);
        }

        /// <summary>根据未保存文档确认结果判断是否允许离开当前会话。</summary>
        /// <param name="choice">原生确认对话框返回的用户选择。</param>
        /// <returns>明确放弃或实际保存成功时返回 true，其余结果均阻止离开。</returns>
        private bool ResolveLeaveChoice(DialogResult choice)
        {
            // 1、只有明确选择“否”才允许后续操作放弃当前内容。
            //    此处不主动清空草稿；目标文档打开失败时仍保留原会话。
            if(choice==DialogResult.No)return true;

            // 2、明确选择“是”时复用统一保存入口。
            //    文件对话框取消、内容校验失败、磁盘冲突或保存失败均返回 false。
            if(choice==DialogResult.Yes)return SaveDocument(false);

            // 3、取消、关闭及任何未识别结果一律阻止离开，
            //    不调用保存、不改变路径或正式文档与草稿。
            return false;
        }

        /// <summary>确认可离开当前文档后新建普通文档。</summary>
        private void NewDocument()
        {
            if(CanLeave())ShowResult(_editor.TryNew("未命名文档",true));
        }

        /// <summary>创建用于读取文档或导入资源的统一原生文件选择器。</summary>
        /// <param name="filter">当前入口允许显示的文件类型过滤条件。</param>
        /// <returns>由调用方使用 using 释放的单文件打开对话框。</returns>
        private static OpenFileDialog CreateOpenDialog(string filter)
        {
            // 1、不同导入入口只传入自己的过滤条件；实际文件内容仍由原有服务校验，
            //    不能仅凭扩展名或原生对话框的存在性检查接受文件。
            // 2、明确限制为单文件并要求文件及目录存在。
            //    RestoreDirectory 请求原生对话框在关闭后恢复工作目录，
            //    避免浏览其他目录影响宿主随后使用相对路径的操作。
            return new OpenFileDialog
            {
                Filter=filter,
                CheckFileExists=true,
                CheckPathExists=true,
                Multiselect=false,
                RestoreDirectory=true
            };
        }

        /// <summary>创建普通文档另存为对话框，保留统一覆盖确认逻辑。</summary>
        /// <returns>由调用方使用 using 释放的保存对话框。</returns>
        private static SaveFileDialog CreateSaveDialog()
        {
            // 1、使用现有文档过滤条件及默认扩展名，不改变文件契约。
            //    仅要求目标目录存在，不要求目标文件已经存在。
            // 2、与打开对话框统一请求恢复工作目录；覆盖确认仍由 SaveDocument
            //    负责，避免原生确认与现有确认重复弹出或绕过业务检查。
            return new SaveFileDialog
            {
                Filter=DocumentFilter,
                DefaultExt="odoc",
                AddExtension=true,
                CheckPathExists=true,
                CheckFileExists=false,
                RestoreDirectory=true,
                OverwritePrompt=false
            };
        }

        /// <summary>选择并打开已有文档，失败时保留原会话。</summary>
        private void OpenDocument()
        {
            // 取消选择时不触发未保存确认，也不改变现有会话。
            using(var dialog=CreateOpenDialog(DocumentFilter))
                if(dialog.ShowDialog(this)==DialogResult.OK&&CanLeave())
                    ShowFileResult(_editor.TryOpen(dialog.FileName,true),"打开文档");
        }

        /// <summary>显式导入旧资源包为未保存的新文档。</summary>
        private void ImportLegacy()
        {
            // 只有确认选中文件并允许离开当前会话后，才交给原有资源导入服务。
            using(var dialog=CreateOpenDialog(LegacyImageFilter))
                if(dialog.ShowDialog(this)==DialogResult.OK&&CanLeave())
                    ShowFileResult(_editor.TryImportImagePackage(dialog.FileName,true),"导入旧资源包");
        }

        /// <summary>将候选草稿保存到指定路径并反馈结果。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <param name="overwrite">是否允许覆盖已有目标文件。</param>
        /// <returns>保存成功时返回 true。</returns>
        private bool SaveToPath(string path,bool overwrite)=>ShowFileResult(_editor.TrySaveAs(path,overwrite),"保存文档");

        /// <summary>区分直接保存与另存为，目标文件存在时要求覆盖确认。</summary>
        /// <param name="saveAs">是否强制选择另存为路径。</param>
        /// <returns>实际保存成功时返回 true。</returns>
        private bool SaveDocument(bool saveAs)
        {
            if(!_editor.HasDocument)return false;
            // 1、已有路径的直接保存仍通过底层冲突检测，不强制覆盖外部修改。
            if(!saveAs&&_editor.FilePath!=null)return SaveToPath(_editor.FilePath,true);
            using(var dialog=CreateSaveDialog())
            {
                if(dialog.ShowDialog(this)!=DialogResult.OK)return false;
                // 2、另存为时独立确认目标覆盖；取消不更改当前路径或草稿。
                bool exists=File.Exists(dialog.FileName);
                if(exists&&MessageBox.Show(this,"是否覆盖选定文件？","覆盖确认",MessageBoxButtons.YesNo,
                    MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return false;
                return SaveToPath(dialog.FileName,exists);
            }
        }

        /// <summary>区分磁盘重新加载与内存已保存快照恢复。</summary>
        /// <param name="reload">是否读取磁盘而非恢复内存基线。</param>
        private void RestoreDocument(bool reload)
        {
            // 先确认放弃，再由会话执行恢复；文件读取失败不会清除草稿。
            if(_editor.IsDirty&&MessageBox.Show(this,"此操作将放弃当前未保存内容。是否继续？","恢复确认",
                MessageBoxButtons.YesNo,MessageBoxIcon.Warning,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            ShowFileResult(reload?_editor.TryReload(true):_editor.TryRevert(true),reload?"重新加载文档":"恢复已保存文档");
        }

        /// <summary>明确确认后放弃草稿，不修改已经应用的内存快照。</summary>
        private void DiscardDraft()
        {
            if(!_editor.HasDraft)return;
            if(MessageBox.Show(this,"是否放弃当前编辑草稿？已应用的内存内容不受影响。","草稿确认",
                MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)==DialogResult.Yes)
                ShowResult(_editor.TryDiscardDraft());
        }

        /// <summary>导入一张普通静态图片到当前草稿，返回图片状态。</summary>
        /// <param name="path">指定的文件路径。</param>
        /// <returns>图片处理状态。</returns>
        private ImagePreviewStatus ImportPath(string path)
        {
            // 1、由服务验证原始字节并返回确切资源身份，不使用文件名或列表末尾判断。
            var result=_editor.ImportImage(path,out var imported);
            // 2、仅在成功后刷新并选中新图片，完成后统一生成一次预览。
            //    失败时不重建列表，保留原选择、文字选区和已显示的位图。
            if(result==ImagePreviewStatus.Ready)
                RefreshViewCore("图片已加入草稿。",imported);
            else
            {
                _status.Text=DescribeImageImportFailure(result);
                UpdateState();
            }
            return result;
        }

        /// <summary>生成普通静态图片导入失败的反馈，区别文件读取与预览操作。</summary>
        /// <param name="result">资源导入服务返回的图片处理状态。</param>
        /// <returns>中文错误反馈及适用的恢复建议。</returns>
        private string DescribeImageImportFailure(ImagePreviewStatus result)
        {
            // 1、仅使用服务实际返回的状态。Failed 可能表示文件不存在、被占用或无权读取，
            //    不将其误报为已确认的图片解码错误或具体的权限错误。
            string message;
            switch(result)
            {
                case ImagePreviewStatus.Failed:
                    message="图片文件读取失败；请检查文件是否存在、是否被占用及访问权限后重试。";
                    break;
                case ImagePreviewStatus.FormatMismatch:
                    message="图片资源格式不一致；请选择扩展名与实际编码格式一致的图片。";
                    break;
                case ImagePreviewStatus.InvalidContent:
                    message="图片内容无效；请选择完整且有效的静态图片。";
                    break;
                case ImagePreviewStatus.ResourceLimitExceeded:
                    message="图片资源超过限制；请检查文件大小、像素尺寸及文档资源容量。";
                    break;
                case ImagePreviewStatus.AdapterUnavailable:
                    message="当前图片格式不受支持；请选择 PNG、JPEG、BMP、GIF、TIFF 或 TGA 图片。";
                    break;
                case ImagePreviewStatus.NoAsset:
                    // 同一状态也用于无文档会话；只依据现有会话区分显示语义。
                    message=_editor.HasDocument?"尚未提供待导入图片资源。":"尚未打开文档；无法导入图片。";
                    break;
                default:
                    // 未识别为导入成功的状态不能借用预览完成等文字作为导入结果。
                    message="图片导入未完成；请检查当前资源后重试。";
                    break;
            }

            // 2、导入失败不会发布新的资源快照；存在当前会话时明确说明内容保留。
            //    不主动重试、不替换旧预览，也不改变文字草稿或资源选择。
            return AppendRetainedContentNotice(message);
        }

        /// <summary>选择一个受支持的普通静态图片文件。</summary>
        private void ImportImages()
        {
            // 文件选择取消不创建草稿资源；通过同一静态图片导入入口校验内容。
            using(var dialog=CreateOpenDialog(StaticImageFilter))
                if(dialog.ShowDialog(this)==DialogResult.OK)ImportPath(dialog.FileName);
        }

        /// <summary>明确确认后仅移除当前草稿的选中资源。</summary>
        private void RemoveImage()
        {
            var resource=SelectedResource;
            if(resource==null)return;
            if(MessageBox.Show(this,"是否从当前草稿移除此图片？原始文件不会删除。","移除图片",
                MessageBoxButtons.YesNo,MessageBoxIcon.Question,MessageBoxDefaultButton.Button2)!=DialogResult.Yes)return;
            RemoveConfirmedResource(resource);
        }

        /// <summary>执行已经确认的图片移除，并在成功后选择相邻仍存在的资源。</summary>
        /// <param name="resource">确认移除的当前选中资源。</param>
        /// <returns>实际移除草稿资源时返回 true；失败保持现有列表及预览。</returns>
        private bool RemoveConfirmedResource(OfflineImageResource resource)
        {
            // 1、确认资源仍是当前选中对象，避免使用已经失效的确认结果。
            //    此入口仅在 RemoveImage 确认后调用，不替代用户确认。
            if(resource==null||!ReferenceEquals(resource,SelectedResource))return false;

            // 2、从当前显示顺序预先确定相邻资源，优先下一项，末尾则选择上一项。
            //    使用资源身份而非重建后可能变化的索引定位。
            int index=_images.SelectedIndex;
            int neighbor=index+1<_images.Items.Count?index+1:index-1;
            var preferred=neighbor>=0?(_images.Items[neighbor] as ResourceItem)?.Resource.Reference:null;

            // 3、服务按资源身份及内容版本移除草稿，不删除外部图片文件。
            //    失败时不刷新；最后一项被移除后，原选择无法匹配，预览自然清空。
            if(!_editor.RemoveImage(resource.Reference.ResourceId,resource.Reference.ContentVersion))
                return false;
            RefreshViewCore("图片已从草稿移除。",preferred);
            return true;
        }


        /// <summary>处理独立窗口文件快捷键，同时保护文字编辑框原生的编辑按键。</summary>
        /// <param name="msg">当前 Windows 键盘消息。</param>
        /// <param name="keyData">按键及修饰键组合。</param>
        /// <returns>快捷键已处理时返回 true，否则返回基类处理结果。</returns>
        protected override bool ProcessCmdKey(ref Message msg,Keys keyData)
        {
            // 1、释放过程中不执行任何窗口命令。
            if(!_disposing&&TryHandleShortcut(keyData))return true;
            // 2、未分派的按键交给 WinForms，保留输入框的选择、复制、粘贴和删除。
            return base.ProcessCmdKey(ref msg,keyData);
        }

        /// <summary>将明确的窗口快捷键分派到已有操作入口，不绕过保存及关闭确认。</summary>
        /// <param name="keyData">待分派的按键组合。</param>
        /// <returns>属于窗口命令时返回 true，否则返回 false。</returns>
        private bool TryHandleShortcut(Keys keyData)
        {
            switch(keyData)
            {
                // 1、文件级命令复用工具栏的同一方法；无文档时保存/导入命令不弹窗。
                case Keys.Control|Keys.N: NewDocument();return true;
                case Keys.Control|Keys.O: OpenDocument();return true;
                case Keys.Control|Keys.S: if(_save.Enabled)SaveDocument(false);return true;
                case Keys.Control|Keys.Shift|Keys.S: if(_saveAs.Enabled)SaveDocument(true);return true;
                case Keys.Control|Keys.I: if(_import.Enabled)ImportImages();return true;
                case Keys.Control|Keys.Enter:
                    if(_apply.Enabled)ShowResult(_editor.TryApplyDraft());
                    return true;
                // 2、Delete 只有在图片列表实际获得焦点时才代表移除资源。
                case Keys.Delete:
                    if(_images.Focused&&_remove.Enabled){RemoveImage();return true;}
                    return false;
                default:return false;
            }
        }

        /// <summary>在窗口关闭前确认未保存内容。</summary>
        /// <param name="e">对应事件参数。</param>
        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            base.OnFormClosing(e);
            if(!e.Cancel&&!CanLeave())e.Cancel=true;
        }

        /// <summary>释放窗口拥有的缩略图、文档会话及基础控件资源。</summary>
        /// <param name="disposing">是否释放托管资源。</param>
        protected override void Dispose(bool disposing)
        {
            // 1、先屏蔽事件并标记释放，避免清理资源列表时触发状态刷新。
            //    重复 Dispose 不再访问已经释放的控件。
            if(disposing&&!_disposing)
            {
                _disposing=true;
                try
                {
                    // 先解除显示反馈监听，保持原有窗口清理顺序，不触发任何额外操作。
                    _notes.NativeTextAssigned-=NotesNativeTextAssigned;
                    DetachFeedbackPresentation();
                    // 解除预览绘制和显示监听，避免关闭时保留历史说明。
                    _preview.Paint-=PaintEmptyPreview;
                    _preview.SizeChanged-=InvalidatePreviewPresentation;
                    _details.TextChanged-=InvalidatePreviewPresentation;
                    if(!_preview.IsDisposed)_preview.AccessibleDescription=string.Empty;

                    // 2、先解除 PictureBox 对位图的引用，再清理列表持有的原始资源。
                    ReleasePreview();
                    _images.Items.Clear();
                    _displayedDocument=null;

                    // 3、窗口独占编辑会话。宿主若仍持有已释放窗口的引用，也不应
                    //    因此继续持有正式文档和草稿中的图片字节。
                    //    正常关闭的保存确认由 OnFormClosing 处理；显式 Dispose
                    //    是最终资源清理，不弹出对话框、不保存或修改磁盘文件。
                    _editor.TryClose(true);
                }
                finally
                {
                    // 4、即使前序清理异常，也要释放独立 ToolTip 及基础窗体资源。
                    try{ReleaseFeedbackTip();}
                    finally{base.Dispose(disposing);}
                }
                return;
            }
            base.Dispose(disposing);
        }
    }
}
