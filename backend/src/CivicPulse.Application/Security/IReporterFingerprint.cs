namespace CivicPulse.Application.Security;

/// <summary>HMAC-SHA-256 reporter fingerprint.</summary>
public interface IReporterFingerprint
{
    string ForAccount(long accountId);
}
