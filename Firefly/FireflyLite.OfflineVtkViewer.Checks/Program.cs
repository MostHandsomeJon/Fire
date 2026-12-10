using System;
using System.IO;
using System.Reflection;
using FireflyLite.OfflineVtkViewer;
using FireflyLite.Application.Vtk;

internal static class Program
{
    /// <summary>默认运行二十一组固定检查；另提供只读的程序集身份审查入口。</summary>
    private static int Main(string[] args)
    {
        if (args.Length != 0)
        {
            if (args.Length != 3 || args[0] != "--audit-sdk")
            {
                Console.Error.WriteLine("Invalid audit arguments.");
                return 2;
            }
            return AuditSdk(args[1], args[2]);
        }
        var cases = new Action[] { Coalescing, ReentrantRequest, Failures, Percentiles, BoundedSamples, Stop, DiagnosticsDirty, CleanupOrder, CleanupExceptions, SdkDeclarations, SdkIdentityComparison, SdkFileInspection, ModelFilePolicyAccepted, ModelFilePolicyRejected, ViewPreferencesRange, ViewPreferencesFailure, ImageViewerDetachedCopy, ImageViewerRejectsInvalidFiles, ImageViewerInvalidPathAndCorruption, ModelSummaryCounts, ModelSummaryDetachedBounds };
        int passed = 0;
        foreach (var test in cases)
        {
            try { test(); Console.WriteLine("PASS " + test.Method.Name); passed++; }
            catch (Exception ex) { Console.Error.WriteLine("FAIL " + test.Method.Name + ": " + ex.Message); }
        }
        Console.WriteLine("Offline VTK managed checks: " + passed + " / " + cases.Length);
        return passed == cases.Length ? 0 : 1;
    }

    /// <summary>输出各文件审查结果；元数据匹配仍不代表原生 SDK 可以运行。</summary>
    private static int AuditSdk(string projectPath, string directory)
    {
        try
        {
            var declarations = SdkMetadataAudit.ReadDeclarations(projectPath);
            bool allMatch = true;
            foreach (var declaration in declarations)
            {
                var result = SdkMetadataAudit.Inspect(directory, declaration);
                Console.WriteLine(result.Status + " " + result.FileName + " | " + result.Detail);
                allMatch &= result.Matches;
            }
            Console.WriteLine("Metadata only; runtime, native dependencies and rendering NOT verified.");
            return allMatch ? 0 : 1;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine("Audit failed: " + ex.Message);
            return 2;
        }
    }

    /// <summary>断言辅助，不静默吞掉检查失败。</summary>
    private static void Require(bool condition, string name)
    { if (!condition) throw new InvalidOperationException(name); }

    /// <summary>模拟一次成功主动调用。</summary>
    private static void Sample(RenderRefreshTracker t, double ms)
    { Require(t.Request() && t.TryBegin(), "begin"); t.Complete(ms); }

    /// <summary>多个请求只生成一次待处理调用。</summary>
    private static void Coalescing()
    {
        var t = new RenderRefreshTracker();
        Require(!t.TryBegin() && t.Request() && !t.Request() && !t.Request(), "coalesce");
        Require(t.Requests == 3 && t.Coalesced == 2 && t.TryBegin() && !t.TryBegin(), "counts");
        t.Complete(10);
        Require(!t.HasPending && !t.TryBegin() && t.Succeeded == 1, "complete");
    }

    /// <summary>渲染过程中到达的新请求保留，禁止重入。</summary>
    private static void ReentrantRequest()
    {
        var t = new RenderRefreshTracker();
        Require(t.Request() && t.TryBegin() && t.Request() && !t.Request(), "during render");
        Require(!t.TryBegin() && t.HasPending, "no recursion");
        t.Complete(1);
        Require(t.TryBegin(), "next frame");
        t.Complete(2);
        Require(t.Succeeded == 2 && t.Coalesced == 1 && !t.HasPending, "next done");
    }

    /// <summary>失败以及非法耗时不会污染成功样本。</summary>
    private static void Failures()
    {
        var t = new RenderRefreshTracker();
        Require(t.Request() && t.TryBegin(), "start");
        try { t.Complete(double.NaN); throw new InvalidOperationException("invalid sample accepted"); }
        catch (ArgumentOutOfRangeException) { }
        t.Fail(); t.Fail();
        Require(t.Failed == 1 && t.Succeeded == 0 && !t.TryGetStatistics(out _, out _), "failure");
        Sample(t, 3);
        Require(t.SampleCount == 1 && t.Succeeded == 1, "recovery");
    }

