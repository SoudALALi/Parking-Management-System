using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Cars;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;

namespace ParkingManagement.API.Controllers;

/// <summary>CRUD endpoints for cars.</summary>
[ApiController]
[Route("api/cars")]
[Authorize(Roles = AppRoles.AnyRole)]
public class CarsController(ICarService carService) : ControllerBase
{
    /// <summary>Lists cars with pagination, filtering, sorting and searching.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CarDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<CarDto>>>> GetAll(
        [FromQuery] CarQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await carService.GetAllAsync(parameters, cancellationToken);
        return Ok(ApiResponse<PagedResult<CarDto>>.Ok(result));
    }

    /// <summary>Gets a single car by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<CarDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CarDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await carService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<CarDto>.Ok(result));
    }

    /// <summary>Creates a new car and assigns it to an employee. Admin or Manager.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse<CarDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<CarDto>>> Create(
        [FromBody] CreateCarDto dto, CancellationToken cancellationToken)
    {
        var result = await carService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<CarDto>.Ok(result, "Car created successfully."));
    }

    /// <summary>Updates an existing car. Admin or Manager.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse<CarDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CarDto>>> Update(
        int id, [FromBody] UpdateCarDto dto, CancellationToken cancellationToken)
    {
        var result = await carService.UpdateAsync(id, dto, cancellationToken);
        return Ok(ApiResponse<CarDto>.Ok(result, "Car updated successfully."));
    }

    /// <summary>Deletes a car without parking or payment history. Admin or Manager.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.AdminOrManager)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken cancellationToken)
    {
        await carService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Car deleted successfully."));
    }
}
