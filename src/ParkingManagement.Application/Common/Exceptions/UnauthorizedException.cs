namespace ParkingManagement.Application.Common.Exceptions;

/// <summary>Thrown when authentication fails (bad credentials / invalid token). Maps to HTTP 401.</summary>
public class UnauthorizedException(string message = "Authentication failed.") : Exception(message);
