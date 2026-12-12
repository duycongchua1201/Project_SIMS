using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SIMS.Domain.Entities;

namespace SIMS.Persistence.Data.Configurations;

public class StudentConfiguration : IEntityTypeConfiguration<Student>
{
    public void Configure(EntityTypeBuilder<Student> b)
    {
        b.ToTable("Students");
        b.HasKey(x => x.Id);
        b.Property(x => x.StudentCode).IsRequired().HasMaxLength(20);
        b.HasIndex(x => x.StudentCode).IsUnique();
        b.Property(x => x.FullName).IsRequired().HasMaxLength(150);
        b.Property(x => x.Gender).HasMaxLength(10);
        b.Property(x => x.PhoneNumber).HasMaxLength(20);
        b.Property(x => x.Address).HasMaxLength(250);
        b.Property(x => x.Email).IsRequired().HasMaxLength(150);
        b.Property(x => x.Major).IsRequired().HasMaxLength(100);
        b.Property(x => x.UserId).IsRequired().HasMaxLength(450);
        b.HasIndex(x => x.UserId);
    }
}