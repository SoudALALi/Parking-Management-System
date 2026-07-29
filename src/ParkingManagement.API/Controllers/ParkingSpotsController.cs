using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Parking;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;

namespace ParkingManagement.API.Controllers;

/// <summary>CRUD endpoints for parking spots.</summary>
[ApiController]
[Route("api/parking-spots")]
[Authorize(Roles = AppRoles.AnyRole)]
public class ParkingSpotsController(IParkingSpotService parkingSpotService) : ControllerBase
{
    /// <summary>Lists parking spots with pagination and filters (place, occupancy).</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ParkingSpotDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<ParkingSpotDto>>>> GetAll(
        [FromQuery] ParkingSpotQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await parkingSpotService.GetAllAsync(parameters, cancellationToken);
        return Ok(ApiResponse<PagedResult<ParkingSpotDto>>.Ok(result));
    }

    /// <summary>Gets a single parking spot by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<ParkingSpotDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ParkingSpotDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await parkingSpotService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<ParkingSpotDto>.Ok(result));
    }

    /// <summary>Creates a parking spot within a place's capacity. Admin only.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ApiResponse<ParkingSpotDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ParkingSpotDto>>> Create(
        [FromBody] CreateParkingSpotDto dto, CancellationToken cancellationToken)
    {
        var result = await parkingSpotService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<ParkingSpotDto>.Ok(result, "Parking spot created successfully."));
    }

    /// <summary>Updates a parking spot's number. Admin only.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ApiResponse<ParkingSpotDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ParkingSpotDto>>> Update(
        int id, [FromBody] UpdateParkingSpotDto dto, CancellationToken cancellationToken)
    {
        var result = await parkingSpotService.UpdateAsync(id, dto, cancellationToken);
        return Ok(ApiResponse<ParkingSpotDto>.Ok(result, "Parking spot updated successfully."));
    }

    /// <summary>Deletes a free parking spot without history. Admin only.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken cancellationToken)
    {
        await parkingSpotService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Parking spot deleted successfully."));
    }
}
