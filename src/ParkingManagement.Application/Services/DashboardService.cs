using Microsoft.EntityFrameworkCore;
using ParkingManagement.Application.DTOs.Dashboard;
using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Enums;

namespace ParkingManagement.Application.Services;

public class DashboardService(IUnitOfWork unitOfWork) : IDashboardService
{
    public async Task<DashboardSummaryDto> GetSummaryAsync(CancellationToken cancellationToken = default)
    {
        var totalSpots = await unitOfWork.ParkingSpots.CountAsync(cancellationToken: cancellationToken);
        var occupiedSpots = await unitOfWork.ParkingSpots.CountAsync(s => s.IsOccupied, cancellationToken);

        var now = DateTime.UtcNow;
        var currentMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        var monthlyRevenue = await unitOfWork.MonthlyPayments.Query()
            .Where(p => p.Month == currentMonth && p.Status == PaymentStatus.Paid)
            .SumAsync(p => (decimal?)p.Amount, cancellationToken) ?? 0m;

        var pendingStats = await unitOfWork.MonthlyPayments.Query()
            .Where(p => p.Status == PaymentStatus.Pending)
            .GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), Amount = g.Sum(p => p.Amount) })
            .FirstOrDefaultAsync(cancellationToken);

        var paidStats = await unitOfWork.MonthlyPayments.Query()
            .Where(p => p.Status == PaymentStatus.Paid)
            .GroupBy(_ => 1)
            .Select(g => new { Count = g.Count(), Amount = g.Sum(p => p.Amount) })
            .FirstOrDefaultAsync(cancellationToken);

        return new DashboardSummaryDto
        {
            TotalCompanies = await unitOfWork.Companies.CountAsync(cancellationToken: cancellationToken),
            TotalEmployees = await unitOfWork.Employees.CountAsync(cancellationToken: cancellationToken),
            TotalCars = await unitOfWork.Cars.CountAsync(cancellationToken: cancellationToken),
            TotalParkingPlaces = await unitOfWork.ParkingPlaces.CountAsync(cancellationToken: cancellationToken),
            TotalParkingSpots = totalSpots,
            AvailableParkingSpots = totalSpots - occupiedSpots,
            OccupiedParkingSpots = occupiedSpots,
            OccupancyPercentage = totalSpots == 0 ? 0 : Math.Round(occupiedSpots * 100.0 / totalSpots, 2),
            MonthlyRevenue = monthlyRevenue,
            PendingPayments = pendingStats?.Count ?? 0,
            PendingPaymentsAmount = pendingStats?.Amount ?? 0m,
            PaidPayments = paidStats?.Count ?? 0,
            PaidPaymentsAmount = paidStats?.Amount ?? 0m
        };
    }

    public async Task<IReadOnlyCollection<CarsPerCompanyDto>> GetCarsPerCompanyAsync(CancellationToken cancellationToken = default)
    {
        return await unitOfWork.Companies.Query()
            .OrderBy(c => c.Name)
            .Select(c => new CarsPerCompanyDto
            {
                CompanyId = c.Id,
                CompanyName = c.Name,
                CarCount = c.Cars.Count
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<EmployeesPerCompanyDto>> GetEmployeesPerCompanyAsync(CancellationToken cancellationToken = default)
    {
        return await unitOfWork.Companies.Query()
            .OrderBy(c => c.Name)
            .Select(c => new EmployeesPerCompanyDto
            {
                CompanyId = c.Id,
                CompanyName = c.Name,
                EmployeeCount = c.Employees.Count
            })
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<ParkingUtilizationDto>> GetParkingUtilizationAsync(CancellationToken cancellationToken = default)
    {
        var utilization = await unitOfWork.ParkingPlaces.Query()
            .OrderBy(p => p.Name)
            .Select(p => new ParkingUtilizationDto
            {
                ParkingPlaceId = p.Id,
                ParkingPlaceName = p.Name,
                TotalSpots = p.ParkingSpots.Count,
                OccupiedSpots = p.ParkingSpots.Count(s => s.IsOccupied),
                AvailableSpots = p.ParkingSpots.Count(s => !s.IsOccupied)
            })
            .ToListAsync(cancellationToken);

        foreach (var place in utilization)
        {
            place.UtilizationPercentage = place.TotalSpots == 0
                ? 0
                : Math.Round(place.OccupiedSpots * 100.0 / place.TotalSpots, 2);
        }

        return utilization;
    }
}
