namespace CivicPulse.Api.Contracts;

public sealed record SessionView(
    bool Authenticated,
    bool SessionExpired,
    SessionUserView? User,
    SessionPreferencesView Preferences,
    SessionCityView City,
    SessionMapsView Maps,
    SessionLimitsView Limits,
    SessionDemoView? Demo);

public sealed record SessionUserView(string DisplayName, string Role, string LandingPath);

public sealed record SessionPreferencesView(string Language, string Theme);

public sealed record SessionCityView(string Name, SessionCentreView Centre, int DefaultRadiusKm);

public sealed record SessionCentreView(double Lat, double Lon);

public sealed record SessionMapsView(SessionMapLayerView Street, SessionMapLayerView Satellite);

public sealed record SessionMapLayerView(string UrlTemplate, string Attribution, int MaxZoom);

public sealed record SessionLimitsView(
    int TitleMinLength,
    int TitleMaxLength,
    int DescriptionMinLength,
    int DescriptionMaxLength,
    int AddressMinLength,
    int AddressMaxLength,
    int NoteMinLength,
    int NoteMaxLength,
    int PageSize,
    int PageMax,
    int CsvMaxRows,
    int CommunityWindow,
    int CommunityIssuesMax,
    int OpenWorkMax,
    int PhotoMaxBytes,
    int PhotoMaxSidePixels,
    int PhotoMaxTotalPixels,
    int RadiusKmMin,
    int RadiusKmMax,
    int RadiusKmDefault,
    int DuplicateSuggestionRadiusMeters,
    int DuplicateLinkRadiusMeters,
    int SessionMinutes,
    int PasswordMinLength,
    int PasswordMaxLength,
    int PasswordMaxUtf8Bytes,
    int ZoneRadiusMeters,
    int ReverseFallbackRadiusMeters,
    int EarthRadiusMeters);

public sealed record SessionDemoView(string Password, IReadOnlyList<SessionDemoAccountView> Accounts);

public sealed record SessionDemoAccountView(string Role, string Email);

public sealed record RegisterRequest(string? DisplayName, string? Email, string? Password, string? PasswordConfirmation);

public sealed record RegisterResponse(string Next);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record LoginResponse(SessionUserView User);

public sealed record PreferencesRequest(string? Language, string? Theme, string? Next);

public sealed record PreferencesResponse(string Language, string Theme, string ReturnPath);
