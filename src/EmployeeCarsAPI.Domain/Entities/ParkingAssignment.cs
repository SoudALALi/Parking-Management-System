using EmployeeCarsAPI.Domain.Common;
using EmployeeCarsAPI.Domain.Enums;

namespace EmployeeCarsAPI.Domain.Entities;

/// <summary>
/// A record of a car occupying a parking spot. Forms the complete parking history:
/// an assignment is Active while the car is parked and Released once it leaves.
/// </summary>
public class ParkingAssignment : BaseEntity
{
    public int CarId { get; set; }

    public int ParkingSpotId { get; set; }

    public DateTime AssignedDate { get; set; }

    public DateTime? ReleasedDate { get; set; }

    public ParkingStatus Status { get; set; } = ParkingStatus.Active;

    public Car Car { get; set; } = null!;

    public ParkingSpot ParkingSpot { get; set; } = null!;
}
