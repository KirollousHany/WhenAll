using WhenAll.Domain.Entities;

namespace WhenAll.Application.Interfaces.Infrastructure;

// Interface Segregation + Dependency Inversion: isolates password hashing behind a minimal contract.
public interface IPasswordHasher
{
    string HashPassword(User user, string rawPassword);
    bool VerifyPassword(User user, string hashedPassword, string providedPassword);
}
