using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Parking;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;

namespace ParkingManagement.API.Controllers;

/// <summary>CRUD endpoints for parking places.</summary>
[ApiController]
[Route("api/parking-places")]
[Authorize(Roles = AppRoles.AnyRole)]
public class ParkingPlacesController(IParkingPlaceService parkingPlaceService) : ControllerBase
{
    /// <summary>Lists parking places with occupancy details.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<ParkingPlaceDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<ParkingPlaceDto>>>> GetAll(
        [FromQuery] ParkingPlaceQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await parkingPlaceService.GetAllAsync(parameters, cancellationToken);
        return Ok(ApiResponse<PagedResult<ParkingPlaceDto>>.Ok(result));
    }

    /// <summary>Gets a single parking place by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<ParkingPlaceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ParkingPlaceDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await parkingPlaceService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<ParkingPlaceDto>.Ok(result));
    }

    /// <summary>Creates a parking place and auto-creates its spots. Admin only.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ApiResponse<ParkingPlaceDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<ParkingPlaceDto>>> Create(
        [FromBody] CreateParkingPlaceDto dto, CancellationToken cancellationToken)
    {
        var result = await parkingPlaceService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<ParkingPlaceDto>.Ok(result, "Parking place created successfully."));
    }

    /// <summary>Updates a parking place, adjusting spots to match capacity. Admin only.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ApiResponse<ParkingPlaceDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<ParkingPlaceDto>>> Update(
        int id, [FromBody] UpdateParkingPlaceDto dto, CancellationToken cancellationToken)
    {
        var result = await parkingPlaceService.UpdateAsync(id, dto, cancellationToken);
        return Ok(ApiResponse<ParkingPlaceDto>.Ok(result, "Parking place updated successfully."));
    }

    /// <summary>Deletes a parking place without parking history. Admin only.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken cancellationToken)
    {
        await parkingPlaceService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Parking place deleted successfully."));
    }
}
