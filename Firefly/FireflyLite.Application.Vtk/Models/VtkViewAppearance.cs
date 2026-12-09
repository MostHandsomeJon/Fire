using System;
using System.Drawing;

namespace FireflyLite.Application.Vtk
{
    /// <summary>
    /// 宿主提供的普通视口只读外观快照，字体由宿主负责。
    /// </summary>
    public sealed class VtkViewAppearance
    {
        #region 外观属性
        /// <summary>
        /// 宿主共享字体。
        /// </summary>
        public Font Font { get; }
        /// <summary>
        /// 窗口底色。
        /// </summary>
        public Color WindowBack { get; }
        /// <summary>
        /// 正文文字色。
        /// </summary>
        public Color Text { get; }
        /// <summary>
        /// 辅助文字色。
        /// </summary>
        public Color MutedText { get; }
        /// <summary>
        /// 输入框底色。
        /// </summary>
        public Color InputFill { get; }
        /// <summary>
        /// 按钮底色。
        /// </summary>
        public Color SecondaryButtonBack { get; }
        /// <summary>
        /// 按钮文字色。
        /// </summary>
        public Color ActionButtonText { get; }
        /// <summary>
        /// 按钮边框色。
        /// </summary>
        public Color SecondaryButtonBorder { get; }
        /// <summary>
        /// 悬停色。
        /// </summary>
        public Color SecondaryButtonHover { get; }
        /// <summary>
        /// 按下色。
        /// </summary>
        public Color SecondaryButtonPressed { get; }
        #endregion

        #region 构造方法
        /// <summary>
        /// 保存现有主题颜色及共享字体。
        /// </summary>
        /// <param name="font">宿主字体。</param>
        /// <param name="windowBack">窗口底色。</param>
        /// <param name="text">正文文字色。</param>
        /// <param name="mutedText">辅助文字色。</param>
        /// <param name="inputFill">输入框底色。</param>
        /// <param name="secondaryButtonBack">按钮底色。</param>
        /// <param name="actionButtonText">按钮文字色。</param>
        /// <param name="secondaryButtonBorder">按钮边框色。</param>
        /// <param name="secondaryButtonHover">悬停色。</param>
        /// <param name="secondaryButtonPressed">按下色。</param>
        public VtkViewAppearance(Font font, Color windowBack, Color text, Color mutedText, Color inputFill, Color secondaryButtonBack, Color actionButtonText, Color secondaryButtonBorder, Color secondaryButtonHover, Color secondaryButtonPressed)
        {
            // 不复制或释放宿主共享字体，避免主题资源重复所有权。
            Font = font ?? throw new ArgumentNullException(nameof(font));
            WindowBack = windowBack;
            Text = text;
            MutedText = mutedText;
            InputFill = inputFill;
            SecondaryButtonBack = secondaryButtonBack;
            ActionButtonText = actionButtonText;
            SecondaryButtonBorder = secondaryButtonBorder;
            SecondaryButtonHover = secondaryButtonHover;
            SecondaryButtonPressed = secondaryButtonPressed;
        }
        #endregion
    }
}
