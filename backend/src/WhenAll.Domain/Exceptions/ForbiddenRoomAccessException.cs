namespace WhenAll.Domain.Exceptions;

public sealed class ForbiddenRoomAccessException(string message) : Exception(message);
