using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Payments;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;

namespace ParkingManagement.API.Controllers;

/// <summary>Endpoints for monthly payments ($20 per car per month).</summary>
[ApiController]
[Route("api/monthly-payments")]
[Authorize(Roles = AppRoles.AnyRole)]
public class MonthlyPaymentsController(IMonthlyPaymentService paymentService) : ControllerBase
{
    /// <summary>Lists monthly payments with pagination and filters.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<MonthlyPaymentDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<MonthlyPaymentDto>>>> GetAll(
        [FromQuery] MonthlyPaymentQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await paymentService.GetAllAsync(parameters, cancellationToken);
        return Ok(ApiResponse<PagedResult<MonthlyPaymentDto>>.Ok(result));
    }

    /// <summary>Gets a single payment by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<MonthlyPaymentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<MonthlyPaymentDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await paymentService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<MonthlyPaymentDto>.Ok(result));
    }

    /// <summary>Creates a payment record for a car and month. Admin or Manager.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse<MonthlyPaymentDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<MonthlyPaymentDto>>> Create(
        [FromBody] CreateMonthlyPaymentDto dto, CancellationToken cancellationToken)
    {
        var result = await paymentService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<MonthlyPaymentDto>.Ok(result, "Payment created successfully."));
    }

    /// <summary>Generates the monthly charges for every active car. Admin or Manager.</summary>
    [HttpPost("generate")]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse<int>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<int>>> Generate(
        [FromBody] GeneratePaymentsDto dto, CancellationToken cancellationToken)
    {
        var count = await paymentService.GenerateMonthlyPaymentsAsync(dto, cancellationToken);
        return Ok(ApiResponse<int>.Ok(count, $"{count} payment(s) generated."));
    }

    /// <summary>Updates a payment's status. Admin or Manager.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse<MonthlyPaymentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<MonthlyPaymentDto>>> Update(
        int id, [FromBody] UpdateMonthlyPaymentDto dto, CancellationToken cancellationToken)
    {
        var result = await paymentService.UpdateAsync(id, dto, cancellationToken);
        return Ok(ApiResponse<MonthlyPaymentDto>.Ok(result, "Payment updated successfully."));
    }

    /// <summary>Marks a payment as paid. Admin or Manager.</summary>
    [HttpPost("{id:int}/pay")]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse<MonthlyPaymentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<MonthlyPaymentDto>>> MarkAsPaid(int id, CancellationToken cancellationToken)
    {
        var result = await paymentService.MarkAsPaidAsync(id, cancellationToken);
        return Ok(ApiResponse<MonthlyPaymentDto>.Ok(result, "Payment marked as paid."));
    }

    /// <summary>Deletes an unpaid payment record. Admin or Manager.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken cancellationToken)
    {
        await paymentService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Payment deleted successfully."));
    }
}
