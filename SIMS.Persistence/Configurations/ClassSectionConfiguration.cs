using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Data.Configurations;

public class ClassSectionConfiguration : IEntityTypeConfiguration<ClassSection>
{
    public void Configure(EntityTypeBuilder<ClassSection> b)
    {
        b.ToTable("ClassSections");
        b.HasKey(x => x.Id);
        b.Property(x => x.Semester).IsRequired().HasMaxLength(20);
        b.Property(x => x.Schedule).HasMaxLength(100);

        b.HasOne(x => x.Course)
         .WithMany(c => c.ClassSections)
         .HasForeignKey(x => x.CourseId)
         .OnDelete(DeleteBehavior.Restrict);

        b.HasOne(x => x.Faculty)
         .WithMany(f => f.ClassSections)
         .HasForeignKey(x => x.FacultyId)
         .OnDelete(DeleteBehavior.Restrict);
    }
}