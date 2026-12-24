namespace CivicPulse.Api.Contracts;

public sealed record RegisterRequest(string? DisplayName, string? Email, string? Password, string? PasswordConfirmation);

public sealed record RegisterResponse(string Next);

public sealed record LoginRequest(string? Email, string? Password);

public sealed record LoginResponse(SessionUserView User);
