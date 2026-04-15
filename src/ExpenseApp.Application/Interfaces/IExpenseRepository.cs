using ExpenseApp.Domain.Entities;
using ExpenseApp.Domain.Enums;

namespace ExpenseApp.Application.Interfaces;

/// <summary>Repository contract for <see cref="Expense"/> persistence operations.</summary>
public interface IExpenseRepository
{
    Task<Expense?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Expense>> GetByEmployeeNumberAsync(string employeeNumber, CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Expense>> GetAllAsync(CancellationToken cancellationToken = default);
    Task<IReadOnlyList<Expense>> GetByStatusAsync(ExpenseSyncStatus status, CancellationToken cancellationToken = default);
    Task AddAsync(Expense expense, CancellationToken cancellationToken = default);
    Task UpdateAsync(Expense expense, CancellationToken cancellationToken = default);
    Task<bool> ExistsByIdempotencyKeyAsync(Guid idempotencyKey, CancellationToken cancellationToken = default);
}
