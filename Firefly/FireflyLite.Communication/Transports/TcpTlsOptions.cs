using System;
using System.Net.Security;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Security.Cryptography.X509Certificates;

namespace FireflyLite.Communication.Transports
{
    /// <summary>
    /// TCP TLS配置选项
    /// <para>
    /// TLS默认使用系统证书链、名称、有效期和吊销校验；不提供忽略所有证书错误的开关。
    /// </para>
    /// <para>
    /// 特点：
    /// - 支持TLS 1.2协议
    /// - 支持证书固定（Certificate Pinning）
    /// - 支持客户端证书
    /// - 强制证书有效性校验
    /// </para>
    /// </summary>
    public sealed class TcpTlsOptions
    {
        /// <summary>
        /// 目标主机名
        /// <para>用于TLS证书验证，默认使用连接地址</para>
        /// </summary>
        public string TargetHost { get; set; }

        /// <summary>
        /// 启用的SSL/TLS协议
        /// <para>默认为TLS 1.2，仅支持TLS 1.2或操作系统策略None</para>
        /// </summary>
        public SslProtocols EnabledProtocols { get; set; } = SslProtocols.Tls12;

        /// <summary>
        /// 是否检查证书吊销状态
        /// <para>默认为true，建议保持开启以确保安全性</para>
        /// </summary>
        public bool CheckCertificateRevocation { get; set; } = true;

        /// <summary>
        /// 客户端证书集合
        /// <para>用于双向TLS认证</para>
        /// </summary>
        public X509CertificateCollection ClientCertificates { get; set; } = new X509CertificateCollection();

        /// <summary>
        /// 固定的服务器证书SHA256哈希值
        /// <para>
        /// 可选私有PKI信任方式：精确固定叶证书SHA256，仍检查名称和有效期；默认固定模式不进行证书链吊销校验；RequireSystemTrustWithPin 可同时要求系统验证。
        /// 必须为64位十六进制字符串（不含冒号和空格）。
        /// </para>
        /// </summary>
        public string PinnedServerCertificateSha256 { get; set; }

        /// <summary>换证过渡期的下一张叶证书 SHA256；必须同时配置当前 pin。更换后重建 Transport。</summary>
        public string NextPinnedServerCertificateSha256 { get; set; }

        /// <summary>固定证书时仍要求系统链验证（包括配置的吊销检查）。默认 false 保持私有 PKI 兼容。</summary>
        public bool RequireSystemTrustWithPin { get; set; }

        internal bool UsesCertificatePin => PinnedServerCertificateSha256 != null;

        /// <summary>
        /// 创建配置快照并验证参数
        /// </summary>
        /// <param name="host">连接主机地址</param>
        /// <returns>验证后的配置快照</returns>
        /// <exception cref="ArgumentOutOfRangeException">协议版本不支持</exception>
        /// <exception cref="ArgumentException">证书固定值格式无效</exception>
        internal TcpTlsOptions Snapshot(string host)
        {
            // 1. 确定目标主机名（优先使用配置的 TargetHost，否则使用连接地址）
            var target = string.IsNullOrWhiteSpace(TargetHost) ? host : TargetHost;

            // 2. 验证协议版本（仅支持 TLS 1.2 或操作系统策略 None）
            if (EnabledProtocols != SslProtocols.None && EnabledProtocols != SslProtocols.Tls12)
                throw new ArgumentOutOfRangeException(nameof(EnabledProtocols), "仅支持TLS1.2或操作系统策略None，禁止启用旧TLS/SSL协议");

            // 3. 规范化证书固定值（移除冒号和空格，转大写）
            var pin = PinnedServerCertificateSha256?.Replace(":", "").Replace(" ", "").ToUpperInvariant();

            // 4. 验证证书固定值格式（必须为 64 位十六进制字符串）
            if (pin != null && (pin.Length != 64 || !System.Text.RegularExpressions.Regex.IsMatch(pin, "\\A[0-9A-F]{64}\\z")))
                throw new ArgumentException("证书固定值必须为64位SHA256十六进制", nameof(PinnedServerCertificateSha256));

            var nextPin = NextPinnedServerCertificateSha256?.Replace(":", "").Replace(" ", "").ToUpperInvariant();
            if (nextPin != null && (pin == null || nextPin.Length != 64 || !System.Text.RegularExpressions.Regex.IsMatch(nextPin, "\\A[0-9A-F]{64}\\z")))
                throw new ArgumentException("下一张证书必须是64位SHA256且同时配置当前证书", nameof(NextPinnedServerCertificateSha256));

            // 5. 创建配置快照（克隆配置对象）
            return new TcpTlsOptions
            {
                TargetHost = target,
                EnabledProtocols = EnabledProtocols,
                CheckCertificateRevocation = CheckCertificateRevocation,
                PinnedServerCertificateSha256 = pin,
                NextPinnedServerCertificateSha256 = nextPin,
                RequireSystemTrustWithPin = RequireSystemTrustWithPin,
                ClientCertificates = ClientCertificates == null ? new X509CertificateCollection() : new X509CertificateCollection(ClientCertificates)
            };
        }

