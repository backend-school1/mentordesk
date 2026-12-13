using MentorDesk.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace MentorDesk.Infrastructure.Configurations;

public class CardProgressConfiguration : IEntityTypeConfiguration<CardProgress>
{
    public void Configure(EntityTypeBuilder<CardProgress> builder)
    {
        builder.HasKey(p => p.Id);

        builder.HasIndex(p => new { p.StudentId, p.CardId })
            .IsUnique();
    }
}
