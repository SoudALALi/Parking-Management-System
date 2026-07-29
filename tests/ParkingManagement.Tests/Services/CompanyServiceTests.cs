using Microsoft.Extensions.Logging.Abstractions;
using ParkingManagement.Application.Common.Exceptions;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Companies;
using ParkingManagement.Application.Services;
using ParkingManagement.Domain.Constants;
using ParkingManagement.Tests.TestUtilities;
using Xunit;

namespace ParkingManagement.Tests.Services;

public class CompanyServiceTests
{
    private static CompanyService CreateService(
        Persistence.Context.ApplicationDbContext context,
        FakeCurrentUserService? currentUser = null)
    {
        return new CompanyService(
            TestHelpers.CreateUnitOfWork(context),
            TestHelpers.CreateMapper(),
            currentUser ?? new FakeCurrentUserService(),
            NullLogger<CompanyService>.Instance);
    }

    [Fact]
    public async Task CreateAsync_CreatesCompany()
    {
        await using var context = TestHelpers.CreateContext();
        var service = CreateService(context);

        var result = await service.CreateAsync(new CreateCompanyDto
        {
            Name = "Acme",
            MonthlyFee = 20m,
            ContactEmail = "acme@example.com",
            ContactPhone = "+1-555-0101"
        });

        Assert.True(result.Id > 0);
        Assert.Equal("Acme", result.Name);
        Assert.True(result.IsActive);
        Assert.Single(context.Companies);
    }

    [Fact]
    public async Task CreateAsync_DuplicateName_Throws()
    {
        await using var context = TestHelpers.CreateContext();
        context.Companies.Add(TestHelpers.CreateCompany());
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<ConflictException>(() => service.CreateAsync(new CreateCompanyDto
        {
            Name = "Test Company 1",
            MonthlyFee = 20m,
            ContactEmail = "x@example.com",
            ContactPhone = "+1-555-0102"
        }));
    }

    [Fact]
    public async Task GetAllAsync_SupportsSearchAndPaging()
    {
        await using var context = TestHelpers.CreateContext();
        for (var i = 1; i <= 5; i++)
        {
            context.Companies.Add(TestHelpers.CreateCompany(i));
        }

        await context.SaveChangesAsync();
        var service = CreateService(context);

        var page = await service.GetAllAsync(new CompanyQueryParameters { PageNumber = 1, PageSize = 2 });
        Assert.Equal(5, page.TotalCount);
        Assert.Equal(2, page.Items.Count);
        Assert.Equal(3, page.TotalPages);

        var searched = await service.GetAllAsync(new CompanyQueryParameters { Search = "Company 3" });
        Assert.Single(searched.Items);
    }

    [Fact]
    public async Task GetByIdAsync_Missing_ThrowsNotFound()
    {
        await using var context = TestHelpers.CreateContext();
        var service = CreateService(context);

        await Assert.ThrowsAsync<NotFoundException>(() => service.GetByIdAsync(999));
    }

    [Fact]
    public async Task DeleteAsync_WithEmployees_ThrowsBusinessRule()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        context.Employees.Add(TestHelpers.CreateEmployee(company));
        await context.SaveChangesAsync();

        var service = CreateService(context);

        await Assert.ThrowsAsync<BusinessRuleException>(() => service.DeleteAsync(company.Id));
    }

    [Fact]
    public async Task GetByIdAsync_CompanyScopedUser_CannotAccessOtherCompany()
    {
        await using var context = TestHelpers.CreateContext();
        var company1 = TestHelpers.CreateCompany(1);
        var company2 = TestHelpers.CreateCompany(2);
        context.Companies.AddRange(company1, company2);
        await context.SaveChangesAsync();

        var scopedUser = new FakeCurrentUserService
        {
            Roles = [AppRoles.CompanyUser],
            CompanyId = company1.Id
        };
        var service = CreateService(context, scopedUser);

        await Assert.ThrowsAsync<ForbiddenAccessException>(() => service.GetByIdAsync(company2.Id));

        var own = await service.GetByIdAsync(company1.Id);
        Assert.Equal(company1.Id, own.Id);
    }

    [Fact]
    public async Task GetAllAsync_CompanyScopedUser_SeesOnlyOwnCompany()
    {
        await using var context = TestHelpers.CreateContext();
        var company1 = TestHelpers.CreateCompany(1);
        var company2 = TestHelpers.CreateCompany(2);
        context.Companies.AddRange(company1, company2);
        await context.SaveChangesAsync();

        var scopedUser = new FakeCurrentUserService
        {
            Roles = [AppRoles.CompanyUser],
            CompanyId = company1.Id
        };
        var service = CreateService(context, scopedUser);

        var result = await service.GetAllAsync(new CompanyQueryParameters());
        Assert.Single(result.Items);
        Assert.Equal(company1.Id, result.Items.First().Id);
    }

    [Fact]
    public async Task UpdateAsync_UpdatesFields()
    {
        await using var context = TestHelpers.CreateContext();
        var company = TestHelpers.CreateCompany();
        context.Companies.Add(company);
        await context.SaveChangesAsync();

        var service = CreateService(context);
        var updated = await service.UpdateAsync(company.Id, new UpdateCompanyDto
        {
            Name = "Renamed Co",
            MonthlyFee = 25m,
            ContactEmail = "new@example.com",
            ContactPhone = "+1-555-0103",
            IsActive = false
        });

        Assert.Equal("Renamed Co", updated.Name);
        Assert.Equal(25m, updated.MonthlyFee);
        Assert.False(updated.IsActive);
    }
}
