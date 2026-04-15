using ExpenseApp.Domain.Enums;

namespace ExpenseApp.Domain.Entities;

/// <summary>Represents a single recorded expense submitted by an authenticated employee.</summary>
public sealed class Expense
{
    /// <summary>System-generated unique identifier.</summary>
    public Guid Id { get; init; }

    /// <summary>Alphanumeric employee number (max 20 chars). Pre-populated from Entra ID claim.</summary>
    public string EmployeeNumber { get; init; } = string.Empty;

    /// <summary>Expense type code. Maps to a D365 expense category via <see cref="ExpenseTypeConfig"/>.</summary>
    public string ExpenseType { get; init; } = string.Empty;

    /// <summary>Expense amount. Positive decimal, max 2 decimal places, max 9,999,999.99.</summary>
    public decimal Amount { get; init; }

    /// <summary>ISO 4217 currency code selected by the user.</summary>
    public string CurrencyCode { get; init; } = string.Empty;

    /// <summary>Calendar date of the expense.</summary>
    public DateOnly Date { get; init; }

    /// <summary>Optional free-text description (max 150 characters).</summary>
    public string? Description { get; init; }

    /// <summary>Azure Blob Storage path key for the uploaded receipt. Required when <see cref="Amount"/> exceeds the configured threshold.</summary>
    public string? ReceiptStorageKey { get; init; }

    /// <summary>D365 synchronisation lifecycle status.</summary>
    public ExpenseSyncStatus SyncStatus { get; set; } = ExpenseSyncStatus.NotSynced;

    /// <summary>D365 record ID populated on successful sync.</summary>
    public string? D365RecordId { get; set; }

    /// <summary>Client-generated idempotency key. Prevents duplicate D365 records on retry.</summary>
    public Guid IdempotencyKey { get; init; }

    /// <summary>Approval workflow status.</summary>
    public ExpenseApprovalStatus ApprovalStatus { get; set; } = ExpenseApprovalStatus.PendingApproval;

    /// <summary>Entra ID Object ID of the user who submitted the expense.</summary>
    public string CreatedByUserOid { get; init; } = string.Empty;

    /// <summary>UTC timestamp when the record was created.</summary>
    public DateTimeOffset CreatedAt { get; init; }

    /// <summary>UTC timestamp of the last modification.</summary>
    public DateTimeOffset UpdatedAt { get; set; }

    /// <summary>Describes the last D365 error response. Set when <see cref="SyncStatus"/> is <see cref="ExpenseSyncStatus.D365SyncFailed"/>.</summary>
    public string? FailureReason { get; set; }

    /// <summary>UTC timestamp of the most recent D365 sync attempt, success or failure.</summary>
    public DateTimeOffset? LastD365AttemptAt { get; set; }
}
