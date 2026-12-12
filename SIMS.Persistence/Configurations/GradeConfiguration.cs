using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Data.Configurations;

public class GradeConfiguration : IEntityTypeConfiguration<Grade>
{
    public void Configure(EntityTypeBuilder<Grade> b)
    {
        b.ToTable("Grades");
        b.HasKey(x => x.Id);

        // One-to-one relationship with Enrollment.
        b.HasOne(x => x.Enrollment)
         .WithOne(e => e.Grade)
         .HasForeignKey<Grade>(x => x.EnrollmentId)
         .OnDelete(DeleteBehavior.Cascade);
    }
}
