using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Employees;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;

namespace ParkingManagement.API.Controllers;

/// <summary>CRUD endpoints for employees.</summary>
[ApiController]
[Route("api/employees")]
[Authorize(Roles = AppRoles.AnyRole)]
public class EmployeesController(IEmployeeService employeeService) : ControllerBase
{
    /// <summary>Lists employees with pagination, filtering, sorting and searching.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<EmployeeDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<EmployeeDto>>>> GetAll(
        [FromQuery] EmployeeQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await employeeService.GetAllAsync(parameters, cancellationToken);
        return Ok(ApiResponse<PagedResult<EmployeeDto>>.Ok(result));
    }

    /// <summary>Gets a single employee by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<EmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EmployeeDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await employeeService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<EmployeeDto>.Ok(result));
    }

    /// <summary>Creates a new employee. Admin or Manager.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse<EmployeeDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<EmployeeDto>>> Create(
        [FromBody] CreateEmployeeDto dto, CancellationToken cancellationToken)
    {
        var result = await employeeService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<EmployeeDto>.Ok(result, "Employee created successfully."));
    }

    /// <summary>Updates an existing employee. Admin or Manager.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse<EmployeeDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EmployeeDto>>> Update(
        int id, [FromBody] UpdateEmployeeDto dto, CancellationToken cancellationToken)
    {
        var result = await employeeService.UpdateAsync(id, dto, cancellationToken);
        return Ok(ApiResponse<EmployeeDto>.Ok(result, "Employee updated successfully."));
    }

    /// <summary>Deletes an employee without an assigned car. Admin or Manager.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken cancellationToken)
    {
        await employeeService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Employee deleted successfully."));
    }
}
