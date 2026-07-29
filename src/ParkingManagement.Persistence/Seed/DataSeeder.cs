using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using ParkingManagement.Domain.Constants;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Enums;
using ParkingManagement.Persistence.Context;
using ParkingManagement.Persistence.Identity;

namespace ParkingManagement.Persistence.Seed;

/// <summary>
/// Seeds roles, default users and the full sample data set:
/// 6 parking places, 300 spots, 8 companies, 20–30 employees per company,
/// cars for most employees, sample parking assignments and monthly payments.
/// Idempotent — safe to run on every startup.
/// </summary>
public class DataSeeder(
    ApplicationDbContext context,
    UserManager<ApplicationUser> userManager,
    RoleManager<ApplicationRole> roleManager,
    ILogger<DataSeeder> logger)
{
    // Fixed seed keeps generated data stable across environments.
    private readonly Random _random = new(20260101);

    private static readonly string[] FirstNames =
    [
        "James", "Mary", "John", "Patricia", "Robert", "Jennifer", "Michael", "Linda",
        "William", "Elizabeth", "David", "Barbara", "Richard", "Susan", "Joseph", "Jessica",
        "Thomas", "Sarah", "Charles", "Karen", "Omar", "Layla", "Ali", "Nour",
        "Hassan", "Amira", "Khalid", "Rania", "Sami", "Dana"
    ];

    private static readonly string[] LastNames =
    [
        "Smith", "Johnson", "Williams", "Brown", "Jones", "Garcia", "Miller", "Davis",
        "Rodriguez", "Martinez", "Hernandez", "Lopez", "Wilson", "Anderson", "Thomas",
        "Taylor", "Moore", "Jackson", "Martin", "Lee", "Haddad", "Khoury", "Nasser",
        "Saleh", "Aziz", "Farah", "Mansour", "Sayegh", "Khalil", "Barakat"
    ];

    private static readonly (string Manufacturer, string[] Models)[] CarCatalog =
    [
        ("Toyota", ["Corolla", "Camry", "RAV4", "Yaris"]),
        ("Honda", ["Civic", "Accord", "CR-V"]),
        ("Ford", ["Focus", "Fusion", "Escape"]),
        ("Hyundai", ["Elantra", "Sonata", "Tucson"]),
        ("Kia", ["Rio", "Sportage", "Cerato"]),
        ("Nissan", ["Altima", "Sentra", "Qashqai"]),
        ("Volkswagen", ["Golf", "Passat", "Tiguan"]),
        ("BMW", ["320i", "X3", "520i"])
    ];

    private static readonly string[] Colors =
        ["White", "Black", "Silver", "Gray", "Blue", "Red", "Green", "Brown"];

    private static readonly string[] CompanyNames =
    [
        "Acme Logistics", "BlueWave Technologies", "Cedar Consulting", "Delta Manufacturing",
        "Eastline Media", "Falcon Financial", "GreenField Energy", "Horizon Health"
    ];

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        await SeedRolesAsync();
        await SeedParkingPlacesAsync(cancellationToken);
        await SeedCompaniesAsync(cancellationToken);
        await SeedEmployeesAndCarsAsync(cancellationToken);
        await SeedDefaultUsersAsync();
        await SeedParkingAssignmentsAsync(cancellationToken);
        await SeedMonthlyPaymentsAsync(cancellationToken);

        logger.LogInformation("Database seeding completed");
    }

    private async Task SeedRolesAsync()
    {
        foreach (var roleName in AppRoles.All)
        {
            if (!await roleManager.RoleExistsAsync(roleName))
            {
                await roleManager.CreateAsync(new ApplicationRole(roleName)
                {
                    Description = $"{roleName} role"
                });
                logger.LogInformation("Seeded role {Role}", roleName);
            }
        }
    }

    private async Task SeedParkingPlacesAsync(CancellationToken cancellationToken)
    {
        if (await context.ParkingPlaces.AnyAsync(cancellationToken))
        {
            return;
        }

        for (var placeIndex = 1; placeIndex <= ParkingConstants.ParkingPlaceCount; placeIndex++)
        {
            var place = new ParkingPlace
            {
                Name = $"Parking Place {(char)('A' + placeIndex - 1)}",
                Capacity = ParkingConstants.SpotsPerPlace
            };

            for (var spotNumber = 1; spotNumber <= ParkingConstants.SpotsPerPlace; spotNumber++)
            {
                place.ParkingSpots.Add(new ParkingSpot { SpotNumber = spotNumber, IsOccupied = false });
            }

            context.ParkingPlaces.Add(place);
        }

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded {Places} parking places with {Spots} spots",
            ParkingConstants.ParkingPlaceCount, ParkingConstants.TotalSpots);
    }

    private async Task SeedCompaniesAsync(CancellationToken cancellationToken)
    {
        if (await context.Companies.AnyAsync(cancellationToken))
        {
            return;
        }

        for (var i = 0; i < CompanyNames.Length; i++)
        {
            var domain = CompanyNames[i].Replace(" ", "").ToLowerInvariant();
            context.Companies.Add(new Company
            {
                Name = CompanyNames[i],
                MonthlyFee = ParkingConstants.MonthlyFeePerCar,
                ContactEmail = $"contact@{domain}.example.com",
                ContactPhone = $"+1-555-01{i:00}",
                IsActive = true
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded {Count} companies", CompanyNames.Length);
    }

    private async Task SeedEmployeesAndCarsAsync(CancellationToken cancellationToken)
    {
        if (await context.Employees.AnyAsync(cancellationToken))
        {
            return;
        }

        var companies = await context.Companies.OrderBy(c => c.Id).ToListAsync(cancellationToken);
        var plateCounter = 1000;

        foreach (var company in companies)
        {
            var employeeCount = _random.Next(20, 31); // 20–30 employees per company
            var domain = company.Name.Replace(" ", "").ToLowerInvariant();

            for (var i = 0; i < employeeCount; i++)
            {
                var firstName = FirstNames[_random.Next(FirstNames.Length)];
                var lastName = LastNames[_random.Next(LastNames.Length)];

                var employee = new Employee
                {
                    FullName = $"{firstName} {lastName}",
                    Email = $"{firstName.ToLowerInvariant()}.{lastName.ToLowerInvariant()}{i + 1}@{domain}.example.com",
                    Phone = $"+1-555-{_random.Next(1000, 9999)}",
                    Gender = _random.Next(2) == 0 ? Gender.Male : Gender.Female,
                    ShiftType = _random.Next(4) < 3 ? ShiftType.Morning : ShiftType.Night,
                    Company = company,
                    IsActive = true
                };
                context.Employees.Add(employee);

                // Roughly 70% of employees have an assigned car.
                if (_random.Next(10) < 7)
                {
                    var (manufacturer, models) = CarCatalog[_random.Next(CarCatalog.Length)];
                    var car = new Car
                    {
                        PlateNumber = $"PMS-{plateCounter++}",
                        Manufacturer = manufacturer,
                        Model = models[_random.Next(models.Length)],
                        Year = _random.Next(2015, 2027),
                        Color = Colors[_random.Next(Colors.Length)],
                        Company = company,
                        Employee = employee,
                        IsActive = true
                    };
                    context.Cars.Add(car);
                }
            }
        }

        await context.SaveChangesAsync(cancellationToken);

        // Sync the denormalized Employee.CarId column with the authoritative Car.EmployeeId FK.
        var cars = await context.Cars.ToListAsync(cancellationToken);
        var employeesById = await context.Employees.ToDictionaryAsync(e => e.Id, cancellationToken);
        foreach (var car in cars)
        {
            employeesById[car.EmployeeId].CarId = car.Id;
        }

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded {Employees} employees and {Cars} cars",
            employeesById.Count, cars.Count);
    }

    private async Task SeedDefaultUsersAsync()
    {
        var firstCompanyId = await context.Companies.OrderBy(c => c.Id).Select(c => c.Id).FirstAsync();

        await CreateUserAsync("admin", "admin@parking.example.com", "Admin123!", "System Administrator", AppRoles.Admin, null);
        await CreateUserAsync("manager", "manager@parking.example.com", "Manager123!", "Parking Manager", AppRoles.Manager, null);
        await CreateUserAsync("companyuser", "companyuser@parking.example.com", "Company123!", "Company User", AppRoles.CompanyUser, firstCompanyId);
    }

    private async Task CreateUserAsync(string userName, string email, string password, string fullName, string role, int? companyId)
    {
        if (await userManager.FindByNameAsync(userName) is not null)
        {
            return;
        }

        var user = new ApplicationUser
        {
            UserName = userName,
            Email = email,
            EmailConfirmed = true,
            FullName = fullName,
            CompanyId = companyId,
            IsActive = true
        };

        var result = await userManager.CreateAsync(user, password);
        if (result.Succeeded)
        {
            await userManager.AddToRoleAsync(user, role);
            logger.LogInformation("Seeded user {UserName} with role {Role}", userName, role);
        }
        else
        {
            logger.LogWarning("Failed to seed user {UserName}: {Errors}",
                userName, string.Join("; ", result.Errors.Select(e => e.Description)));
        }
    }

    private async Task SeedParkingAssignmentsAsync(CancellationToken cancellationToken)
    {
        if (await context.ParkingAssignments.AnyAsync(cancellationToken))
        {
            return;
        }

        var cars = await context.Cars.OrderBy(c => c.Id).ToListAsync(cancellationToken);
        var freeSpots = await context.ParkingSpots
            .OrderBy(s => s.ParkingPlaceId).ThenBy(s => s.SpotNumber)
            .ToListAsync(cancellationToken);

        var now = DateTime.UtcNow;
        var spotIndex = 0;

        // Historical (released) assignments for the last few days.
        foreach (var car in cars.Take(80))
        {
            var daysAgo = _random.Next(2, 10);
            var assigned = now.AddDays(-daysAgo).AddHours(_random.Next(6, 10));
            context.ParkingAssignments.Add(new ParkingAssignment
            {
                Car = car,
                ParkingSpot = freeSpots[_random.Next(freeSpots.Count)],
                AssignedDate = assigned,
                ReleasedDate = assigned.AddHours(_random.Next(6, 12)),
                Status = ParkingStatus.Released
            });
        }

        // Active assignments: roughly two thirds of the cars are currently parked.
        foreach (var car in cars.Where((_, i) => i % 3 != 0))
        {
            if (spotIndex >= freeSpots.Count)
            {
                break;
            }

            var spot = freeSpots[spotIndex++];
            spot.IsOccupied = true;
            context.ParkingAssignments.Add(new ParkingAssignment
            {
                Car = car,
                ParkingSpot = spot,
                AssignedDate = now.AddHours(-_random.Next(1, 9)),
                Status = ParkingStatus.Active
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded parking assignments ({Active} active)", spotIndex);
    }

    private async Task SeedMonthlyPaymentsAsync(CancellationToken cancellationToken)
    {
        if (await context.MonthlyPayments.AnyAsync(cancellationToken))
        {
            return;
        }

        var cars = await context.Cars.Include(c => c.Company).ToListAsync(cancellationToken);
        var now = DateTime.UtcNow;
        var currentMonth = new DateTime(now.Year, now.Month, 1, 0, 0, 0, DateTimeKind.Utc);

        foreach (var car in cars)
        {
            // Two past months: paid. Current month: mostly pending, some paid, a few overdue.
            for (var offset = 2; offset >= 1; offset--)
            {
                var month = currentMonth.AddMonths(-offset);
                context.MonthlyPayments.Add(new MonthlyPayment
                {
                    Car = car,
                    CompanyId = car.CompanyId,
                    Month = month,
                    Amount = car.Company.MonthlyFee,
                    Status = PaymentStatus.Paid,
                    PaymentDate = month.AddDays(_random.Next(1, 10))
                });
            }

            var roll = _random.Next(10);
            context.MonthlyPayments.Add(new MonthlyPayment
            {
                Car = car,
                CompanyId = car.CompanyId,
                Month = currentMonth,
                Amount = car.Company.MonthlyFee,
                Status = roll < 4 ? PaymentStatus.Paid : roll < 9 ? PaymentStatus.Pending : PaymentStatus.Overdue,
                PaymentDate = roll < 4 ? currentMonth.AddDays(_random.Next(1, 10)) : null
            });
        }

        await context.SaveChangesAsync(cancellationToken);
        logger.LogInformation("Seeded monthly payments for {Cars} cars", cars.Count);
    }
}
