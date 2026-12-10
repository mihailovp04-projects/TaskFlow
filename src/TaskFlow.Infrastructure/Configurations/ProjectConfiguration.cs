using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using TaskFlow.Domain.Entities;
using TaskFlow.Infrastructure.Identity;

namespace TaskFlow.Infrastructure.Configurations;

public class ProjectConfiguration : IEntityTypeConfiguration<Project>
{
    public void Configure(EntityTypeBuilder<Project> builder)
    {
        builder.ToTable("Projects");
        builder.HasKey(p => p.Id);

        builder.Property(p => p.Color)
    .HasMaxLength(Project.ColorMaxLength);


        builder.Property(p => p.Name)
            .IsRequired()
            .HasMaxLength(Project.NameMaxLength);

        builder.Property(p => p.Description)
            .HasMaxLength(Project.DescriptionMaxLength);

        builder.Property(p => p.OwnerId).HasMaxLength(450);

        builder.HasIndex(p => new { p.OwnerId, p.Name }).IsUnique();

        builder.HasOne<AppUser>()
            .WithMany()
            .HasForeignKey(p => p.OwnerId)
            .OnDelete(DeleteBehavior.Restrict);

        // Анонимные объекты: HasData задаёт значения столбцов и не вызывает конструктор Project
        builder.HasData(
            new { Id = 1, Name = "Inbox", Description = (string?)"Tasks without a category", CreatedAt = SeedConstants.SeedDate },
            new { Id = 2, Name = "TaskFlow", Description = (string?)"Course project", CreatedAt = SeedConstants.SeedDate });
    }
}
