using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using CivicPulse.Application.Security;
using CivicPulse.Infrastructure.Configuration;
using Microsoft.Extensions.Options;

namespace CivicPulse.Infrastructure.Security;

/// <summary>
/// HMAC-SHA-256 of <c>reporter:{accountId}</c> as 64 lower-case hex (TRD §12.1–12.4).
/// Only this type and <c>SecretsStartupValidator</c> may read FingerprintKey (TD-14).
/// </summary>
public sealed class HmacReporterFingerprint : IReporterFingerprint
{
    private readonly byte[] _key;

    public HmacReporterFingerprint(IOptions<SecurityOptions> security)
    {
        ArgumentNullException.ThrowIfNull(security);
        var encoded = security.Value.FingerprintKey;
        if (string.IsNullOrWhiteSpace(encoded))
        {
            throw new InvalidOperationException(
                "Configuration setting 'Security:FingerprintKey' is missing or too weak. See README section \"Secrets\".");
        }

        try
        {
            _key = Convert.FromBase64String(encoded);
        }
        catch (FormatException exception)
        {
            throw new InvalidOperationException(
                "Configuration setting 'Security:FingerprintKey' is missing or too weak. See README section \"Secrets\".",
                exception);
        }

        if (_key.Length < 32)
        {
            throw new InvalidOperationException(
                "Configuration setting 'Security:FingerprintKey' is missing or too weak. See README section \"Secrets\".");
        }
    }

    /// <summary>Test and known-answer construction with an already-decoded key.</summary>
    public HmacReporterFingerprint(byte[] key)
    {
        ArgumentNullException.ThrowIfNull(key);
        if (key.Length < 32)
        {
            throw new ArgumentException("Fingerprint key must be at least 32 bytes.", nameof(key));
        }

        _key = (byte[])key.Clone();
    }

    public string ForAccount(long accountId)
    {
        var payload = "reporter:" + accountId.ToString(CultureInfo.InvariantCulture);
        var payloadBytes = Encoding.UTF8.GetBytes(payload);
        var hash = HMACSHA256.HashData(_key, payloadBytes);
        return Convert.ToHexString(hash).ToLowerInvariant();
    }
}
