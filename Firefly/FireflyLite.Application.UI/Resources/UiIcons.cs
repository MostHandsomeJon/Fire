using System;
using System.Collections.Generic;
using System.Drawing;
using System.IO;
using System.Reflection;

namespace FireflyLite.Application.UI.Resources
{
    /// <summary>
    /// UI 程序集内嵌 PNG 图标。界面统一从这里取图，业务工程不要再复制一份 Resources。
    /// </summary>
    public static class UiIcons
    {
        private const string ResourcePrefix = "FireflyLite.Application.UI.Resources.Icons.Png.";
        private static readonly Assembly Assembly = typeof(UiIcons).Assembly;
        private static readonly Dictionary<string, Image> Cache = new Dictionary<string, Image>(StringComparer.OrdinalIgnoreCase);

        public static Image Camera { get { return Get("camera.png"); } }
        public static Image Crosshair { get { return Get("crosshair.png"); } }
        public static Image FolderOpen { get { return Get("folder-open.png"); } }
        public static Image FolderPlus { get { return Get("folder-plus.png"); } }
        public static Image Link { get { return Get("link.png"); } }
        public static Image Lock { get { return Get("lock.png"); } }
        public static Image LockOpen { get { return Get("lock-open.png"); } }
        public static Image Play { get { return Get("play.png"); } }
        public static Image Refresh { get { return Get("refresh.png"); } }
        public static Image Save { get { return Get("save.png"); } }
        public static Image Settings { get { return Get("settings.png"); } }
        public static Image Stop { get { return Get("stop.png"); } }
        public static Image Unlink { get { return Get("unlink.png"); } }

        // 填充类型图案。白色单色图，按钮里用 TintIconImage 染成当前图标色。
        public static Image FillSingleLine { get { return Get("pattern-single-line.png"); } }
        public static Image FillDoubleLine { get { return Get("pattern-double-line.png"); } }
        public static Image FillConcentric { get { return Get("pattern-concentric.png"); } }
        public static Image FillArc { get { return Get("pattern-arc.png"); } }
        public static Image FillOptimizedArc { get { return Get("pattern-optimized-arc.png"); } }
        public static Image FillZigzag { get { return Get("pattern-zigzag.png"); } }
        public static Image FillWave { get { return Get("pattern-wave.png"); } }
        public static Image FillArbitraryAngle { get { return Get("pattern-arbitrary.png"); } }

        // 投影 / 包裹模式图标。白色单色图，按钮里用 TintIconImage 染成当前图标色。
        public static Image ProjectionProject { get { return Get("projection-project.png"); } }
        public static Image ProjectionWrap { get { return Get("projection-wrap.png"); } }
        public static Image ProjectionWrapXY { get { return Get("projection-wrap-xy.png"); } }
        public static Image ProjectionCylinder { get { return Get("projection-cylinder.png"); } }
        public static Image ProjectionSphere { get { return Get("projection-sphere.png"); } }
        public static Image ProjectionRevolution { get { return Get("projection-revolution.png"); } }

        /// <summary>
        /// 按文件名加载内嵌 PNG，例如 folder-open.png。返回程序集共享只读位图，
        /// 调用方不得修改或释放；需要独立所有权时自行复制。
        /// </summary>
        public static Image Get(string fileName)
        {
            if (string.IsNullOrEmpty(fileName))
                return null;

            // 1、资源文件名统一小写，首次请求也保持与缓存键一致的大小写规则。
            string key = fileName.ToLowerInvariant();
            lock (Cache)
            {
                // 2、查找、解码、发布在同一临界区；避免两个线程同时创建同一位图。
                Image cached;
                if (Cache.TryGetValue(key, out cached))
                    return cached;

                string resourceName = ResourcePrefix + key;
                Stream stream = Assembly.GetManifestResourceStream(resourceName);
                if (stream == null)
                    throw new InvalidOperationException("未找到内嵌图标资源: " + resourceName);

                // 3、复制源图后释放临时图及流，缓存仅保留一个独立位图。
                using (stream)
                using (var temp = Image.FromStream(stream))
                {
                    cached = new Bitmap(temp);
                }
                Cache.Add(key, cached);
                return cached;
            }
        }
    }
}
