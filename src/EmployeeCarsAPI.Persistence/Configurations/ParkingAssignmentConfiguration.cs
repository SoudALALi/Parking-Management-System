using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using EmployeeCarsAPI.Domain.Entities;

namespace EmployeeCarsAPI.Persistence.Configurations;

public class ParkingAssignmentConfiguration : IEntityTypeConfiguration<ParkingAssignment>
{
    public void Configure(EntityTypeBuilder<ParkingAssignment> builder)
    {
        builder.ToTable("ParkingAssignments");

        builder.HasOne(a => a.Car)
            .WithMany(c => c.ParkingAssignments)
            .HasForeignKey(a => a.CarId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.HasIndex(a => a.Status);

        builder.HasIndex(a => a.AssignedDate);
    }
}
