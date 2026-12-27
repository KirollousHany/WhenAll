namespace WhenAll.Domain.Exceptions;

public sealed class InvalidEditKeyException(string message) : Exception(message);
