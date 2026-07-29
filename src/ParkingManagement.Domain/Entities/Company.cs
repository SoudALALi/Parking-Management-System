using ParkingManagement.Domain.Common;

namespace ParkingManagement.Domain.Entities;

/// <summary>
/// A company renting parking capacity. Pays a monthly fee per registered car.
/// </summary>
public class Company : BaseEntity
{
    public string Name { get; set; } = string.Empty;

    /// <summary>Monthly fee charged per car (defaults to $20).</summary>
    public decimal MonthlyFee { get; set; }

    public string ContactEmail { get; set; } = string.Empty;

    public string ContactPhone { get; set; } = string.Empty;

    public bool IsActive { get; set; } = true;

    public ICollection<Employee> Employees { get; set; } = new List<Employee>();

    public ICollection<Car> Cars { get; set; } = new List<Car>();

    public ICollection<MonthlyPayment> MonthlyPayments { get; set; } = new List<MonthlyPayment>();
}
