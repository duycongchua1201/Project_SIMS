using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Data.Configurations;

public class EnrollmentConfiguration : IEntityTypeConfiguration<Enrollment>
{
    public void Configure(EntityTypeBuilder<Enrollment> b)
    {
        b.ToTable("Enrollments");
        b.HasKey(x => x.Id);

        b.HasOne(x => x.Student)
         .WithMany(s => s.Enrollments)
         .HasForeignKey(x => x.StudentId)
         .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.ClassSection)
         .WithMany(c => c.Enrollments)
         .HasForeignKey(x => x.ClassSectionId)
         .OnDelete(DeleteBehavior.Restrict);

        // A student can enroll in a class section only once.
        b.HasIndex(x => new { x.StudentId, x.ClassSectionId }).IsUnique();
    }
}
