using ExpenseApp.Application.Interfaces;
using ExpenseApp.Application.Services;
using ExpenseApp.Domain.Entities;
using ExpenseApp.Domain.Enums;
using FluentAssertions;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace ExpenseApp.UnitTests.Services;

public sealed class ApprovalServiceTests
{
    private readonly IExpenseRepository _expenseRepo = Substitute.For<IExpenseRepository>();
    private readonly IApprovalLogRepository _logRepo = Substitute.For<IApprovalLogRepository>();
    private readonly ApprovalService _sut;

    public ApprovalServiceTests()
    {
        _sut = new ApprovalService(_expenseRepo, _logRepo, NullLogger<ApprovalService>.Instance);
    }

    [Fact]
    public async Task ApproveAsync_UpdatesStatusAndWritesAuditLog()
    {
        var expense = MakePendingExpense();
        _expenseRepo.GetByIdAsync(expense.Id).Returns(expense);

        await _sut.ApproveAsync(expense.Id, "approver-oid", "Expense.Approve");

        expense.ApprovalStatus.Should().Be(ExpenseApprovalStatus.Approved);
        await _logRepo.Received(1).AddAsync(Arg.Is<ApprovalLog>(l =>
            l.Action == ApprovalAction.Approved && l.Outcome == ApprovalOutcome.Success));
    }

    [Fact]
    public async Task RejectAsync_SetsRejectedAndWritesAuditLogWithReason()
    {
        var expense = MakePendingExpense();
        _expenseRepo.GetByIdAsync(expense.Id).Returns(expense);

        await _sut.RejectAsync(expense.Id, "approver-oid", "Expense.Approve", "Insufficient documentation");

        expense.ApprovalStatus.Should().Be(ExpenseApprovalStatus.Rejected);
        await _logRepo.Received(1).AddAsync(Arg.Is<ApprovalLog>(l =>
            l.Action == ApprovalAction.Rejected && l.RejectionReason == "Insufficient documentation"));
    }

    [Fact]
    public async Task WriteAuditLogAsync_DeniedAttempt_WritesCorrectOutcome()
    {
        await _sut.WriteAuditLogAsync(Guid.NewGuid(), "bad-actor", "none",
            ApprovalAction.Denied, null, ApprovalOutcome.Denied);

        await _logRepo.Received(1).AddAsync(Arg.Is<ApprovalLog>(l =>
            l.Action == ApprovalAction.Denied && l.Outcome == ApprovalOutcome.Denied));
    }

    private static Expense MakePendingExpense() => new Expense
    {
        Id = Guid.NewGuid(),
        EmployeeNumber = "EMP002",
        ExpenseType = "MEALS",
        Amount = 45m,
        CurrencyCode = "GBP",
        Date = DateOnly.FromDateTime(DateTime.Today),
        IdempotencyKey = Guid.NewGuid(),
        CreatedByUserOid = "oid-2",
        CreatedAt = DateTimeOffset.UtcNow,
        UpdatedAt = DateTimeOffset.UtcNow
    };
}
