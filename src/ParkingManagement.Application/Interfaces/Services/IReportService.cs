using ParkingManagement.Application.DTOs.Reports;

namespace ParkingManagement.Application.Interfaces.Services;

public interface IReportService
{
    Task<CompanyMonthlyPaymentReportDto> GetCompanyMonthlyPaymentReportAsync(int companyId, int year, CancellationToken cancellationToken = default);

    Task<ParkingOccupancyReportDto> GetParkingOccupancyReportAsync(CancellationToken cancellationToken = default);

    Task<DailyParkingReportDto> GetDailyParkingReportAsync(DateTime date, CancellationToken cancellationToken = default);

    Task<CarParkingHistoryDto> GetCarParkingHistoryAsync(int carId, CancellationToken cancellationToken = default);

    Task<EmployeeParkingReportDto> GetEmployeeParkingReportAsync(int employeeId, CancellationToken cancellationToken = default);

    Task<IReadOnlyCollection<PlaceUtilizationReportDto>> GetParkingPlaceUtilizationReportAsync(CancellationToken cancellationToken = default);

    Task<MonthlyRevenueReportDto> GetMonthlyRevenueReportAsync(int year, CancellationToken cancellationToken = default);
}
