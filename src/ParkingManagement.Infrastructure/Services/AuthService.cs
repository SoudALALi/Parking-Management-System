using System.Security.Claims;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.DTOs.Auth;
using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;
using ParkingManagement.Infrastructure.Authentication;
using ParkingManagement.Persistence.Identity;

namespace ParkingManagement.Infrastructure.Services;

public class AuthService(
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager,
    ITokenService tokenService,
    IUnitOfWork unitOfWork,
    ICurrentUserService currentUser,
    IOptions<JwtSettings> jwtOptions,
    ILogger<AuthService> logger) : IAuthService
{
    private readonly JwtSettings _jwtSettings = jwtOptions.Value;

    public async Task<AuthResponseDto> RegisterAsync(RegisterRequestDto request, CancellationToken cancellationToken = default)
    {
        if (!await roleManager.RoleExistsAsync(request.Role))
        {
            throw new BusinessRuleException($"Role '{request.Role}' does not exist.");
        }

        // Only administrators may create privileged (Admin / Manager) accounts.
        if (request.Role != AppRoles.CompanyUser && !currentUser.IsInRole(AppRoles.Admin))
        {
            throw new ForbiddenAccessException("Only administrators can register Admin or Manager accounts.");
        }

        if (request.Role == AppRoles.CompanyUser)
        {
            if (!request.CompanyId.HasValue)
            {
                throw new BusinessRuleException("CompanyUser accounts must be linked to a company.");
            }

            var companyExists = await unitOfWork.Companies.AnyAsync(
                c => c.Id == request.CompanyId.Value, cancellationToken);
            if (!companyExists)
            {
                throw new NotFoundException("Company", request.CompanyId.Value);
            }
        }

        if (await userManager.FindByNameAsync(request.UserName) is not null)
        {
            throw new ConflictException($"User name '{request.UserName}' is already taken.");
        }

        if (await userManager.FindByEmailAsync(request.Email) is not null)
        {
            throw new ConflictException($"Email '{request.Email}' is already registered.");
        }

        var user = new ApplicationUser
        {
            UserName = request.UserName,
            Email = request.Email,
            EmailConfirmed = true,
            FullName = request.FullName,
            CompanyId = request.Role == AppRoles.CompanyUser ? request.CompanyId : null,
            IsActive = true
        };

        var createResult = await userManager.CreateAsync(user, request.Password);
        if (!createResult.Succeeded)
        {
            throw new BusinessRuleException(
                $"Registration failed: {string.Join(" ", createResult.Errors.Select(e => e.Description))}");
        }

        await userManager.AddToRoleAsync(user, request.Role);

        logger.LogInformation("User {UserName} registered with role {Role}", user.UserName, request.Role);
        return await BuildAuthResponseAsync(user);
    }

    public async Task<AuthResponseDto> LoginAsync(LoginRequestDto request, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByNameAsync(request.UserName)
                   ?? await userManager.FindByEmailAsync(request.UserName);

        if (user is null || !await userManager.CheckPasswordAsync(user, request.Password))
        {
            logger.LogWarning("Failed login attempt for {UserName}", request.UserName);
            throw new UnauthorizedException("Invalid user name or password.");
        }

        if (!user.IsActive)
        {
            logger.LogWarning("Login attempt for deactivated account {UserName}", request.UserName);
            throw new UnauthorizedException("This account has been deactivated.");
        }

        logger.LogInformation("User {UserName} logged in", user.UserName);
        return await BuildAuthResponseAsync(user);
    }

    public async Task<AuthResponseDto> RefreshTokenAsync(RefreshTokenRequestDto request, CancellationToken cancellationToken = default)
    {
        var principal = tokenService.GetPrincipalFromExpiredToken(request.AccessToken);
        var userId = principal.FindFirstValue(ClaimTypes.NameIdentifier)
            ?? throw new UnauthorizedException("Invalid access token.");

        var user = await userManager.FindByIdAsync(userId)
            ?? throw new UnauthorizedException("Invalid access token.");

        if (!user.IsActive)
        {
            throw new UnauthorizedException("This account has been deactivated.");
        }

        if (user.RefreshToken != request.RefreshToken ||
            user.RefreshTokenExpiresAt is null ||
            user.RefreshTokenExpiresAt < DateTime.UtcNow)
        {
            logger.LogWarning("Invalid refresh token used for user {UserName}", user.UserName);
            throw new UnauthorizedException("Invalid or expired refresh token.");
        }

        logger.LogInformation("Access token refreshed for user {UserName}", user.UserName);
        return await BuildAuthResponseAsync(user);
    }

    private async Task<AuthResponseDto> BuildAuthResponseAsync(ApplicationUser user)
    {
        var roles = await userManager.GetRolesAsync(user);
        var (accessToken, expiresAt) = tokenService.CreateAccessToken(user, roles);

        // Rotate the refresh token on every issue.
        user.RefreshToken = tokenService.CreateRefreshToken();
        user.RefreshTokenExpiresAt = DateTime.UtcNow.AddDays(_jwtSettings.RefreshTokenExpirationDays);
        await userManager.UpdateAsync(user);

        return new AuthResponseDto
        {
            AccessToken = accessToken,
            RefreshToken = user.RefreshToken,
            AccessTokenExpiresAt = expiresAt,
            UserId = user.Id,
            UserName = user.UserName ?? string.Empty,
            Email = user.Email ?? string.Empty,
            FullName = user.FullName,
            Roles = roles.ToArray(),
            CompanyId = user.CompanyId
        };
    }
}
