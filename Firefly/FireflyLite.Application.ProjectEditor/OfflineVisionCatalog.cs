using FireflyLite.Model.Vision;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Application.ProjectEditor
{
    /// <summary>
    /// 第一阶段离线编辑用的示例目录。
    /// 只注册软件数据契约，不能用于实际视觉处理；不加载厂商 SDK。
    /// 正式算子目录将在视觉工程师交付接口之后单独配置。
    /// </summary>
    internal static class OfflineVisionCatalog
    {
        #region 公共方法

        /// <summary>
        /// 创建独立并冻结的示例目录，供工程编辑窗验证拖拽、连线及数据类型。
        /// </summary>
        /// <returns>仅含示例定义的算子注册器。</returns>
        public static OperatorRegistry Create()
        {
            // 1、二维示例使用图像与文本两类端口，不进行图像计算。
            OperatorRegistry registry = new OperatorRegistry();
            registry.Register(new OperatorDefinition("mock.image.source", "示例图像输入", "二维示例",
                null, new[] { new VisionPortDefinition("image", "图像", VisionDataType.Image2D) }));
            registry.Register(new OperatorDefinition("mock.image.inspect", "示例图像检查", "二维示例",
                new[] { new VisionPortDefinition("image", "输入图像", VisionDataType.Image2D) },
                new[] { new VisionPortDefinition("report", "说明", VisionDataType.Text) },
                new[]
                {
                    new VisionParameterDefinition("label", "备注", VisionParameterType.Text, "离线示例"),
                    new VisionParameterDefinition("count", "示例数量", VisionParameterType.Integer, "3", "", 1, 10),
                    new VisionParameterDefinition("ratio", "示例比例", VisionParameterType.Number, "0.5", "", 0, 1),
                    new VisionParameterDefinition("option", "示例选项", VisionParameterType.Boolean, "True"),
                    new VisionParameterDefinition("mode", "示例模式", VisionParameterType.Choice, "basic", choices: new[]
                    {
                        new VisionParameterChoice("basic", "基础"),
                        new VisionParameterChoice("extended", "扩展")
                    })
                }));

            // 2、三维示例只验证有序点云类型传递，不提供真实处理算法。
            registry.Register(new OperatorDefinition("mock.cloud.source", "示例点云输入", "三维示例",
                null, new[] { new VisionPortDefinition("cloud", "点云", VisionDataType.OrganizedPointCloud) }));
            registry.Register(new OperatorDefinition("mock.cloud.inspect", "示例点云检查", "三维示例",
                new[] { new VisionPortDefinition("cloud", "输入点云", VisionDataType.OrganizedPointCloud) },
                new[] { new VisionPortDefinition("report", "说明", VisionDataType.Text) },
                new[] { new VisionParameterDefinition("label", "备注", VisionParameterType.Text, "离线示例") }));

            // 3、通用示例允许两个文本输入，方便验证跨类别数据绑定。
            registry.Register(new OperatorDefinition("mock.report.join", "示例结果汇总", "通用示例",
                new[]
                {
                    new VisionPortDefinition("first", "第一项", VisionDataType.Text),
                    new VisionPortDefinition("second", "第二项", VisionDataType.Text, false)
                },
                new[] { new VisionPortDefinition("report", "说明", VisionDataType.Text) }));
            registry.Seal();
            return registry;
        }

        #endregion
    }
}
