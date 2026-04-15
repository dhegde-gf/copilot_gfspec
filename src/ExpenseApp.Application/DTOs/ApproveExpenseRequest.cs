using ExpenseApp.Domain.Enums;

namespace ExpenseApp.Application.DTOs;

/// <summary>Payload for approver/admin to take an action on an expense.</summary>
public sealed class ApproveExpenseRequest
{
    public ApprovalAction Action { get; init; }

    /// <summary>Required when <see cref="Action"/> is <see cref="ApprovalAction.Rejected"/>.</summary>
    public string? RejectionReason { get; init; }
}
