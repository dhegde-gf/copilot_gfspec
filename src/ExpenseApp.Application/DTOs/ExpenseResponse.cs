using ExpenseApp.Domain.Enums;

namespace ExpenseApp.Application.DTOs;

/// <summary>Read model returned to the caller after expense creation or retrieval.</summary>
public sealed class ExpenseResponse
{
    public Guid Id { get; init; }
    public string EmployeeNumber { get; init; } = string.Empty;
    public string ExpenseType { get; init; } = string.Empty;
    public decimal Amount { get; init; }
    public string CurrencyCode { get; init; } = string.Empty;
    public DateOnly Date { get; init; }
    public string? Description { get; init; }
    public string? ReceiptStorageKey { get; init; }
    public ExpenseSyncStatus SyncStatus { get; init; }
    public string? D365RecordId { get; init; }
    public ExpenseApprovalStatus ApprovalStatus { get; init; }
    public DateTimeOffset CreatedAt { get; init; }
    public DateTimeOffset UpdatedAt { get; init; }
    public string? FailureReason { get; init; }
    public DateTimeOffset? LastD365AttemptAt { get; init; }
}
