using System;
using System.Collections.Generic;
using System.Windows.Forms;
using FireflyLite.Vision.Operators;

namespace FireflyLite.Application.UI.Controls.VisionFlow
{
    /// <summary>
    /// 实例级参数编辑器注册器。按 OperatorDefinition.EditorKey 选择公共或专用控件。
    /// 每次打开窗口必须生成新的控件实例，由窗口负责释放；不缓存控件对象。
    /// 在所属 UI 线程注册、使用，不支持并发修改。
    /// </summary>
    public sealed class OperatorEditorRegistry
    {
        #region 字段与属性

        /// <summary>通用参数编辑器的保留键。</summary>
        public const string AutoKey = "Auto";

        /// <summary>专用编辑器工厂索引。</summary>
        private readonly Dictionary<string, Func<Control>> _factories =
            new Dictionary<string, Func<Control>>(StringComparer.Ordinal);

        #endregion

        #region 公共方法

        /// <summary>注册一个专用控件工厂，不允许覆盖已注册键或保留键。</summary>
        /// <param name="editorKey">与算子定义一致的编辑器键。</param>
        /// <param name="factory">每次返回全新、未挂载且实现编辑契约的控件。</param>
        /// <exception cref="ArgumentException">键无效或使用保留键。</exception>
        /// <exception cref="ArgumentNullException">工厂为空。</exception>
        /// <exception cref="InvalidOperationException">键重复。</exception>
        public void Register(string editorKey, Func<Control> factory)
        {
            // 1、先校验键及工厂，防止通用编辑器被意外覆盖。
            if (string.IsNullOrWhiteSpace(editorKey) || editorKey == AutoKey)
            {
                throw new ArgumentException("编辑器键无效或为保留键。", nameof(editorKey));
            }

            if (factory == null)
            {
                throw new ArgumentNullException(nameof(factory));
            }

            // 2、同一键仅允许一个工厂，避免依注册顺序改变算子编辑方式。
            if (_factories.ContainsKey(editorKey))
            {
                throw new InvalidOperationException("编辑器重复注册：" + editorKey);
            }

            _factories.Add(editorKey, factory);
        }

        /// <summary>为指定算子创建独立编辑控件，未知专用键直接报错，不静默降级。</summary>
        /// <param name="definition">算子定义。</param>
        /// <returns>实现 IOperatorParameterEditor 的可视控件。</returns>
        /// <exception cref="ArgumentNullException">定义为空。</exception>
        /// <exception cref="InvalidOperationException">工厂未注册或返回的控件不符合契约。</exception>
        public Control Create(OperatorDefinition definition)
        {
            if (definition == null)
            {
                throw new ArgumentNullException(nameof(definition));
            }

            // 1、普通算子使用通用控件，特殊算子必须显式注册其工厂。
            if (definition.EditorKey == AutoKey)
            {
                return new ParameterEditorControl();
            }

            Func<Control> factory;
            if (!_factories.TryGetValue(definition.EditorKey, out factory))
            {
                throw new InvalidOperationException("未注册专用参数编辑器：" + definition.EditorKey);
            }

            // 2、验证实例的契约与所有权，不接管其他窗口正在使用的控件。
            Control control = factory();
            if (control == null || control.IsDisposed || control.Parent != null)
            {
                throw new InvalidOperationException("编辑器工厂未返回新的可用控件。");
            }

            if (!(control is IOperatorParameterEditor))
            {
                control.Dispose();
                throw new InvalidOperationException("编辑控件未实现 IOperatorParameterEditor。");
            }

            return control;
        }

        #endregion
    }
}