    /// <summary>确定性样本验证 P50 和 nearest-rank P95。</summary>
    private static void Percentiles()
    {
        var t = new RenderRefreshTracker();
        for (int i = 1; i <= 20; i++) Sample(t, i);
        Require(t.TryGetStatistics(out double median, out double p95) && median == 10.5 && p95 == 19, "percentiles");
    }

    /// <summary>环形缓存只保留最近 120 个成功调用。</summary>
    private static void BoundedSamples()
    {
        var t = new RenderRefreshTracker();
        for (int i = 1; i <= 200; i++) Sample(t, i);
        Require(t.SampleCount == 120 && t.Succeeded == 200, "capacity");
        Require(t.TryGetStatistics(out double median, out double p95) && median == 140.5 && p95 == 194, "rolling");
    }

    /// <summary>仅状态变化生成新摘要；空闲和停止后无重复显示。</summary>
    private static void DiagnosticsDirty()
    {
        var t = new RenderRefreshTracker();
        Require(t.TryTakeDescription(out string initial) && initial.Contains("无成功耗时样本"), "initial");
        Require(!t.TryTakeDescription(out _), "unchanged");
        Sample(t, 6);
        Require(t.TryTakeDescription(out string next) && next.Contains("成功 1") && next.Contains("6.00 ms"), "new sample");
        Require(!t.TryTakeDescription(out _), "consumed");
        t.Request(); t.Stop();
        Require(!t.TryTakeDescription(out _), "stopped");
    }

    /// <summary>所有清理操作保持调用方提供的顺序；空操作不影响其他步骤。</summary>
    private static void CleanupOrder()
    {
        string order = "";
        var result = ResourceCleanup.Run(() => order += "a", null, () => order += "b", () => order += "c");
        Require(result == null && order == "abc", "order");
        Require(ResourceCleanup.Run() == null, "empty");
    }

    /// <summary>普通异常被保留且不会跳过后续清理步骤。</summary>
    private static void CleanupExceptions()
    {
        string order = "";
        var first = new InvalidOperationException("first");
        var second = new ArgumentException("second");
        var result = ResourceCleanup.Run(
            () => { order += "a"; throw first; },
            () => order += "b",
            () => { order += "c"; throw second; },
            () => order += "d");
        Require(order == "abcd", "all steps");
        Require(result != null && result.InnerExceptions.Count == 2 &&
            ReferenceEquals(result.InnerExceptions[0], first) && ReferenceEquals(result.InnerExceptions[1], second), "original errors");
    }

    /// <summary>用普通 XML 测试声明解析、重复拒绝及架构检查，不执行项目。</summary>
    private static void SdkDeclarations()
    {
        string path = Path.GetTempFileName();
        string first = "<Reference Include=\"Kitware.VTK, Version=5.8.0.607, Culture=neutral, PublicKeyToken=995c7fb9db2c1b44, processorArchitecture=AMD64\"/>";
        string second = "<Reference Include=\"Kitware.mummy.Runtime, Version=1.0.2.599, Culture=neutral, PublicKeyToken=995c7fb9db2c1b44, processorArchitecture=AMD64\"/>";
        try
        {
            File.WriteAllText(path, "<Project xmlns=\"http://schemas.microsoft.com/developer/msbuild/2003\"><ItemGroup>" + first + second + "</ItemGroup></Project>");
            var result = SdkMetadataAudit.ReadDeclarations(path);
            Require(result.Length == 2 && result[0].Version == new Version(5, 8, 0, 607) &&
                result[1].ProcessorArchitecture == ProcessorArchitecture.Amd64, "declared identity");
            File.WriteAllText(path, "<Project>" + first + first + second + "</Project>");
            try { SdkMetadataAudit.ReadDeclarations(path); throw new InvalidOperationException("duplicate accepted"); }
            catch (InvalidDataException) { }
            File.WriteAllText(path, "<Project>" + first.Replace("processorArchitecture=AMD64", "processorArchitecture=invalid") + second + "</Project>");
            try { SdkMetadataAudit.ReadDeclarations(path); throw new InvalidOperationException("invalid architecture accepted"); }
            catch (Exception ex) when (ex is InvalidDataException || ex is FileLoadException || ex is ArgumentException) { }
        }
        finally { File.Delete(path); }
    }

