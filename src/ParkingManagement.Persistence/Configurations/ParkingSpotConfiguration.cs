using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using ParkingManagement.Domain.Entities;

namespace ParkingManagement.Persistence.Configurations;

public class ParkingSpotConfiguration : IEntityTypeConfiguration<ParkingSpot>
{
    public void Configure(EntityTypeBuilder<ParkingSpot> builder)
    {
        builder.ToTable("ParkingSpots");

        builder.HasIndex(s => new { s.ParkingPlaceId, s.SpotNumber })
            .IsUnique();

        builder.HasMany(s => s.ParkingAssignments)
            .WithOne(a => a.ParkingSpot)
            .HasForeignKey(a => a.ParkingSpotId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}
