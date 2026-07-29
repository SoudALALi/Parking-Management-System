using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.DTOs.Cars;
using ParkingManagement.Application.Services;
using ParkingManagement.Tests.TestUtilities;
using Xunit;

namespace ParkingManagement.Tests.Services;

public class CarServiceTests
{
    private static CarService CreateService(Persistence.Context.ApplicationDbContext context)
    {
        return new CarService(
            TestHelpers.CreateUnitOfWork(context),
            TestHelpers.CreateMapper(),
            new FakeCurrentUserService(),
            NullLogger<CarService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_CreatesCarAndSyncsEmployeeCarId()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var employee = TestHelpers.CreateEmployee(company);
        context.Employees.Add(employee);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var result = await service.CreateAsync(new CreateCarDto
        {
            PlateNumber = "NEW-0001",
            Manufacturer = "Honda",
            Model = "Civic",
            Year = 2023,
            Color = "Blue",
            CompanyId = company.Id,
            EmployeeId = employee.Id
        });

        Assert.True(result.Id > 0);

        var storedEmployee = await context.Employees.SingleAsync(e => e.Id == employee.Id);
        Assert.Equal(result.Id, storedEmployee.CarId);
    }

    [Fact]
    public async Task CreateAsync_DuplicatePlate_ThrowsConflict()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var employee1 = TestHelpers.CreateEmployee(company, 1);
        var employee2 = TestHelpers.CreateEmployee(company, 2);
        context.Cars.Add(TestHelpers.CreateCar(company, employee1, 1));
        context.Employees.Add(employee2);
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(new CreateCarDto
        {
            PlateNumber = "TST-1001",
            Manufacturer = "Honda",
            Model = "Civic",
            Year = 2023,
            Color = "Blue",
            CompanyId = company.Id,
            EmployeeId = employee2.Id
        }));
    }

    [Fact]
    public async Task CreateAsync_EmployeeAlreadyHasCar_ThrowsBusinessRule()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var employee = TestHelpers.CreateEmployee(company);
        context.Cars.Add(TestHelpers.CreateCar(company, employee));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new CreateCarDto
        {
            PlateNumber = "NEW-0002",
            Manufacturer = "Ford",
            Model = "Focus",
            Year = 2021,
            Color = "Red",
            CompanyId = company.Id,
            EmployeeId = employee.Id
        }));
    }

    [Fact]
    public async Task CreateAsync_EmployeeFromOtherCompany_ThrowsBusinessRule()
    {
        await using var context = TestHelpers.CreateContext();
        var company1 = TestHelpers.CreateCompany(1);
        var company2 = TestHelpers.CreateCompany(2);
        var employee = TestHelpers.CreateEmployee(company2);
        context.Companies.Add(company1);
        context.Employees.Add(employee);
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.CreateAsync(new CreateCarDto
        {
            PlateNumber = "NEW-0003",
            Manufacturer = "Kia",
            Model = "Rio",
            Year = 2020,
            Color = "Black",
            CompanyId = company1.Id,
            EmployeeId = employee.Id
        }));
    }

    [Fact]
    public async Task UpdateAsync_ReassignEmployee_SyncsBothEmployees()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var employee1 = TestHelpers.CreateEmployee(company, 1);
        var employee2 = TestHelpers.CreateEmployee(company, 2);
        var car = TestHelpers.CreateCar(company, employee1);
        context.Cars.Add(car);
        context.Employees.Add(employee2);
        await context.SaveChangesAsync();

        employee1.CarId = car.Id;
        await context.SaveChangesAsync();

        var service = CreateService(context);
        await service.UpdateAsync(car.Id, new UpdateCarDto
        {
            PlateNumber = car.PlateNumber,
            Manufacturer = car.Manufacturer,
            Model = car.Model,
            Year = car.Year,
            Color = car.Color,
            EmployeeId = employee2.Id,
            IsActive = true
        });

        var stored1 = await context.Employees.SingleAsync(e => e.Id == employee1.Id);
        var stored2 = await context.Employees.SingleAsync(e => e.Id == employee2.Id);
        Assert.Null(stored1.CarId);
        Assert.Equal(car.Id, stored2.CarId);
    }

    [Fact]
    public async Task DeleteAsync_ActivelyParkedCar_ThrowsBusinessRule()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var employee = TestHelpers.CreateEmployee(company);
        var car = TestHelpers.CreateCar(company, employee);
        var place = TestHelpers.CreateParkingPlace();
        context.Cars.Add(car);
        context.ParkingPlaces.Add(place);
        await context.SaveChangesAsync();

        context.ParkingAssignments.Add(new Domain.Entities.ParkingAssignment
        {
            CarId = car.Id,
            ParkingSpotId = place.ParkingSpots.First().Id,
            AssignedDate = DateTime.UtcNow,
            Status = Domain.Enums.ParkingStatus.Active
        });
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(car.Id));
    }
}
