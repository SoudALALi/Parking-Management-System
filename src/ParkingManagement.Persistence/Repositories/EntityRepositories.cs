using Microsoft.EntityFrameworkCore;
using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Enums;
using ParkingManagement.Persistence.Context;

namespace ParkingManagement.Persistence.Repositories;

public class CompanyRepository(ApplicationDbContext context)
    : GenericRepository<Company>(context), ICompanyRepository
{
    public Task<bool> NameExistsAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default) =>
        DbSet.AnyAsync(c => c.Name == name && (excludeId == null || c.Id != excludeId), cancellationToken);
}

public class EmployeeRepository(ApplicationDbContext context)
    : GenericRepository<Employee>(context), IEmployeeRepository
{
    public Task<bool> EmailExistsAsync(string email, int? excludeId = null, CancellationToken cancellationToken = default) =>
        DbSet.AnyAsync(e => e.Email == email && (excludeId == null || e.Id != excludeId), cancellationToken);
}

public class CarRepository(ApplicationDbContext context)
    : GenericRepository<Car>(context), ICarRepository
{
    public Task<bool> PlateNumberExistsAsync(string plateNumber, int? excludeId = null, CancellationToken cancellationToken = default) =>
        DbSet.AnyAsync(c => c.PlateNumber == plateNumber && (excludeId == null || c.Id != excludeId), cancellationToken);
}

public class ParkingPlaceRepository(ApplicationDbContext context)
    : GenericRepository<ParkingPlace>(context), IParkingPlaceRepository;

public class ParkingSpotRepository(ApplicationDbContext context)
    : GenericRepository<ParkingSpot>(context), IParkingSpotRepository
{
    public Task<ParkingSpot?> GetFirstAvailableSpotAsync(CancellationToken cancellationToken = default) =>
        DbSet.Where(s => !s.IsOccupied)
            .OrderBy(s => s.ParkingPlaceId)
            .ThenBy(s => s.SpotNumber)
            .FirstOrDefaultAsync(cancellationToken);
}

public class ParkingAssignmentRepository(ApplicationDbContext context)
    : GenericRepository<ParkingAssignment>(context), IParkingAssignmentRepository
{
    public Task<ParkingAssignment?> GetActiveByCarIdAsync(int carId, CancellationToken cancellationToken = default) =>
        DbSet.FirstOrDefaultAsync(a => a.CarId == carId && a.Status == ParkingStatus.Active, cancellationToken);

    public Task<ParkingAssignment?> GetActiveBySpotIdAsync(int parkingSpotId, CancellationToken cancellationToken = default) =>
        DbSet.FirstOrDefaultAsync(a => a.ParkingSpotId == parkingSpotId && a.Status == ParkingStatus.Active, cancellationToken);
}

public class MonthlyPaymentRepository(ApplicationDbContext context)
    : GenericRepository<MonthlyPayment>(context), IMonthlyPaymentRepository
{
    public Task<bool> ExistsForCarAndMonthAsync(int carId, DateTime month, int? excludeId = null, CancellationToken cancellationToken = default) =>
        DbSet.AnyAsync(
            p => p.CarId == carId && p.Month == month && (excludeId == null || p.Id != excludeId),
            cancellationToken);
}
