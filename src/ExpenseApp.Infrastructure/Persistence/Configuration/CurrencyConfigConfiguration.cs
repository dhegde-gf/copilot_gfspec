using ExpenseApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseApp.Infrastructure.Persistence.Configuration;

internal sealed class CurrencyConfigConfiguration : IEntityTypeConfiguration<CurrencyConfig>
{
    public void Configure(EntityTypeBuilder<CurrencyConfig> builder)
    {
        builder.ToTable("CurrencyConfigs");
        builder.HasKey(c => c.Code);

        builder.Property(c => c.Code)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(c => c.DisplayName)
            .IsRequired()
            .HasMaxLength(100);
    }
}
