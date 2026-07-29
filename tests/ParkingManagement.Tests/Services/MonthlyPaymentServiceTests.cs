using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.DTOs.Payments;
using ParkingManagement.Application.Services;
using ParkingManagement.Domain.Enums;
using ParkingManagement.Persistence.Context;
using ParkingManagement.Tests.TestUtilities;
using Xunit;

namespace ParkingManagement.Tests.Services;

public class MonthlyPaymentServiceTests
{
    private static MonthlyPaymentService CreateService(ApplicationDbContext context)
    {
        return new MonthlyPaymentService(
            TestHelpers.CreateUnitOfWork(context),
            TestHelpers.CreateMapper(),
            new FakeCurrentUserService(),
            NullLogger<MonthlyPaymentService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_Creates20DollarPendingPayment()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var car = TestHelpers.CreateCar(company, TestHelpers.CreateEmployee(company));
        context.Cars.Add(car);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var result = await service.CreateAsync(new CreateMonthlyPaymentDto
        {
            CarId = car.Id,
            Year = 2026,
            Month = 7
        });

        Assert.Equal(20m, result.Amount);
        Assert.Equal(PaymentStatus.Pending, result.Status);
        Assert.Equal(new DateTime(2026, 7, 1), result.Month.Date);
        Assert.Equal(company.Id, result.CompanyId);
    }

    [Fact]
    public async Task CreateAsync_DuplicateCarAndMonth_ThrowsConflict()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var car = TestHelpers.CreateCar(company, TestHelpers.CreateEmployee(company));
        context.Cars.Add(car);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var dto = new CreateMonthlyPaymentDto { CarId = car.Id, Year = 2026, Month = 7 };

        await service.CreateAsync(dto);

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(dto));
    }

    [Fact]
    public async Task MarkAsPaidAsync_SetsStatusAndDate()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var car = TestHelpers.CreateCar(company, TestHelpers.CreateEmployee(company));
        context.Cars.Add(car);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var payment = await service.CreateAsync(new CreateMonthlyPaymentDto { CarId = car.Id, Year = 2026, Month = 7 });

        var paid = await service.MarkAsPaidAsync(payment.Id);
        Assert.Equal(PaymentStatus.Paid, paid.Status);
        Assert.NotNull(paid.PaymentDate);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.MarkAsPaidAsync(payment.Id));
    }

    [Fact]
    public async Task GenerateMonthlyPaymentsAsync_CreatesPaymentsForActiveCarsOnly_AndIsIdempotent()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var employee1 = TestHelpers.CreateEmployee(company, 1);
        var employee2 = TestHelpers.CreateEmployee(company, 2);
        var employee3 = TestHelpers.CreateEmployee(company, 3);
        var activeCar1 = TestHelpers.CreateCar(company, employee1, 1);
        var activeCar2 = TestHelpers.CreateCar(company, employee2, 2);
        var inactiveCar = TestHelpers.CreateCar(company, employee3, 3);
        inactiveCar.IsActive = false;
        context.Cars.AddRange(activeCar1, activeCar2, inactiveCar);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var dto = new GeneratePaymentsDto { Year = 2026, Month = 8 };

        var created = await service.GenerateMonthlyPaymentsAsync(dto);
        Assert.Equal(2, created);

        var repeat = await service.GenerateMonthlyPaymentsAsync(dto);
        Assert.Equal(0, repeat);

        Assert.Equal(2, await context.MonthlyPayments.CountAsync());
        Assert.All(context.MonthlyPayments, p => Assert.Equal(20m, p.Amount));
    }

    [Fact]
    public async Task DeleteAsync_PaidPayment_ThrowsBusinessRule()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        var car = TestHelpers.CreateCar(company, TestHelpers.CreateEmployee(company));
        context.Cars.Add(car);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var payment = await service.CreateAsync(new CreateMonthlyPaymentDto { CarId = car.Id, Year = 2026, Month = 7 });
        await service.MarkAsPaidAsync(payment.Id);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(payment.Id));
    }
}
