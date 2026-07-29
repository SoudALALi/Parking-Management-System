using ParkingManagement.Application.DTOs.Auth;
using ParkingManagement.Application.DTOs.Cars;
using ParkingManagement.Application.DTOs.Companies;
using ParkingManagement.Application.DTOs.Employees;
using ParkingManagement.Application.DTOs.Parking;
using ParkingManagement.Application.DTOs.Payments;
using ParkingManagement.Application.Validators;
using ParkingManagement.Domain.Enums;
using Xunit;

namespace ParkingManagement.Tests.Validators;

public class ValidatorTests
{
    [Fact]
    public void CreateCompanyDtoValidator_ValidInput_Passes()
    {
        var validator = new CreateCompanyDtoValidator();
        var result = validator.Validate(new CreateCompanyDto
        {
            Name = "Acme",
            MonthlyFee = 20m,
            ContactEmail = "acme@example.com",
            ContactPhone = "+1-555-0101"
        });

        Assert.True(result.IsValid);
    }

    [Theory]
    [InlineData("", "acme@example.com", "+1-555-0101")] // missing name
    [InlineData("Acme", "not-an-email", "+1-555-0101")] // bad email
    [InlineData("Acme", "acme@example.com", "abc")] // bad phone
    public void CreateCompanyDtoValidator_InvalidInput_Fails(string name, string email, string phone)
    {
        var validator = new CreateCompanyDtoValidator();
        var result = validator.Validate(new CreateCompanyDto
        {
            Name = name,
            MonthlyFee = 20m,
            ContactEmail = email,
            ContactPhone = phone
        });

        Assert.False(result.IsValid);
    }

    [Fact]
    public void CreateCompanyDtoValidator_NonPositiveFee_Fails()
    {
        var validator = new CreateCompanyDtoValidator();
        var result = validator.Validate(new CreateCompanyDto
        {
            Name = "Acme",
            MonthlyFee = 0m,
            ContactEmail = "acme@example.com",
            ContactPhone = "+1-555-0101"
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateCompanyDto.MonthlyFee));
    }

    [Fact]
    public void CreateEmployeeDtoValidator_InvalidEmailAndCompany_Fails()
    {
        var validator = new CreateEmployeeDtoValidator();
        var result = validator.Validate(new CreateEmployeeDto
        {
            FullName = "Jane",
            Email = "bad-email",
            Phone = "+1-555-0202",
            Gender = Gender.Female,
            ShiftType = ShiftType.Morning,
            CompanyId = 0
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeDto.Email));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateEmployeeDto.CompanyId));
    }

    [Fact]
    public void CreateCarDtoValidator_InvalidYearAndMissingPlate_Fails()
    {
        var validator = new CreateCarDtoValidator();
        var result = validator.Validate(new CreateCarDto
        {
            PlateNumber = "",
            Manufacturer = "Toyota",
            Model = "Corolla",
            Year = 1900,
            Color = "White",
            CompanyId = 1,
            EmployeeId = 1
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateCarDto.PlateNumber));
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateCarDto.Year));
    }

    [Fact]
    public void RegisterRequestDtoValidator_WeakPassword_Fails()
    {
        var validator = new RegisterRequestDtoValidator();
        var result = validator.Validate(new RegisterRequestDto
        {
            UserName = "newuser",
            Email = "newuser@example.com",
            Password = "weak",
            FullName = "New User",
            Role = "CompanyUser",
            CompanyId = 1
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequestDto.Password));
    }

    [Fact]
    public void RegisterRequestDtoValidator_CompanyUserWithoutCompany_Fails()
    {
        var validator = new RegisterRequestDtoValidator();
        var result = validator.Validate(new RegisterRequestDto
        {
            UserName = "newuser",
            Email = "newuser@example.com",
            Password = "Password1!",
            FullName = "New User",
            Role = "CompanyUser",
            CompanyId = null
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequestDto.CompanyId));
    }

    [Fact]
    public void RegisterRequestDtoValidator_UnknownRole_Fails()
    {
        var validator = new RegisterRequestDtoValidator();
        var result = validator.Validate(new RegisterRequestDto
        {
            UserName = "newuser",
            Email = "newuser@example.com",
            Password = "Password1!",
            FullName = "New User",
            Role = "SuperAdmin"
        });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(RegisterRequestDto.Role));
    }

    [Fact]
    public void CreateMonthlyPaymentDtoValidator_InvalidMonth_Fails()
    {
        var validator = new CreateMonthlyPaymentDtoValidator();
        var result = validator.Validate(new CreateMonthlyPaymentDto { CarId = 1, Year = 2026, Month = 13 });

        Assert.False(result.IsValid);
        Assert.Contains(result.Errors, e => e.PropertyName == nameof(CreateMonthlyPaymentDto.Month));
    }

    [Fact]
    public void CreateParkingAssignmentDtoValidator_Works()
    {
        var validator = new CreateParkingAssignmentDtoValidator();

        Assert.True(validator.Validate(new CreateParkingAssignmentDto { CarId = 1 }).IsValid);
        Assert.True(validator.Validate(new CreateParkingAssignmentDto { CarId = 1, ParkingSpotId = 5 }).IsValid);
        Assert.False(validator.Validate(new CreateParkingAssignmentDto { CarId = 0 }).IsValid);
        Assert.False(validator.Validate(new CreateParkingAssignmentDto { CarId = 1, ParkingSpotId = 0 }).IsValid);
    }

    [Fact]
    public void LoginRequestDtoValidator_EmptyFields_Fail()
    {
        var validator = new LoginRequestDtoValidator();
        var result = validator.Validate(new LoginRequestDto { UserName = "", Password = "" });

        Assert.False(result.IsValid);
        Assert.Equal(2, result.Errors.Count);
    }
}
