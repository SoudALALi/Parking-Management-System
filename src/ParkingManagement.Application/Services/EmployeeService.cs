using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.Extensions.Logging;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.Common.Extensions;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Employees;
using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Application.Services;

public class EmployeeService(
    IUnitOfWork unitOfWork,
    IMapper mapper,
    ICurrentUserService currentUser,
    ILogger<EmployeeService> logger) : IEmployeeService
{
    public async Task<PagedResult<EmployeeDto>> GetAllAsync(EmployeeQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = unitOfWork.Employees.Query();

        if (currentUser.IsCompanyScoped)
        {
            query = query.Where(e => e.CompanyId == currentUser.CompanyId);
        }
        else if (parameters.CompanyId.HasValue)
        {
            query = query.Where(e => e.CompanyId == parameters.CompanyId.Value);
        }

        if (parameters.Gender.HasValue)
        {
            query = query.Where(e => e.Gender == parameters.Gender.Value);
        }

        if (parameters.ShiftType.HasValue)
        {
            query = query.Where(e => e.ShiftType == parameters.ShiftType.Value);
        }

        if (parameters.IsActive.HasValue)
        {
            query = query.Where(e => e.IsActive == parameters.IsActive.Value);
        }

        if (parameters.HasCar.HasValue)
        {
            query = parameters.HasCar.Value
                ? query.Where(e => e.CarId != null)
                : query.Where(e => e.CarId == null);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var term = parameters.Search.Trim();
            query = query.Where(e =>
                e.FullName.Contains(term) ||
                e.Email.Contains(term) ||
                e.Phone.Contains(term));
        }

        return await query
            .ApplySorting(parameters.SortBy, parameters.SortDirection, e => e.FullName)
            .ProjectTo<EmployeeDto>(mapper.ConfigurationProvider)
            .ToPagedResultAsync(parameters.PageNumber, parameters.PageSize, cancellationToken);
    }

    public async Task<EmployeeDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var employee = await FindEmployeeAsync(id, cancellationToken);
        EnsureCompanyAccess(employee.CompanyId);

        var dto = mapper.Map<EmployeeDto>(employee);
        dto.CompanyName = (await unitOfWork.Companies.GetByIdAsync(employee.CompanyId, cancellationToken))?.Name ?? string.Empty;
        if (employee.CarId.HasValue)
        {
            dto.CarPlateNumber = (await unitOfWork.Cars.GetByIdAsync(employee.CarId.Value, cancellationToken))?.PlateNumber;
        }

        return dto;
    }

    public async Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, CancellationToken cancellationToken = default)
    {
        var company = await unitOfWork.Companies.GetByIdAsync(dto.CompanyId, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), dto.CompanyId);

        if (await unitOfWork.Employees.EmailExistsAsync(dto.Email, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"An employee with email '{dto.Email}' already exists.");
        }

        var employee = mapper.Map<Employee>(dto);
        employee.IsActive = true;

        await unitOfWork.Employees.AddAsync(employee, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Employee {EmployeeName} created with id {EmployeeId} for company {CompanyId}",
            employee.FullName, employee.Id, company.Id);

        var result = mapper.Map<EmployeeDto>(employee);
        result.CompanyName = company.Name;
        return result;
    }

    public async Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeDto dto, CancellationToken cancellationToken = default)
    {
        var employee = await FindEmployeeAsync(id, cancellationToken);

        var company = await unitOfWork.Companies.GetByIdAsync(dto.CompanyId, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), dto.CompanyId);

        if (await unitOfWork.Employees.EmailExistsAsync(dto.Email, id, cancellationToken))
        {
            throw new ConflictException($"An employee with email '{dto.Email}' already exists.");
        }

        if (dto.CompanyId != employee.CompanyId && employee.CarId.HasValue)
        {
            throw new BusinessRuleException(
                "Cannot move an employee to another company while a car is assigned to them.");
        }

        mapper.Map(dto, employee);
        unitOfWork.Employees.Update(employee);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Employee {EmployeeId} updated", id);

        var result = mapper.Map<EmployeeDto>(employee);
        result.CompanyName = company.Name;
        return result;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var employee = await FindEmployeeAsync(id, cancellationToken);

        if (await unitOfWork.Cars.AnyAsync(c => c.EmployeeId == id, cancellationToken))
        {
            throw new BusinessRuleException(
                "Cannot delete an employee with an assigned car. Reassign or delete the car first.");
        }

        unitOfWork.Employees.Remove(employee);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Employee {EmployeeId} deleted", id);
    }

    private async Task<Employee> FindEmployeeAsync(int id, CancellationToken cancellationToken)
    {
        return await unitOfWork.Employees.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Employee), id);
    }

    private void EnsureCompanyAccess(int companyId)
    {
        if (currentUser.IsCompanyScoped && currentUser.CompanyId != companyId)
        {
            throw new ForbiddenAccessException("You can only access data belonging to your own company.");
        }
    }
}
