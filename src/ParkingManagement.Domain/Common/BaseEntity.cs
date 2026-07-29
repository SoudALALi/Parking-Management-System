namespace ParkingManagement.Domain.Common;

/// <summary>
/// Base class for all domain entities providing identity and audit timestamps.
/// </summary>
public abstract class BaseEntity
{
    public int Id { get; set; }

    public DateTime CreatedAt { get; set; }

    public DateTime? UpdatedAt { get; set; }
}
