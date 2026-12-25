namespace CivicPulse.Domain.Entities;

/// <summary>Citizen-submitted fields of a new reported complaint.</summary>
public sealed record NewComplaintDetails(
    string Title,
    string Description,
    string Address,
    double Latitude,
    double Longitude,
    long CategoryId,
    bool Anonymous);
