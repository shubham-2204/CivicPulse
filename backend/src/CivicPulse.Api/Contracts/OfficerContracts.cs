namespace CivicPulse.Api.Contracts;

public sealed record CreateOfficerRequest(
    string? DisplayName,
    string? Email,
    string? Password,
    long? DepartmentId);
