using Microsoft.AspNetCore.Mvc;
using Moq;
using ParkingManagement.API.Controllers;
using ParkingManagement.Application.Common.Models;
using ParkingManagement.Application.DTOs.Auth;
using ParkingManagement.Application.DTOs.Companies;
using ParkingManagement.Application.DTOs.Parking;
using ParkingManagement.Application.Interfaces.Services;
using Xunit;

namespace ParkingManagement.Tests.Controllers;

public class CompaniesControllerTests
{
    private readonly Mock<ICompanyService> _companyService = new();

    [Fact]
    public async Task GetAll_ReturnsOkEnvelope()
    {
        var paged = new PagedResult<CompanyDto>
        {
            Items = [new CompanyDto { Id = 1, Name = "Acme" }],
            PageNumber = 1,
            PageSize = 10,
            TotalCount = 1
        };
        _companyService
            .Setup(s => s.GetAllAsync(It.IsAny<CompanyQueryParameters>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(paged);

        var controller = new CompaniesController(_companyService.Object);
        var response = await controller.GetAll(new CompanyQueryParameters(), CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        var envelope = Assert.IsType<ApiResponse<PagedResult<CompanyDto>>>(ok.Value);
        Assert.True(envelope.Success);
        Assert.Single(envelope.Data!.Items);
    }

    [Fact]
    public async Task GetById_ReturnsCompany()
    {
        _companyService
            .Setup(s => s.GetByIdAsync(7, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanyDto { Id = 7, Name = "Acme" });

        var controller = new CompaniesController(_companyService.Object);
        var response = await controller.GetById(7, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        var envelope = Assert.IsType<ApiResponse<CompanyDto>>(ok.Value);
        Assert.Equal(7, envelope.Data!.Id);
    }

    [Fact]
    public async Task Create_ReturnsCreatedAtAction()
    {
        _companyService
            .Setup(s => s.CreateAsync(It.IsAny<CreateCompanyDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new CompanyDto { Id = 3, Name = "Acme" });

        var controller = new CompaniesController(_companyService.Object);
        var response = await controller.Create(new CreateCompanyDto { Name = "Acme" }, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(response.Result);
        Assert.Equal(nameof(CompaniesController.GetById), created.ActionName);
        var envelope = Assert.IsType<ApiResponse<CompanyDto>>(created.Value);
        Assert.True(envelope.Success);
    }

    [Fact]
    public async Task Delete_CallsService()
    {
        var controller = new CompaniesController(_companyService.Object);
        var response = await controller.Delete(5, CancellationToken.None);

        Assert.IsType<OkObjectResult>(response.Result);
        _companyService.Verify(s => s.DeleteAsync(5, It.IsAny<CancellationToken>()), Times.Once);
    }
}

public class AuthControllerTests
{
    private readonly Mock<IAuthService> _authService = new();

    [Fact]
    public async Task Login_ReturnsToken()
    {
        _authService
            .Setup(s => s.LoginAsync(It.IsAny<LoginRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthResponseDto { AccessToken = "token", UserName = "admin" });

        var controller = new AuthController(_authService.Object);
        var response = await controller.Login(
            new LoginRequestDto { UserName = "admin", Password = "Admin123!" }, CancellationToken.None);

        var ok = Assert.IsType<OkObjectResult>(response.Result);
        var envelope = Assert.IsType<ApiResponse<AuthResponseDto>>(ok.Value);
        Assert.Equal("token", envelope.Data!.AccessToken);
    }

    [Fact]
    public async Task Register_DelegatesToService()
    {
        _authService
            .Setup(s => s.RegisterAsync(It.IsAny<RegisterRequestDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new AuthResponseDto { UserName = "new" });

        var controller = new AuthController(_authService.Object);
        await controller.Register(new RegisterRequestDto { UserName = "new" }, CancellationToken.None);

        _authService.Verify(s => s.RegisterAsync(
            It.Is<RegisterRequestDto>(r => r.UserName == "new"), It.IsAny<CancellationToken>()), Times.Once);
    }
}

public class ParkingAssignmentsControllerTests
{
    private readonly Mock<IParkingAssignmentService> _assignmentService = new();

    [Fact]
    public async Task Assign_ReturnsCreatedAssignment()
    {
        _assignmentService
            .Setup(s => s.AssignAsync(It.IsAny<CreateParkingAssignmentDto>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ParkingAssignmentDto { Id = 11, CarId = 4 });

        var controller = new ParkingAssignmentsController(_assignmentService.Object);
        var response = await controller.Assign(new CreateParkingAssignmentDto { CarId = 4 }, CancellationToken.None);

        var created = Assert.IsType<CreatedAtActionResult>(response.Result);
        var envelope = Assert.IsType<ApiResponse<ParkingAssignmentDto>>(created.Value);
        Assert.Equal(11, envelope.Data!.Id);
    }

    [Fact]
    public async Task Release_ReturnsReleasedAssignment()
    {
        _assignmentService
            .Setup(s => s.ReleaseAsync(11, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new ParkingAssignmentDto { Id = 11 });

        var controller = new ParkingAssignmentsController(_assignmentService.Object);
        var response = await controller.Release(11, CancellationToken.None);

        Assert.IsType<OkObjectResult>(response.Result);
        _assignmentService.Verify(s => s.ReleaseAsync(11, It.IsAny<CancellationToken>()), Times.Once);
    }
}