    /// <summary>检查名称、版本、区域、标识及架构五类差异，使用人工元数据。</summary>
    private static void SdkIdentityComparison()
    {
        var expected = new AssemblyName("Example, Version=1.2.3.4, Culture=neutral, PublicKeyToken=995c7fb9db2c1b44")
            { ProcessorArchitecture = ProcessorArchitecture.Amd64 };
        var same = new AssemblyName(expected.FullName) { ProcessorArchitecture = ProcessorArchitecture.Amd64 };
        Require(SdkMetadataAudit.Compare(expected, same).Length == 0, "same identity");
        var different = new AssemblyName("Other, Version=2.0.0.0, Culture=en-US, PublicKeyToken=null")
            { ProcessorArchitecture = ProcessorArchitecture.X86 };
        var differences = SdkMetadataAudit.Compare(expected, different);
        Require(string.Join(",", differences) == "Name,Version,Culture,PublicKeyToken,ProcessorArchitecture", "all mismatches");
    }

    /// <summary>检查缺失、非程序集、实际普通程序集不匹配及匹配；不需要厂家文件。</summary>
    private static void SdkFileInspection()
    {
        string directory = Path.Combine(Path.GetTempPath(), "offline-vtk-audit-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        var expected = new AssemblyName("Example, Version=1.2.3.4, Culture=neutral, PublicKeyToken=null")
            { ProcessorArchitecture = ProcessorArchitecture.Amd64 };
        string path = Path.Combine(directory, expected.Name + ".dll");
        try
        {
            Require(SdkMetadataAudit.Inspect(directory, expected).Status == "MISSING", "missing");
            File.WriteAllText(path, "not an assembly");
            Require(SdkMetadataAudit.Inspect(directory, expected).Status == "INVALID_IMAGE", "invalid image");
            string ownAssembly = typeof(Program).Assembly.Location;
            File.Copy(ownAssembly, path, true);
            Require(SdkMetadataAudit.Inspect(directory, expected).Status == "MISMATCH", "wrong identity");
            var actual = AssemblyName.GetAssemblyName(ownAssembly);
            File.Copy(ownAssembly, Path.Combine(directory, actual.Name + ".dll"));
            Require(SdkMetadataAudit.Inspect(directory, actual).Matches, "matching metadata");
        }
        finally { Directory.Delete(directory, true); }
    }

    /// <summary>验证普通文件基本约束；人工内容不是有效几何。</summary>
    private static void ModelFilePolicyAccepted()
    {
        string directory = Path.Combine(Path.GetTempPath(), "viewer-policy-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (string name in new[] { "sample.STL", "sample.ply" })
            {
                string path = Path.Combine(directory, name);
                File.WriteAllText(path, "ordinary test content");
                Require(ModelFilePolicy.ValidateModel(path).Name == name, "accepted extension");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    /// <summary>拒绝缺失、空文件、错误后缀和超限文件；不调用原生解析器。</summary>
    private static void ModelFilePolicyRejected()
    {
        string directory = Path.Combine(Path.GetTempPath(), "viewer-policy-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string empty = Path.Combine(directory, "empty.stl");
            File.WriteAllBytes(empty, new byte[0]);
            string other = Path.Combine(directory, "other.txt");
            File.WriteAllText(other, "sample");
            string large = Path.Combine(directory, "large.ply");
            using (var stream = File.Create(large)) stream.SetLength(ModelFilePolicy.MaxModelBytes + 1);
            foreach (string path in new[] { empty, other, large, Path.Combine(directory, "missing.stl") })
            {
                try { ModelFilePolicy.ValidateModel(path); throw new InvalidOperationException("invalid file accepted"); }
                catch (InvalidDataException) { }
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    /// <summary>窗口显示偏好默认值、边界、相同值去重及窗口隔离。</summary>
    private static void ViewPreferencesRange()
    {
        var first = new VtkViewPreferences();
        var second = new VtkViewPreferences();
        int applied = 0;
        Require(first.PointSize == 2 && second.PointSize == 2, "default");
        Require(!first.SetPointSize(2, _ => applied++), "unchanged");
        Require(first.SetPointSize(1, _ => applied++) && first.SetPointSize(8, _ => applied++), "bounds");
        Require(first.PointSize == 8 && second.PointSize == 2 && applied == 2, "isolation");
        foreach (int size in new[] { 0, 9, int.MinValue, int.MaxValue })
        {
            try { first.SetPointSize(size, _ => applied++); throw new InvalidOperationException("invalid accepted"); }
            catch (ArgumentOutOfRangeException) { }
        }
        Require(first.PointSize == 8 && applied == 2, "invalid unchanged");
    }

    /// <summary>原生显示更新异常不发布偏好；无模型时可独立更新。</summary>
    private static void ViewPreferencesFailure()
    {
        var settings = new VtkViewPreferences();
        var failure = new InvalidOperationException("synthetic display failure");
        try { settings.SetPointSize(4, _ => throw failure); throw new Exception("failure swallowed"); }
        catch (InvalidOperationException ex) { Require(ReferenceEquals(ex, failure), "original exception"); }
        Require(settings.PointSize == 2, "previous value retained");
        Require(settings.SetPointSize(4, null) && settings.PointSize == 4, "no model");
        int applied = 0;
        Require(settings.SetPointSize(5, size => applied = size) && applied == 5 && settings.PointSize == 5, "recovery");
    }

    /// <summary>使用固定合成显示摘要，验证 STL 顶点记录数与唯一点数不能混用。</summary>
    private static void ModelSummaryCounts()
    {
        // 四个唯一顶点组成两个三角面时，共有六条三角面顶点记录。
        // 本检查只构造托管显示摘要，不创建、读取或处理实际三维模型。
        var bounds = new double[] { 0, 1, 0, 1, 0, 0 };
        var surface = new ModelDisplayInfo("sample.stl", 2, 4, 1.25, 2, 6, bounds);
        Require(surface.FileName == "sample.stl" && surface.CellCount == 2 &&
            surface.PointCount == 4 && surface.FaceCount == 2 &&
            surface.StlVertexRecordCount == 6 && surface.LoadMilliseconds == 1.25,
            "STL summary counts");

        // 普通点集不具有 STL 专属顶点记录数；面数和原始单元数也分别记录。
        var points = new ModelDisplayInfo("sample.ply", 4, 4, 0.5, 0, null, bounds);
        Require(points.FileName == "sample.ply" && points.PointCount == 4 &&
            points.CellCount == 4 && points.FaceCount == 0 &&
            !points.StlVertexRecordCount.HasValue && points.LoadMilliseconds == 0.5,
            "PLY summary counts");
    }

    /// <summary>验证普通显示摘要不持有传入数组，也不随其他摘要的创建改变。</summary>
    private static void ModelSummaryDetachedBounds()
    {
        // 使用固定文化设置保证四位小数断言可复现，并在结束后恢复测试线程设置。
        var previous = System.Threading.Thread.CurrentThread.CurrentCulture;
        try
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = System.Globalization.CultureInfo.InvariantCulture;
            var bounds = new double[] { -1.5, 2, -3, 4.25, 0, 0 };
            var first = new ModelDisplayInfo("first.stl", 2, 4, 1, 2, 6, bounds);
            string expected = "X：-1.5000 ～ 2.0000\r\nY：-3.0000 ～ 4.2500\r\nZ：0.0000 ～ 0.0000";
            Require(first.BoundsSummary == expected, "formatted display bounds");

            // 修改原始数组并建立另一份摘要，已有显示文字必须保持独立。
            bounds[0] = -9;
            var second = new ModelDisplayInfo("second.ply", 4, 4, 1, 0, null, bounds);
            Require(first.BoundsSummary == expected && second.BoundsSummary.StartsWith("X：-9.0000") &&
                first.FileName != second.FileName, "detached summary");
        }
        finally
        {
            System.Threading.Thread.CurrentThread.CurrentCulture = previous;
        }
    }

    /// <summary>真实普通静态图像解码后可独占打开及删除原文件，位图仍可读。</summary>
    private static void ImageViewerDetachedCopy()
    {
        string directory = Path.Combine(Path.GetTempPath(), "offline-image-view-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            foreach (string extension in new[] { ".png", ".jpg", ".bmp" })
            {
                string path = Path.Combine(directory, "sample" + extension);
                var format = extension == ".png" ? System.Drawing.Imaging.ImageFormat.Png :
                    extension == ".jpg" ? System.Drawing.Imaging.ImageFormat.Jpeg : System.Drawing.Imaging.ImageFormat.Bmp;
                using (var original = new System.Drawing.Bitmap(12, 8))
                {
                    using (var graphics = System.Drawing.Graphics.FromImage(original))
                        graphics.Clear(System.Drawing.Color.CornflowerBlue);
                    original.Save(path, format);
                }
                using (var copy = OfflineImageViewer.LoadImage(path))
                {
                    // Windows 独占打开必须成功，证明解码方法未留下源文件句柄。
                    using (var exclusive = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                        Require(exclusive.Length > 0, "source unlocked");
                    File.Delete(path);
                    Require(!File.Exists(path) && copy.Width == 12 && copy.Height == 8, "detached dimensions");
                    var pixel = copy.GetPixel(6, 4);
                    Require(pixel.B > pixel.R && pixel.G > pixel.R, "detached color");
                }
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    /// <summary>拒绝空文件、超限文件、未知后缀及编码不一致的普通图片。</summary>
    private static void ImageViewerRejectsInvalidFiles()
    {
        string directory = Path.Combine(Path.GetTempPath(), "offline-image-reject-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string empty = Path.Combine(directory, "empty.png");
            File.WriteAllBytes(empty, new byte[0]);
            string oversized = Path.Combine(directory, "large.bmp");
            using (var stream = File.Create(oversized)) stream.SetLength(32L * 1024 * 1024 + 1);
            string mismatch = Path.Combine(directory, "wrong.jpg");
            using (var bitmap = new System.Drawing.Bitmap(3, 2))
                bitmap.Save(mismatch, System.Drawing.Imaging.ImageFormat.Png);
            string unsupported = Path.Combine(directory, "sample.txt");
            File.WriteAllText(unsupported, "ordinary test");
            foreach (string path in new[] { empty, oversized, mismatch, unsupported })
            {
                try
                {
                    using (var image = OfflineImageViewer.LoadImage(path))
                        throw new InvalidOperationException("invalid image accepted");
                }
                catch (InvalidDataException) { }
                using (var exclusive = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                    Require(exclusive.CanWrite, "failure releases source");
            }
        }
        finally { Directory.Delete(directory, true); }
    }

    /// <summary>空路径及损坏图片不得产生可用位图，失败后不占用临时文件。</summary>
    private static void ImageViewerInvalidPathAndCorruption()
    {
        foreach (string path in new[] { null, string.Empty, "   " })
        {
            try
            {
                using (var bitmap = OfflineImageViewer.LoadImage(path))
                    throw new InvalidOperationException("invalid path accepted");
            }
            catch (ArgumentException ex)
            {
                Require(ex.ParamName == "path", "invalid path parameter");
            }
        }

        string directory = Path.Combine(Path.GetTempPath(), "offline-corrupt-image-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        try
        {
            string path = Path.Combine(directory, "corrupt.png");
            // 非空但不含有效图像编码；不以空文件检查代替实际解码失败。
            File.WriteAllText(path, "this is not an encoded image");
            try
            {
                using (var bitmap = OfflineImageViewer.LoadImage(path))
                    throw new InvalidOperationException("corrupt image accepted");
            }
            catch (InvalidDataException ex)
            {
                Require(ex.InnerException is ArgumentException, "decoder evidence");
            }
            catch (OutOfMemoryException)
            {
                // GDI+ 也可能用此异常报告无效格式；生产代码不吞掉真实内存异常。
            }
            using (var exclusive = new FileStream(path, FileMode.Open, FileAccess.ReadWrite, FileShare.None))
                Require(exclusive.Length > 0, "corrupt source unlocked");
        }
        finally { Directory.Delete(directory, true); }
    }

    /// <summary>释放时取消待处理请求，并忽略迟到回调。</summary>
    private static void Stop()
    {
        var t = new RenderRefreshTracker();
        Require(t.Request() && t.TryBegin() && t.Request(), "start");
        t.Stop(); t.Stop(); t.Complete(1); t.Fail();
        Require(!t.HasPending && !t.Request() && !t.TryBegin() && t.Succeeded == 0 && t.Failed == 0, "stopped");
    }
}
