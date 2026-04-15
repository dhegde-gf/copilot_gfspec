using ExpenseApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseApp.Infrastructure.Persistence.Configuration;

internal sealed class ExpenseTypeConfigConfiguration : IEntityTypeConfiguration<ExpenseTypeConfig>
{
    public void Configure(EntityTypeBuilder<ExpenseTypeConfig> builder)
    {
        builder.ToTable("ExpenseTypeConfigs");
        builder.HasKey(e => e.Code);

        builder.Property(e => e.Code)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(e => e.DisplayName)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(e => e.D365CategoryCode)
            .IsRequired()
            .HasMaxLength(50);
    }
}
