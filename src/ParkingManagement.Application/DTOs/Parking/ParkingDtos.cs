using ParkingManagement.Domain.Enums;

namespace ParkingManagement.Application.DTOs.Parking;

public class ParkingPlaceDto
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int TotalSpots { get; set; }
    public int OccupiedSpots { get; set; }
    public int AvailableSpots { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateParkingPlaceDto
{
    public string Name { get; set; } = string.Empty;
    public int Capacity { get; set; } = 50;
}

public class UpdateParkingPlaceDto
{
    public string Name { get; set; } = string.Empty;
    public int Capacity { get; set; }
}

public class ParkingSpotDto
{
    public int Id { get; set; }
    public int ParkingPlaceId { get; set; }
    public string ParkingPlaceName { get; set; } = string.Empty;
    public int SpotNumber { get; set; }
    public bool IsOccupied { get; set; }
    public string? OccupiedByPlateNumber { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateParkingSpotDto
{
    public int ParkingPlaceId { get; set; }
    public int SpotNumber { get; set; }
}

public class UpdateParkingSpotDto
{
    public int SpotNumber { get; set; }
}

public class ParkingAssignmentDto
{
    public int Id { get; set; }
    public int CarId { get; set; }
    public string CarPlateNumber { get; set; } = string.Empty;
    public int ParkingSpotId { get; set; }
    public int SpotNumber { get; set; }
    public string ParkingPlaceName { get; set; } = string.Empty;
    public DateTime AssignedDate { get; set; }
    public DateTime? ReleasedDate { get; set; }
    public ParkingStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
}

public class CreateParkingAssignmentDto
{
    public int CarId { get; set; }

    /// <summary>Optional. When omitted the first available spot is assigned automatically.</summary>
    public int? ParkingSpotId { get; set; }
}
