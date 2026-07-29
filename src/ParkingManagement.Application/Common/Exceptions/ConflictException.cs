namespace ParkingManagement.Application.Common.Exceptions;

/// <summary>Thrown when an operation conflicts with existing state (e.g. duplicates). Maps to HTTP 409.</summary>
public class ConflictException(string message) : Exception(message);
