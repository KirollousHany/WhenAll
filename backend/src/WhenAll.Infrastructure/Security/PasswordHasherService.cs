using Microsoft.AspNetCore.Identity;
using WhenAll.Application.Interfaces.Infrastructure;
using WhenAll.Domain.Entities;

namespace WhenAll.Infrastructure.Security;

public sealed class PasswordHasherService : IPasswordHasher
{
    private readonly PasswordHasher<User> _hasher = new();

    public string HashPassword(User user, string rawPassword) =>
        _hasher.HashPassword(user, rawPassword);

    public bool VerifyPassword(User user, string hashedPassword, string providedPassword) =>
        _hasher.VerifyHashedPassword(user, hashedPassword, providedPassword) != PasswordVerificationResult.Failed;
}
