using System.Net.Mail;
using WhenAll.Domain.Exceptions;

namespace WhenAll.Domain.Entities;

// Rich Domain Entity + Static Factory pattern: protects user invariants with private setters and explicit creation.
public sealed class User
{
    public const int MaxDisplayNameLength = 60;
    public const int MinDisplayNameLength = 2;
    public const int MaxEmailLength = 254;
    public const int MinPasswordLength = 8;
    public const int MaxPasswordLength = 128;

    private readonly List<Room> _rooms = [];

    private User() { } // Required by EF Core

    public int Id { get; private set; }
    public string Email { get; private set; } = string.Empty;
    public string DisplayName { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<Room> Rooms => _rooms.AsReadOnly();

    public static User Create(string displayName, string email, DateTime createdAtUtc)
    {
        var normalizedName = ValidateDisplayName(displayName);
        var normalizedEmail = NormalizeAndValidateEmail(email);

        return new User
        {
            DisplayName = normalizedName,
            Email = normalizedEmail,
            CreatedAtUtc = createdAtUtc
        };
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new DomainRuleException("Password hash is required.");

        PasswordHash = passwordHash;
    }

    public static string ValidateDisplayName(string? displayName)
    {
        var trimmed = (displayName ?? string.Empty).Trim();
        if (trimmed.Length < MinDisplayNameLength || trimmed.Length > MaxDisplayNameLength)
            throw new DomainRuleException(
                $"Display name must be between {MinDisplayNameLength} and {MaxDisplayNameLength} characters.");

        return trimmed;
    }

    public static string NormalizeAndValidateEmail(string? email)
    {
        var normalized = (email ?? string.Empty).Trim().ToLowerInvariant();
        if (string.IsNullOrEmpty(normalized) || normalized.Length > MaxEmailLength)
            throw new DomainRuleException($"Email must be valid and at most {MaxEmailLength} characters.");

        try
        {
            var parsed = new MailAddress(normalized);
            if (!string.Equals(parsed.Address, normalized, StringComparison.Ordinal))
                throw new DomainRuleException("Please enter a valid email address.");
        }
        catch (FormatException)
        {
            throw new DomainRuleException("Please enter a valid email address.");
        }

        return normalized;
    }

    public static void ValidateRawPassword(string? rawPassword)
    {
        if (string.IsNullOrWhiteSpace(rawPassword) ||
            rawPassword.Length < MinPasswordLength ||
            rawPassword.Length > MaxPasswordLength)
        {
            throw new DomainRuleException(
                $"Password must be between {MinPasswordLength} and {MaxPasswordLength} characters.");
        }
    }
}
