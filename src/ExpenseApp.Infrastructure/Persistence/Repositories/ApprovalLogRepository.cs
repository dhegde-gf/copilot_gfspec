using ExpenseApp.Application.Interfaces;
using ExpenseApp.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ExpenseApp.Infrastructure.Persistence.Repositories;

internal sealed class ApprovalLogRepository : IApprovalLogRepository
{
    private readonly AppDbContext _context;

    public ApprovalLogRepository(AppDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(ApprovalLog log, CancellationToken cancellationToken = default)
    {
        await _context.ApprovalLogs.AddAsync(log, cancellationToken);
        await _context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ApprovalLog>> GetByExpenseIdAsync(Guid expenseId, CancellationToken cancellationToken = default)
    {
        var results = await _context.ApprovalLogs
            .AsNoTracking()
            .Where(a => a.ExpenseId == expenseId)
            .ToListAsync(cancellationToken);
        return results.OrderBy(a => a.Timestamp).ToList();
    }
}
