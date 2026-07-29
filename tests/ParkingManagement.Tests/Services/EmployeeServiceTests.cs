using Microsoft.Extensions.Logging.Abstractions;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.DTOs.Employees;
using ParkingManagement.Application.Services;
using ParkingManagement.Domain.Enums;
using ParkingManagement.Tests.TestUtilities;
using Xunit;

namespace ParkingManagement.Tests.Services;

public class EmployeeServiceTests
{
    private static EmployeeService CreateService(Persistence.Context.ApplicationDbContext context)
    {
        return new EmployeeService(
            TestHelpers.CreateUnitOfWork(context),
            TestHelpers.CreateMapper(),
            new FakeCurrentUserService(),
            NullLogger<EmployeeService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_CreatesEmployee()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        context.Companies.Add(company);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var result = await service.CreateAsync(new CreateEmployeeDto
        {
            FullName = "Jane Doe",
            Email = "jane.doe@test.example.com",
            Phone = "+1-555-0201",
            Gender = Gender.Female,
            ShiftType = ShiftType.Night,
            CompanyId = company.Id
        });

        Assert.True(result.Id > 0);
        Assert.Equal(company.Id, result.CompanyId);
        Assert.Equal("Test Company 1", result.CompanyName);
    }

    [Fact]
    public async Task CreateAsync_DuplicateEmail_ThrowsConflict()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        context.Employees.Add(TestHelpers.CreateEmployee(company));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(new CreateEmployeeDto
        {
            FullName = "Duplicate Email",
            Email = "employee1@test.example.com",
            Phone = "+1-555-0202",
            Gender = Gender.Male,
            ShiftType = ShiftType.Morning,
            CompanyId = company.Id
        }));
    }

    [Fact]
    public async Task CreateAsync_UnknownCompany_ThrowsNotFound()
    {
        await using var context = TestHelpers.CreateContext();
        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.CreateAsync(new CreateEmployeeDto
        {
            FullName = "No Company",
            Email = "nocompany@test.example.com",
            Phone = "+1-555-0203",
            Gender = Gender.Male,
            ShiftType = ShiftType.Morning,
            CompanyId = 12345
        }));
    }

    [Fact]
    public async Task DeleteAsync_EmployeeWithCar_ThrowsBusinessRule()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var employee = TestHelpers.CreateEmployee(company);
        context.Cars.Add(TestHelpers.CreateCar(company, employee));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(employee.Id));
    }

    [Fact]
    public async Task UpdateAsync_MoveCompanyWithCar_ThrowsBusinessRule()
    {
        await using var context = TestHelpers.CreateContext();
        var company1 = TestHelpers.CreateCompany(1);
        var company2 = TestHelpers.CreateCompany(2);
        var employee = TestHelpers.CreateEmployee(company1);
        var car = TestHelpers.CreateCar(company1, employee);
        context.Companies.Add(company2);
        context.Cars.Add(car);
        await context.SaveChangesAsync();

        employee.CarId = car.Id;
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.UpdateAsync(employee.Id, new UpdateEmployeeDto
        {
            FullName = employee.FullName,
            Email = employee.Email,
            Phone = employee.Phone,
            Gender = employee.Gender,
            ShiftType = employee.ShiftType,
            CompanyId = company2.Id
        }));
    }
}
