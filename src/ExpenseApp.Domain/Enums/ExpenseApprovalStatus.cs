namespace ExpenseApp.Domain.Enums;

/// <summary>Approval workflow status for an expense.</summary>
public enum ExpenseApprovalStatus
{
    /// <summary>Awaiting approver action.</summary>
    PendingApproval,

    /// <summary>Approved by an authorised approver.</summary>
    Approved,

    /// <summary>Rejected by an authorised approver.</summary>
    Rejected
}
