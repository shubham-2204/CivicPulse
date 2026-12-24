using CivicPulse.Application.Accounts;
using CivicPulse.Application.Evidence;
using CivicPulse.Application.Imaging;
using CivicPulse.Application.Locations;
using CivicPulse.Application.Persistence;
using CivicPulse.Application.Security;
using CivicPulse.Domain;
using CivicPulse.Domain.Complaints;
using CivicPulse.Domain.Entities;
using CivicPulse.Domain.Enums;
using CivicPulse.Domain.Lifecycle;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SkiaSharp;

namespace CivicPulse.Infrastructure.Seeding;

/// <summary>TRD §30.5 / §30.4 step 5: optional fictional demo accounts and complaints.</summary>
public static class DemoDataSeeder
{
    public const string CitizenEmail = "citizen@demo.civicpulse.invalid";
    public const string OfficerEmail = "officer@demo.civicpulse.invalid";
    public const string AdministratorEmail = "admin@demo.civicpulse.invalid";
    public const int ComplaintCount = 100;

    private static readonly string[] _demoEmails = [CitizenEmail, OfficerEmail, AdministratorEmail];

    private static readonly Action<ILogger, Exception?> _logCreated =
        LoggerMessage.Define(
            LogLevel.Information,
            new EventId(1, nameof(DemoDataSeeder)),
            "Demo accounts and fictional complaints created.");

    private static readonly Action<ILogger, Exception?> _logUnchanged =
        LoggerMessage.Define(
            LogLevel.Information,
            new EventId(2, nameof(DemoDataSeeder)),
            "Demo accounts already present; demo seed left unchanged.");

    public static async Task RunAsync(
        IServiceProvider services,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(services);

        await using var scope = services.CreateAsyncScope();
        var sp = scope.ServiceProvider;
        var db = sp.GetRequiredService<IApplicationDbContext>();
        var logger = sp.GetRequiredService<ILoggerFactory>().CreateLogger(typeof(DemoDataSeeder));
        await sp.GetRequiredService<EnsureAnonymousAccount>().ExecuteAsync(cancellationToken);

        if (await HasAnyDemoAccountAsync(db, cancellationToken))
        {
            _logUnchanged(logger, null);
            return;
        }

        var photos = await DrawPhotosAsync(sp.GetRequiredService<IImageSanitizer>(), cancellationToken);
        var context = new SeedContext(
            db,
            sp.GetRequiredService<IReporterFingerprint>(),
            sp.GetRequiredService<ZoneResolver>(),
            sp.GetRequiredService<EvidenceService>(),
            sp.GetRequiredService<IRandomSource>(),
            photos.Original,
            photos.Repair,
            sp.GetRequiredService<TimeProvider>().GetUtcNow().UtcDateTime);

        await sp.GetRequiredService<ITransactionRunner>().RunAsync(
            ct => SeedAsync(context, sp.GetRequiredService<IPasswordHasher>(), ct),
            cancellationToken);

        _logCreated(logger, null);
    }

    private static Task<bool> HasAnyDemoAccountAsync(
        IApplicationDbContext db,
        CancellationToken cancellationToken) =>
        db.Users.AnyAsync(user => _demoEmails.Contains(user.Email), cancellationToken);

    private static async Task<(SanitizedImage Original, SanitizedImage Repair)> DrawPhotosAsync(
        IImageSanitizer sanitizer,
        CancellationToken cancellationToken) =>
        (
            await sanitizer.SanitizeAsync(DrawJpeg(SKColors.SteelBlue), cancellationToken),
            await sanitizer.SanitizeAsync(DrawJpeg(SKColors.SeaGreen), cancellationToken));

    private static async Task SeedAsync(
        SeedContext context,
        IPasswordHasher hasher,
        CancellationToken cancellationToken)
    {
        var passwordHash = hasher.Hash(DemoCredentials.Password);
        var accounts = await CreateAccountsAsync(context, passwordHash, cancellationToken);
        await SeedComplaintsAsync(context, accounts, cancellationToken);
    }

