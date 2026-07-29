using AutoMapper;
using AutoMapper.QueryableExtensions;
using Microsoft.Extensions.Logging;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.Common.Extensions;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Cars;
using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Enums;

namespace ParkingManagement.Application.Services;

public class CarService(
    IUnitOfWork unitOfWork,
    IMapper mapper,
    ICurrentUserService currentUser,
    ILogger<CarService> logger) : ICarService
{
    public async Task<PagedResult<CarDto>> GetAllAsync(CarQueryParameters parameters, CancellationToken cancellationToken = default)
    {
        var query = unitOfWork.Cars.Query();

        if (currentUser.IsCompanyScoped)
        {
            query = query.Where(c => c.CompanyId == currentUser.CompanyId);
        }
        else if (parameters.CompanyId.HasValue)
        {
            query = query.Where(c => c.CompanyId == parameters.CompanyId.Value);
        }

        if (parameters.EmployeeId.HasValue)
        {
            query = query.Where(c => c.EmployeeId == parameters.EmployeeId.Value);
        }

        if (parameters.IsActive.HasValue)
        {
            query = query.Where(c => c.IsActive == parameters.IsActive.Value);
        }

        if (parameters.Year.HasValue)
        {
            query = query.Where(c => c.Year == parameters.Year.Value);
        }

        if (!string.IsNullOrWhiteSpace(parameters.Search))
        {
            var term = parameters.Search.Trim();
            query = query.Where(c =>
                c.PlateNumber.Contains(term) ||
                c.Manufacturer.Contains(term) ||
                c.Model.Contains(term) ||
                c.Color.Contains(term));
        }

        return await query
            .ApplySorting(parameters.SortBy, parameters.SortDirection, c => c.PlateNumber)
            .ProjectTo<CarDto>(mapper.ConfigurationProvider)
            .ToPagedResultAsync(parameters.PageNumber, parameters.PageSize, cancellationToken);
    }

    public async Task<CarDto> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var car = await FindCarAsync(id, cancellationToken);
        EnsureCompanyAccess(car.CompanyId);

        var dto = mapper.Map<CarDto>(car);
        dto.CompanyName = (await unitOfWork.Companies.GetByIdAsync(car.CompanyId, cancellationToken))?.Name ?? string.Empty;
        dto.EmployeeName = (await unitOfWork.Employees.GetByIdAsync(car.EmployeeId, cancellationToken))?.FullName ?? string.Empty;
        dto.IsCurrentlyParked = await unitOfWork.ParkingAssignments
            .AnyAsync(a => a.CarId == id && a.Status == ParkingStatus.Active, cancellationToken);
        return dto;
    }

    public async Task<CarDto> CreateAsync(CreateCarDto dto, CancellationToken cancellationToken = default)
    {
        var company = await unitOfWork.Companies.GetByIdAsync(dto.CompanyId, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), dto.CompanyId);

        var employee = await unitOfWork.Employees.GetByIdAsync(dto.EmployeeId, cancellationToken)
            ?? throw new NotFoundException(nameof(Employee), dto.EmployeeId);

        if (await unitOfWork.Cars.PlateNumberExistsAsync(dto.PlateNumber, cancellationToken: cancellationToken))
        {
            throw new ConflictException($"A car with plate number '{dto.PlateNumber}' already exists.");
        }

        if (employee.CompanyId != dto.CompanyId)
        {
            throw new BusinessRuleException("The employee must belong to the same company as the car.");
        }

        if (await unitOfWork.Cars.AnyAsync(c => c.EmployeeId == dto.EmployeeId, cancellationToken))
        {
            throw new BusinessRuleException("This employee already has an assigned car.");
        }

        var car = mapper.Map<Car>(dto);
        car.IsActive = true;

        await unitOfWork.Cars.AddAsync(car, cancellationToken);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        // Keep the denormalized Employee.CarId column in sync with the authoritative FK.
        employee.CarId = car.Id;
        unitOfWork.Employees.Update(employee);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Car {PlateNumber} created with id {CarId} for company {CompanyId}, employee {EmployeeId}",
            car.PlateNumber, car.Id, company.Id, employee.Id);

        var result = mapper.Map<CarDto>(car);
        result.CompanyName = company.Name;
        result.EmployeeName = employee.FullName;
        return result;
    }

    public async Task<CarDto> UpdateAsync(int id, UpdateCarDto dto, CancellationToken cancellationToken = default)
    {
        var car = await FindCarAsync(id, cancellationToken);

        if (await unitOfWork.Cars.PlateNumberExistsAsync(dto.PlateNumber, id, cancellationToken))
        {
            throw new ConflictException($"A car with plate number '{dto.PlateNumber}' already exists.");
        }

        var newEmployee = await unitOfWork.Employees.GetByIdAsync(dto.EmployeeId, cancellationToken)
            ?? throw new NotFoundException(nameof(Employee), dto.EmployeeId);

        if (newEmployee.CompanyId != car.CompanyId)
        {
            throw new BusinessRuleException("The employee must belong to the same company as the car.");
        }

        if (dto.EmployeeId != car.EmployeeId)
        {
            if (await unitOfWork.Cars.AnyAsync(c => c.EmployeeId == dto.EmployeeId && c.Id != id, cancellationToken))
            {
                throw new BusinessRuleException("This employee already has an assigned car.");
            }

            var previousEmployee = await unitOfWork.Employees.GetByIdAsync(car.EmployeeId, cancellationToken);
            if (previousEmployee is not null)
            {
                previousEmployee.CarId = null;
                unitOfWork.Employees.Update(previousEmployee);
            }

            newEmployee.CarId = id;
            unitOfWork.Employees.Update(newEmployee);
        }

        mapper.Map(dto, car);
        unitOfWork.Cars.Update(car);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Car {CarId} updated", id);

        var result = mapper.Map<CarDto>(car);
        result.EmployeeName = newEmployee.FullName;
        result.CompanyName = (await unitOfWork.Companies.GetByIdAsync(car.CompanyId, cancellationToken))?.Name ?? string.Empty;
        return result;
    }

    public async Task DeleteAsync(int id, CancellationToken cancellationToken = default)
    {
        var car = await FindCarAsync(id, cancellationToken);

        if (await unitOfWork.ParkingAssignments.AnyAsync(a => a.CarId == id && a.Status == ParkingStatus.Active, cancellationToken))
        {
            throw new BusinessRuleException("Cannot delete a car that is currently parked. Release it first.");
        }

        var hasHistory = await unitOfWork.ParkingAssignments.AnyAsync(a => a.CarId == id, cancellationToken)
                         || await unitOfWork.MonthlyPayments.AnyAsync(p => p.CarId == id, cancellationToken);
        if (hasHistory)
        {
            throw new BusinessRuleException(
                "Cannot delete a car with parking or payment history. Deactivate it instead.");
        }

        var employee = await unitOfWork.Employees.GetByIdAsync(car.EmployeeId, cancellationToken);
        if (employee is not null)
        {
            employee.CarId = null;
            unitOfWork.Employees.Update(employee);
        }

        unitOfWork.Cars.Remove(car);
        await unitOfWork.SaveChangesAsync(cancellationToken);

        logger.LogInformation("Car {CarId} deleted", id);
    }

    private async Task<Car> FindCarAsync(int id, CancellationToken cancellationToken)
    {
        return await unitOfWork.Cars.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException(nameof(Car), id);
    }

    private void EnsureCompanyAccess(int companyId)
    {
        if (currentUser.IsCompanyScoped && currentUser.CompanyId != companyId)
        {
            throw new ForbiddenAccessException("You can only access data belonging to your own company.");
        }
    }
}
