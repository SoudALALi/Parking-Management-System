using System.Security.Claims;
using Microsoft.AspNetCore.Http;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;
using ParkingManagement.Infrastructure.Authentication;

namespace ParkingManagement.Infrastructure.Services;

/// <summary>
/// Reads the authenticated caller's identity from the current HTTP context.
/// </summary>
public class CurrentUserService(IHttpContextAccessor httpContextAccessor) : ICurrentUserService
{
    private ClaimsPrincipal? Principal => httpContextAccessor.HttpContext?.User;

    public string? UserId => Principal?.FindFirstValue(ClaimTypes.NameIdentifier);

    public string? UserName => Principal?.FindFirstValue(ClaimTypes.Name);

    public IReadOnlyCollection<string> Roles =>
        Principal?.FindAll(ClaimTypes.Role).Select(c => c.Value).ToArray() ?? [];

    public int? CompanyId
    {
        get
        {
            var value = Principal?.FindFirstValue(AppClaimTypes.CompanyId);
            return int.TryParse(value, out var companyId) ? companyId : null;
        }
    }

    public bool IsAuthenticated => Principal?.Identity?.IsAuthenticated == true;

    public bool IsInRole(string role) => Principal?.IsInRole(role) == true;

    public bool IsCompanyScoped =>
        IsInRole(AppRoles.CompanyUser) && !IsInRole(AppRoles.Admin) && !IsInRole(AppRoles.Manager);
}
