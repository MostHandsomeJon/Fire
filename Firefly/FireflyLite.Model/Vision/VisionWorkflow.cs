using System;
using System.Collections.Generic;

namespace FireflyLite.Model.Vision
{
    /// <summary>视觉端口的数据类型。只描述数据契约，不依赖 OpenCV、VTK 或厂商句柄。</summary>
    public enum VisionDataType
    {
        Image2D = 1, Mask2D, DepthImage, OrganizedPointCloud, UnorganizedPointCloud,
        Mesh3D, Point2D, Point3D, Pose2D, Pose3D, NormalField, CurvatureField,
        Region2D, Region3D, Transform3D, Number, Boolean, Text, QualityReport
    }

    /// <summary>可持久化的算子实例；同一类型可以在流程中出现多次。</summary>
    public sealed class VisionOperatorNode
    {
        /// <summary>节点唯一标识，移动或重命名时保持不变。</summary>
        public Guid Id { get; set; } = Guid.NewGuid();
        /// <summary>注册器中的稳定算子类型标识。</summary>
        public string OperatorTypeId { get; set; }
        /// <summary>工程师自定义的显示名称。</summary>
        public string Name { get; set; }
        /// <summary>是否参与流程执行；禁用节点不得保留活动连接。</summary>
        public bool IsEnabled { get; set; } = true;
        /// <summary>逻辑画布横坐标，不保存窗口像素位置。</summary>
        public double X { get; set; }
        /// <summary>逻辑画布纵坐标。</summary>
        public double Y { get; set; }
        /// <summary>参数键及不依赖区域语言的文本值；类型、单位由算子定义决定。</summary>
        public Dictionary<string, string> Parameters { get; set; } = new Dictionary<string, string>(StringComparer.Ordinal);
    }

    /// <summary>执行关系，仅规定先后顺序，不负责传递数据。</summary>
    public sealed class VisionExecutionConnection
    {
        /// <summary>前置节点。</summary>
        public Guid SourceNodeId { get; set; }
        /// <summary>后续节点。</summary>
        public Guid TargetNodeId { get; set; }
    }

    /// <summary>端口引用。节点 ID 与稳定端口键共同定位端口。</summary>
    public sealed class VisionPortReference
    {
        /// <summary>所属节点。</summary>
        public Guid NodeId { get; set; }
        /// <summary>算子定义中的端口键。</summary>
        public string PortKey { get; set; }
    }

    /// <summary>数据引用，与画布上的执行连线独立保存。</summary>
    public sealed class VisionDataBinding
    {
        /// <summary>上游输出端口。</summary>
        public VisionPortReference Source { get; set; }
        /// <summary>下游输入端口。</summary>
        public VisionPortReference Target { get; set; }
    }

    /// <summary>工程视觉流程的纯配置文档；不保存运行结果、图像对象或原生句柄。</summary>
    public sealed class VisionWorkflow
    {
        /// <summary>流程标识。</summary>
        public Guid Id { get; set; } = Guid.NewGuid();
        /// <summary>流程名称。</summary>
        public string Name { get; set; } = "视觉流程";
        /// <summary>算子实例集合。</summary>
        public List<VisionOperatorNode> Nodes { get; set; } = new List<VisionOperatorNode>();
        /// <summary>执行关系集合。</summary>
        public List<VisionExecutionConnection> ExecutionConnections { get; set; } = new List<VisionExecutionConnection>();
        /// <summary>输入数据绑定集合。</summary>
        public List<VisionDataBinding> DataBindings { get; set; } = new List<VisionDataBinding>();
        /// <summary>按业务名称显式选择的最终输出，不默认使用最后一个节点。</summary>
        public Dictionary<string, VisionPortReference> Outputs { get; set; } = new Dictionary<string, VisionPortReference>(StringComparer.Ordinal);
    }
}
