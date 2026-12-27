using WhenAll.Application.DTOs;
using WhenAll.Domain.Entities;

namespace WhenAll.Application.Mappers;

// Explicit Static Mapper pattern: guarantees PasswordHash is never serialized into API responses.
public static class AuthMappings
{
    public static UserProfileDto ToProfileDto(this User user) =>
        new(user.Id, user.DisplayName, user.Email, user.CreatedAtUtc);
}
