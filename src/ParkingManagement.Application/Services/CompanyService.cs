using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.Extensions.Logging;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.Common.Extensions;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Companies;
using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Application.Services;

public class CompanyService(
    IUnitOfWork unitOfWork,
    IMapper mapper,
    ICurrentUserService currentUser,
    ILogger<CompanyService> logger) : ICompanyService
{
    public async Task<PagedResult<CompanyDto>> GetAllAsync(CompanyQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = unitOfWork.Companies.Query();

        if (currentUser.IsCompanyScoped)
        {
            query = query.Where(c => c.Id == currentUser.CompanyId);
        }

        if (parameters.IsActive.HasValue)
        {
            query = query.Where(c => c.IsActive == parameters.IsActive.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var term = parameters.Search.Trim();
            query = query.Where(c =>
                c.Name.Contains(term) ||
                c.ContactEmail.Contains(term) ||
                c.ContactPhone.Contains(term));
        }

        return await query
            .ApplySorting(parameters.SortBy, parameters.SortDirection, c => c.Name)
            .ProjectTo<CompanyDto>(mapper.ConfigurationProvider)
            .ToPagedResultAsync(parameters.PageNumber, parameters.PageSize, cancellationToken);
    }

    public async Task<CompanyDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        EnsureCompanyAccess(id);

        var company = await unitOfWork.Companies.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), id);

        var dto = mapper.Map<CompanyDto>(company);
        dto.EmployeeCount = await unitOfWork.Employees.CountAsync(e => e.CompanyId == id, cancellationToken);
        dto.CarCount = await unitOfWork.Cars.CountAsync(c => c.CompanyId == id, cancellationToken);
        return dto;
    }

    public async Task<CompanyDto> CreateAsync(CreateCompanyDto dto, CancellationToken cancellationToken = default)
    {
        if (await unitOfWork.Companies.NameExistsAsync(dto.Name, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"A company named '{dto.Name}' already exists.");
        }

        var company = mapper.Map<Company>(dto);
        company.IsActive = true;

        await unitOfWork.Companies.AddAsync(company, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Company {CompanyName} created with id {CompanyId}", company.Name, company.Id);
        return mapper.Map<CompanyDto>(company);
    }

    public async Task<CompanyDto> UpdateAsync(int id, UpdateCompanyDto dto, CancellationToken cancellationToken = default)
    {
        var company = await unitOfWork.Companies.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), id);

        if (await unitOfWork.Companies.NameExistsAsync(dto.Name, id, cancellationToken))
        {
            throw new ConflictException($"A company named '{dto.Name}' already exists.");
        }

        mapper.Map(dto, company);
        unitOfWork.Companies.Update(company);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Company {CompanyId} updated", id);
        return mapper.Map<CompanyDto>(company);
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var company = await unitOfWork.Companies.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), id);

        var hasEmployees = await unitOfWork.Employees.AnyAsync(e => e.CompanyId == id, cancellationToken);
        var hasCars = await unitOfWork.Cars.AnyAsync(c => c.CompanyId == id, cancellationToken);
        if (hasEmployees || hasCars)
        {
            throw new BusinessRuleException(
                "Cannot delete a company that still has employees or cars. Deactivate it instead.");
        }

        unitOfWork.Companies.Remove(company);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Company {CompanyId} deleted", id);
    }

    private void EnsureCompanyAccess(int companyId)
    {
        if (currentUser.IsCompanyScoped && currentUser.CompanyId != companyId)
        {
            throw new ForbiddenAccessException("You can only access data belonging to your own company.");
        }
    }
}
