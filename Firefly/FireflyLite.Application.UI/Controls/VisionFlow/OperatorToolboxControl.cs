using System;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;
using FireflyLite.Application.UI.Theming;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    /// <summary>
    /// 视觉算子工具箱。根据注册器生成分类树，支持搜索和拖入画布。
    /// 不创建节点实例，不持有算法执行器。
    /// </summary>
    public sealed class OperatorToolboxControl : UserControl
    {
        #region 字段与属性

        /// <summary>用于标识本软件算子类型拖放数据的专用格式。</summary>
        public const string DragFormat = "FireflyLite.Vision.OperatorTypeId";

        /// <summary>当前绑定的算子注册器；未绑定时工具箱为空。</summary>
        private OperatorRegistry registry;

        /// <summary>过滤算子名称、分类和类型键的搜索框。</summary>
        private readonly TextBox searchBox = new TextBox();

        /// <summary>按分类显示定义的树控件；叶节点 Tag 保存算子类型键。</summary>
        private readonly TreeView tree = new TreeView();

        #endregion

        #region 构造函数

        /// <summary>初始化工具箱的搜索区和分类树。</summary>
        public OperatorToolboxControl()
        {
            // 1、沿用现有主题，不为视觉模块另建一套全局颜色。
            BackColor = FireflyTheme.ContentBack;
            ForeColor = FireflyTheme.Text;
            Font = FireflyTheme.UiFont;

            // 2、搜索框与算子树分别占据顶部和剩余区域。
            searchBox.Dock = DockStyle.Top;
            searchBox.BackColor = FireflyTheme.PrimaryButton;
            searchBox.ForeColor = ForeColor;
            tree.Dock = DockStyle.Fill;
            tree.BackColor = BackColor;
            tree.ForeColor = ForeColor;
            tree.BorderStyle = BorderStyle.None;
            tree.HideSelection = false;
            Controls.Add(tree);
            Controls.Add(searchBox);

            // 3、使用 TreeView 的 ItemDrag 启动拖放，不在鼠标按下时创建节点。
            searchBox.TextChanged += delegate { RefreshDefinitions(); };
            tree.ItemDrag += OnOperatorDrag;
        }

        #endregion

        #region 公共方法

        /// <summary>绑定当前工程可使用的算子注册器并刷新分类。</summary>
        /// <param name="value">算子注册器，null 表示清空工具箱。</param>
        public void BindRegistry(OperatorRegistry value)
        {
            registry = value;
            RefreshDefinitions();
        }

        #endregion

        #region 私有方法

        /// <summary>根据搜索关键字重建分类树，不改变注册器中的定义。</summary>
        private void RefreshDefinitions()
        {
            // 1、批量更新树节点，防止搜索时产生频繁重绘。
            tree.BeginUpdate();
            try
            {
                tree.Nodes.Clear();
                if (registry == null)
                {
                    return;
                }

                // 2、匹配名称、分类或稳定类型键；仅显示匹配的分类。
                string query = searchBox.Text.Trim();
                var definitions = registry.GetAll().Where(d =>
                    d.Name.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    d.Category.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0 ||
                    d.TypeId.IndexOf(query, StringComparison.OrdinalIgnoreCase) >= 0);
                foreach (var group in definitions.GroupBy(d => d.Category))
                {
                    TreeNode category = new TreeNode(string.IsNullOrEmpty(group.Key) ? "通用" : group.Key);
                    foreach (OperatorDefinition definition in group)
                    {
                        category.Nodes.Add(new TreeNode(definition.Name) { Tag = definition.TypeId });
                    }
                    tree.Nodes.Add(category);
                    category.Expand();
                }
            }
            finally
            {
                // 3、即使刷新中途发生异常也恢复树控件的绘制状态。
                tree.EndUpdate();
            }
        }

        /// <summary>将算子类型键交给系统拖放机制，不传递参数字典或实际实例。</summary>
        /// <param name="sender">触发事件的树控件。</param>
        /// <param name="e">包含被拖动树节点的事件数据。</param>
        private void OnOperatorDrag(object sender, ItemDragEventArgs e)
        {
            // 1、分类节点没有类型键，不允许拖入画布。
            TreeNode node = e.Item as TreeNode;
            string typeId = node == null ? null : node.Tag as string;
            if (string.IsNullOrWhiteSpace(typeId))
            {
                return;
            }

            // 2、只有目标画布接受专用格式时才允许 Copy，工具箱不删除原定义。
            DataObject data = new DataObject();
            data.SetData(DragFormat, false, typeId);
            tree.DoDragDrop(data, DragDropEffects.Copy);
        }

        #endregion
    }
}
