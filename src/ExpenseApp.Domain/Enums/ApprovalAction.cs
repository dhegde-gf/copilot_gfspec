namespace ExpenseApp.Domain.Enums;

/// <summary>Type of action recorded in an approval audit log entry.</summary>
public enum ApprovalAction
{
    /// <summary>Approver approved the expense.</summary>
    Approved,

    /// <summary>Approver rejected the expense.</summary>
    Rejected,

    /// <summary>Unauthorised user attempted to approve/reject; action denied.</summary>
    Denied,

    /// <summary>Admin triggered a manual D365 re-sync; recorded regardless of outcome.</summary>
    AdminSyncRetried
}
