using FluentValidation;
using ParkingManagement.Application.DTOs.Parking;

namespace ParkingManagement.Application.Validators;

public class CreateParkingPlaceDtoValidator : AbstractValidator<CreateParkingPlaceDto>
{
    public CreateParkingPlaceDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Parking place name is required.")
            .MaximumLength(100);

        RuleFor(x => x.Capacity)
            .InclusiveBetween(1, 1000).WithMessage("Capacity must be between 1 and 1000.");
    }
}

public class UpdateParkingPlaceDtoValidator : AbstractValidator<UpdateParkingPlaceDto>
{
    public UpdateParkingPlaceDtoValidator()
    {
        RuleFor(x => x.Name)
            .NotEmpty().WithMessage("Parking place name is required.")
            .MaximumLength(100);

        RuleFor(x => x.Capacity)
            .InclusiveBetween(1, 1000).WithMessage("Capacity must be between 1 and 1000.");
    }
}

public class CreateParkingSpotDtoValidator : AbstractValidator<CreateParkingSpotDto>
{
    public CreateParkingSpotDtoValidator()
    {
        RuleFor(x => x.ParkingPlaceId)
            .GreaterThan(0).WithMessage("A valid parking place is required.");

        RuleFor(x => x.SpotNumber)
            .GreaterThan(0).WithMessage("Spot number must be greater than zero.");
    }
}

public class UpdateParkingSpotDtoValidator : AbstractValidator<UpdateParkingSpotDto>
{
    public UpdateParkingSpotDtoValidator()
    {
        RuleFor(x => x.SpotNumber)
            .GreaterThan(0).WithMessage("Spot number must be greater than zero.");
    }
}

public class CreateParkingAssignmentDtoValidator : AbstractValidator<CreateParkingAssignmentDto>
{
    public CreateParkingAssignmentDtoValidator()
    {
        RuleFor(x => x.CarId)
            .GreaterThan(0).WithMessage("A valid car is required.");

        RuleFor(x => x.ParkingSpotId)
            .GreaterThan(0).When(x => x.ParkingSpotId.HasValue)
            .WithMessage("Parking spot id must be greater than zero when provided.");
    }
}
