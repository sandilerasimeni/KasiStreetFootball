using System.ComponentModel.DataAnnotations;

namespace KasiStreetFootball.Api.Dtos;

public sealed record RegisterRequest(
    [property: Required, EmailAddress, StringLength(256)] string Email,
    [property: Required, StringLength(100, MinimumLength = 8)] string Password,
    [property: Required, StringLength(80, MinimumLength = 2)] string DisplayName);

public sealed record LoginRequest(
    [property: Required, EmailAddress, StringLength(256)] string Email,
    [property: Required, StringLength(100, MinimumLength = 8)] string Password);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresUtc, string DisplayName);
