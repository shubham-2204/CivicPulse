using CivicPulse.Application.Security;
using CivicPulse.Domain.Entities;

namespace CivicPulse.Application.Accounts;

/// <summary>Resolves reporter account id and fingerprint for complaint creation (TRD §12.4).</summary>
public sealed class ReporterIdentity
{
    private readonly IReporterFingerprint _fingerprint;
    private readonly EnsureAnonymousAccount _ensureAnonymous;

    public ReporterIdentity(IReporterFingerprint fingerprint, EnsureAnonymousAccount ensureAnonymous)
    {
        _fingerprint = fingerprint;
        _ensureAnonymous = ensureAnonymous;
    }

    public async Task<ReporterIdentityResult> ResolveAsync(
        User caller,
        bool anonymous,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(caller);

        if (!anonymous)
        {
            return new ReporterIdentityResult(
                caller.Id,
                _fingerprint.ForAccount(caller.Id),
                Anonymous: false);
        }

        var systemAccount = await _ensureAnonymous.ExecuteAsync(cancellationToken);
        return new ReporterIdentityResult(
            systemAccount.Id,
            _fingerprint.ForAccount(caller.Id),
            Anonymous: true);
    }
}

public sealed record ReporterIdentityResult(long ReporterId, string Fingerprint, bool Anonymous);
