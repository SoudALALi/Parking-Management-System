namespace ParkingManagement.Application.Common.Exceptions;

/// <summary>Thrown when the caller is authenticated but not allowed to access a resource. Maps to HTTP 403.</summary>
public class ForbiddenAccessException(string message = "You do not have permission to access this resource.")
    : Exception(message);
