using ParkingManagement.Domain.Common;

namespace ParkingManagement.Domain.Entities;

/// <summary>
/// A physical parking area containing a fixed number of spots (50 by default).
/// </summary>
public class ParkingPlace : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    public int Capacity { get; set; } = 50;

    public ICollection<ParkingSpot> ParkingSpots { get; set; } = new List<ParkingSpot>();
}