    private static async Task<SeedAccounts> CreateAccountsAsync(
        SeedContext context,
        string passwordHash,
        CancellationToken cancellationToken)
    {
        var db = context.Db;
        var citizen = User.CreateCitizen(CitizenEmail, passwordHash, "Demo Citizen", context.Now);
        var officer = User.CreateOfficer(
            OfficerEmail,
            passwordHash,
            "Demo Officer",
            departmentId: 1,
            context.Now);
        var administrator = User.CreateAdministrator(
            AdministratorEmail,
            passwordHash,
            "Demo Administrator",
            context.Now);
        db.Users.Add(citizen);
        db.Users.Add(officer);
        db.Users.Add(administrator);

        var extraReporters = new List<User>();
        for (var i = 2; i <= 6; i++)
        {
            extraReporters.Add(
                User.CreateCitizen(
                    $"reporter{i}@demo.civicpulse.invalid",
                    passwordHash,
                    $"Demo Reporter {i}",
                    context.Now));
        }

        db.Users.AddRange(extraReporters);
        await db.SaveChangesAsync(cancellationToken);
        db.AdministrationEvents.Add(
            AdministrationEvent.Create(
                AdministrationEventCode.OfficerCreated,
                administrator.Id,
                officer.Id,
                context.Now));
        await db.SaveChangesAsync(cancellationToken);

        var anonymous = await db.Users.SingleAsync(
            user => user.Email == AnonymousAccount.Email,
            cancellationToken);
        var reporters = new List<User> { citizen };
        reporters.AddRange(extraReporters);
        return new SeedAccounts(citizen, officer, administrator, anonymous, reporters);
    }

    private static async Task SeedComplaintsAsync(
        SeedContext context,
        SeedAccounts accounts,
        CancellationToken cancellationToken)
    {
        var categories = await context.Db.Categories.AsNoTracking()
            .OrderBy(c => c.Id)
            .ToListAsync(cancellationToken);
        Complaint? issueRoot = null;
        for (var index = 0; index < ComplaintCount; index++)
        {
            issueRoot = await SeedOneComplaintAsync(
                context,
                accounts,
                categories,
                issueRoot,
                index,
                cancellationToken);
        }
    }

    private static async Task<Complaint?> SeedOneComplaintAsync(
        SeedContext context,
        SeedAccounts accounts,
        List<Category> categories,
        Complaint? issueRoot,
        int index,
        CancellationToken cancellationToken)
    {
        var plan = PlanFor(index);
        var created = context.Now.AddDays(-plan.AgeDays).AddHours(-plan.AgeHours);
        var category = categories[plan.CategoryIndex % categories.Count];
        var lat = 26.8500 + ((index % 10) * 0.012);
        var lon = 75.7400 + ((index / 10) * 0.012);
        if (plan.LinkedToRoot && issueRoot is not null)
        {
            lat = issueRoot.Latitude + 0.0002;
            lon = issueRoot.Longitude + 0.0002;
            category = categories.Single(c => c.Id == issueRoot.CategoryId);
        }

        var reporter = accounts.Reporters[plan.ReporterIndex % accounts.Reporters.Count];
        var complaint = await InsertReportedAsync(
            context,
            accounts,
            plan,
            category,
            reporter,
            lat,
            lon,
            created,
            cancellationToken);

        issueRoot = await LinkIssueAsync(context, complaint, plan, issueRoot, cancellationToken);
        await AdvanceLifecycleAsync(context, accounts, complaint, plan, created, cancellationToken);
        await MaybeSupportAsync(context, accounts, complaint, plan, reporter, created, cancellationToken);
        return issueRoot;
    }

