using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Dashboard;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;

namespace ParkingManagement.API.Controllers;

/// <summary>Dashboard statistics endpoints.</summary>
[ApiController]
[Route("api/dashboard")]
[Authorize(Roles = AppRoles.AnyRole)]
public class DashboardController(IDashboardService dashboardService) : ControllerBase
{
    /// <summary>
    /// Returns the full dashboard summary: totals, occupancy, revenue and
    /// payment statistics in one call.
    /// </summary>
    [HttpGet("summary")]
    [ProducesResponseType(typeof(ApiResponse<DashboardSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DashboardSummaryDto>>> GetSummary(CancellationToken cancellationToken)
    {
        var result = await dashboardService.GetSummaryAsync(cancellationToken);
        return Ok(ApiResponse<DashboardSummaryDto>.Ok(result));
    }

    /// <summary>Returns the number of cars per company.</summary>
    [HttpGet("cars-per-company")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<CarsPerCompanyDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<CarsPerCompanyDto>>>> GetCarsPerCompany(CancellationToken cancellationToken)
    {
        var result = await dashboardService.GetCarsPerCompanyAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<CarsPerCompanyDto>>.Ok(result));
    }

    /// <summary>Returns the number of employees per company.</summary>
    [HttpGet("employees-per-company")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<EmployeesPerCompanyDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<EmployeesPerCompanyDto>>>> GetEmployeesPerCompany(CancellationToken cancellationToken)
    {
        var result = await dashboardService.GetEmployeesPerCompanyAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<EmployeesPerCompanyDto>>.Ok(result));
    }

    /// <summary>Returns per-place parking utilization.</summary>
    [HttpGet("parking-utilization")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<ParkingUtilizationDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<ParkingUtilizationDto>>>> GetParkingUtilization(CancellationToken cancellationToken)
    {
        var result = await dashboardService.GetParkingUtilizationAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<ParkingUtilizationDto>>.Ok(result));
    }
}
