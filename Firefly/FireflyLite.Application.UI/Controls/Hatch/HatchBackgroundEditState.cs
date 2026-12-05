using System;
using FireflyLite.Model.Hatch;

namespace FireflyLite.Application.UI.Controls.Hatch
{
    /// <summary>
    /// 背景配置面板的编辑状态。不依赖 WinForms，可以直接单元测试。
    /// 输入是源曲线包围盒、目标包围盒（都可能读不到）和当前变换；
    /// 输出是本次填充专用的变换 <see cref="Placement"/>。工程原始曲线不会被修改。
    /// 所有位置尺寸的换算都委托给 <see cref="HatchBackgroundPlacement"/>。
    /// </summary>
    public sealed class HatchBackgroundEditState
    {
        /// <summary>
        /// 位置的绝对上限（mm），坐标与尺寸都夹紧在 ±MaxCoordinate 之内。界面输入框使用同一个值。
        /// </summary>
        public const double MaxCoordinate = 100000;

        /// <summary>
        /// 宽度和高度的下限（mm），必须大于 0。界面输入框使用同一个值。
        /// </summary>
        public const double MinSize = 0.001;

        /// <summary>
        /// 背景曲线对象的 ID。
        /// </summary>
        private readonly Guid sourceId;

        /// <summary>
        /// 工程中背景曲线的包围盒；读不到时为空。
        /// </summary>
        private readonly HatchBounds? sourceBounds;

        /// <summary>
        /// 被填充对象的包围盒；读不到时为空。
        /// </summary>
        private readonly HatchBounds? targetBounds;

        /// <summary>
        /// 当前变换，永不为 null。
        /// </summary>
        private HatchBackgroundSource placement;

        /// <summary>
        /// 变换后的背景实例包围盒。只有有源包围盒时有意义。
        /// </summary>
        private HatchBounds current;

        /// <summary>
        /// 创建编辑状态。
        /// </summary>
        /// <param name="sourceId">背景曲线对象的 ID。</param>
        /// <param name="sourceBounds">背景曲线的包围盒；读不到时传 null。</param>
        /// <param name="targetBounds">被填充对象的包围盒；读不到时传 null。</param>
        /// <param name="placement">当前变换；为 null 时使用恒等变换。它的 ID 必须与 <paramref name="sourceId"/> 一致。</param>
        public HatchBackgroundEditState(Guid sourceId, HatchBounds? sourceBounds, HatchBounds? targetBounds, HatchBackgroundSource placement)
        {
            // 1、ID 必须一致。
            if (placement != null && placement.SourceId != sourceId)
            {
                throw new ArgumentException("变换的来源 ID 与曲线 ID 不一致。", "placement");
            }

            this.sourceId = sourceId;
            this.sourceBounds = sourceBounds;
            this.targetBounds = targetBounds;

            // 2、无效的旧变换按恒等处理，避免面板无法打开；验证器会另外报告它。
            if (placement != null && HatchBackgroundPlacement.IsValid(placement))
            {
                this.placement = placement.Clone();
            }
            else
            {
                this.placement = HatchBackgroundPlacement.Identity(sourceId);
            }

            // 3、有源包围盒时算出当前包围盒和高宽比。
            if (sourceBounds.HasValue)
            {
                ApplyPlacement(this.placement);
            }
        }

        /// <summary>
        /// 是否读到了背景曲线的包围盒。
        /// </summary>
        public bool HasSource
        {
            get
            {
                return sourceBounds.HasValue;
            }
        }

        /// <summary>
        /// 是否读到了被填充对象的包围盒。
        /// </summary>
        public bool HasTarget
        {
            get
            {
                return targetBounds.HasValue;
            }
        }

        /// <summary>
        /// 被填充对象的包围盒；没有时为空。只读，供预览使用。
        /// </summary>
        public HatchBounds? TargetBounds
        {
            get
            {
                return targetBounds;
            }
        }

