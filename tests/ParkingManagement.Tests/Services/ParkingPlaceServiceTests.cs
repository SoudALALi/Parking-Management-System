using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.DTOs.Parking;
using ParkingManagement.Application.Services;
using ParkingManagement.Persistence.Context;
using ParkingManagement.Tests.TestUtilities;
using Xunit;

namespace ParkingManagement.Tests.Services;

public class ParkingPlaceServiceTests
{
    private static ParkingPlaceService CreateService(ApplicationDbContext context)
    {
        return new ParkingPlaceService(
            TestHelpers.CreateUnitOfWork(context),
            TestHelpers.CreateMapper(),
            NullLogger<ParkingPlaceService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_AutoCreatesSpotsMatchingCapacity()
    {
        await using var context = TestHelpers.CreateContext();
        var service = CreateService(context);

        var result = await service.CreateAsync(new CreateParkingPlaceDto { Name = "North Lot", Capacity = 50 });

        Assert.Equal(50, result.TotalSpots);
        Assert.Equal(50, result.AvailableSpots);
        Assert.Equal(50, await context.ParkingSpots.CountAsync(s => s.ParkingPlaceId == result.Id));
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_ThrowsConflict()
    {
        await using var context = TestHelpers.CreateContext();
        var service = CreateService(context);
        await service.CreateAsync(new CreateParkingPlaceDto { Name = "North Lot", Capacity = 5 });

        await Assert.ThrowsAsync<ConflictException>(() =>
            service.CreateAsync(new CreateParkingPlaceDto { Name = "North Lot", Capacity = 5 }));
    }

    [Fact]
    public async Task UpdateAsync_IncreasingCapacity_AddsSpots()
    {
        await using var context = TestHelpers.CreateContext();
        var service = CreateService(context);
        var place = await service.CreateAsync(new CreateParkingPlaceDto { Name = "Lot", Capacity = 3 });

        var updated = await service.UpdateAsync(place.Id, new UpdateParkingPlaceDto { Name = "Lot", Capacity = 5 });

        Assert.Equal(5, updated.TotalSpots);
    }

    [Fact]
    public async Task UpdateAsync_ReducingCapacityBelowOccupiedSpots_Throws()
    {
        await using var context = TestHelpers.CreateContext();
        var service = CreateService(context);
        var place = await service.CreateAsync(new CreateParkingPlaceDto { Name = "Lot", Capacity = 2 });

        // Occupy the highest-numbered spot so the reduction would remove it.
        var lastSpot = await context.ParkingSpots
            .Where(s => s.ParkingPlaceId == place.Id)
            .OrderByDescending(s => s.SpotNumber)
            .FirstAsync();
        lastSpot.IsOccupied = true;
        await context.SaveChangesAsync();

        await Assert.ThrowsAsync<BusinessRuleException>(() =>
            service.UpdateAsync(place.Id, new UpdateParkingPlaceDto { Name = "Lot", Capacity = 1 }));
    }
}
