using Microsoft.AspNetCore.Identity;

namespace ParkingManagement.Persistence.Identity;

/// <summary>
/// Application account. CompanyUser accounts carry a CompanyId that scopes
/// every query they run to their own company's data.
/// </summary>
public class ApplicationUser : IdentityUser
{
    public string FullName { get; set; } = string.Empty;

    public int? CompanyId { get; set; }

    public bool IsActive { get; set; } = true;

    public string? RefreshToken { get; set; }

    public DateTime? RefreshTokenExpiresAt { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
}
