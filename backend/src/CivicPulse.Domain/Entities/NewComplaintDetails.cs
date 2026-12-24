namespace CivicPulse.Domain.Entities;

/// <summary>Citizen-submitted fields of a new reported complaint (T-01).</summary>
public sealed record NewComplaintDetails(
    string Title,
    string Description,
    string Address,
    double Latitude,
    double Longitude,
    long CategoryId,
    bool Anonymous);
