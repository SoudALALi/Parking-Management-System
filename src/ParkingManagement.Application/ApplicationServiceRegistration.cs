using System.Reflection;
using FluentValidation;
using Microsoft.Extensions.DependencyInjection;
using ParkingManagement.Application.Interfaces.Services;
using ParkingManagement.Application.Services;

namespace ParkingManagement.Application;

/// <summary>
/// Registers all Application-layer services, validators and mapping profiles.
/// </summary>
public static class ApplicationServiceRegistration
{
    public static IServiceCollection AddApplicationServices(this IServiceCollection services)
    {
        var assembly = Assembly.GetExecutingAssembly();

        services.AddAutoMapper(_ => { }, assembly);
        services.AddValidatorsFromAssembly(assembly);

        services.AddScoped<ICompanyService, CompanyService>();
        services.AddScoped<IEmployeeService, EmployeeService>();
        services.AddScoped<ICarService, CarService>();
        services.AddScoped<IParkingPlaceService, ParkingPlaceService>();
        services.AddScoped<IParkingSpotService, ParkingSpotService>();
        services.AddScoped<IParkingAssignmentService, ParkingAssignmentService>();
        services.AddScoped<IMonthlyPaymentService, MonthlyPaymentService>();
        services.AddScoped<IDashboardService, DashboardService>();
        services.AddScoped<IReportService, ReportService>();

        return services;
    }
}
