using System;
using System.Collections.Generic;
using System.Linq;
using FireflyLite.Model.Projection;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace FireflyLite.Tests.Projection
{
    /// <summary>
    /// 投影 / 包裹能力规则：可选模式、SDK 编号、参数支持矩阵、可编辑条件、数值保留与校验。
    /// 矩阵是产品规则，来自调试软件的六种模式界面；改动时应同时更新这里的期望值。
    /// </summary>
    [TestClass]
    public class ProjectionUiCapabilitiesTests
    {
        private const ProjectionType P = ProjectionType.Projection;
        private const ProjectionType W = ProjectionType.Wrap;
        private const ProjectionType C = ProjectionType.CylinderWrap;
        private const ProjectionType S = ProjectionType.SphereWrap;
        private const ProjectionType R = ProjectionType.RevolutionWrap;
        private const ProjectionType X = ProjectionType.WrapXY;

        /// <summary>
        /// 每个参数支持它的模式集合，独立于实现手写一遍。
        /// </summary>
        private static readonly Dictionary<ProjectionParameter, ProjectionType[]> Matrix =
            new Dictionary<ProjectionParameter, ProjectionType[]>
            {
                { ProjectionParameter.WrapAlongY, new[] { W, C, R } },
                { ProjectionParameter.RemoveNoIntersection, new[] { P, X } },
                { ProjectionParameter.MaxVerticalLine, new[] { P, X } },
                { ProjectionParameter.ProjectToLowerSurface, new[] { P } },
                { ProjectionParameter.ZLimit, new[] { P } },
                { ProjectionParameter.Diameter, new[] { W, C, S } },
                { ProjectionParameter.Offset, new[] { W, C, S } },
                { ProjectionParameter.AutoReduce, new[] { P, W, C, S, R, X } },
                { ProjectionParameter.ReduceTolerance, new[] { P, W, C, S, R, X } },
                { ProjectionParameter.RotateEnabled, new[] { R } },
                { ProjectionParameter.RotateX, new[] { R } },
                { ProjectionParameter.RotateY, new[] { R } },
                { ProjectionParameter.RotateZ, new[] { R } }
            };

        [TestMethod]
        public void SelectableTypes_OrderMatchesSelectorLayout()
        {
            CollectionAssert.AreEqual(
                new[] { P, W, X, C, S, R },
                ProjectionUiCapabilities.SelectableTypes.ToList());
        }

        [TestMethod]
        public void SdkNumbers_AreStable()
        {
            Assert.AreEqual(0, ProjectionUiCapabilities.GetSdkMode(ProjectionType.Projection));
            Assert.AreEqual(1, ProjectionUiCapabilities.GetSdkMode(ProjectionType.Wrap));
            Assert.AreEqual(2, ProjectionUiCapabilities.GetSdkMode(ProjectionType.CylinderWrap));
            Assert.AreEqual(3, ProjectionUiCapabilities.GetSdkMode(ProjectionType.SphereWrap));
            Assert.AreEqual(4, ProjectionUiCapabilities.GetSdkMode(ProjectionType.RevolutionWrap));
            Assert.AreEqual(5, ProjectionUiCapabilities.GetSdkMode(ProjectionType.WrapXY));
        }

        [TestMethod]
        public void IsSelectable_RejectsUndefinedValue()
        {
            Assert.IsFalse(ProjectionUiCapabilities.IsSelectable((ProjectionType)99));
        }

        [TestMethod]
        [ExpectedException(typeof(ArgumentException))]
        public void GetSdkMode_UndefinedValue_Throws()
        {
            ProjectionUiCapabilities.GetSdkMode((ProjectionType)99);
        }

        [TestMethod]
        public void IsSupported_MatchesMatrixForEveryTypeAndParameter()
        {
            // 1、矩阵必须覆盖枚举里的每个参数，新增参数时这里会提醒补充。
            foreach (ProjectionParameter parameter in Enum.GetValues(typeof(ProjectionParameter)))
            {
                Assert.IsTrue(Matrix.ContainsKey(parameter), "矩阵缺少参数 " + parameter);
            }

            // 2、逐个模式、逐个参数对照。
            foreach (ProjectionType type in ProjectionUiCapabilities.SelectableTypes)
            {
                foreach (KeyValuePair<ProjectionParameter, ProjectionType[]> row in Matrix)
                {
                    bool expected = row.Value.Contains(type);
                    Assert.AreEqual(expected, ProjectionUiCapabilities.IsSupported(type, row.Key),
                        type + " / " + row.Key);
                }
            }
        }

        [TestMethod]
        public void IsSupported_SphereOffsetIsEditable()
        {
            Assert.IsTrue(ProjectionUiCapabilities.IsSupported(ProjectionType.SphereWrap, ProjectionParameter.Offset));
        }

        [TestMethod]
        public void IsSupported_UndefinedType_SupportsNothing()
        {
            foreach (ProjectionParameter parameter in Enum.GetValues(typeof(ProjectionParameter)))
            {
                Assert.IsFalse(ProjectionUiCapabilities.IsSupported((ProjectionType)99, parameter));
            }
        }

        [TestMethod]
        public void IsSupported_UndefinedParameter_ReturnsFalse()
        {
            Assert.IsFalse(ProjectionUiCapabilities.IsSupported(ProjectionType.Projection, (ProjectionParameter)99));
        }

        [TestMethod]
        public void IsEditable_NullSettings_ReturnsFalse()
        {
            Assert.IsFalse(ProjectionUiCapabilities.IsEditable(null, ProjectionParameter.AutoReduce));
        }

        [TestMethod]
        public void IsEditable_Disabled_NothingEditable()
        {
            foreach (ProjectionType type in ProjectionUiCapabilities.SelectableTypes)
            {
                ProjectionSettings settings = new ProjectionSettings { Enabled = false, Type = type };
                foreach (ProjectionParameter parameter in Enum.GetValues(typeof(ProjectionParameter)))
                {
                    Assert.IsFalse(ProjectionUiCapabilities.IsEditable(settings, parameter), type + " / " + parameter);
                }
            }
        }

        [TestMethod]
        public void IsEditable_Enabled_FollowsSupportExceptDependents()
        {
            foreach (ProjectionType type in ProjectionUiCapabilities.SelectableTypes)
            {
                ProjectionSettings settings = new ProjectionSettings { Enabled = true, Type = type };
                foreach (ProjectionParameter parameter in Enum.GetValues(typeof(ProjectionParameter)))
                {
                    // 减点精度和旋转角度依赖前置开关，默认关闭，所以先排除。
                    if (parameter == ProjectionParameter.ReduceTolerance
                        || parameter == ProjectionParameter.RotateX
                        || parameter == ProjectionParameter.RotateY
                        || parameter == ProjectionParameter.RotateZ)
                    {
                        continue;
                    }

                    Assert.AreEqual(
                        ProjectionUiCapabilities.IsSupported(type, parameter),
                        ProjectionUiCapabilities.IsEditable(settings, parameter),
                        type + " / " + parameter);
                }
            }
        }

        [TestMethod]
        public void IsEditable_ReduceTolerance_RequiresAutoReduce()
        {
            ProjectionSettings settings = new ProjectionSettings { Enabled = true, Type = ProjectionType.Wrap };
            Assert.IsFalse(ProjectionUiCapabilities.IsEditable(settings, ProjectionParameter.ReduceTolerance));

            settings.Reduce.Enabled = true;
            Assert.IsTrue(ProjectionUiCapabilities.IsEditable(settings, ProjectionParameter.ReduceTolerance));
        }

        [TestMethod]
        public void IsEditable_RotateAngles_RequireRotationEnabledAndRevolution()
        {
            ProjectionParameter[] angles =
            {
                ProjectionParameter.RotateX, ProjectionParameter.RotateY, ProjectionParameter.RotateZ
            };

            // 1、旋转体包裹但未启用旋转：角度不可编辑，开关本身可编辑。
            ProjectionSettings settings = new ProjectionSettings { Enabled = true, Type = ProjectionType.RevolutionWrap };
            Assert.IsTrue(ProjectionUiCapabilities.IsEditable(settings, ProjectionParameter.RotateEnabled));
            foreach (ProjectionParameter angle in angles)
            {
                Assert.IsFalse(ProjectionUiCapabilities.IsEditable(settings, angle));
            }

            // 2、启用旋转后三个角度可编辑。
            settings.Rotation.Enabled = true;
            foreach (ProjectionParameter angle in angles)
            {
                Assert.IsTrue(ProjectionUiCapabilities.IsEditable(settings, angle));
            }

            // 3、切到其它模式，即使旋转开关保留为开，角度也不可编辑。
            settings.Type = ProjectionType.Projection;
            Assert.IsTrue(settings.Rotation.Enabled);
            foreach (ProjectionParameter angle in angles)
            {
                Assert.IsFalse(ProjectionUiCapabilities.IsEditable(settings, angle));
            }
        }

        [TestMethod]
        public void Clone_IsDeepAndComplete()
        {
            ProjectionSettings source = new ProjectionSettings
            {
                Enabled = true,
                Type = ProjectionType.RevolutionWrap,
                WrapAlongY = true,
                RemoveNoIntersection = false,
                MaxVerticalLine = 0.5,
                ProjectToLowerSurface = true,
                ZLimit = -3,
                Diameter = 40,
                Offset = 1.5
            };
            source.Reduce.Enabled = true;
            source.Reduce.Tolerance = 0.2;
            source.Rotation.Enabled = true;
            source.Rotation.X = 10;
            source.Rotation.Y = 20;
            source.Rotation.Z = 30;

            ProjectionSettings copy = source.Clone();

            Assert.AreNotSame(source, copy);
            Assert.AreNotSame(source.Reduce, copy.Reduce);
            Assert.AreNotSame(source.Rotation, copy.Rotation);
            Assert.AreEqual(source.Type, copy.Type);
            Assert.AreEqual(source.Diameter, copy.Diameter);
            Assert.AreEqual(source.Reduce.Tolerance, copy.Reduce.Tolerance);
            Assert.AreEqual(source.Rotation.Z, copy.Rotation.Z);

            copy.Rotation.X = 99;
            Assert.AreEqual(10, source.Rotation.X);
        }

        [TestMethod]
        public void SwitchingType_KeepsStoredValues()
        {
            // 1、在旋转体包裹下填好旋转参数，再切到投影，最后切回。
            ProjectionSettings settings = new ProjectionSettings { Enabled = true, Type = ProjectionType.RevolutionWrap };
            settings.WrapAlongY = true;
            settings.Rotation.Enabled = true;
            settings.Rotation.X = 15;

            settings.Type = ProjectionType.Projection;
            settings.Type = ProjectionType.RevolutionWrap;

            // 2、切换类型只改 Type，不应清空任何参数。
            Assert.IsTrue(settings.WrapAlongY);
            Assert.IsTrue(settings.Rotation.Enabled);
            Assert.AreEqual(15, settings.Rotation.X);
        }

        [TestMethod]
        public void Validate_DisabledSettings_NoIssues()
        {
            ProjectionSettings settings = new ProjectionSettings { Enabled = false, Diameter = double.NaN };
            Assert.AreEqual(0, ProjectionValidator.Validate(settings).Count);
        }

        [TestMethod]
        public void Validate_Defaults_NoIssues()
        {
            ProjectionSettings settings = new ProjectionSettings { Enabled = true };
            Assert.AreEqual(0, ProjectionValidator.Validate(settings).Count);
        }

        [TestMethod]
        public void Validate_UndefinedType_ReportsTypeNotAvailable()
        {
            ProjectionSettings settings = new ProjectionSettings { Enabled = true, Type = (ProjectionType)99 };
            IReadOnlyList<ProjectionIssue> issues = ProjectionValidator.Validate(settings);
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(ProjectionIssueCode.TypeNotAvailable, issues[0].Code);
        }

        [TestMethod]
        public void Validate_UnsupportedParameter_IsIgnored()
        {
            // 投影模式下直径灰显，旧的非法值不应阻止应用。
            ProjectionSettings settings = new ProjectionSettings
            {
                Enabled = true,
                Type = ProjectionType.Projection,
                Diameter = -5
            };
            Assert.AreEqual(0, ProjectionValidator.Validate(settings).Count);

            // 切到包裹后，直径可编辑，同一个值才被报告。
            settings.Type = ProjectionType.Wrap;
            IReadOnlyList<ProjectionIssue> issues = ProjectionValidator.Validate(settings);
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(ProjectionParameter.Diameter, issues[0].Parameter);
            Assert.AreEqual(ProjectionIssueCode.ValueNegative, issues[0].Code);
        }

        [TestMethod]
        public void Validate_ReduceTolerance_OnlyWhenAutoReduceOn()
        {
            ProjectionSettings settings = new ProjectionSettings { Enabled = true };
            settings.Reduce.Tolerance = -1;
            Assert.AreEqual(0, ProjectionValidator.Validate(settings).Count);

            settings.Reduce.Enabled = true;
            IReadOnlyList<ProjectionIssue> issues = ProjectionValidator.Validate(settings);
            Assert.AreEqual(1, issues.Count);
            Assert.AreEqual(ProjectionParameter.ReduceTolerance, issues[0].Parameter);
        }

        [TestMethod]
        public void Validate_NotFiniteValues_AreReported()
        {
            ProjectionSettings settings = new ProjectionSettings { Enabled = true, Type = ProjectionType.RevolutionWrap };
            settings.Rotation.Enabled = true;
            settings.Rotation.X = double.NaN;
            settings.Rotation.Y = double.PositiveInfinity;

            IReadOnlyList<ProjectionIssue> issues = ProjectionValidator.Validate(settings);
            Assert.AreEqual(2, issues.Count);
            Assert.IsTrue(issues.All(i => i.Code == ProjectionIssueCode.ValueNotFinite));
        }

        [TestMethod]
        public void Validate_NegativeZLimitAndOffset_AreAllowed()
        {
            ProjectionSettings settings = new ProjectionSettings { Enabled = true, Type = ProjectionType.Projection, ZLimit = -10 };
            Assert.AreEqual(0, ProjectionValidator.Validate(settings).Count);

            settings.Type = ProjectionType.SphereWrap;
            settings.Offset = -2;
            Assert.AreEqual(0, ProjectionValidator.Validate(settings).Count);
        }
    }
}
