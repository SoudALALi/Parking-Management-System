using FluentValidation;
using ParkingManagement.Application.DTOs.Employees;

namespace ParkingManagement.Application.Validators;

public class CreateEmployeeDtoValidator : AbstractValidator<CreateEmployeeDto>
{
    public CreateEmployeeDtoValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(200);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Email must be a valid email address.")
            .MaximumLength(256);

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Phone is required.")
            .Matches(@"^\+?[0-9\s\-()]{7,20}$").WithMessage("Phone must be a valid phone number.");

        RuleFor(x => x.Gender)
            .IsInEnum().WithMessage("Gender must be Male or Female.");

        RuleFor(x => x.ShiftType)
            .IsInEnum().WithMessage("Shift type must be Morning or Night.");

        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("A valid company is required.");
    }
}

public class UpdateEmployeeDtoValidator : AbstractValidator<UpdateEmployeeDto>
{
    public UpdateEmployeeDtoValidator()
    {
        RuleFor(x => x.FullName)
            .NotEmpty().WithMessage("Full name is required.")
            .MaximumLength(200);

        RuleFor(x => x.Email)
            .NotEmpty().WithMessage("Email is required.")
            .EmailAddress().WithMessage("Email must be a valid email address.")
            .MaximumLength(256);

        RuleFor(x => x.Phone)
            .NotEmpty().WithMessage("Phone is required.")
            .Matches(@"^\+?[0-9\s\-()]{7,20}$").WithMessage("Phone must be a valid phone number.");

        RuleFor(x => x.Gender)
            .IsInEnum().WithMessage("Gender must be Male or Female.");

        RuleFor(x => x.ShiftType)
            .IsInEnum().WithMessage("Shift type must be Morning or Night.");

        RuleFor(x => x.CompanyId)
            .GreaterThan(0).WithMessage("A valid company is required.");
    }
}
