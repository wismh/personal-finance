namespace Finance.Api.DTOs;

public sealed record RegisterRequest(string Email, string Password, string? BaseCurrency, string? TimeZone);

public sealed record LoginRequest(string Email, string Password);

public sealed record UserSettingsDto(string BaseCurrency, string TimeZone, string DateFormat, string Theme);

public sealed record UserDto(Guid Id, string Email, UserSettingsDto Settings);

public sealed record AuthResponse(string AccessToken, DateTimeOffset ExpiresAt, UserDto User);

public sealed record UpdateSettingsRequest(string BaseCurrency, string TimeZone, string DateFormat, string Theme);
