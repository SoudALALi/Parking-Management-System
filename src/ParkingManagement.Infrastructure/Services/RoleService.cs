using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.DTOs.Users;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;
using ParkingManagement.Persistence.Identity;

namespace ParkingManagement.Infrastructure.Services;

public class RoleService(
    RoleManager<ApplicationRole> roleManager,
    UserManager<ApplicationUser> userManager,
    ILogger<RoleService> logger) : IRoleService
{
    public async Task<IReadOnlyCollection<RoleDto>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var roles = await roleManager.Roles.AsNoTracking().OrderBy(r => r.Name).ToListAsync(cancellationToken);

        var dtos = new List<RoleDto>(roles.Count);
        foreach (var role in roles)
        {
            var users = await userManager.GetUsersInRoleAsync(role.Name!);
            dtos.Add(new RoleDto { Id = role.Id, Name = role.Name ?? string.Empty, UserCount = users.Count });
        }

        return dtos;
    }

    public async Task<RoleDto> GetByIdAsync(string id, CancellationToken cancellationToken = default)
    {
        var role = await roleManager.FindByIdAsync(id)
            ?? throw new NotFoundException("Role", id);

        var users = await userManager.GetUsersInRoleAsync(role.Name!);
        return new RoleDto { Id = role.Id, Name = role.Name ?? string.Empty, UserCount = users.Count };
    }

    public async Task<RoleDto> CreateAsync(CreateRoleDto dto, CancellationToken cancellationToken = default)
    {
        if (await roleManager.RoleExistsAsync(dto.Name))
        {
            throw new ConflictException($"Role '{dto.Name}' already exists.");
        }

        var role = new ApplicationRole(dto.Name);
        var result = await roleManager.CreateAsync(role);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException(
                $"Role creation failed: {string.Join(" ", result.Errors.Select(e => e.Description))}");
        }

        logger.LogInformation("Role {RoleName} created", dto.Name);
        return new RoleDto { Id = role.Id, Name = role.Name ?? string.Empty, UserCount = 0 };
    }

    public async Task<RoleDto> UpdateAsync(string id, UpdateRoleDto dto, CancellationToken cancellationToken = default)
    {
        var role = await roleManager.FindByIdAsync(id)
            ?? throw new NotFoundException("Role", id);

        if (AppRoles.All.Contains(role.Name))
        {
            throw new BusinessRuleException($"The built-in role '{role.Name}' cannot be renamed.");
        }

        if (await roleManager.RoleExistsAsync(dto.Name))
        {
            throw new ConflictException($"Role '{dto.Name}' already exists.");
        }

        role.Name = dto.Name;
        var result = await roleManager.UpdateAsync(role);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException(
                $"Role update failed: {string.Join(" ", result.Errors.Select(e => e.Description))}");
        }

        logger.LogInformation("Role {RoleId} renamed to {RoleName}", id, dto.Name);
        return await GetByIdAsync(id, cancellationToken);
    }

    public async Task DeleteAsync(string id, CancellationToken cancellationToken = default)
    {
        var role = await roleManager.FindByIdAsync(id)
            ?? throw new NotFoundException("Role", id);

        if (AppRoles.All.Contains(role.Name))
        {
            throw new BusinessRuleException($"The built-in role '{role.Name}' cannot be deleted.");
        }

        var users = await userManager.GetUsersInRoleAsync(role.Name!);
        if (users.Count > 0)
        {
            throw new BusinessRuleException("Cannot delete a role that is assigned to users.");
        }

        var result = await roleManager.DeleteAsync(role);
        if (!result.Succeeded)
        {
            throw new BusinessRuleException(
                $"Role deletion failed: {string.Join(" ", result.Errors.Select(e => e.Description))}");
        }

        logger.LogInformation("Role {RoleName} deleted", role.Name);
    }
}
