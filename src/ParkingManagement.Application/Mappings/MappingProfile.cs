using AutoMapper;
using ParkingManagement.Application.DTOs.Cars;
using ParkingManagement.Application.DTOs.Companies;
using ParkingManagement.Application.DTOs.Employees;
using ParkingManagement.Application.DTOs.Parking;
using ParkingManagement.Application.DTOs.Payments;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Domain.Enums;

namespace ParkingManagement.Application.Mappings;

/// <summary>
/// AutoMapper configuration for entity ↔ DTO conversions. Member expressions are
/// kept EF-translatable so the same maps work with ProjectTo on IQueryable.
/// </summary>
public class MappingProfile : Profile
{
    public MappingProfile()
    {
        // Companies
        CreateMap<Company, CompanyDto>()
            .ForMember(d => d.EmployeeCount, o => o.MapFrom(s => s.Employees.Count))
            .ForMember(d => d.CarCount, o => o.MapFrom(s => s.Cars.Count));
        CreateMap<CreateCompanyDto, Company>();
        CreateMap<UpdateCompanyDto, Company>();

        // Employees
        CreateMap<Employee, EmployeeDto>()
            .ForMember(d => d.CompanyName, o => o.MapFrom(s => s.Company.Name))
            .ForMember(d => d.CarPlateNumber, o => o.MapFrom(s => s.Car != null ? s.Car.PlateNumber : null));
        CreateMap<CreateEmployeeDto, Employee>();
        CreateMap<UpdateEmployeeDto, Employee>();

        // Cars
        CreateMap<Car, CarDto>()
            .ForMember(d => d.CompanyName, o => o.MapFrom(s => s.Company.Name))
            .ForMember(d => d.EmployeeName, o => o.MapFrom(s => s.Employee.FullName))
            .ForMember(d => d.IsCurrentlyParked,
                o => o.MapFrom(s => s.ParkingAssignments.Any(a => a.Status == ParkingStatus.Active)));
        CreateMap<CreateCarDto, Car>();
        CreateMap<UpdateCarDto, Car>();

        // Parking places
        CreateMap<ParkingPlace, ParkingPlaceDto>()
            .ForMember(d => d.TotalSpots, o => o.MapFrom(s => s.ParkingSpots.Count))
            .ForMember(d => d.OccupiedSpots, o => o.MapFrom(s => s.ParkingSpots.Count(x => x.IsOccupied)))
            .ForMember(d => d.AvailableSpots, o => o.MapFrom(s => s.ParkingSpots.Count(x => !x.IsOccupied)));
        CreateMap<CreateParkingPlaceDto, ParkingPlace>();
        CreateMap<UpdateParkingPlaceDto, ParkingPlace>();

        // Parking spots
        CreateMap<ParkingSpot, ParkingSpotDto>()
            .ForMember(d => d.ParkingPlaceName, o => o.MapFrom(s => s.ParkingPlace.Name))
            .ForMember(d => d.OccupiedByPlateNumber, o => o.MapFrom(s => s.ParkingAssignments
                .Where(a => a.Status == ParkingStatus.Active)
                .Select(a => a.Car.PlateNumber)
                .FirstOrDefault()));
        CreateMap<CreateParkingSpotDto, ParkingSpot>();

        // Parking assignments
        CreateMap<ParkingAssignment, ParkingAssignmentDto>()
            .ForMember(d => d.CarPlateNumber, o => o.MapFrom(s => s.Car.PlateNumber))
            .ForMember(d => d.SpotNumber, o => o.MapFrom(s => s.ParkingSpot.SpotNumber))
            .ForMember(d => d.ParkingPlaceName, o => o.MapFrom(s => s.ParkingSpot.ParkingPlace.Name));

        // Monthly payments
        CreateMap<MonthlyPayment, MonthlyPaymentDto>()
            .ForMember(d => d.CompanyName, o => o.MapFrom(s => s.Company.Name))
            .ForMember(d => d.CarPlateNumber, o => o.MapFrom(s => s.Car.PlateNumber));
    }
}
