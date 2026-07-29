namespace ParkingManagement.Application.Common.Exceptions;

/// <summary>Thrown when a business rule is violated. Maps to HTTP 400.</summary>
public class BusinessRuleException(string message) : Exception(message);
