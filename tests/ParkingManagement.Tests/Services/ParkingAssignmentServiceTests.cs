using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.DTOs.Parking;
using ParkingManagement.Application.Services;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Enums;
using ParkingManagement.Persistence.Context;
using ParkingManagement.Tests.TestUtilities;
using Xunit;

namespace ParkingManagement.Tests.Services;

public class ParkingAssignmentServiceTests
{
    private static ParkingAssignmentService CreateService(ApplicationDbContext context)
    {
        return new ParkingAssignmentService(
            TestHelpers.CreateUnitOfWork(context),
            TestHelpers.CreateMapper(),
            new FakeCurrentUserService(),
            NullLogger<ParkingAssignmentService>.Instance);
    }

    private static async Task<(Car Car, ParkingPlace Place)> SeedCarAndPlaceAsync(
        ApplicationDbContext context, int spots = 3)
    {
        var company = TestHelpers.CreateCompany();
        var employee = TestHelpers.CreateEmployee(company);
        var car = TestHelpers.CreateCar(company, employee);
        var place = TestHelpers.CreateParkingPlace(spots);
        context.Cars.Add(car);
        context.ParkingPlaces.Add(place);
        await context.SaveChangesAsync();
        return (car, place);
    }

    [Fact]
    public async Task AssignAsync_AutoSelectsFirstFreeSpot_AndOccupiesIt()
    {
        await using var context = TestHelpers.CreateContext();
        var (car, place) = await SeedCarAndPlaceAsync(context);
        var service = CreateService(context);

        var result = await service.AssignAsync(new CreateParkingAssignmentDto { CarId = car.Id });

        Assert.Equal(ParkingStatus.Active, result.Status);
        Assert.Equal(car.Id, result.CarId);

        var spot = await context.ParkingSpots.SingleAsync(s => s.Id == result.ParkingSpotId);
        Assert.True(spot.IsOccupied);
        Assert.Equal(1, spot.SpotNumber);
        Assert.Equal(place.Id, spot.ParkingPlaceId);
    }

    [Fact]
    public async Task AssignAsync_CarAlreadyParked_ThrowsBusinessRule()
    {
        await using var context = TestHelpers.CreateContext();
        var (car, _) = await SeedCarAndPlaceAsync(context);
        var service = CreateService(context);

        await service.AssignAsync(new CreateParkingAssignmentDto { CarId = car.Id });

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.AssignAsync(new CreateParkingAssignmentDto { CarId = car.Id }));
    }

    [Fact]
    public async Task AssignAsync_SpotOccupied_ThrowsConflict()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var employee1 = TestHelpers.CreateEmployee(company, 1);
        var employee2 = TestHelpers.CreateEmployee(company, 2);
        var car1 = TestHelpers.CreateCar(company, employee1, 1);
        var car2 = TestHelpers.CreateCar(company, employee2, 2);
        var place = TestHelpers.CreateParkingPlace(2);
        context.Cars.AddRange(car1, car2);
        context.ParkingPlaces.Add(place);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var firstSpotId = place.ParkingSpots.OrderBy(s => s.SpotNumber).First().Id;

        await service.AssignAsync(new CreateParkingAssignmentDto { CarId = car1.Id, ParkingSpotId = firstSpotId });

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.AssignAsync(new CreateParkingAssignmentDto { CarId = car2.Id, ParkingSpotId = firstSpotId }));
    }

    [Fact]
    public async Task AssignAsync_NoFreeSpots_ThrowsBusinessRule()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var employee1 = TestHelpers.CreateEmployee(company, 1);
        var employee2 = TestHelpers.CreateEmployee(company, 2);
        var car1 = TestHelpers.CreateCar(company, employee1, 1);
        var car2 = TestHelpers.CreateCar(company, employee2, 2);
        var place = TestHelpers.CreateParkingPlace(1); // single spot
        context.Cars.AddRange(car1, car2);
        context.ParkingPlaces.Add(place);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        await service.AssignAsync(new CreateParkingAssignmentDto { CarId = car1.Id });

        var exception = await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.AssignAsync(new CreateParkingAssignmentDto { CarId = car2.Id }));
        Assert.Contains("No free parking spot", exception.Message);
    }

    [Fact]
    public async Task AssignAsync_InactiveCar_ThrowsBusinessRule()
    {
        await using var context = TestHelpers.CreateContext();
        var (car, _) = await SeedCarAndPlaceAsync(context);
        car.IsActive = false;
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.AssignAsync(new CreateParkingAssignmentDto { CarId = car.Id }));
    }

    [Fact]
    public async Task ReleaseAsync_FreesSpot_AndClosesHistory()
    {
        await using var context = TestHelpers.CreateContext();
        var (car, _) = await SeedCarAndPlaceAsync(context);
        var service = CreateService(context);

        var assignment = await service.AssignAsync(new CreateParkingAssignmentDto { CarId = car.Id });
        var released = await service.ReleaseAsync(assignment.Id);

        Assert.Equal(ParkingStatus.Released, released.Status);
        Assert.NotNull(released.ReleasedDate);

        var spot = await context.ParkingSpots.SingleAsync(s => s.Id == assignment.ParkingSpotId);
        Assert.False(spot.IsOccupied);

        // History is preserved.
        Assert.Equal(1, await context.ParkingAssignments.CountAsync());
    }

    [Fact]
    public async Task ReleaseAsync_AlreadyReleased_ThrowsBusinessRule()
    {
        await using var context = TestHelpers.CreateContext();
        var (car, _) = await SeedCarAndPlaceAsync(context);
        var service = CreateService(context);

        var assignment = await service.AssignAsync(new CreateParkingAssignmentDto { CarId = car.Id });
        await service.ReleaseAsync(assignment.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.ReleaseAsync(assignment.Id));
    }

    [Fact]
    public async Task AssignAsync_AfterRelease_CanParkAgain()
    {
        await using var context = TestHelpers.CreateContext();
        var (car, _) = await SeedCarAndPlaceAsync(context);
        var service = CreateService(context);

        var first = await service.AssignAsync(new CreateParkingAssignmentDto { CarId = car.Id });
        await service.ReleaseAsync(first.Id);
        var second = await service.AssignAsync(new CreateParkingAssignmentDto { CarId = car.Id });

        Assert.Equal(ParkingStatus.Active, second.Status);
        Assert.Equal(2, await context.ParkingAssignments.CountAsync());
    }

    [Fact]
    public async Task DeleteAsync_ActiveAssignment_ThrowsBusinessRule()
    {
        await using var context = TestHelpers.CreateContext();
        var (car, _) = await SeedCarAndPlaceAsync(context);
        var service = CreateService(context);

        var assignment = await service.AssignAsync(new CreateParkingAssignmentDto { CarId = car.Id });

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(assignment.Id));
    }
}