    private static async Task<Complaint> InsertReportedAsync(
        SeedContext context,
        SeedAccounts accounts,
        DemoPlan plan,
        Category category,
        User reporter,
        double lat,
        double lon,
        DateTime created,
        CancellationToken cancellationToken)
    {
        var reporterId = plan.Anonymous ? accounts.Anonymous.Id : reporter.Id;
        var actorId = reporterId;
        var zone = context.Zones.Resolve(lat, lon);
        var complaint = Complaint.CreateReported(
            ReferenceNumber.Create(created.Year, context.Random),
            new NewComplaintDetails(
                $"Fictional civic report {created.Day:D2}-{lat:0.00}",
                "Fictional demonstration description for CivicPulse demo data.",
                "Demo street, Jaipur",
                lat,
                lon,
                category.Id,
                plan.Anonymous),
            category.DepartmentId,
            reporterId,
            context.Fingerprint.ForAccount(reporter.Id),
            zone.ZoneCode,
            SlaCalculator.DueAt(created, category.TargetHours),
            created);
        context.Db.Complaints.Add(complaint);
        await context.Db.SaveChangesAsync(cancellationToken);
        await context.Evidence.AddSanitizedAsync(
            complaint.Id,
            EvidencePurpose.Original,
            context.OriginalPhoto,
            cancellationToken);
        context.Db.ComplaintEvents.Add(
            ComplaintEventWriter.CreateReported(
                complaint.Id,
                actorId,
                created,
                plan.Anonymous));
        await context.Db.SaveChangesAsync(cancellationToken);
        return complaint;
    }

    private static async Task<Complaint?> LinkIssueAsync(
        SeedContext context,
        Complaint complaint,
        DemoPlan plan,
        Complaint? issueRoot,
        CancellationToken cancellationToken)
    {
        if (plan.LinkedToRoot && issueRoot is not null)
        {
            complaint.SetIssueRootId(issueRoot.IssueRootId ?? issueRoot.Id);
        }
        else
        {
            complaint.SetIssueRootId(complaint.Id);
            if (plan.BecomesRoot)
            {
                issueRoot = complaint;
            }
        }

        await context.Db.SaveChangesAsync(cancellationToken);
        return issueRoot;
    }

    private static async Task AdvanceLifecycleAsync(
        SeedContext context,
        SeedAccounts accounts,
        Complaint complaint,
        DemoPlan plan,
        DateTime created,
        CancellationToken cancellationToken)
    {
        if (plan.Status == ComplaintStatus.Reported)
        {
            return;
        }

        var stamp = created.AddHours(2);
        if (plan.Status == ComplaintStatus.Rejected)
        {
            await WriteTransitionAsync(
                context,
                complaint.Reject(created.AddHours(3)),
                complaint.Id,
                accounts.Administrator.Id,
                created.AddHours(3),
                "Outside municipal remit area",
                subjectName: null,
                anonymous: false,
                cancellationToken);
            return;
        }

        await WriteTransitionAsync(
            context,
            complaint.Assign(1, accounts.Officer.Id, stamp),
            complaint.Id,
            accounts.Administrator.Id,
            stamp,
            "Please handle this fictional report",
            accounts.Officer.DisplayName,
            anonymous: false,
            cancellationToken);

        if (plan.Status == ComplaintStatus.Assigned)
        {
            return;
        }

        stamp = stamp.AddHours(2);
        await WriteTransitionAsync(
            context,
            complaint.StartWork(stamp),
            complaint.Id,
            accounts.Officer.Id,
            stamp,
            "Crew is on site now",
            subjectName: null,
            anonymous: false,
            cancellationToken);

        if (plan.Status == ComplaintStatus.InProgress)
        {
            return;
        }

        stamp = stamp.AddHours(2);
        await context.Evidence.AddSanitizedAsync(
            complaint.Id,
            EvidencePurpose.Repair,
            context.RepairPhoto,
            cancellationToken);
        await WriteTransitionAsync(
            context,
            complaint.Resolve(stamp),
            complaint.Id,
            accounts.Officer.Id,
            stamp,
            "Repair completed on site",
            subjectName: null,
            anonymous: false,
            cancellationToken);

        if (plan.Status != ComplaintStatus.Closed)
        {
            return;
        }

        stamp = stamp.AddHours(2);
        var actorId = plan.Anonymous ? accounts.Anonymous.Id : complaint.ReporterId;
        await WriteTransitionAsync(
            context,
            complaint.Confirm(stamp),
            complaint.Id,
            actorId,
            stamp,
            userNote: null,
            subjectName: null,
            plan.Anonymous,
            cancellationToken);
    }

