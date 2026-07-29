using Microsoft.EntityFrameworkCore;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.DTOs.Reports;
using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Enums;

namespace ParkingManagement.Application.Services;

public class ReportService(IUnitOfWork unitOfWork, ICurrentUserService currentUser) : IReportService
{
    public async Task<CompanyMonthlyPaymentReportDto> GetCompanyMonthlyPaymentReportAsync(int companyId, int year, CancellationToken cancellationToken = default)
    {
        EnsureCompanyAccess(companyId);

        var company = await unitOfWork.Companies.GetByIdAsync(companyId, cancellationToken)
            ?? throw new NotFoundException(nameof(Company), companyId);

        var payments = await unitOfWork.MonthlyPayments.Query()
            .Where(p => p.CompanyId == companyId && p.Month.Year == year)
            .Select(p => new { p.Month, p.Amount, p.Status })
            .ToListAsync(cancellationToken);

        var months = payments
            .GroupBy(p => p.Month.Month)
            .OrderBy(g => g.Key)
            .Select(g => new MonthlyPaymentSummaryDto
            {
                Year = year,
                Month = g.Key,
                PaymentCount = g.Count(),
                TotalAmount = g.Sum(p => p.Amount),
                PaidAmount = g.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount),
                PendingAmount = g.Where(p => p.Status == PaymentStatus.Pending).Sum(p => p.Amount),
                OverdueAmount = g.Where(p => p.Status == PaymentStatus.Overdue).Sum(p => p.Amount)
            })
            .ToList();

