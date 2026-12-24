using CivicPulse.Application.Accounts;
using CivicPulse.Application.Evidence;
using CivicPulse.Application.Imaging;
using CivicPulse.Application.Locations;
using CivicPulse.Application.Persistence;
using CivicPulse.Domain;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Errors;
using CivicPulse.Domain.Exceptions;
using CivicPulse.Domain.Geography;
using CivicPulse.Domain.Lifecycle;
using Microsoft.EntityFrameworkCore;

namespace CivicPulse.Application.Complaints;

/// <summary>API-17 complaint submission T-01 (TRD §9.6, §14.6, §33.7 DBO-01).</summary>
public sealed class SubmitComplaint
{
    public const int MaxReferenceAttempts = 3;
    public const string ReferenceUniqueConstraint = "UX_complaints_reference";

    private readonly IApplicationDbContext _db;
    private readonly ITransactionRunner _transactions;
    private readonly IComplaintRowLock _locks;
    private readonly IDatabaseErrorClassifier _errorClassifier;
    private readonly IImageSanitizer _sanitizer;
    private readonly EvidenceService _evidence;
    private readonly ReporterIdentity _reporterIdentity;
    private readonly ZoneResolver _zoneResolver;
    private readonly IRandomSource _random;
    private readonly TimeProvider _timeProvider;

    public SubmitComplaint(
        IApplicationDbContext db,
        ITransactionRunner transactions,
        IComplaintRowLock locks,
        IDatabaseErrorClassifier errorClassifier,
        IImageSanitizer sanitizer,
        EvidenceService evidence,
        ReporterIdentity reporterIdentity,
        ZoneResolver zoneResolver,
        IRandomSource random,
        TimeProvider timeProvider)
    {
        _db = db;
        _transactions = transactions;
        _locks = locks;
        _errorClassifier = errorClassifier;
        _sanitizer = sanitizer;
        _evidence = evidence;
        _reporterIdentity = reporterIdentity;
        _zoneResolver = zoneResolver;
        _random = random;
        _timeProvider = timeProvider;
    }

    public async Task<SubmitComplaintResult> ExecuteAsync(
        User caller,
        UserRole role,
        SubmitComplaintCommand command,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(caller);
        ArgumentNullException.ThrowIfNull(command);

        if (role != UserRole.Citizen)
        {
            throw new ForbiddenException(ErrorCodes.RoleNotAllowed);
        }

        var errors = ValidateDetails(command);
        if (errors.Count > 0)
        {
            throw new ValidationException(ErrorCodes.ReportDetailsInvalid, errors);
        }

        var category = await _db.Categories.AsNoTracking()
            .SingleOrDefaultAsync(c => c.Id == command.CategoryId!.Value, cancellationToken);
        if (category is null)
        {
            throw new ValidationException(ErrorCodes.CategoryInvalid);
        }

        var department = await _db.Departments.AsNoTracking()
            .SingleAsync(d => d.Id == category.DepartmentId, cancellationToken);

        // Photograph before the transaction (TRD §14.6).
        var photoBytes = command.PhotoBytes ?? ReadOnlyMemory<byte>.Empty;
        var sanitized = _sanitizer.Sanitize(photoBytes.Span, cancellationToken);

        var now = _timeProvider.GetUtcNow().UtcDateTime;
        var zone = _zoneResolver.Resolve(command.Latitude!.Value, command.Longitude!.Value);
        var dueAt = SlaCalculator.DueAt(now, category.TargetHours);

        for (var attempt = 1; ; attempt++)
        {
            var reference = ReferenceNumber.Create(now.Year, _random);
            try
            {
                return await PersistAttemptAsync(
                    caller,
                    command,
                    category,
                    department,
                    sanitized,
                    zone.ZoneCode,
                    dueAt,
                    now,
                    reference,
                    cancellationToken);
            }
            catch (DbUpdateException exception) when (
                attempt < MaxReferenceAttempts
                && _errorClassifier.IsUniqueConstraintViolation(exception, ReferenceUniqueConstraint))
            {
                // Rollback already occurred in ITransactionRunner; retry with a fresh reference (DBO-01).
            }
        }
    }

