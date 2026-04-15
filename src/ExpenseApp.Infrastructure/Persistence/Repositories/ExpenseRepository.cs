using ExpenseApp.Application.Interfaces;
using ExpenseApp.Domain.Entities;
using ExpenseApp.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ExpenseApp.Infrastructure.Persistence.Repositories;

internal sealed class ExpenseRepository : IExpenseRepository
{
    private readonly AppDbContext _context;

    public ExpenseRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task<Expense?> GetByIdAsync(Guid id, CancellationToken cancellationToken = default)
        => await _context.Expenses
            .AsNoTracking()
            .FirstOrDefaultAsync(e => e.Id == id, cancellationToken);

    public async Task<IReadOnlyList<Expense>> GetByEmployeeNumberAsync(string employeeNumber, CancellationToken cancellationToken = default)
    {
        var results = await _context.Expenses
            .AsNoTracking()
            .Where(e => e.EmployeeNumber == employeeNumber)
            .ToListAsync(cancellationToken);
        return results.OrderByDescending(e => e.CreatedAt).ToList();
    }

    public async Task<IReadOnlyList<Expense>> GetAllAsync(CancellationToken cancellationToken = default)
    {
        var results = await _context.Expenses
            .AsNoTracking()
            .ToListAsync(cancellationToken);
        return results.OrderByDescending(e => e.CreatedAt).ToList();
    }

    public async Task AddAsync(Expense expense, CancellationToken cancellationToken = default)
    {
        await _context.Expenses.AddAsync(expense, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task UpdateAsync(Expense expense, CancellationToken cancellationToken = default)
    {
        _context.Expenses.Update(expense);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> ExistsByIdempotencyKeyAsync(Guid idempotencyKey, CancellationToken cancellationToken = default)
        => await _context.Expenses.AnyAsync(e => e.IdempotencyKey == idempotencyKey, cancellationToken);

    public async Task<IReadOnlyList<Expense>> GetByStatusAsync(ExpenseSyncStatus status, CancellationToken cancellationToken = default)
        => await _context.Expenses
            .Where(e => e.SyncStatus == status)
            .OrderBy(e => e.CreatedAt)
            .ToListAsync(cancellationToken);
}
