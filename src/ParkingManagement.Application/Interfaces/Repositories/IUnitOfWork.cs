namespace ParkingManagement.Application.Interfaces.Repositories;

/// <summary>
/// Coordinates repositories over a single database context / transaction boundary.
/// </summary>
public interface IUnitOfWork : IDisposable
{
    ICompanyRepository Companies { get; }

    IEmployeeRepository Employees { get; }

    ICarRepository Cars { get; }

    IParkingPlaceRepository ParkingPlaces { get; }

    IParkingSpotRepository ParkingSpots { get; }

    IParkingAssignmentRepository ParkingAssignments { get; }

    IMonthlyPaymentRepository MonthlyPayments { get; }

    Task<int> SaveChangesAsync(CancellationToken cancellationToken = default);
}
