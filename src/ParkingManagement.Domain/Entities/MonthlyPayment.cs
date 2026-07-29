using ParkingManagement.Domain.Common;
using ParkingManagement.Domain.Enums;

namespace ParkingManagement.Domain.Entities;

/// <summary>
/// A monthly parking charge for one car of a company ($20 per car per month).
/// The (CarId, Month) pair is unique — a car is billed once per month.
/// </summary>
public class MonthlyPayment : BaseEntity
{
    public int CompanyId { get; set; }

    public int CarId { get; set; }

    /// <summary>First day of the billed month (e.g. 2026-07-01 for July 2026).</summary>
    public DateTime Month { get; set; }

    public decimal Amount { get; set; }

    public DateTime? PaymentDate { get; set; }

    public PaymentStatus Status { get; set; } = PaymentStatus.Pending;

    public Company Company { get; set; } = null!;

    public Car Car { get; set; } = null!;
}
