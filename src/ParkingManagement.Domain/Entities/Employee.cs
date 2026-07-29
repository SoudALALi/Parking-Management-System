using ParkingManagement.Domain.Common;
using ParkingManagement.Domain.Enums;

namespace ParkingManagement.Domain.Entities;

/// <summary>
/// An employee of a company. May have exactly one assigned car.
/// </summary>
public class Employee : BaseEntity
{
    public string FullName { get; set; } = string.Empty;

    public string Email { get; set; } = string.Empty;

    public string Phone { get; set; } = string.Empty;

    public Gender Gender { get; set; }

    public ShiftType ShiftType { get; set; }

    public int CompanyId { get; set; }

    /// <summary>
    /// Denormalized reference to the employee's assigned car. The authoritative
    /// relationship is <see cref="Car.EmployeeId"/>; this column is kept in sync
    /// by the application layer to satisfy quick lookups without a join.
    /// </summary>
    public int? CarId { get; set; }

    public bool IsActive { get; set; } = true;

    public Company Company { get; set; } = null!;

    /// <summary>The car assigned to this employee (inverse of Car.Employee).</summary>
    public Car? Car { get; set; }
}
