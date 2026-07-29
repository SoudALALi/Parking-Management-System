using ParkingManagement.Domain.Enums;

namespace ParkingManagement.Application.DTOs.Payments;

public class MonthlyPaymentDto
{
    public int Id { get; set; }
    public int CompanyId { get; set; }
    public string CompanyName { get; set; } = string.Empty;
    public int CarId { get; set; }
    public string CarPlateNumber { get; set; } = string.Empty;
    public DateTime Month { get; set; }
    public decimal Amount { get; set; }
    public DateTime? PaymentDate { get; set; }
    public PaymentStatus Status { get; set; }
    public DateTime CreatedAt { get; set; }
    public DateTime? UpdatedAt { get; set; }
}

public class CreateMonthlyPaymentDto
{
    public int CarId { get; set; }
    public int Year { get; set; }
    public int Month { get; set; }
}

public class UpdateMonthlyPaymentDto
{
    public PaymentStatus Status { get; set; }
    public DateTime? PaymentDate { get; set; }
}

/// <summary>Request to generate the $20 charges for every active car for a given month.</summary>
public class GeneratePaymentsDto
{
    public int Year { get; set; }
    public int Month { get; set; }
}