    private static async Task WriteTransitionAsync(
        SeedContext context,
        ComplaintTransition transition,
        long complaintId,
        long actorUserId,
        DateTime stamp,
        string? userNote,
        string? subjectName,
        bool anonymous,
        CancellationToken cancellationToken)
    {
        context.Db.ComplaintEvents.Add(
            ComplaintEventWriter.Create(
                complaintId,
                transition,
                actorUserId,
                stamp,
                userNote,
                subjectName,
                anonymous));
        await context.Db.SaveChangesAsync(cancellationToken);
    }

    private static async Task MaybeSupportAsync(
        SeedContext context,
        SeedAccounts accounts,
        Complaint complaint,
        DemoPlan plan,
        User reporter,
        DateTime created,
        CancellationToken cancellationToken)
    {
        if (!plan.Supported || plan.Anonymous)
        {
            return;
        }

        var supporter = accounts.Reporters[(plan.ReporterIndex + 1) % accounts.Reporters.Count];
        if (supporter.Id == reporter.Id)
        {
            return;
        }

        context.Db.ComplaintSupports.Add(
            ComplaintSupport.Create(complaint.Id, supporter.Id, created.AddHours(1)));
        await context.Db.SaveChangesAsync(cancellationToken);
    }

    private static DemoPlan PlanFor(int index)
    {
        var status = (index % 10) switch
        {
            0 or 1 or 2 => ComplaintStatus.Reported,
            3 or 4 => ComplaintStatus.Assigned,
            5 => ComplaintStatus.InProgress,
            6 => ComplaintStatus.Resolved,
            7 => ComplaintStatus.Closed,
            _ => ComplaintStatus.Rejected,
        };
        var overdue = status is ComplaintStatus.Reported
            or ComplaintStatus.Assigned
            or ComplaintStatus.InProgress
            && index % 7 == 0;
        var assignedWork = status is not ComplaintStatus.Reported and not ComplaintStatus.Rejected;
        return new DemoPlan(
            Status: status,
            CategoryIndex: assignedWork ? 0 : index % 16,
            AgeDays: overdue ? 20 : 2 + (index % 5),
            AgeHours: index % 8,
            ReporterIndex: index % 6,
            Anonymous: index % 9 == 0,
            LinkedToRoot: index is >= 1 and <= 5,
            BecomesRoot: index == 0,
            Supported: index % 4 == 0);
    }

    private static byte[] DrawJpeg(SKColor color)
    {
        using var bitmap = new SKBitmap(new SKImageInfo(64, 64, SKColorType.Rgba8888, SKAlphaType.Premul));
        using var canvas = new SKCanvas(bitmap);
        canvas.Clear(color);
        using var image = SKImage.FromBitmap(bitmap);
        using var encoded = image.Encode(SKEncodedImageFormat.Jpeg, 90);
        return encoded!.ToArray();
    }

    private sealed record SeedContext(
        IApplicationDbContext Db,
        IReporterFingerprint Fingerprint,
        ZoneResolver Zones,
        EvidenceService Evidence,
        IRandomSource Random,
        SanitizedImage OriginalPhoto,
        SanitizedImage RepairPhoto,
        DateTime Now);

    private sealed record SeedAccounts(
        User Citizen,
        User Officer,
        User Administrator,
        User Anonymous,
        List<User> Reporters);

    private sealed record DemoPlan(
        ComplaintStatus Status,
        int CategoryIndex,
        int AgeDays,
        int AgeHours,
        int ReporterIndex,
        bool Anonymous,
        bool LinkedToRoot,
        bool BecomesRoot,
        bool Supported);
}
