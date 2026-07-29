using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Users;
using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;
using ParkingManagement.Persistence.Identity;

namespace ParkingManagement.Infrastructure.Services;

public class UserService(
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager,
    IUnitOfWork unitOfWork,
    ILogger<UserService> logger) : IUserService
{
    public async Task<PagedResult<UserDto>> GetAllAsync(UserQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = userManager.Users.AsNoTracking();

        if (parameters.CompanyId.HasValue)
        {
            query = query.Where(u => u.CompanyId == parameters.CompanyId.Value);
        }

        if (parameters.IsActive.HasValue)
        {
            query = query.Where(u => u.IsActive == parameters.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var term = parameters.Search.Trim();
            query = query.Where(u =>
                u.UserName!.Contains(term) ||
                u.Email!.Contains(term) ||
                u.FullName.Contains(term));
        }

        var descending = string.Equals(parameters.SortDirection, "desc", StringComparison.OrdinalIgnoreCase);
        query = parameters.SortBy?.ToLowerInvariant() switch
        {
            "email" => descending ? query.OrderByDescending(u => u.Email) : query.OrderBy(u => u.Email),
            "fullname" => descending ? query.OrderByDescending(u => u.FullName) : query.OrderBy(u => u.FullName),
            "createdat" => descending ? query.OrderByDescending(u => u.CreatedAt) : query.OrderBy(u => u.CreatedAt),
            _ => descending ? query.OrderByDescending(u => u.UserName) : query.OrderBy(u => u.UserName)
        };

        var totalCount = await query.CountAsync(cancellationToken);
        var users = await query
            .Skip((parameters.PageNumber - 1) * parameters.PageSize)
            .Take(parameters.PageSize)
            .ToListAsync(cancellationToken);

        var dtos = new List<UserDto>(users.Count);
        foreach (var user in users)
        {
            var roles = (await userManager.GetRolesAsync(user)).ToArray();
            if (!string.IsNullOrWhiteSpace(parameters.Role) && !roles.Contains(parameters.Role))
            {
                continue;
            }

            dtos.Add(MapUser(user, roles));
        }

        return new PagedResult<UserDto>
        {
            Items = dtos,
            PageNumber = parameters.PageNumber,
            PageSize = parameters.PageSize,
            TotalCount = totalCount
        };
    }

    public async Task<UserDto> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(id)
            ?? throw new NotFoundException("User", id);

        var roles = (await userManager.GetRolesAsync(user)).ToArray();
        return MapUser(user, roles);
    }

    public async Task<UserDto> CreateAsync(CreateUserDto dto, CancellationToken cancellationToken = default)
    {
        if (await userManager.FindByNameAsync(dto.UserName) is not null)
        {
            throw new ConflictException($"User name '{dto.UserName}' is already taken.");
        }

        if (await userManager.FindByEmailAsync(dto.Email) is not null)
        {
            throw new ConflictException($"Email '{dto.Email}' is already registered.");
        }

        foreach (var role in dto.Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                throw new BusinessRuleException($"Role '{role}' does not exist.");
            }
        }

        if (dto.CompanyId.HasValue &&
            !await unitOfWork.Companies.AnyAsync(c => c.Id == dto.CompanyId.Value, cancellationToken))
        {
            throw new NotFoundException("Company", dto.CompanyId.Value);
        }

        var user = new ApplicationUser
        {
            UserName = dto.UserName,
            Email = dto.Email,
            EmailConfirmed = true,
            FullName = dto.FullName,
            CompanyId = dto.CompanyId,
            IsActive = true
        };

        var result = await userManager.CreateAsync(user, dto.Password);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException(
                $"User creation failed: {string.Join(" ", result.Errors.Select(e => e.Description))}");
        }

        if (dto.Roles.Count > 0)
        {
            await userManager.AddToRolesAsync(user, dto.Roles);
        }

        logger.LogInformation("User {UserName} created", user.UserName);
        return await GetByIdAsync(user.Id, cancellationToken);
    }

    public async Task<UserDto> UpdateAsync(string id, UpdateUserDto dto, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(id)
            ?? throw new NotFoundException("User", id);

        foreach (var role in dto.Roles)
        {
            if (!await roleManager.RoleExistsAsync(role))
            {
                throw new BusinessRuleException($"Role '{role}' does not exist.");
            }
        }

        if (dto.CompanyId.HasValue &&
            !await unitOfWork.Companies.AnyAsync(c => c.Id == dto.CompanyId.Value, cancellationToken))
        {
            throw new NotFoundException("Company", dto.CompanyId.Value);
        }

        user.Email = dto.Email;
        user.FullName = dto.FullName;
        user.CompanyId = dto.CompanyId;
        user.IsActive = dto.IsActive;

        var updateResult = await userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
        {
            throw new BusinessRuleException(
                $"User update failed: {string.Join(" ", updateResult.Errors.Select(e => e.Description))}");
        }

        if (dto.Roles.Count > 0)
        {
            var currentRoles = await userManager.GetRolesAsync(user);
            await userManager.RemoveFromRolesAsync(user, currentRoles);
            await userManager.AddToRolesAsync(user, dto.Roles);
        }

        logger.LogInformation("User {UserName} updated", user.UserName);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var user = await userManager.FindByIdAsync(id)
            ?? throw new NotFoundException("User", id);

        if (await userManager.IsInRoleAsync(user, AppRoles.Admin))
        {
            var admins = await userManager.GetUsersInRoleAsync(AppRoles.Admin);
            if (admins.Count <= 1)
            {
                throw new BusinessRuleException("Cannot delete the last Admin account.");
            }
        }

        var result = await userManager.DeleteAsync(user);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException(
                $"User deletion failed: {string.Join(" ", result.Errors.Select(e => e.Description))}");
        }

        logger.LogInformation("User {UserName} deleted", user.UserName);
    }

    private static UserDto MapUser(ApplicationUser user, string[] roles) => new()
    {
        Id = user.Id,
        UserName = user.UserName ?? string.Empty,
        Email = user.Email ?? string.Empty,
        FullName = user.FullName,
        CompanyId = user.CompanyId,
        IsActive = user.IsActive,
        Roles = roles,
        CreatedAt = user.CreatedAt
    };
}
