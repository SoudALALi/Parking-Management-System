namespace ParkingManagement.Application.Interfaces.Services;

/// <summary>
/// Ambient information about the authenticated caller, used for auditing and
/// company-level data scoping.
/// </summary>
public interface ICurrentUserService
{
    string? UserId { get; }

    string? UserName { get; }

    IReadOnlyCollection<string> Roles { get; }

    /// <summary>Company the caller belongs to. Only set for CompanyUser accounts.</summary>
    int? CompanyId { get; }

    bool IsAuthenticated { get; }

    bool IsInRole(string role);

    /// <summary>True when the caller is a CompanyUser restricted to their own company's data.</summary>
    bool IsCompanyScoped { get; }
}
