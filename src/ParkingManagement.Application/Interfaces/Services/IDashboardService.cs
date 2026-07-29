using ParkingManagement.Application.DTOs.Dashboard;

namespace ParkingManagement.Application.Interfaces.Services;

public interface IDashboardService
{
    Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<CarsPerCompanyDto>> GetCarsPerCompanyAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<EmployeesPerCompanyDto>> GetEmployeesPerCompanyAsync(CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<ParkingUtilizationDto>> GetParkingUtilizationAsync(CancellationToken cancellationToken = default);
}
