using ExpenseApp.Domain.Entities;
using ExpenseApp.Domain.Enums;
using ExpenseApp.Infrastructure.Persistence;
using ExpenseApp.Infrastructure.Persistence.Repositories;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace ExpenseApp.IntegrationTests.Repositories;

public sealed class ApprovalLogRepositoryTests : IDisposable
{
    private readonly AppDbContext _context;
    private readonly ApprovalLogRepository _sut;

    public ApprovalLogRepositoryTests()
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseSqlite("DataSource=:memory:")
            .Options;
        _context = new AppDbContext(options);
        _context.Database.OpenConnection();
        _context.Database.EnsureCreated();
        _sut = new ApprovalLogRepository(_context);
    }

    [Fact]
    public async Task AddAsync_PersistsApprovalLog()
    {
        var expenseId = Guid.NewGuid();
        var log = MakeLog(expenseId);
        await _sut.AddAsync(log);

        var result = await _sut.GetByExpenseIdAsync(expenseId);
        result.Should().ContainSingle(l => l.Id == log.Id);
    }

    [Fact]
    public async Task GetByExpenseIdAsync_ReturnsOrderedByTimestamp()
    {
        var expenseId = Guid.NewGuid();
        var earlier = MakeLog(expenseId, DateTimeOffset.UtcNow.AddMinutes(-5));
        var later = MakeLog(expenseId, DateTimeOffset.UtcNow);
        await _sut.AddAsync(later);
        await _sut.AddAsync(earlier);

        var result = await _sut.GetByExpenseIdAsync(expenseId);

        result.Should().HaveCount(2);
        result[0].Timestamp.Should().BeBefore(result[1].Timestamp);
    }

    [Fact]
    public void Repository_DoesNotExposeUpdateOrDeleteMethods()
    {
        // The IApprovalLogRepository interface only has AddAsync and GetByExpenseIdAsync.
        // This test validates via Reflection that no mutation methods beyond AddAsync exist.
        var methods = typeof(ExpenseApp.Application.Interfaces.IApprovalLogRepository)
            .GetMethods()
            .Select(m => m.Name)
            .ToList();

        methods.Should().Contain("AddAsync");
        methods.Should().Contain("GetByExpenseIdAsync");
        methods.Should().NotContain("UpdateAsync");
        methods.Should().NotContain("DeleteAsync");
        methods.Should().NotContain("RemoveAsync");
    }

    private static ApprovalLog MakeLog(Guid expenseId, DateTimeOffset? timestamp = null) => new ApprovalLog
    {
        Id = Guid.NewGuid(),
        ExpenseId = expenseId,
        ApproverIdentity = "approver-oid",
        ApproverRole = "Expense.Approve",
        Action = ApprovalAction.Approved,
        Timestamp = timestamp ?? DateTimeOffset.UtcNow,
        Outcome = ApprovalOutcome.Success
    };

    public void Dispose()
    {
        _context.Database.CloseConnection();
        _context.Dispose();
    }
}
