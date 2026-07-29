using Microsoft.EntityFrameworkCore;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Enums;
using ParkingManagement.Persistence.Repositories;
using ParkingManagement.Tests.TestUtilities;
using Xunit;

namespace ParkingManagement.Tests.Repositories;

public class RepositoryTests
{
    [Fact]
    public async Task GenericRepository_AddAndGetById_Works()
    {
        await using var context = TestHelpers.CreateContext();
        var repository = new CompanyRepository(context);

        var company = TestHelpers.CreateCompany();
        await repository.AddAsync(company);
        await context.SaveChangesAsync();

        var loaded = await repository.GetByIdAsync(company.Id);
        Assert.NotNull(loaded);
        Assert.Equal("Test Company 1", loaded.Name);
        Assert.NotEqual(default, loaded.CreatedAt); // audit timestamp applied on save
    }

    [Fact]
    public async Task CarRepository_PlateNumberExists_RespectsExclusion()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var car = TestHelpers.CreateCar(company, TestHelpers.CreateEmployee(company));
        context.Cars.Add(car);
        await context.SaveChangesAsync();

        var repository = new CarRepository(context);

        Assert.True(await repository.PlateNumberExistsAsync("TST-1001"));
        Assert.False(await repository.PlateNumberExistsAsync("TST-1001", excludeId: car.Id));
        Assert.False(await repository.PlateNumberExistsAsync("OTHER-1"));
    }

    [Fact]
    public async Task EmployeeRepository_EmailExists_RespectsExclusion()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var employee = TestHelpers.CreateEmployee(company);
        context.Employees.Add(employee);
        await context.SaveChangesAsync();

        var repository = new EmployeeRepository(context);

        Assert.True(await repository.EmailExistsAsync("employee1@test.example.com"));
        Assert.False(await repository.EmailExistsAsync("employee1@test.example.com", excludeId: employee.Id));
    }

    [Fact]
    public async Task ParkingSpotRepository_GetFirstAvailableSpot_OrdersByPlaceThenNumber()
    {
        await using var context = TestHelpers.CreateContext();
        var place1 = TestHelpers.CreateParkingPlace(2, 1);
        var place2 = TestHelpers.CreateParkingPlace(2, 2);
        context.ParkingPlaces.AddRange(place1, place2);
        await context.SaveChangesAsync();

        // Occupy the very first spot; the next free one should be place1 spot2.
        var firstSpot = await context.ParkingSpots
            .OrderBy(s => s.ParkingPlaceId).ThenBy(s => s.SpotNumber)
            .FirstAsync();
        firstSpot.IsOccupied = true;
        await context.SaveChangesAsync();

        var repository = new ParkingSpotRepository(context);
        var available = await repository.GetFirstAvailableSpotAsync();

        Assert.NotNull(available);
        Assert.Equal(firstSpot.ParkingPlaceId, available.ParkingPlaceId);
        Assert.Equal(2, available.SpotNumber);
    }

    [Fact]
    public async Task ParkingAssignmentRepository_GetActiveByCarId_IgnoresReleased()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var car = TestHelpers.CreateCar(company, TestHelpers.CreateEmployee(company));
        var place = TestHelpers.CreateParkingPlace(2);
        context.Cars.Add(car);
        context.ParkingPlaces.Add(place);
        await context.SaveChangesAsync();

        var spots = place.ParkingSpots.OrderBy(s => s.SpotNumber).ToList();
        context.ParkingAssignments.AddRange(
            new ParkingAssignment
            {
                CarId = car.Id,
                ParkingSpotId = spots[0].Id,
                AssignedDate = DateTime.UtcNow.AddDays(-1),
                ReleasedDate = DateTime.UtcNow.AddHours(-20),
                Status = ParkingStatus.Released
            },
            new ParkingAssignment
            {
                CarId = car.Id,
                ParkingSpotId = spots[1].Id,
                AssignedDate = DateTime.UtcNow,
                Status = ParkingStatus.Active
            });
        await context.SaveChangesAsync();

        var repository = new ParkingAssignmentRepository(context);
        var active = await repository.GetActiveByCarIdAsync(car.Id);

        Assert.NotNull(active);
        Assert.Equal(spots[1].Id, active.ParkingSpotId);
    }

    [Fact]
    public async Task MonthlyPaymentRepository_ExistsForCarAndMonth_Works()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var car = TestHelpers.CreateCar(company, TestHelpers.CreateEmployee(company));
        context.Cars.Add(car);
        await context.SaveChangesAsync();

        var month = new DateTime(2026, 7, 1, 0, 0, 0, DateTimeKind.Utc);
        context.MonthlyPayments.Add(new MonthlyPayment
        {
            CarId = car.Id,
            CompanyId = company.Id,
            Month = month,
            Amount = 20m,
            Status = PaymentStatus.Pending
        });
        await context.SaveChangesAsync();

        var repository = new MonthlyPaymentRepository(context);

        Assert.True(await repository.ExistsForCarAndMonthAsync(car.Id, month));
        Assert.False(await repository.ExistsForCarAndMonthAsync(car.Id, month.AddMonths(1)));
    }

    [Fact]
    public async Task UnitOfWork_ExposesAllRepositories_AndSaves()
    {
        await using var context = TestHelpers.CreateContext();
        var unitOfWork = TestHelpers.CreateUnitOfWork(context);

        await unitOfWork.Companies.AddAsync(TestHelpers.CreateCompany());
        var saved = await unitOfWork.SaveChangesAsync();

        Assert.Equal(1, saved);
        Assert.NotNull(unitOfWork.Employees);
        Assert.NotNull(unitOfWork.Cars);
        Assert.NotNull(unitOfWork.ParkingPlaces);
        Assert.NotNull(unitOfWork.ParkingSpots);
        Assert.NotNull(unitOfWork.ParkingAssignments);
        Assert.NotNull(unitOfWork.MonthlyPayments);
    }
}
