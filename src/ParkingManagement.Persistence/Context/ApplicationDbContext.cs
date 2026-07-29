using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using ParkingManagement.Domain.Common;
using ParkingManagement.Domain.Entities;
using ParkingManagement.Persistence.Identity;

namespace ParkingManagement.Persistence.Context;

public class ApplicationDbContext(DbContextOptions<ApplicationDbContext> options)
    : IdentityDbContext<ApplicationUser, ApplicationRole, string>(options)
{
    public DbSet<Company> Companies => Set<Company>();

    public DbSet<Employee> Employees => Set<Employee>();

    public DbSet<Car> Cars => Set<Car>();

    public DbSet<ParkingPlace> ParkingPlaces => Set<ParkingPlace>();

    public DbSet<ParkingSpot> ParkingSpots => Set<ParkingSpot>();

    public DbSet<ParkingAssignment> ParkingAssignments => Set<ParkingAssignment>();

    public DbSet<MonthlyPayment> MonthlyPayments => Set<MonthlyPayment>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.ApplyConfigurationsFromAssembly(typeof(ApplicationDbContext).Assembly);

        if (Database.IsSqlServer())
        {
            // Filtered unique indexes give database-level enforcement of the
            // "one active assignment per car / per spot" rules. They are applied
            // only on SQL Server because relational filtered indexes are not
            // supported by the in-memory test provider.
            builder.Entity<ParkingAssignment>()
                .HasIndex(a => a.CarId)
                .HasDatabaseName("IX_ParkingAssignments_ActiveCar")
                .IsUnique()
                .HasFilter("[Status] = 1");

            builder.Entity<ParkingAssignment>()
                .HasIndex(a => a.ParkingSpotId)
                .HasDatabaseName("IX_ParkingAssignments_ActiveSpot")
                .IsUnique()
                .HasFilter("[Status] = 1");
        }
    }

    public override Task<int> SaveChangesAsync(CancellationToken cancellationToken = default)
    {
        ApplyAuditTimestamps();
        return base.SaveChangesAsync(cancellationToken);
    }

    public override int SaveChanges()
    {
        ApplyAuditTimestamps();
        return base.SaveChanges();
    }

    private void ApplyAuditTimestamps()
    {
        var now = DateTime.UtcNow;

        foreach (var entry in ChangeTracker.Entries<BaseEntity>())
        {
            switch (entry.State)
            {
                case EntityState.Added:
                    if (entry.Entity.CreatedAt == default)
                    {
                        entry.Entity.CreatedAt = now;
                    }

                    break;
                case EntityState.Modified:
                    entry.Entity.UpdatedAt = now;
                    break;
            }
        }
    }
}
