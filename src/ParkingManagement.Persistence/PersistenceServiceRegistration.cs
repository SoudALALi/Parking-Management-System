using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using ParkingManagement.Application.Interfaces.Repositories;
using ParkingManagement.Persistence.Context;
using ParkingManagement.Persistence.Repositories;
using ParkingManagement.Persistence.Seed;

namespace ParkingManagement.Persistence;

/// <summary>
/// Registers the database context, repositories and the data seeder.
/// </summary>
public static class PersistenceServiceRegistration
{
    public static IServiceCollection AddPersistenceServices(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(
                configuration.GetConnectionString("DefaultConnection"),
                sql => sql.MigrationsAssembly(typeof(ApplicationDbContext).Assembly.FullName)));

        services.AddScoped<ICompanyRepository, CompanyRepository>();
        services.AddScoped<IEmployeeRepository, EmployeeRepository>();
        services.AddScoped<ICarRepository, CarRepository>();
        services.AddScoped<IParkingPlaceRepository, ParkingPlaceRepository>();
        services.AddScoped<IParkingSpotRepository, ParkingSpotRepository>();
        services.AddScoped<IParkingAssignmentRepository, ParkingAssignmentRepository>();
        services.AddScoped<IMonthlyPaymentRepository, MonthlyPaymentRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        services.AddScoped<DataSeeder>();

        return services;
    }
}
