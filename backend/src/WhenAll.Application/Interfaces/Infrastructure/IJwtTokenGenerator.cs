using WhenAll.Domain.Entities;

namespace WhenAll.Application.Interfaces.Infrastructure;

public sealed record JwtResult(string Token, DateTime ExpiresAtUtc);

// Interface Segregation + Dependency Inversion: isolates JWT signing details from Application services.
public interface IJwtTokenGenerator
{
    JwtResult GenerateToken(User user);
}
