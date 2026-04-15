using ExpenseApp.Domain.Entities;

namespace ExpenseApp.Application.Interfaces;

/// <summary>Append-only repository contract for <see cref="ApprovalLog"/> entries. No update or delete operations are permitted.</summary>
public interface IApprovalLogRepository
{
    Task AddAsync(ApprovalLog log, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<ApprovalLog>> GetByExpenseIdAsync(Guid expenseId, CancellationToken cancellationToken = default);
}
