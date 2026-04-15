using ExpenseApp.Domain.Enums;

namespace ExpenseApp.Domain.Entities;

/// <summary>
/// Immutable audit record for an expense approval action.
/// Append-only: no UPDATE or DELETE is permitted at application or DB level.
/// </summary>
public sealed record ApprovalLog
{
    /// <summary>System-generated unique identifier.</summary>
    public Guid Id { get; init; }

    /// <summary>Reference to the expense being acted on.</summary>
    public Guid ExpenseId { get; init; }

    /// <summary>Entra ID Object ID of the acting user. Never a display name or email.</summary>
    public string ApproverIdentity { get; init; } = string.Empty;

    /// <summary>The Entra ID app role the actor held at action time.</summary>
    public string ApproverRole { get; init; } = string.Empty;

    /// <summary>Type of approval action taken.</summary>
    public ApprovalAction Action { get; init; }

    /// <summary>Optional rejection reason (max 500 characters). Present only for <see cref="ApprovalAction.Rejected"/>.</summary>
    public string? RejectionReason { get; init; }

    /// <summary>UTC timestamp set at insert time.</summary>
    public DateTimeOffset Timestamp { get; init; }

    /// <summary>Outcome of the action.</summary>
    public ApprovalOutcome Outcome { get; init; }
}
