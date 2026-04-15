using ExpenseApp.Application.Interfaces;
using ExpenseApp.Application.Services;
using ExpenseApp.Domain.Entities;
using ExpenseApp.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;
using NSubstitute.ExceptionExtensions;

namespace ExpenseApp.UnitTests.Services;

public sealed class AdminSyncServiceTests
{
    private readonly IExpenseRepository _expenseRepo = Substitute.For<IExpenseRepository>();
    private readonly IApprovalLogRepository _logRepo = Substitute.For<IApprovalLogRepository>();
    private readonly ID365ExpenseClient _d365Client = Substitute.For<ID365ExpenseClient>();
    private readonly AdminSyncService _sut;

    public AdminSyncServiceTests()
    {
        _sut = new AdminSyncService(_expenseRepo, _logRepo, _d365Client, NullLogger<AdminSyncService>.Instance);
    }

    [Fact]
    public async Task RetrySyncAsync_Success_UpdatesStatusToD365Synced()
    {
        var expense = MakeFailedExpense();
        _expenseRepo.GetByIdAsync(expense.Id).Returns(expense);
        _d365Client.CreateExpenseAsync(Arg.Any<Application.DTOs.D365ExpenseRequest>()).Returns("D365-RETRY");

        await _sut.RetrySyncAsync(expense.Id, "admin-oid");

        expense.SyncStatus.Should().Be(ExpenseSyncStatus.D365Synced);
        expense.D365RecordId.Should().Be("D365-RETRY");
        await _logRepo.Received(1).AddAsync(Arg.Is<ApprovalLog>(l => l.Action == ApprovalAction.AdminSyncRetried
            && l.Outcome == ApprovalOutcome.Success));
    }

    [Fact]
    public async Task RetrySyncAsync_D365Fails_LeavesStatusD365SyncFailed()
    {
        var expense = MakeFailedExpense();
        _expenseRepo.GetByIdAsync(expense.Id).Returns(expense);
        _d365Client.CreateExpenseAsync(Arg.Any<Application.DTOs.D365ExpenseRequest>())
            .ThrowsAsync(new HttpRequestException("timeout"));

        await _sut.RetrySyncAsync(expense.Id, "admin-oid");

        expense.SyncStatus.Should().Be(ExpenseSyncStatus.D365SyncFailed);
        await _logRepo.Received(1).AddAsync(Arg.Is<ApprovalLog>(l => l.Outcome == ApprovalOutcome.Denied));
    }

    [Fact]
    public async Task RetrySyncAsync_NotD365SyncFailed_ThrowsInvalidOperationException()
    {
        var expense = MakeFailedExpense();
        expense.SyncStatus = ExpenseSyncStatus.D365Synced;
        _expenseRepo.GetByIdAsync(expense.Id).Returns(expense);

        await _sut.Invoking(s => s.RetrySyncAsync(expense.Id, "admin-oid"))
            .Should().ThrowAsync<InvalidOperationException>();
    }

    private static Expense MakeFailedExpense() => new Expense
    {
        Id = Guid.NewGuid(),
        EmployeeNumber = "EMP001",
        ExpenseType = "TRAVEL",
        Amount = 50m,
        CurrencyCode = "USD",
        Date = DateOnly.FromDateTime(DateTime.Today),
        IdempotencyKey = Guid.NewGuid(),
        CreatedByUserOid = "oid-1",
        CreatedAt = DateTimeOffset.UtcNow,
        UpdatedAt = DateTimeOffset.UtcNow,
        SyncStatus = ExpenseSyncStatus.D365SyncFailed,
        FailureReason = "Previous timeout"
    };
}
