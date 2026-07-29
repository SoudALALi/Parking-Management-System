using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Reports;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;

namespace ParkingManagement.API.Controllers;

/// <summary>Reporting endpoints.</summary>
[ApiController]
[Route("api/reports")]
[Authorize(Roles = AppRoles.AnyRole)]
public class ReportsController(IReportService reportService) : ControllerBase
{
    /// <summary>Company monthly payment report for a given year.</summary>
    [HttpGet("company-monthly-payments/{companyId:int}")]
    [ProducesResponseType(typeof(ApiResponse<CompanyMonthlyPaymentReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CompanyMonthlyPaymentReportDto>>> GetCompanyMonthlyPayments(
        int companyId, [FromQuery] int? year, CancellationToken cancellationToken)
    {
        var result = await reportService.GetCompanyMonthlyPaymentReportAsync(
            companyId, year ?? DateTime.UtcNow.Year, cancellationToken);
        return Ok(ApiResponse<CompanyMonthlyPaymentReportDto>.Ok(result));
    }

    /// <summary>Current parking occupancy snapshot across all places.</summary>
    [HttpGet("parking-occupancy")]
    [ProducesResponseType(typeof(ApiResponse<ParkingOccupancyReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<ParkingOccupancyReportDto>>> GetParkingOccupancy(CancellationToken cancellationToken)
    {
        var result = await reportService.GetParkingOccupancyReportAsync(cancellationToken);
        return Ok(ApiResponse<ParkingOccupancyReportDto>.Ok(result));
    }

    /// <summary>Daily parking activity report (defaults to today).</summary>
    [HttpGet("daily-parking")]
    [ProducesResponseType(typeof(ApiResponse<DailyParkingReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<DailyParkingReportDto>>> GetDailyParking(
        [FromQuery] DateTime? date, CancellationToken cancellationToken)
    {
        var result = await reportService.GetDailyParkingReportAsync(date ?? DateTime.UtcNow.Date, cancellationToken);
        return Ok(ApiResponse<DailyParkingReportDto>.Ok(result));
    }

    /// <summary>Full parking history for one car.</summary>
    [HttpGet("car-parking-history/{carId:int}")]
    [ProducesResponseType(typeof(ApiResponse<CarParkingHistoryDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CarParkingHistoryDto>>> GetCarParkingHistory(
        int carId, CancellationToken cancellationToken)
    {
        var result = await reportService.GetCarParkingHistoryAsync(carId, cancellationToken);
        return Ok(ApiResponse<CarParkingHistoryDto>.Ok(result));
    }

    /// <summary>Parking report for an employee (through their assigned car).</summary>
    [HttpGet("employee-parking/{employeeId:int}")]
    [ProducesResponseType(typeof(ApiResponse<EmployeeParkingReportDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<EmployeeParkingReportDto>>> GetEmployeeParking(
        int employeeId, CancellationToken cancellationToken)
    {
        var result = await reportService.GetEmployeeParkingReportAsync(employeeId, cancellationToken);
        return Ok(ApiResponse<EmployeeParkingReportDto>.Ok(result));
    }

    /// <summary>Utilization report for every parking place.</summary>
    [HttpGet("parking-place-utilization")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyCollection<PlaceUtilizationReportDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<IReadOnlyCollection<PlaceUtilizationReportDto>>>> GetParkingPlaceUtilization(CancellationToken cancellationToken)
    {
        var result = await reportService.GetParkingPlaceUtilizationReportAsync(cancellationToken);
        return Ok(ApiResponse<IReadOnlyCollection<PlaceUtilizationReportDto>>.Ok(result));
    }

    /// <summary>Monthly revenue report for a given year (defaults to the current year).</summary>
    [HttpGet("monthly-revenue")]
    [ProducesResponseType(typeof(ApiResponse<MonthlyRevenueReportDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<MonthlyRevenueReportDto>>> GetMonthlyRevenue(
        [FromQuery] int? year, CancellationToken cancellationToken)
    {
        var result = await reportService.GetMonthlyRevenueReportAsync(year ?? DateTime.UtcNow.Year, cancellationToken);
        return Ok(ApiResponse<MonthlyRevenueReportDto>.Ok(result));
    }
}