        /// <summary>
        /// 能否修改位置尺寸：有源包围盒，并且它有正面积（否则无法计算缩放倍数）。
        /// </summary>
        public bool CanEditSize
        {
            get
            {
                return HasSource && sourceBounds.Value.Width > 0 && sourceBounds.Value.Height > 0;
            }
        }

        /// <summary>
        /// 能否居中：可以编辑，并且读到了目标包围盒。
        /// </summary>
        public bool CanCenter
        {
            get
            {
                return CanEditSize && HasTarget;
            }
        }

        /// <summary>
        /// 能否适配目标：可以编辑，目标也有正面积。
        /// </summary>
        public bool CanFit
        {
            get
            {
                return CanEditSize && HasTarget && targetBounds.Value.Width > 0 && targetBounds.Value.Height > 0;
            }
        }

        /// <summary>
        /// 锁定宽高比。开启时修改宽度或高度，另一项按当前比例联动。
        /// 适配目标、居中、重置不受它限制。
        /// </summary>
        public bool LockAspect { get; set; }

        /// <summary>
        /// 变换后的背景实例包围盒。没有源包围盒时抛出异常。
        /// </summary>
        public HatchBounds Current
        {
            get
            {
                if (!HasSource)
                {
                    throw new InvalidOperationException("没有背景曲线的包围盒。");
                }

                return current;
            }
        }

        /// <summary>
        /// 背景实例与被填充对象的包围盒关系。缺少任一包围盒时为 <see cref="HatchBoundsRelation.Unknown"/>。
        /// 这是包围盒预检查，不是实际裁剪结论。
        /// </summary>
        public HatchBoundsRelation Relation
        {
            get
            {
                if (!HasSource || !HasTarget)
                {
                    return HatchBoundsRelation.Unknown;
                }

                return HatchBackgroundPlacement.Relate(current, targetBounds.Value);
            }
        }

        /// <summary>
        /// 当前变换的副本。可以直接交给 <see cref="HatchViewModel.SetSourcePlacement"/>。
        /// </summary>
        public HatchBackgroundSource Placement
        {
            get
            {
                return placement.Clone();
            }
        }

        /// <summary>
        /// 把背景实例的包围盒设为指定值（mm）。宽度和高度必须大于 0。
        /// </summary>
        public void SetBounds(double x, double y, double width, double height)
        {
            // 1、必须能编辑尺寸。
            if (!CanEditSize)
            {
                throw new InvalidOperationException("当前背景曲线不能调整位置或尺寸。");
            }

            // 2、宽高不大于 0 是调用方的错误，直接报错，不能静默改成下限。
            if (!(width > 0) || !(height > 0))
            {
                throw new ArgumentException("宽度和高度必须大于 0。");
            }

            // 3、将位置和尺寸限制在编辑范围内。
            HatchBounds desired = new HatchBounds(
                Clamp(x, -MaxCoordinate, MaxCoordinate),
                Clamp(y, -MaxCoordinate, MaxCoordinate),
                Clamp(width, MinSize, MaxCoordinate),
                Clamp(height, MinSize, MaxCoordinate));
            ApplyPlacement(HatchBackgroundPlacement.PlaceAt(sourceId, sourceBounds.Value, desired));
        }

        /// <summary>
        /// 把数值夹紧到 [min, max]。NaN 与无穷不是有效的位置或尺寸，直接抛出异常。
        /// </summary>
        private static double Clamp(double value, double min, double max)
        {
            if (double.IsNaN(value) || double.IsInfinity(value))
            {
                throw new ArgumentException("位置和尺寸必须是有限数值。");
            }

            return Math.Max(min, Math.Min(max, value));
        }

        /// <summary>
        /// 修改 X。
        /// </summary>
        public void SetX(double x)
        {
            SetBounds(x, current.Y, current.Width, current.Height);
        }

