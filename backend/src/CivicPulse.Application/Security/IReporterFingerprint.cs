namespace CivicPulse.Application.Security;

/// <summary>HMAC-SHA-256 reporter fingerprint (TRD §12.1, TD-14).</summary>
public interface IReporterFingerprint
{
    string ForAccount(long accountId);
}
