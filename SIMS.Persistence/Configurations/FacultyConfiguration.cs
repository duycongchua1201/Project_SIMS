using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Data.Configurations;

public class FacultyConfiguration : IEntityTypeConfiguration<Faculty>
{
    public void Configure(EntityTypeBuilder<Faculty> b)
    {
        b.ToTable("Faculties");
        b.HasKey(x => x.Id);
        b.Property(x => x.FacultyCode).IsRequired().HasMaxLength(20);
        b.HasIndex(x => x.FacultyCode).IsUnique();
        b.Property(x => x.FullName).IsRequired().HasMaxLength(150);
        b.Property(x => x.Department).IsRequired().HasMaxLength(100);
        b.Property(x => x.Email).IsRequired().HasMaxLength(150);
        b.Property(x => x.UserId).IsRequired().HasMaxLength(450);
        b.HasIndex(x => x.UserId);
    }
}