        return new CompanyMonthlyPaymentReportDto
        {
            CompanyId = companyId,
            CompanyName = company.Name,
            Year = year,
            TotalBilled = months.Sum(m => m.TotalAmount),
            TotalPaid = months.Sum(m => m.PaidAmount),
            TotalPending = months.Sum(m => m.PendingAmount),
            TotalOverdue = months.Sum(m => m.OverdueAmount),
            Months = months
        };
    }

    public async Task<ParkingOccupancyReportDto> GetParkingOccupancyReportAsync(CancellationToken cancellationToken = default)
    {
        var places = await unitOfWork.ParkingPlaces.Query()
            .OrderBy(p => p.Name)
            .Select(p => new PlaceOccupancyDto
            {
                ParkingPlaceId = p.Id,
                ParkingPlaceName = p.Name,
                TotalSpots = p.ParkingSpots.Count,
                OccupiedSpots = p.ParkingSpots.Count(s => s.IsOccupied),
                AvailableSpots = p.ParkingSpots.Count(s => !s.IsOccupied)
            })
            .ToListAsync(cancellationToken);

        foreach (var place in places)
        {
            place.OccupancyPercentage = place.TotalSpots == 0
                ? 0
                : Math.Round(place.OccupiedSpots * 100.0 / place.TotalSpots, 2);
        }

        var totalSpots = places.Sum(p => p.TotalSpots);
        var occupiedSpots = places.Sum(p => p.OccupiedSpots);

        return new ParkingOccupancyReportDto
        {
            GeneratedAt = DateTime.UtcNow,
            TotalSpots = totalSpots,
            OccupiedSpots = occupiedSpots,
            AvailableSpots = totalSpots - occupiedSpots,
            OccupancyPercentage = totalSpots == 0 ? 0 : Math.Round(occupiedSpots * 100.0 / totalSpots, 2),
            Places = places
        };
    }

    public async Task<DailyParkingReportDto> GetDailyParkingReportAsync(DateTime date, CancellationToken cancellationToken = default)
    {
        var dayStart = date.Date;
        var dayEnd = dayStart.AddDays(1);

        var query = unitOfWork.ParkingAssignments.Query()
            .Where(a =>
                (a.AssignedDate >= dayStart && a.AssignedDate < dayEnd) ||
                (a.ReleasedDate >= dayStart && a.ReleasedDate < dayEnd));

        if (currentUser.IsCompanyScoped)
        {
            query = query.Where(a => a.Car.CompanyId == currentUser.CompanyId);
        }

        var entries = await query
            .OrderBy(a => a.AssignedDate)
            .Select(a => new DailyParkingEntryDto
            {
                AssignmentId = a.Id,
                CarPlateNumber = a.Car.PlateNumber,
                CompanyName = a.Car.Company.Name,
                ParkingPlaceName = a.ParkingSpot.ParkingPlace.Name,
                SpotNumber = a.ParkingSpot.SpotNumber,
                AssignedDate = a.AssignedDate,
                ReleasedDate = a.ReleasedDate,
                Status = a.Status
            })
            .ToListAsync(cancellationToken);

        return new DailyParkingReportDto
        {
            Date = dayStart,
            CarsParked = entries.Count(e => e.AssignedDate >= dayStart && e.AssignedDate < dayEnd),
            CarsReleased = entries.Count(e => e.ReleasedDate >= dayStart && e.ReleasedDate < dayEnd),
            StillParked = entries.Count(e => e.Status == ParkingStatus.Active),
            Entries = entries
        };
    }

    public async Task<CarParkingHistoryDto> GetCarParkingHistoryAsync(int carId, CancellationToken cancellationToken = default)
    {
        var car = await unitOfWork.Cars.Query()
            .Where(c => c.Id == carId)
            .Select(c => new
            {
                c.Id,
                c.PlateNumber,
                c.CompanyId,
                CompanyName = c.Company.Name,
                EmployeeName = c.Employee.FullName
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Car), carId);

        EnsureCompanyAccess(car.CompanyId);

        var history = await GetHistoryEntriesAsync(carId, cancellationToken);

        return new CarParkingHistoryDto
        {
            CarId = car.Id,
            PlateNumber = car.PlateNumber,
            EmployeeName = car.EmployeeName,
            CompanyName = car.CompanyName,
            TotalAssignments = history.Count,
            History = history
        };
    }

    public async Task<EmployeeParkingReportDto> GetEmployeeParkingReportAsync(int employeeId, CancellationToken cancellationToken = default)
    {
        var employee = await unitOfWork.Employees.Query()
            .Where(e => e.Id == employeeId)
            .Select(e => new
            {
                e.Id,
                e.FullName,
                e.CompanyId,
                CompanyName = e.Company.Name,
                CarId = (int?)e.Car!.Id,
                CarPlate = e.Car != null ? e.Car.PlateNumber : null
            })
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new NotFoundException(nameof(Employee), employeeId);

        EnsureCompanyAccess(employee.CompanyId);

        var history = employee.CarId.HasValue
            ? await GetHistoryEntriesAsync(employee.CarId.Value, cancellationToken)
            : [];

        return new EmployeeParkingReportDto
        {
            EmployeeId = employee.Id,
            EmployeeName = employee.FullName,
            CompanyName = employee.CompanyName,
            CarPlateNumber = employee.CarPlate,
            TotalAssignments = history.Count,
            History = history
        };
    }

    public async Task<IReadOnlyCollection<PlaceUtilizationReportDto>> GetParkingPlaceUtilizationReportAsync(CancellationToken cancellationToken = default)
    {
        var report = await unitOfWork.ParkingPlaces.Query()
            .OrderBy(p => p.Name)
            .Select(p => new PlaceUtilizationReportDto
            {
                ParkingPlaceId = p.Id,
                ParkingPlaceName = p.Name,
                Capacity = p.Capacity,
                TotalSpots = p.ParkingSpots.Count,
                OccupiedSpots = p.ParkingSpots.Count(s => s.IsOccupied),
                AvailableSpots = p.ParkingSpots.Count(s => !s.IsOccupied),
                TotalAssignmentsAllTime = p.ParkingSpots.SelectMany(s => s.ParkingAssignments).Count(),
                ActiveAssignments = p.ParkingSpots.SelectMany(s => s.ParkingAssignments)
                    .Count(a => a.Status == ParkingStatus.Active)
            })
            .ToListAsync(cancellationToken);

        foreach (var place in report)
        {
            place.CurrentUtilizationPercentage = place.TotalSpots == 0
                ? 0
                : Math.Round(place.OccupiedSpots * 100.0 / place.TotalSpots, 2);
        }

        return report;
    }

    public async Task<MonthlyRevenueReportDto> GetMonthlyRevenueReportAsync(int year, CancellationToken cancellationToken = default)
    {
        var query = unitOfWork.MonthlyPayments.Query().Where(p => p.Month.Year == year);

        if (currentUser.IsCompanyScoped)
        {
            query = query.Where(p => p.CompanyId == currentUser.CompanyId);
        }

        var payments = await query
            .Select(p => new { p.Month, p.Amount, p.Status })
            .ToListAsync(cancellationToken);

        var months = payments
            .GroupBy(p => p.Month.Month)
            .OrderBy(g => g.Key)
            .Select(g => new MonthlyPaymentSummaryDto
            {
                Year = year,
                Month = g.Key,
                PaymentCount = g.Count(),
                TotalAmount = g.Sum(p => p.Amount),
                PaidAmount = g.Where(p => p.Status == PaymentStatus.Paid).Sum(p => p.Amount),
                PendingAmount = g.Where(p => p.Status == PaymentStatus.Pending).Sum(p => p.Amount),
                OverdueAmount = g.Where(p => p.Status == PaymentStatus.Overdue).Sum(p => p.Amount)
            })
            .ToList();

        return new MonthlyRevenueReportDto
        {
            Year = year,
            TotalBilled = months.Sum(m => m.TotalAmount),
            TotalCollected = months.Sum(m => m.PaidAmount),
            TotalOutstanding = months.Sum(m => m.PendingAmount + m.OverdueAmount),
            Months = months
        };
    }

    private async Task<List<ParkingHistoryEntryDto>> GetHistoryEntriesAsync(int carId, CancellationToken cancellationToken)
    {
        var history = await unitOfWork.ParkingAssignments.Query()
            .Where(a => a.CarId == carId)
            .OrderByDescending(a => a.AssignedDate)
            .Select(a => new ParkingHistoryEntryDto
            {
                AssignmentId = a.Id,
                ParkingPlaceName = a.ParkingSpot.ParkingPlace.Name,
                SpotNumber = a.ParkingSpot.SpotNumber,
                AssignedDate = a.AssignedDate,
                ReleasedDate = a.ReleasedDate,
                Status = a.Status
            })
            .ToListAsync(cancellationToken);

        foreach (var entry in history)
        {
            entry.DurationHours = entry.ReleasedDate.HasValue
                ? Math.Round((entry.ReleasedDate.Value - entry.AssignedDate).TotalHours, 2)
                : null;
        }

        return history;
    }

    private void EnsureCompanyAccess(int companyId)
    {
        if (currentUser.IsCompanyScoped && currentUser.CompanyId != companyId)
        {
            throw new ForbiddenAccessException("You can only access data belonging to your own company.");
        }
    }
}
