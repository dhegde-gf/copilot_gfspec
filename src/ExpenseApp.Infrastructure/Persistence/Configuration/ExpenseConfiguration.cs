using ExpenseApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseApp.Infrastructure.Persistence.Configuration;

internal sealed class ExpenseConfiguration : IEntityTypeConfiguration<Expense>
{
    public void Configure(EntityTypeBuilder<Expense> builder)
    {
        builder.ToTable("Expenses");
        builder.HasKey(e => e.Id);

        builder.Property(e => e.EmployeeNumber)
            .IsRequired()
            .HasMaxLength(20);

        builder.Property(e => e.ExpenseType)
            .IsRequired()
            .HasMaxLength(50);

        builder.Property(e => e.Amount)
            .IsRequired()
            .HasColumnType("decimal(18,2)");

        builder.Property(e => e.CurrencyCode)
            .IsRequired()
            .HasMaxLength(3);

        builder.Property(e => e.Date)
            .IsRequired()
            .HasColumnType("date");

        builder.Property(e => e.Description)
            .HasMaxLength(150);

        builder.Property(e => e.ReceiptStorageKey)
            .HasMaxLength(1024);

        builder.Property(e => e.SyncStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(e => e.D365RecordId)
            .HasMaxLength(100);

        builder.HasIndex(e => e.IdempotencyKey)
            .IsUnique()
            .HasDatabaseName("UX_Expenses_IdempotencyKey");

        builder.Property(e => e.ApprovalStatus)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(e => e.CreatedByUserOid)
            .IsRequired()
            .HasMaxLength(36);

        builder.Property(e => e.FailureReason)
            .HasMaxLength(2000);
    }
}
