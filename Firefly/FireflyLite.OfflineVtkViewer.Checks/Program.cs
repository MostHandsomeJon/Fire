using System;
using FireflyLite.OfflineVtkViewer;

internal static class Program
{
    /// <summary>固定的九组托管状态检查；不加载 VTK 或设备程序集。</summary>
    private static int Main()
    {
        var cases = new Action[] { Coalescing, ReentrantRequest, Failures, Percentiles, BoundedSamples, Stop, DiagnosticsDirty, CleanupOrder, CleanupExceptions };
        int passed = 0;
        foreach (var test in cases)
        {
            try { test(); Console.WriteLine("PASS " + test.Method.Name); passed++; }
            catch (Exception ex) { Console.Error.WriteLine("FAIL " + test.Method.Name + ": " + ex.Message); }
        }
        Console.WriteLine("Offline VTK managed checks: " + passed + " / " + cases.Length);
        return passed == cases.Length ? 0 : 1;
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

    /// <summary>释放时取消待处理请求，并忽略迟到回调。</summary>
    private static void Stop()
    {
        var t = new RenderRefreshTracker();
        Require(t.Request() && t.TryBegin() && t.Request(), "start");
        t.Stop(); t.Stop(); t.Complete(1); t.Fail();
        Require(!t.HasPending && !t.Request() && !t.TryBegin() && t.Succeeded == 0 && t.Failed == 0, "stopped");
    }
}
