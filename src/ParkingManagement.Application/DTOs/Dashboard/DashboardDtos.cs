namespace ParkingManagement.Application.DTOs.Dashboard;

public class DashboardSummaryDto
{
    public int TotalCompanies { get; set; }
    public int TotalEmployees { get; set; }
    public int TotalCars { get; set; }
    public int TotalParkingPlaces { get; set; }
    public int TotalParkingSpots { get; set; }
    public int AvailableParkingSpots { get; set; }
    public int OccupiedParkingSpots { get; set; }
    public double OccupancyPercentage { get; set; }
    public decimal MonthlyRevenue { get; set; }
    public int PendingPayments { get; set; }
    public decimal PendingPaymentsAmount { get; set; }
    public int PaidPayments { get; set; }
    public decimal PaidPaymentsAmount { get; set; }
}

public class CarsPerCompanyDto
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int CarCount { get; set; }
}

public class EmployeesPerCompanyDto
{
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int EmployeeCount { get; set; }
}

public class ParkingUtilizationDto
{
    public int ParkingPlaceId { get; set; }
    public string ParkingPlaceName { get; set; } = string.Empty;
    public int TotalSpots { get; set; }
    public int OccupiedSpots { get; set; }
    public int AvailableSpots { get; set; }
    public double UtilizationPercentage { get; set; }
}
