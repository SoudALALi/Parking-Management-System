using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Cars;
using ParkingManagement.Application.DTOs.Companies;
using ParkingManagement.Application.DTOs.Employees;
using ParkingManagement.Application.DTOs.Parking;
using ParkingManagement.Application.DTOs.Payments;

namespace ParkingManagement.Application.Interfaces.Services;

public interface ICompanyService
{
    Task<PagedResult<CompanyDto>> GetAllAsync(CompanyQueryParameters parameters, CancellationToken cancellationToken = default);
    Task<CompanyDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CompanyDto> CreateAsync(CreateCompanyDto dto, CancellationToken cancellationToken = default);
    Task<CompanyDto> UpdateAsync(int id, UpdateCompanyDto dto, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IEmployeeService
{
    Task<PagedResult<EmployeeDto>> GetAllAsync(EmployeeQueryParameters parameters, CancellationToken cancellationToken = default);
    Task<EmployeeDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<EmployeeDto> CreateAsync(CreateEmployeeDto dto, CancellationToken cancellationToken = default);
    Task<EmployeeDto> UpdateAsync(int id, UpdateEmployeeDto dto, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface ICarService
{
    Task<PagedResult<CarDto>> GetAllAsync(CarQueryParameters parameters, CancellationToken cancellationToken = default);
    Task<CarDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<CarDto> CreateAsync(CreateCarDto dto, CancellationToken cancellationToken = default);
    Task<CarDto> UpdateAsync(int id, UpdateCarDto dto, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IParkingPlaceService
{
    Task<PagedResult<ParkingPlaceDto>> GetAllAsync(ParkingPlaceQueryParameters parameters, CancellationToken cancellationToken = default);
    Task<ParkingPlaceDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ParkingPlaceDto> CreateAsync(CreateParkingPlaceDto dto, CancellationToken cancellationToken = default);
    Task<ParkingPlaceDto> UpdateAsync(int id, UpdateParkingPlaceDto dto, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IParkingSpotService
{
    Task<PagedResult<ParkingSpotDto>> GetAllAsync(ParkingSpotQueryParameters parameters, CancellationToken cancellationToken = default);
    Task<ParkingSpotDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<ParkingSpotDto> CreateAsync(CreateParkingSpotDto dto, CancellationToken cancellationToken = default);
    Task<ParkingSpotDto> UpdateAsync(int id, UpdateParkingSpotDto dto, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IParkingAssignmentService
{
    Task<PagedResult<ParkingAssignmentDto>> GetAllAsync(ParkingAssignmentQueryParameters parameters, CancellationToken cancellationToken = default);
    Task<ParkingAssignmentDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Parks a car: validates business rules, occupies the spot and records history.</summary>
    Task<ParkingAssignmentDto> AssignAsync(CreateParkingAssignmentDto dto, CancellationToken cancellationToken = default);

    /// <summary>Releases the active assignment, freeing the spot and closing the history record.</summary>
    Task<ParkingAssignmentDto> ReleaseAsync(int assignmentId, CancellationToken cancellationToken = default);

    Task DeleteAsync(int id, CancellationToken cancellationToken = default);
}

public interface IMonthlyPaymentService
{
    Task<PagedResult<MonthlyPaymentDto>> GetAllAsync(MonthlyPaymentQueryParameters parameters, CancellationToken cancellationToken = default);
    Task<MonthlyPaymentDto> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<MonthlyPaymentDto> CreateAsync(CreateMonthlyPaymentDto dto, CancellationToken cancellationToken = default);
    Task<MonthlyPaymentDto> UpdateAsync(int id, UpdateMonthlyPaymentDto dto, CancellationToken cancellationToken = default);
    Task DeleteAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Marks a pending/overdue payment as paid.</summary>
    Task<MonthlyPaymentDto> MarkAsPaidAsync(int id, CancellationToken cancellationToken = default);

    /// <summary>Generates the monthly $20 charge for every active car that has no payment for the month yet.</summary>
    Task<int> GenerateMonthlyPaymentsAsync(GeneratePaymentsDto dto, CancellationToken cancellationToken = default);
}
