using ParkingManagement.Domain.Common;

namespace ParkingManagement.Domain.Entities;

/// <summary>
/// A single parking spot inside a parking place. Holds at most one car at a time.
/// </summary>
public class ParkingSpot : BaseEntity
{
    public int ParkingPlaceId { get; set; }

    /// <summary>Spot number within its parking place (1..Capacity).</summary>
    public int SpotNumber { get; set; }

    public bool IsOccupied { get; set; }

    public ParkingPlace ParkingPlace { get; set; } = null!;

    public ICollection<ParkingAssignment> ParkingAssignments { get; set; } = new List<ParkingAssignment>();
}
