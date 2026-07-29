using ParkingManagement.Domain.Common;

namespace ParkingManagement.Domain.Entities;

/// <summary>
/// A car owned by a company and assigned to exactly one employee.
/// </summary>
public class Car : BaseEntity
{
    public string PlateNumber { get; set; } = string.Empty;

    public string Manufacturer { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public int Year { get; set; }

    public string Color { get; set; } = string.Empty;

    public int CompanyId { get; set; }

    /// <summary>The employee this car is assigned to (unique — one car per employee).</summary>
    public int EmployeeId { get; set; }

    public bool IsActive { get; set; } = true;

    public Company Company { get; set; } = null!;

    public Employee Employee { get; set; } = null!;

    public ICollection<ParkingAssignment> ParkingAssignments { get; set; } = new List<ParkingAssignment>();

    public ICollection<MonthlyPayment> MonthlyPayments { get; set; } = new List<MonthlyPayment>();
}
