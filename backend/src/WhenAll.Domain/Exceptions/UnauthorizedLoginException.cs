namespace WhenAll.Domain.Exceptions;

public sealed class UnauthorizedLoginException(string message) : Exception(message);
