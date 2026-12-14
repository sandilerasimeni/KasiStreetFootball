namespace KasiStreetFootball.Core.Services;

public sealed class NotFoundException(string message) : Exception(message);