        /// <summary>
        /// 验证服务器证书
        /// </summary>
        /// <param name="sender">发送者</param>
        /// <param name="certificate">服务器证书</param>
        /// <param name="chain">证书链</param>
        /// <param name="errors">SSL策略错误</param>
        /// <returns>证书有效返回 true，否则返回 false</returns>
        internal bool ValidateCertificate(object sender, X509Certificate certificate, X509Chain chain, SslPolicyErrors errors)
        {
            // 1. 如果未启用证书固定，直接使用默认策略错误检查
            if (PinnedServerCertificateSha256 == null)
            {
                return errors == SslPolicyErrors.None;
            }

            if (RequireSystemTrustWithPin && errors != SslPolicyErrors.None) return false;

            // 2. 检查证书是否存在，以及是否有名称不匹配或证书不可用错误
            if (certificate == null || (errors & (SslPolicyErrors.RemoteCertificateNotAvailable | SslPolicyErrors.RemoteCertificateNameMismatch)) != 0)
            {
                return false;
            }

            // 3. 创建叶证书对象和 SHA256 哈希计算器
            using (var leaf = new X509Certificate2(certificate))
            using (var sha = SHA256.Create())
            {
                // 4. 检查证书有效期
                var now = DateTime.UtcNow;
                if (now < leaf.NotBefore.ToUniversalTime() || now > leaf.NotAfter.ToUniversalTime())
                {
                    return false;
                }

                // 5. 检查证书扩展用途（必须允许服务器身份验证）
                foreach (var extension in leaf.Extensions)
                {
                    var usage = extension as X509EnhancedKeyUsageExtension;
                    if (usage == null)
                    {
                        continue;
                    }

                    // 5.1 检查是否允许服务器身份验证
                    bool serverAllowed = false;
                    foreach (Oid oid in usage.EnhancedKeyUsages)
                    {
                        // OID 1.3.6.1.5.5.7.3.1 = Server Authentication
                        // OID 2.5.29.37.0 = Any Purpose
                        if (oid.Value == "1.3.6.1.5.5.7.3.1" || oid.Value == "2.5.29.37.0")
                        {
                            serverAllowed = true;
                        }
                    }

                    // 5.2 如果不允许服务器身份验证，验证失败
                    if (!serverAllowed)
                    {
                        return false;
                    }
                }

                // 6. 计算证书 SHA256 哈希值并与固定值比较
                var actual = BitConverter.ToString(sha.ComputeHash(leaf.RawData)).Replace("-", "");
                return string.Equals(actual, PinnedServerCertificateSha256, StringComparison.Ordinal)
                    || string.Equals(actual, NextPinnedServerCertificateSha256, StringComparison.Ordinal);
            }
        }
    }
}
