using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Companies;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Constants;

namespace ParkingManagement.API.Controllers;

/// <summary>CRUD endpoints for companies.</summary>
[ApiController]
[Route("api/companies")]
[Authorize(Roles = AppRoles.AnyRole)]
public class CompaniesController(ICompanyService companyService) : ControllerBase
{
    /// <summary>Lists companies with pagination, filtering, sorting and searching.</summary>
    [HttpGet]
    [ProducesResponseType(typeof(ApiResponse<PagedResult<CompanyDto>>), StatusCodes.Status200OK)]
    public async Task<ActionResult<ApiResponse<PagedResult<CompanyDto>>>> GetAll(
        [FromQuery] CompanyQueryParameters parameters, CancellationToken cancellationToken)
    {
        var result = await companyService.GetAllAsync(parameters, cancellationToken);
        return Ok(ApiResponse<PagedResult<CompanyDto>>.Ok(result));
    }

    /// <summary>Gets a single company by id.</summary>
    [HttpGet("{id:int}")]
    [ProducesResponseType(typeof(ApiResponse<CompanyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CompanyDto>>> GetById(int id, CancellationToken cancellationToken)
    {
        var result = await companyService.GetByIdAsync(id, cancellationToken);
        return Ok(ApiResponse<CompanyDto>.Ok(result));
    }

    /// <summary>Creates a new company. Admin only.</summary>
    [HttpPost]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ApiResponse<CompanyDto>), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status409Conflict)]
    public async Task<ActionResult<ApiResponse<CompanyDto>>> Create(
        [FromBody] CreateCompanyDto dto, CancellationToken cancellationToken)
    {
        var result = await companyService.CreateAsync(dto, cancellationToken);
        return CreatedAtAction(nameof(GetById), new { id = result.Id },
            ApiResponse<CompanyDto>.Ok(result, "Company created successfully."));
    }

    /// <summary>Updates an existing company. Admin only.</summary>
    [HttpPut("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ApiResponse<CompanyDto>), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse<CompanyDto>>> Update(
        int id, [FromBody] UpdateCompanyDto dto, CancellationToken cancellationToken)
    {
        var result = await companyService.UpdateAsync(id, dto, cancellationToken);
        return Ok(ApiResponse<CompanyDto>.Ok(result, "Company updated successfully."));
    }

    /// <summary>Deletes a company without employees or cars. Admin only.</summary>
    [HttpDelete("{id:int}")]
    [Authorize(Roles = AppRoles.Admin)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status200OK)]
    [ProducesResponseType(typeof(ApiResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ApiResponse>> Delete(int id, CancellationToken cancellationToken)
    {
        await companyService.DeleteAsync(id, cancellationToken);
        return Ok(ApiResponse.Ok("Company deleted successfully."));
    }
}
