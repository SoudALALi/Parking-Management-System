using AutoMapper;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Application.Mappings;
using ParkingManagement.Domain.Constants;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Enums;
using ParkingManagement.Persistence.Context;
using ParkingManagement.Persistence.Repositories;

namespace ParkingManagement.Tests.TestUtilities;

/// <summary>Creates isolated in-memory database contexts and common fixtures.</summary>
public static class TestHelpers
{
    public static ApplicationDbContext CreateContext()
    {
        var options = new DbContextOptionsBuilder<ApplicationDbContext>()
            .UseInMemoryDatabase($"parking-tests-{Guid.NewGuid()}")
            .EnableSensitiveDataLogging()
            .Options;

        return new ApplicationDbContext(options);
    }

    public static UnitOfWork CreateUnitOfWork(ApplicationDbContext context) => new(context);

    public static IMapper CreateMapper()
    {
        var configuration = new MapperConfiguration(
            cfg => cfg.AddProfile<MappingProfile>(),
            NullLoggerFactory.Instance);

        return configuration.CreateMapper();
    }

    public static Company CreateCompany(int suffix = 1) => new()
    {
        Name = $"Test Company {suffix}",
        MonthlyFee = ParkingConstants.MonthlyFeePerCar,
        ContactEmail = $"contact{suffix}@test.example.com",
        ContactPhone = "+1-555-0100",
        IsActive = true
    };

    public static Employee CreateEmployee(Company company, int suffix = 1) => new()
    {
        FullName = $"Employee {suffix}",
        Email = $"employee{suffix}@test.example.com",
        Phone = "+1-555-0200",
        Gender = Gender.Male,
        ShiftType = ShiftType.Morning,
        Company = company,
        IsActive = true
    };

    public static Car CreateCar(Company company, Employee employee, int suffix = 1) => new()
    {
        PlateNumber = $"TST-{1000 + suffix}",
        Manufacturer = "Toyota",
        Model = "Corolla",
        Year = 2022,
        Color = "White",
        Company = company,
        Employee = employee,
        IsActive = true
    };

    public static ParkingPlace CreateParkingPlace(int spots = 3, int suffix = 1)
    {
        var place = new ParkingPlace { Name = $"Test Place {suffix}", Capacity = spots };
        for (var i = 1; i <= spots; i++)
        {
            place.ParkingSpots.Add(new ParkingSpot { SpotNumber = i, IsOccupied = false });
        }

        return place;
    }
}

/// <summary>Configurable stand-in for the authenticated caller.</summary>
public class FakeCurrentUserService : ICurrentUserService
{
    public string? UserId { get; set; } = "test-user";

    public string? UserName { get; set; } = "tester";

    public IReadOnlyCollection<string> Roles { get; set; } = [AppRoles.Admin];

    public int? CompanyId { get; set; }

    public bool IsAuthenticated { get; set; } = true;

    public bool IsInRole(string role) => Roles.Contains(role);

    public bool IsCompanyScoped =>
        IsInRole(AppRoles.CompanyUser) && !IsInRole(AppRoles.Admin) && !IsInRole(AppRoles.Manager);
}
