namespace ExpenseApp.Domain.Enums;

/// <summary>D365 synchronisation lifecycle for an expense record.</summary>
public enum ExpenseSyncStatus
{
    /// <summary>Initial state. D365 call not yet attempted.</summary>
    NotSynced,

    /// <summary>D365 call failed; pending background retry.</summary>
    D365SyncPending,

    /// <summary>Successfully created in D365.</summary>
    D365Synced,

    /// <summary>All retries exhausted; requires admin intervention.</summary>
    D365SyncFailed
}
