namespace KasiStreetFootball.Core.Services;

public sealed class ConflictException(string message) : Exception(message);