    private Task<SubmitComplaintResult> PersistAttemptAsync(
        User caller,
        SubmitComplaintCommand command,
        Category category,
        Department department,
        SanitizedImage sanitized,
        string zoneCode,
        DateTime dueAt,
        DateTime now,
        string reference,
        CancellationToken cancellationToken) =>
        _transactions.RunAsync(
            async ct =>
            {
                long? issueRootId = null;
                if (command.LinkedComplaintId is long linkedId)
                {
                    issueRootId = await ValidateLinkAsync(
                        linkedId,
                        category.Id,
                        command.Latitude!.Value,
                        command.Longitude!.Value,
                        ct);
                }

                var identity = await _reporterIdentity.ResolveAsync(caller, command.Anonymous, ct);

                var complaint = Complaint.CreateReported(
                    reference,
                    new NewComplaintDetails(
                        command.Title!,
                        command.Description!,
                        command.Address!,
                        command.Latitude!.Value,
                        command.Longitude!.Value,
                        category.Id,
                        identity.Anonymous),
                    category.DepartmentId,
                    identity.ReporterId,
                    identity.Fingerprint,
                    zoneCode,
                    dueAt,
                    now);

                _db.Complaints.Add(complaint);
                await _db.SaveChangesAsync(ct);

                complaint.SetIssueRootId(issueRootId ?? complaint.Id);
                await _db.SaveChangesAsync(ct);

                await _evidence.AddSanitizedAsync(
                    complaint.Id,
                    EvidencePurpose.Original,
                    sanitized,
                    ct);

                var actorId = identity.Anonymous ? identity.ReporterId : caller.Id;
                _db.ComplaintEvents.Add(
                    ComplaintEventWriter.CreateReported(
                        complaint.Id,
                        actorId,
                        now,
                        identity.Anonymous));
                await _db.SaveChangesAsync(ct);

                return new SubmitComplaintResult(
                    complaint.Id,
                    complaint.Reference,
                    ComplaintStatusLiteral.ToLiteral(complaint.Status),
                    new SubmitDepartment(department.Id, department.Name),
                    complaint.DueAt);
            },
            cancellationToken);

    private async Task<long> ValidateLinkAsync(
        long linkedId,
        long categoryId,
        double latitude,
        double longitude,
        CancellationToken cancellationToken)
    {
        await _locks.LockComplaintForShareAsync(linkedId, cancellationToken);
        var linked = await _db.Complaints
            .SingleOrDefaultAsync(c => c.Id == linkedId, cancellationToken);

        if (linked is null || linked.DeletedAt is not null)
        {
            throw new NotFoundException(ErrorCodes.ReportNotFound);
        }

        if (linked.CategoryId != categoryId
            || linked.Status is ComplaintStatus.Closed or ComplaintStatus.Rejected
            || GeoDistance.MetresBetween(latitude, longitude, linked.Latitude, linked.Longitude)
                > DomainLimits.DuplicateLinkRadiusMeters)
        {
            throw new ValidationException(ErrorCodes.LinkInvalid);
        }

        return linked.IssueRootId ?? linked.Id;
    }

    private static Dictionary<string, string[]> ValidateDetails(SubmitComplaintCommand command)
    {
        var errors = new Dictionary<string, string[]>(StringComparer.Ordinal);

        if (command.CategoryId is null or <= 0)
        {
            errors["categoryId"] = ["REQUIRED"];
        }

        ValidateText(errors, "title", command.Title, DomainLimits.TitleMinLength, DomainLimits.TitleMaxLength);
        ValidateText(
            errors,
            "description",
            command.Description,
            DomainLimits.DescriptionMinLength,
            DomainLimits.DescriptionMaxLength);
        ValidateText(errors, "address", command.Address, DomainLimits.AddressMinLength, DomainLimits.AddressMaxLength);

        if (!IsValidCoordinate(command.Latitude, command.Longitude))
        {
            errors["latitude"] = ["INVALID_COORDINATE"];
            errors["longitude"] = ["INVALID_COORDINATE"];
        }

        return errors;
    }

    private static void ValidateText(
        Dictionary<string, string[]> errors,
        string field,
        string? value,
        int minTrimmed,
        int maxSubmitted)
    {
        if (value is null)
        {
            errors[field] = ["REQUIRED"];
            return;
        }

        if (value.Length > maxSubmitted)
        {
            errors[field] = ["TOO_LONG"];
            return;
        }

        var trimmed = value.Trim();
        if (trimmed.Length < minTrimmed)
        {
            errors[field] = ["TOO_SHORT"];
        }
    }

    private static bool IsValidCoordinate(double? lat, double? lon) =>
        lat is not null
        && lon is not null
        && double.IsFinite(lat.Value)
        && double.IsFinite(lon.Value)
        && lat.Value is >= -90 and <= 90
        && lon.Value is >= -180 and <= 180;
}

public sealed class SubmitComplaintCommand
{
    public long? CategoryId { get; init; }

    public string? Title { get; init; }

    public string? Description { get; init; }

    public string? Address { get; init; }

    public double? Latitude { get; init; }

    public double? Longitude { get; init; }

    public bool Anonymous { get; init; }

    public long? LinkedComplaintId { get; init; }

    public ReadOnlyMemory<byte>? PhotoBytes { get; init; }
}

public sealed record SubmitComplaintResult(
    long Id,
    string Reference,
    string Status,
    SubmitDepartment Department,
    DateTime DueAt);

public sealed record SubmitDepartment(long Id, string Name);
