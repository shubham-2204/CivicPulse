namespace CivicPulse.Api.Contracts;

public sealed record PreferencesRequest(string? Language, string? Theme, string? Next);

public sealed record PreferencesResponse(string Language, string Theme, string ReturnPath);
