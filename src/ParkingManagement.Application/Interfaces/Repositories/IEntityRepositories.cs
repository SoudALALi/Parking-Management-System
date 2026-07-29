using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Application.Interfaces.Repositories;

public interface ICompanyRepository : IGenericRepository<Company>
{
    Task<bool> NameExistsAsync(string name, int? excludeId = null, CancellationToken cancellationToken = default);
}

public interface IEmployeeRepository : IGenericRepository<Employee>
{
    Task<bool> EmailExistsAsync(string email, int? excludeId = null, CancellationToken cancellationToken = default);
}

public interface ICarRepository : IGenericRepository<Car>
{
    Task<bool> PlateNumberExistsAsync(string plateNumber, int? excludeId = null, CancellationToken cancellationToken = default);
}

public interface IParkingPlaceRepository : IGenericRepository<ParkingPlace>
{
}

public interface IParkingSpotRepository : IGenericRepository<ParkingSpot>
{
    /// <summary>Returns the first free spot ordered by place then spot number, or null when the parking is full.</summary>
    Task<ParkingSpot?> GetFirstAvailableSpotAsync(CancellationToken cancellationToken = default);
}

public interface IParkingAssignmentRepository : IGenericRepository<ParkingAssignment>
{
    Task<ParkingAssignment?> GetActiveByCarIdAsync(int carId, CancellationToken cancellationToken = default);

    Task<ParkingAssignment?> GetActiveBySpotIdAsync(int parkingSpotId, CancellationToken cancellationToken = default);
}

public interface IMonthlyPaymentRepository : IGenericRepository<MonthlyPayment>
{
    /// <summary>True when the car already has a payment record for the given month (first-of-month date).</summary>
    Task<bool> ExistsForCarAndMonthAsync(int carId, DateTime month, int? excludeId = null, CancellationToken cancellationToken = default);
}
