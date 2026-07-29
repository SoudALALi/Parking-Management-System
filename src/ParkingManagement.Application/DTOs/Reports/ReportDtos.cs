using ParkingManagement.Domain.Enums;

namespace ParkingManagement.Application.DTOs.Reports;

public class CompanyMonthlyPaymentReportDto
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int Year { get; set; }
    public decimal TotalBilled { get; set; }
    public decimal TotalPaid { get; set; }
    public decimal TotalPending { get; set; }
    public decimal TotalOverdue { get; set; }
    public IReadOnlyCollection<MonthlyPaymentSummaryDto> Months { get; set; } = [];
}

public class MonthlyPaymentSummaryDto
{
    public int Year { get; set; }
    public int Month { get; set; }
    public int PaymentCount { get; set; }
    public decimal TotalAmount { get; set; }
    public decimal PaidAmount { get; set; }
    public decimal PendingAmount { get; set; }
    public decimal OverdueAmount { get; set; }
}

public class ParkingOccupancyReportDto
{
    public DateTime GeneratedAt { get; set; }
    public int TotalSpots { get; set; }
    public int OccupiedSpots { get; set; }
    public int AvailableSpots { get; set; }
    public double OccupancyPercentage { get; set; }
    public IReadOnlyCollection<PlaceOccupancyDto> Places { get; set; } = [];
}

public class PlaceOccupancyDto
{
    public int ParkingPlaceId { get; set; }
    public string ParkingPlaceName { get; set; } = string.Empty;
    public int TotalSpots { get; set; }
    public int OccupiedSpots { get; set; }
    public int AvailableSpots { get; set; }
    public double OccupancyPercentage { get; set; }
}

public class DailyParkingReportDto
{
    public DateTime Date { get; set; }
    public int CarsParked { get; set; }
    public int CarsReleased { get; set; }
    public int StillParked { get; set; }
    public IReadOnlyCollection<DailyParkingEntryDto> Entries { get; set; } = [];
}

public class DailyParkingEntryDto
{
    public int AssignmentId { get; set; }
    public string CarPlateNumber { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string ParkingPlaceName { get; set; } = string.Empty;
    public int SpotNumber { get; set; }
    public DateTime AssignedDate { get; set; }
    public DateTime? ReleasedDate { get; set; }
    public ParkingStatus Status { get; set; }
}

public class CarParkingHistoryDto
{
    public int CarId { get; set; }
    public string PlateNumber { get; set; } = string.Empty;
    public string EmployeeName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public int TotalAssignments { get; set; }
    public IReadOnlyCollection<ParkingHistoryEntryDto> History { get; set; } = [];
}

public class ParkingHistoryEntryDto
{
    public int AssignmentId { get; set; }
    public string ParkingPlaceName { get; set; } = string.Empty;
    public int SpotNumber { get; set; }
    public DateTime AssignedDate { get; set; }
    public DateTime? ReleasedDate { get; set; }
    public ParkingStatus Status { get; set; }
    public double? DurationHours { get; set; }
}

public class EmployeeParkingReportDto
{
    public int EmployeeId { get; set; }
    public string EmployeeName { get; set; } = string.Empty;
    public string CompanyName { get; set; } = string.Empty;
    public string? CarPlateNumber { get; set; }
    public int TotalAssignments { get; set; }
    public IReadOnlyCollection<ParkingHistoryEntryDto> History { get; set; } = [];
}

public class PlaceUtilizationReportDto
{
    public int ParkingPlaceId { get; set; }
    public string ParkingPlaceName { get; set; } = string.Empty;
    public int Capacity { get; set; }
    public int TotalSpots { get; set; }
    public int OccupiedSpots { get; set; }
    public int AvailableSpots { get; set; }
    public double CurrentUtilizationPercentage { get; set; }
    public int TotalAssignmentsAllTime { get; set; }
    public int ActiveAssignments { get; set; }
}

public class MonthlyRevenueReportDto
{
    public int Year { get; set; }
    public decimal TotalBilled { get; set; }
    public decimal TotalCollected { get; set; }
    public decimal TotalOutstanding { get; set; }
    public IReadOnlyCollection<MonthlyPaymentSummaryDto> Months { get; set; } = [];
}
