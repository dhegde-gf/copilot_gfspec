namespace ExpenseApp.Domain.Enums;

/// <summary>Outcome of an approval or admin action.</summary>
public enum ApprovalOutcome
{
    /// <summary>The intended action completed successfully.</summary>
    Success,

    /// <summary>The action was denied (unauthorised attempt).</summary>
    Denied
}
