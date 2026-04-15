using ExpenseApp.Domain.Enums;

namespace ExpenseApp.Application.DTOs;

/// <summary>Read model for a single approval audit log entry.</summary>
public sealed class ApprovalLogResponse
{
    public Guid Id { get; init; }
    public Guid ExpenseId { get; init; }
    public string ApproverIdentity { get; init; } = string.Empty;
    public string ApproverRole { get; init; } = string.Empty;
    public ApprovalAction Action { get; init; }
    public string? RejectionReason { get; init; }
    public DateTimeOffset Timestamp { get; init; }
    public ApprovalOutcome Outcome { get; init; }
}
