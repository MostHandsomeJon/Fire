namespace FireflyLite.Application.UI.Controls
{
    /// <summary>屏幕预览状态；资源可读取不代表编码内容已经验证。</summary>
    public enum ImagePreviewStatus
    {
        Ready, Drawn, NoAsset, AssetNotFound, AssetVersionMismatch, AssetVersionConflict,
        FormatMismatch, AdapterUnavailable, InvalidContent, ResourceLimitExceeded,
        UnsupportedOptions, ViewUnavailable, Failed
    }
}
