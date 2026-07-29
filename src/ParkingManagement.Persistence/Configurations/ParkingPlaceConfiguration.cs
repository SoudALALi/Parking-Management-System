using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Persistence.Configurations;

public class ParkingPlaceConfiguration : IEntityTypeConfiguration<ParkingPlace>
{
    public void Configure(EntityTypeBuilder<ParkingPlace> builder)
    {
        builder.ToTable("ParkingPlaces");

        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(100);

        builder.HasIndex(p => p.Name)
            .IsUnique();

        builder.Property(p => p.Capacity)
            .HasDefaultValue(50);

        builder.HasMany(p => p.ParkingSpots)
            .WithOne(s => s.ParkingPlace)
            .HasForeignKey(s => s.ParkingPlaceId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}
