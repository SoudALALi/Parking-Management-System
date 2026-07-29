using System.Security.Claims;
using ParkingManagement.Persistence.Identity;

namespace ParkingManagement.Infrastructure.Authentication;

public interface ITokenService
{
    (string Token, DateTime ExpiresAt) CreateAccessToken(ApplicationUser user, IEnumerable<string> roles);

    string CreateRefreshToken();

    /// <summary>
    /// Extracts the principal from an expired access token, validating everything
    /// except its lifetime. Used by the refresh-token flow.
    /// </summary>
    ClaimsPrincipal GetPrincipalFromExpiredToken(string accessToken);
}
