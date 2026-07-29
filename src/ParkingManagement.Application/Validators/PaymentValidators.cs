using FluentValidation;
using ParkingManagement.Application.DTOs.Payments;

namespace ParkingManagement.Application.Validators;

public class CreateMonthlyPaymentDtoValidator : AbstractValidator<CreateMonthlyPaymentDto>
{
    public CreateMonthlyPaymentDtoValidator()
    {
        RuleFor(x => x.CarId)
            .GreaterThan(0).WithMessage("A valid car is required.");

        RuleFor(x => x.Year)
            .InclusiveBetween(2000, 2100).WithMessage("Year must be between 2000 and 2100.");

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12).WithMessage("Month must be between 1 and 12.");
    }
}

public class UpdateMonthlyPaymentDtoValidator : AbstractValidator<UpdateMonthlyPaymentDto>
{
    public UpdateMonthlyPaymentDtoValidator()
    {
        RuleFor(x => x.Status)
            .IsInEnum().WithMessage("Status must be Pending, Paid or Overdue.");
    }
}

public class GeneratePaymentsDtoValidator : AbstractValidator<GeneratePaymentsDto>
{
    public GeneratePaymentsDtoValidator()
    {
        RuleFor(x => x.Year)
            .InclusiveBetween(2000, 2100).WithMessage("Year must be between 2000 and 2100.");

        RuleFor(x => x.Month)
            .InclusiveBetween(1, 12).WithMessage("Month must be between 1 and 12.");
    }
}
