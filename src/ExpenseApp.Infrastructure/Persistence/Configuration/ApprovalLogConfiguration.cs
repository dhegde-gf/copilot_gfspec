using ExpenseApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ExpenseApp.Infrastructure.Persistence.Configuration;

internal sealed class ApprovalLogConfiguration : IEntityTypeConfiguration<ApprovalLog>
{
    public void Configure(EntityTypeBuilder<ApprovalLog> builder)
    {
        builder.ToTable("ApprovalLogs");
        builder.HasKey(a => a.Id);

        builder.Property(a => a.ExpenseId)
            .IsRequired();

        builder.Property(a => a.ApproverIdentity)
            .IsRequired()
            .HasMaxLength(36);

        builder.Property(a => a.ApproverRole)
            .IsRequired()
            .HasMaxLength(100);

        builder.Property(a => a.Action)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.Property(a => a.RejectionReason)
            .HasMaxLength(500);

        builder.Property(a => a.Outcome)
            .IsRequired()
            .HasConversion<string>()
            .HasMaxLength(30);

        builder.HasIndex(a => a.ExpenseId)
            .HasDatabaseName("IX_ApprovalLogs_ExpenseId");
    }
}
