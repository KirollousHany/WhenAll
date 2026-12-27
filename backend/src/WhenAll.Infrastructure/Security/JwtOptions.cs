using System.ComponentModel.DataAnnotations;

namespace WhenAll.Infrastructure.Security;

// Options pattern: strongly typed JWT config validated immediately on startup.
public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    [Required, MinLength(32)]
    public string Key { get; init; } = string.Empty;

    [Required]
    public string Issuer { get; init; } = string.Empty;

    [Required]
    public string Audience { get; init; } = string.Empty;

    [Range(5, 10080)]
    public int ExpirationMinutes { get; init; } = 1440;
}
