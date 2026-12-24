using CivicPulse.Application;
using CivicPulse.Application.Access;
using CivicPulse.Application.Accounts;
using CivicPulse.Application.Administration;
using CivicPulse.Application.Catalogue;
using CivicPulse.Application.Community;
using CivicPulse.Application.Complaints;
using CivicPulse.Application.Evidence;
using CivicPulse.Application.Imaging;
using CivicPulse.Application.Insights;
using CivicPulse.Application.Locations;
using CivicPulse.Application.Officer;
using CivicPulse.Infrastructure.Imaging;
using CivicPulse.Infrastructure.Locations;
using Microsoft.Extensions.DependencyInjection;

namespace CivicPulse.UnitTests.Architecture;

/// <summary>
/// Guards that <see cref="ApplicationServiceCollectionExtensions.AddCivicPulseApplication"/>
/// registers the same Application types and lifetimes as the previous Program.cs and locations split.
/// </summary>
public sealed class ApplicationServiceRegistrationTests
{
    private static readonly (Type Service, ServiceLifetime Lifetime)[] _expectedApplication =
    [
        (typeof(RegisterCitizen), ServiceLifetime.Scoped),
        (typeof(SignIn), ServiceLifetime.Scoped),
        (typeof(SignOutSession), ServiceLifetime.Scoped),
        (typeof(SetPreferences), ServiceLifetime.Scoped),
        (typeof(GetProfile), ServiceLifetime.Scoped),
        (typeof(UpdateProfile), ServiceLifetime.Scoped),
        (typeof(SupportComplaint), ServiceLifetime.Scoped),
        (typeof(CommunityQuery), ServiceLifetime.Scoped),
        (typeof(GetCommunityMap), ServiceLifetime.Scoped),
        (typeof(GetNearbyFeed), ServiceLifetime.Scoped),
        (typeof(GetCommunityIssueSummary), ServiceLifetime.Scoped),
        (typeof(GetInsights), ServiceLifetime.Scoped),
        (typeof(GetPublicStatistics), ServiceLifetime.Scoped),
        (typeof(GetPublicTracking), ServiceLifetime.Scoped),
        (typeof(ExportComplaintsCsv), ServiceLifetime.Scoped),
        (typeof(GetCatalogue), ServiceLifetime.Scoped),
        (typeof(ComplaintAccessPolicy), ServiceLifetime.Scoped),
        (typeof(ComplaintLockService), ServiceLifetime.Scoped),
        (typeof(FindSimilarComplaints), ServiceLifetime.Scoped),
        (typeof(SubmitComplaint), ServiceLifetime.Scoped),
        (typeof(RefuseComplaintEdit), ServiceLifetime.Scoped),
        (typeof(ListMyComplaints), ServiceLifetime.Scoped),
        (typeof(ListMyDeletedComplaints), ServiceLifetime.Scoped),
        (typeof(GetComplaintDetail), ServiceLifetime.Scoped),
        (typeof(GetEvidenceContent), ServiceLifetime.Scoped),
        (typeof(ConfirmComplaint), ServiceLifetime.Scoped),
        (typeof(ReopenComplaint), ServiceLifetime.Scoped),
        (typeof(SoftDeleteComplaint), ServiceLifetime.Scoped),
        (typeof(RestoreComplaint), ServiceLifetime.Scoped),
        (typeof(AssignComplaint), ServiceLifetime.Scoped),
        (typeof(RejectComplaint), ServiceLifetime.Scoped),
        (typeof(StartWorkComplaint), ServiceLifetime.Scoped),
        (typeof(PostProgressComplaint), ServiceLifetime.Scoped),
        (typeof(ResolveComplaint), ServiceLifetime.Scoped),
        (typeof(ListAllComplaints), ServiceLifetime.Scoped),
        (typeof(ListAssignedComplaints), ServiceLifetime.Scoped),
        (typeof(ListOfficers), ServiceLifetime.Scoped),
        (typeof(CreateOfficer), ServiceLifetime.Scoped),
        (typeof(SetOfficerEnabled), ServiceLifetime.Scoped),
        (typeof(GetAdminDashboard), ServiceLifetime.Scoped),
        (typeof(GetOfficerDashboard), ServiceLifetime.Scoped),
        (typeof(EnsureAnonymousAccount), ServiceLifetime.Scoped),
        (typeof(ReporterIdentity), ServiceLifetime.Scoped),
        (typeof(EvidenceService), ServiceLifetime.Scoped),
        (typeof(ZoneResolver), ServiceLifetime.Singleton),
        (typeof(ListZones), ServiceLifetime.Singleton),
        (typeof(SearchLocalities), ServiceLifetime.Singleton),
        (typeof(SearchAddresses), ServiceLifetime.Scoped),
        (typeof(ReverseGeocode), ServiceLifetime.Scoped),
    ];

    [Fact]
    [Trait("Req", "AUD-23")]
    public void AddCivicPulseApplication_RegistersTheSameServicesAndLifetimes()
    {
        var services = new ServiceCollection();
        services.AddCivicPulseApplication();

        var actual = services
            .Select(descriptor => (
                descriptor.ServiceType,
                Implementation: descriptor.ImplementationType ?? descriptor.ServiceType,
                descriptor.Lifetime))
            .OrderBy(item => item.ServiceType.FullName, StringComparer.Ordinal)
            .ToArray();

        var expected = _expectedApplication
            .Select(item => (ServiceType: item.Service, Implementation: item.Service, item.Lifetime))
            .OrderBy(item => item.ServiceType.FullName, StringComparer.Ordinal)
            .ToArray();

        Assert.Equal(expected, actual);
    }

    [Fact]
    [Trait("Req", "AUD-23")]
    public void LocationsAndImaging_RegisterInfrastructurePortsWithUnchangedLifetimes()
    {
        var services = new ServiceCollection();
        services.AddCivicPulseLocations();
        services.AddCivicPulseImaging();

        Assert.Contains(
            services,
            descriptor => descriptor.ServiceType == typeof(IGazetteer)
                && descriptor.Lifetime == ServiceLifetime.Singleton);
        Assert.Contains(
            services,
            descriptor => descriptor.ServiceType == typeof(IGeocoder)
                && descriptor.Lifetime == ServiceLifetime.Singleton);
        Assert.Contains(
            services,
            descriptor => descriptor.ServiceType == typeof(IImageSanitizer)
                && descriptor.ImplementationType == typeof(SkiaImageSanitizer)
                && descriptor.Lifetime == ServiceLifetime.Singleton);
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(ZoneResolver));
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(ListZones));
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(SearchLocalities));
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(SearchAddresses));
        Assert.DoesNotContain(services, descriptor => descriptor.ServiceType == typeof(ReverseGeocode));
    }
}
