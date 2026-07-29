using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Persistence.Configurations;

public class CarConfiguration : IEntityTypeConfiguration<Car>
{
    public void Configure(EntityTypeBuilder<Car> builder)
    {
        builder.ToTable("Cars");

        builder.Property(c => c.PlateNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.HasIndex(c => c.PlateNumber)
            .IsUnique();

        builder.Property(c => c.Manufacturer)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.Model)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(c => c.Color)
            .IsRequired()
            .HasMaxLength(50);

        // One-to-one: each car belongs to exactly one employee and an employee
        // can have at most one car (unique FK).
        builder.HasOne(c => c.Employee)
            .WithOne(e => e.Car)
            .HasForeignKey<Car>(c => c.EmployeeId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(c => c.EmployeeId)
            .IsUnique();
    }
}
