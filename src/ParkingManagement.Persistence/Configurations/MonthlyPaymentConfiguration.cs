using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Persistence.Configurations;

public class MonthlyPaymentConfiguration : IEntityTypeConfiguration<MonthlyPayment>
{
    public void Configure(EntityTypeBuilder<MonthlyPayment> builder)
    {
        builder.ToTable("MonthlyPayments");

        builder.Property(p => p.Amount)
            .HasPrecision(18, 2);

        // A car is billed exactly once per month.
        builder.HasIndex(p => new { p.CarId, p.Month })
            .IsUnique();

        builder.HasOne(p => p.Car)
            .WithMany(c => c.MonthlyPayments)
            .HasForeignKey(p => p.CarId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(p => p.Status);
    }
}
