using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Parking;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;

namespace ParkingManagement.API.Controllers;

/// <summary>Endpoints for parking assignments (parking / releasing cars) and history.</summary>
[ApiController]
[Route("api/parking-assignments")]
[Authorize(Roles = AppRoles.AnyRole)]
public class ParkingAssignmentsController(IParkingAssignmentService assignmentService) : ControllerBase
{
    /// <summary>Lists parking assignments (history) with pagination and filters.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ParkingAssignmentDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<ParkingAssignmentDto>>>> GetAll(
        [FromQuery] ParkingAssignmentQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await assignmentService.GetAllAsync(parameters, cancellationToken);
        return Ok(ApiResponse<PagedResult<ParkingAssignmentDto>>.Ok(result));
    }

    /// <summary>Gets a single parking assignment by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<ParkingAssignmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ParkingAssignmentDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await assignmentService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<ParkingAssignmentDto>.Ok(result));
    }

    /// <summary>
    /// Parks a car. When no spot is specified the first available spot is used.
    /// Admin or Manager.
    /// </summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse<ParkingAssignmentDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ParkingAssignmentDto>>> Assign(
        [FromBody] CreateParkingAssignmentDto dto, CancellationToken cancellationToken)
    {
        var result = await assignmentService.AssignAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<ParkingAssignmentDto>.Ok(result, "Car parked successfully."));
    }

    /// <summary>Releases an active assignment, freeing its spot. Admin or Manager.</summary>
    [HttpPost("{id:int}/release")]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse<ParkingAssignmentDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ParkingAssignmentDto>>> Release(int id, CancellationToken cancellationToken)
    {
        var result = await assignmentService.ReleaseAsync(id, cancellationToken);
        return Ok(ApiResponse<ParkingAssignmentDto>.Ok(result, "Car released successfully."));
    }

    /// <summary>Deletes a released assignment record. Admin or Manager.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken cancellationToken)
    {
        await assignmentService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Parking assignment deleted successfully."));
    }
}
