using CivicPulse.Application.Access;
using CivicPulse.Application.Accounts;
using CivicPulse.Application.Administration;
using CivicPulse.Application.Catalogue;
using CivicPulse.Application.Community;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Evidence;
using CivicPulse.Application.Insights;
using CivicPulse.Application.Locations;
using CivicPulse.Application.Officer;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.Application;

/// <summary>Registers Application use cases with the lifetimes used by the composition root.</summary>
public static class ApplicationServiceCollectionExtensions
{
    public static IServiceCollection AddCivicPulseApplication(this IServiceCollection services)
    {
        ArgumentNullException.ThrowIfNull(services);

        services.AddScoped<RegisterCitizen>();
        services.AddScoped<SignIn>();
        services.AddScoped<SignOutSession>();
        services.AddScoped<SetPreferences>();
        services.AddScoped<GetProfile>();
        services.AddScoped<UpdateProfile>();
        services.AddScoped<SupportComplaint>();
        services.AddScoped<CommunityQuery>();
        services.AddScoped<GetCommunityMap>();
        services.AddScoped<GetNearbyFeed>();
        services.AddScoped<GetCommunityIssueSummary>();
        services.AddScoped<GetInsights>();
        services.AddScoped<GetPublicStatistics>();
        services.AddScoped<GetPublicTracking>();
        services.AddScoped<ExportComplaintsCsv>();
        services.AddScoped<GetCatalogue>();
        services.AddScoped<ComplaintAccessPolicy>();
        services.AddScoped<ComplaintLockService>();
        services.AddScoped<FindSimilarComplaints>();
        services.AddScoped<SubmitComplaint>();
        services.AddScoped<RefuseComplaintEdit>();
        services.AddScoped<ListMyComplaints>();
        services.AddScoped<ListMyDeletedComplaints>();
        services.AddScoped<GetComplaintDetail>();
        services.AddScoped<GetEvidenceContent>();
        services.AddScoped<ConfirmComplaint>();
        services.AddScoped<ReopenComplaint>();
        services.AddScoped<SoftDeleteComplaint>();
        services.AddScoped<RestoreComplaint>();
        services.AddScoped<AssignComplaint>();
        services.AddScoped<RejectComplaint>();
        services.AddScoped<StartWorkComplaint>();
        services.AddScoped<PostProgressComplaint>();
        services.AddScoped<ResolveComplaint>();
        services.AddScoped<ListAllComplaints>();
        services.AddScoped<ListAssignedComplaints>();
        services.AddScoped<ListOfficers>();
        services.AddScoped<CreateOfficer>();
        services.AddScoped<SetOfficerEnabled>();
        services.AddScoped<GetAdminDashboard>();
        services.AddScoped<GetOfficerDashboard>();
        services.AddScoped<EnsureAnonymousAccount>();
        services.AddScoped<ReporterIdentity>();
        services.AddScoped<EvidenceService>();
        services.AddSingleton<ZoneResolver>();
        services.AddSingleton<ListZones>();
        services.AddSingleton<SearchLocalities>();
        services.AddScoped<SearchAddresses>();
        services.AddScoped<ReverseGeocode>();

        return services;
    }
}
