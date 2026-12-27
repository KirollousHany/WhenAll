using WhenAll.Application.DTOs;
using WhenAll.Application.Interfaces.Infrastructure;
using WhenAll.Application.Interfaces.Repositories;
using WhenAll.Application.Interfaces.Services;
using WhenAll.Application.Mappers;
using WhenAll.Domain.Entities;
using WhenAll.Domain.Exceptions;

namespace WhenAll.Application.Services;

// Single Responsibility Principle: handles only host authentication and account lifecycle.
public sealed class AuthService(
    IUserRepository userRepository,
    IPasswordHasher passwordHasher,
    IJwtTokenGenerator jwtTokenGenerator) : IAuthService
{
    public async Task<AuthResponse> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = User.NormalizeAndValidateEmail(request.Email);
        User.ValidateRawPassword(request.Password);

        if (await userRepository.EmailExistsAsync(normalizedEmail, cancellationToken))
            throw new ConflictException("An account with this email already exists.");

        var user = User.Create(request.DisplayName, normalizedEmail, DateTime.UtcNow);
        user.SetPasswordHash(passwordHasher.HashPassword(user, request.Password));

        await userRepository.AddAsync(user, cancellationToken);

        var jwt = jwtTokenGenerator.GenerateToken(user);
        return new AuthResponse(jwt.Token, jwt.ExpiresAtUtc, user.ToProfileDto());
    }

    public async Task<AuthResponse> LoginAsync(
        LoginRequest request,
        CancellationToken cancellationToken = default)
    {
        var normalizedEmail = User.NormalizeAndValidateEmail(request.Email);
        var user = await userRepository.GetByEmailAsync(normalizedEmail, cancellationToken);

        if (user is null || !passwordHasher.VerifyPassword(user, user.PasswordHash, request.Password))
            throw new UnauthorizedLoginException("Invalid email or password.");

        var jwt = jwtTokenGenerator.GenerateToken(user);
        return new AuthResponse(jwt.Token, jwt.ExpiresAtUtc, user.ToProfileDto());
    }

    public async Task<UserProfileDto> GetCurrentUserAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Account not found.");

        return user.ToProfileDto();
    }

    public async Task DeleteAccountAsync(
        int userId,
        CancellationToken cancellationToken = default)
    {
        var user = await userRepository.GetByIdAsync(userId, cancellationToken)
            ?? throw new NotFoundException("Account not found.");

        // SQL ON DELETE CASCADE removes all owned rooms, days, participants, and availability blocks.
        await userRepository.DeleteAsync(user, cancellationToken);
    }
}
