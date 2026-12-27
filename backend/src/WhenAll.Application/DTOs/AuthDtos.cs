using System.ComponentModel.DataAnnotations;
using WhenAll.Domain.Entities;

namespace WhenAll.Application.DTOs;

public sealed record RegisterRequest(
    [Required, MinLength(User.MinDisplayNameLength), MaxLength(User.MaxDisplayNameLength)]
    string DisplayName,
    [Required, EmailAddress, MaxLength(User.MaxEmailLength)]
    string Email,
    [Required, MinLength(User.MinPasswordLength), MaxLength(User.MaxPasswordLength)]
    string Password);

public sealed record LoginRequest(
    [Required, EmailAddress, MaxLength(User.MaxEmailLength)]
    string Email,
    [Required, MaxLength(User.MaxPasswordLength)]
    string Password);

public sealed record UserProfileDto(
    int Id,
    string DisplayName,
    string Email,
    DateTime CreatedAtUtc);

public sealed record AuthResponse(
    string Token,
    DateTime ExpiresAtUtc,
    UserProfileDto User);
