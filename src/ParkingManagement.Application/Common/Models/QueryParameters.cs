using ParkingManagement.Domain.Enums;

namespace ParkingManagement.Application.Common.Models;

/// <summary>
/// Base paging / sorting / searching parameters shared by all list endpoints.
/// </summary>
public class QueryParameters
{
    private const int MaxPageSize = 100;
    private int _pageSize = 10;
    private int _pageNumber = 1;

    public int PageNumber
    {
        get => _pageNumber;
        set => _pageNumber = value < 1 ? 1 : value;
    }

    public int PageSize
    {
        get => _pageSize;
        set => _pageSize = value < 1 ? 10 : Math.Min(value, MaxPageSize);
    }

    /// <summary>Property name to sort by (e.g. "Name", "CreatedAt").</summary>
    public string? SortBy { get; set; }

    /// <summary>"asc" (default) or "desc".</summary>
    public string? SortDirection { get; set; }

    /// <summary>Free-text search applied to the entity's searchable fields.</summary>
    public string? Search { get; set; }
}

public class CompanyQueryParameters : QueryParameters
{
    public bool? IsActive { get; set; }
}

public class EmployeeQueryParameters : QueryParameters
{
    public int? CompanyId { get; set; }
    public Gender? Gender { get; set; }
    public ShiftType? ShiftType { get; set; }
    public bool? IsActive { get; set; }
    public bool? HasCar { get; set; }
}

public class CarQueryParameters : QueryParameters
{
    public int? CompanyId { get; set; }
    public int? EmployeeId { get; set; }
    public bool? IsActive { get; set; }
    public int? Year { get; set; }
}

public class ParkingPlaceQueryParameters : QueryParameters
{
}

public class ParkingSpotQueryParameters : QueryParameters
{
    public int? ParkingPlaceId { get; set; }
    public bool? IsOccupied { get; set; }
}

public class ParkingAssignmentQueryParameters : QueryParameters
{
    public int? CarId { get; set; }
    public int? ParkingSpotId { get; set; }
    public int? ParkingPlaceId { get; set; }
    public ParkingStatus? Status { get; set; }
    public DateTime? FromDate { get; set; }
    public DateTime? ToDate { get; set; }
}

public class MonthlyPaymentQueryParameters : QueryParameters
{
    public int? CompanyId { get; set; }
    public int? CarId { get; set; }
    public PaymentStatus? Status { get; set; }
    public int? Year { get; set; }
    public int? Month { get; set; }
}

public class UserQueryParameters : QueryParameters
{
    public string? Role { get; set; }
    public int? CompanyId { get; set; }
    public bool? IsActive { get; set; }
}
