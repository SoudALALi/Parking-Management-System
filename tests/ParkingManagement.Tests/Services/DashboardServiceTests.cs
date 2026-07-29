using ParkingManagement.Application.Services;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Enums;
using ParkingManagement.Tests.TestUtilities;
using Xunit;

namespace ParkingManagement.Tests.Services;

public class DashboardServiceTests
{
    [Fact]
    public async Task GetSummaryAsync_ComputesCountsAndOccupancy()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var employee = TestHelpers.CreateEmployee(company);
        var car = TestHelpers.CreateCar(company, employee);
        var place = TestHelpers.CreateParkingPlace(4);
        place.ParkingSpots.First().IsOccupied = true;
        context.Cars.Add(car);
        context.ParkingPlaces.Add(place);
        await context.SaveChangesAsync();

        var now = DateTime.UtcNow;
        var currentMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);
        context.MonthlyPayments.Add(new MonthlyPayment
        {
            CarId = car.Id,
            CompanyId = company.Id,
            Month = currentMonth,
            Amount = 20m,
            Status = PaymentStatus.Paid,
            PaymentDate = now
        });
        await context.SaveChangesAsync();

        var service = new DashboardService(TestHelpers.CreateUnitOfWork(context));
        var summary = await service.GetSummaryAsync();

        Assert.Equal(1, summary.TotalCompanies);
        Assert.Equal(1, summary.TotalEmployees);
        Assert.Equal(1, summary.TotalCars);
        Assert.Equal(1, summary.TotalParkingPlaces);
        Assert.Equal(4, summary.TotalParkingSpots);
        Assert.Equal(1, summary.OccupiedParkingSpots);
        Assert.Equal(3, summary.AvailableParkingSpots);
        Assert.Equal(25.0, summary.OccupancyPercentage);
        Assert.Equal(20m, summary.MonthlyRevenue);
        Assert.Equal(1, summary.PaidPayments);
        Assert.Equal(0, summary.PendingPayments);
    }

    [Fact]
    public async Task GetParkingUtilizationAsync_ReturnsPerPlaceStats()
    {
        await using var context = TestHelpers.CreateContext();
        var place1 = TestHelpers.CreateParkingPlace(2, 1);
        var place2 = TestHelpers.CreateParkingPlace(2, 2);
        place1.ParkingSpots.First().IsOccupied = true;
        context.ParkingPlaces.AddRange(place1, place2);
        await context.SaveChangesAsync();

        var service = new DashboardService(TestHelpers.CreateUnitOfWork(context));
        var utilization = await service.GetParkingUtilizationAsync();

        Assert.Equal(2, utilization.Count);
        var first = utilization.First(u => u.ParkingPlaceId == place1.Id);
        Assert.Equal(50.0, first.UtilizationPercentage);
        Assert.Equal(1, first.AvailableSpots);
    }
}
