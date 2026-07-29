using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Persistence.Configurations;

public class CompanyConfiguration : IEntityTypeConfiguration<Company>
{
    public void Configure(EntityTypeBuilder<Company> builder)
    {
        builder.ToTable("Companies");

        builder.Property(c => c.Name)
            .IsRequired()
            .HasMaxLength(200);

        builder.HasIndex(c => c.Name)
            .IsUnique();

        builder.Property(c => c.MonthlyFee)
            .HasPrecision(18, 2);

        builder.Property(c => c.ContactEmail)
            .IsRequired()
            .HasMaxLength(256);

        builder.Property(c => c.ContactPhone)
            .IsRequired()
            .HasMaxLength(30);

        builder.HasMany(c => c.Employees)
            .WithOne(e => e.Company)
            .HasForeignKey(e => e.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.Cars)
            .WithOne(car => car.Company)
            .HasForeignKey(car => car.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasMany(c => c.MonthlyPayments)
            .WithOne(p => p.Company)
            .HasForeignKey(p => p.CompanyId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
