using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Users;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;

namespace ParkingManagement.API.Controllers;

/// <summary>Role management endpoints. Admin only.</summary>
[ApiController]
[Route("api/roles")]
[Authorize(Roles = AppRoles.Admin)]
public class RolesController(IRoleService roleService) : ControllerBase
{
    /// <summary>Lists all roles with their user counts.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<RoleDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<RoleDto>>>> GetAll(CancellationToken cancellationToken)
    {
        var result = await roleService.GetAllAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<RoleDto>>.Ok(result));
    }

    /// <summary>Gets a single role by id.</summary>
    [HttpGet("{id}")]
    [ProducesResponseType(typeof(ApiResponse<RoleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<RoleDto>>> GetById(string id, CancellationToken cancellationToken)
    {
        var result = await roleService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<RoleDto>.Ok(result));
    }

    /// <summary>Creates a new role.</summary>
    [HttpPost]
    [ProducesResponseType(typeof(ApiResponse<RoleDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<RoleDto>>> Create(
        [FromBody] CreateRoleDto dto, CancellationToken cancellationToken)
    {
        var result = await roleService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<RoleDto>.Ok(result, "Role created successfully."));
    }

    /// <summary>Renames a custom role (built-in roles are protected).</summary>
    [HttpPut("{id}")]
    [ProducesResponseType(typeof(ApiResponse<RoleDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<RoleDto>>> Update(
        string id, [FromBody] UpdateRoleDto dto, CancellationToken cancellationToken)
    {
        var result = await roleService.UpdateAsync(id, dto, cancellationToken);
        return Ok(ApiResponse<RoleDto>.Ok(result, "Role updated successfully."));
    }

    /// <summary>Deletes an unused custom role.</summary>
    [HttpDelete("{id}")]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> Delete(string id, CancellationToken cancellationToken)
    {
        await roleService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Role deleted successfully."));
    }
}
