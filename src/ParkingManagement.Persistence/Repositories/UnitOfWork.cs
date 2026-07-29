using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Persistence.Context;

namespace ParkingManagement.Persistence.Repositories;

public class UnitOfWork(ApplicationDbContext context) : IUnitOfWork
{
    private ICompanyRepository? _companies;
    private IEmployeeRepository? _employees;
    private ICarRepository? _cars;
    private IParkingPlaceRepository? _parkingPlaces;
    private IParkingSpotRepository? _parkingSpots;
    private IParkingAssignmentRepository? _parkingAssignments;
    private IMonthlyPaymentRepository? _monthlyPayments;

    public ICompanyRepository Companies => _companies ??= new CompanyRepository(context);

    public IEmployeeRepository Employees => _employees ??= new EmployeeRepository(context);

    public ICarRepository Cars => _cars ??= new CarRepository(context);

    public IParkingPlaceRepository ParkingPlaces => _parkingPlaces ??= new ParkingPlaceRepository(context);

    public IParkingSpotRepository ParkingSpots => _parkingSpots ??= new ParkingSpotRepository(context);

    public IParkingAssignmentRepository ParkingAssignments => _parkingAssignments ??= new ParkingAssignmentRepository(context);

    public IMonthlyPaymentRepository MonthlyPayments => _monthlyPayments ??= new MonthlyPaymentRepository(context);

    public Task<int> SaveChangesAsync(CancellationToken cancellationToken = default) =>
        context.SaveChangesAsync(cancellationToken);

    public void Dispose() => GC.SuppressFinalize(this);
}