        /// <summary>
        /// 修改 Y。
        /// </summary>
        public void SetY(double y)
        {
            SetBounds(current.X, y, current.Width, current.Height);
        }

        /// <summary>
        /// 修改宽度。锁定宽高比时高度按比例联动。宽度必须大于 0。
        /// </summary>
        public void SetWidth(double width)
        {
            if (LockAspect)
            {
                SetLockedSize(width, current.Width);
                return;
            }

            SetBounds(current.X, current.Y, width, current.Height);
        }

        /// <summary>
        /// 修改高度。锁定宽高比时宽度按比例联动。高度必须大于 0。
        /// </summary>
        public void SetHeight(double height)
        {
            if (LockAspect)
            {
                SetLockedSize(height, current.Height);
                return;
            }

            SetBounds(current.X, current.Y, current.Width, height);
        }

        /// <summary>
        /// 居中：保持当前尺寸，中心对准被填充对象的中心。
        /// </summary>
        public void Center()
        {
            // 1、必须能居中。
            if (!CanCenter)
            {
                throw new InvalidOperationException("无法居中：缺少包围盒。");
            }

            // 2、只改位置，尺寸不变。
            ApplyPlacement(HatchBackgroundPlacement.Center(sourceId, sourceBounds.Value, current, targetBounds.Value));
        }

        /// <summary>
        /// 适配目标：位置和尺寸都与被填充对象的包围盒重合。
        /// </summary>
        public void FitToTarget()
        {
            // 1、必须能适配。
            if (!CanFit)
            {
                throw new InvalidOperationException("无法适配：缺少包围盒。");
            }

            // 2、目标包围盒即期望结果。
            ApplyPlacement(HatchBackgroundPlacement.Fit(sourceId, sourceBounds.Value, targetBounds.Value));
        }

        /// <summary>
        /// 重置：恢复为恒等变换，即曲线在工程中的原始位置和尺寸。
        /// </summary>
        public void Reset()
        {
            // 1、没有源包围盒时没有可恢复的位置。
            if (!HasSource)
            {
                throw new InvalidOperationException("没有背景曲线的包围盒。");
            }

            ApplyPlacement(HatchBackgroundPlacement.Identity(sourceId));
        }

        /// <summary>
        /// 统一载入和编辑的数值范围，随后一起更新包围盒与变换。
        /// </summary>
        private void ApplyPlacement(HatchBackgroundSource candidate)
        {
            HatchBounds bounds = HatchBackgroundPlacement.Apply(sourceBounds.Value, candidate);
            if (CanEditSize)
            {
                double x = Clamp(bounds.X, -MaxCoordinate, MaxCoordinate);
                double y = Clamp(bounds.Y, -MaxCoordinate, MaxCoordinate);
                double width = Clamp(bounds.Width, MinSize, MaxCoordinate);
                double height = Clamp(bounds.Height, MinSize, MaxCoordinate);
                if (x != bounds.X || y != bounds.Y || width != bounds.Width || height != bounds.Height)
                {
                    bounds = new HatchBounds(x, y, width, height);
                    candidate = HatchBackgroundPlacement.PlaceAt(sourceId, sourceBounds.Value, bounds);
                }
            }

            placement = candidate;
            current = bounds;
        }

        private void SetLockedSize(double requested, double currentSize)
        {
            if (!CanEditSize)
            {
                throw new InvalidOperationException("当前背景曲线不能调整位置或尺寸。");
            }

            if (double.IsNaN(requested) || double.IsInfinity(requested) || requested <= 0)
            {
                throw new ArgumentException("尺寸必须是大于 0 的有限数值。");
            }

            double minScale = MinSize / Math.Min(current.Width, current.Height);
            double maxScale = MaxCoordinate / Math.Max(current.Width, current.Height);
            double scale = Math.Max(minScale, Math.Min(maxScale, requested / currentSize));
            SetBounds(current.X, current.Y, current.Width * scale, current.Height * scale);
        }
    }
}
