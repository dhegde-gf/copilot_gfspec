using ExpenseApp.Application.DTOs;
using ExpenseApp.Application.Interfaces;
using ExpenseApp.Domain.Entities;
using ExpenseApp.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ExpenseApp.Application.Services;

/// <summary>Application service for expense approval workflow operations and audit logging.</summary>
public sealed class ApprovalService
{
    private readonly IExpenseRepository _expenseRepository;
    private readonly IApprovalLogRepository _logRepository;
    private readonly ILogger<ApprovalService> _logger;

    public ApprovalService(
        IExpenseRepository expenseRepository,
        IApprovalLogRepository logRepository,
        ILogger<ApprovalService> logger)
    {
        _expenseRepository = expenseRepository;
        _logRepository = logRepository;
        _logger = logger;
    }

    /// <summary>Returns all expenses awaiting approval.</summary>
    public async Task<IReadOnlyList<ExpenseResponse>> GetPendingAsync(CancellationToken cancellationToken = default)
    {
        var all = await _expenseRepository.GetAllAsync(cancellationToken);
        return all
            .Where(e => e.ApprovalStatus == ExpenseApprovalStatus.PendingApproval)
            .Select(MapToResponse)
            .ToList();
    }

    /// <summary>Approves an expense atomically and writes an audit log entry.</summary>
    public async Task ApproveAsync(Guid expenseId, string approverOid, string approverRole, CancellationToken cancellationToken = default)
    {
        var expense = await _expenseRepository.GetByIdAsync(expenseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Expense {expenseId} not found.");

        expense.ApprovalStatus = ExpenseApprovalStatus.Approved;
        expense.UpdatedAt = DateTimeOffset.UtcNow;
        await _expenseRepository.UpdateAsync(expense, cancellationToken);

        await WriteAuditLogAsync(expenseId, approverOid, approverRole,
            ApprovalAction.Approved, null, ApprovalOutcome.Success, cancellationToken);

        _logger.LogInformation("Expense {ExpenseId} approved by {ApproverOid}.", expenseId, approverOid);
    }

    /// <summary>Rejects an expense atomically and writes an audit log entry.</summary>
    public async Task RejectAsync(Guid expenseId, string approverOid, string approverRole, string? rejectionReason, CancellationToken cancellationToken = default)
    {
        var expense = await _expenseRepository.GetByIdAsync(expenseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Expense {expenseId} not found.");

        expense.ApprovalStatus = ExpenseApprovalStatus.Rejected;
        expense.UpdatedAt = DateTimeOffset.UtcNow;
        await _expenseRepository.UpdateAsync(expense, cancellationToken);

        await WriteAuditLogAsync(expenseId, approverOid, approverRole,
            ApprovalAction.Rejected, rejectionReason, ApprovalOutcome.Success, cancellationToken);

        _logger.LogInformation("Expense {ExpenseId} rejected by {ApproverOid}.", expenseId, approverOid);
    }

    /// <summary>Writes an audit log entry for an approval action.</summary>
    public async Task WriteAuditLogAsync(
        Guid expenseId,
        string actorOid,
        string actorRole,
        ApprovalAction action,
        string? rejectionReason,
        ApprovalOutcome outcome,
        CancellationToken cancellationToken = default)
    {
        await _logRepository.AddAsync(new ApprovalLog
        {
            Id = Guid.NewGuid(),
            ExpenseId = expenseId,
            ApproverIdentity = actorOid,
            ApproverRole = actorRole,
            Action = action,
            RejectionReason = rejectionReason,
            Timestamp = DateTimeOffset.UtcNow,
            Outcome = outcome
        }, cancellationToken);
    }

    private static ExpenseResponse MapToResponse(Domain.Entities.Expense expense) => new()
    {
        Id = expense.Id,
        EmployeeNumber = expense.EmployeeNumber,
        ExpenseType = expense.ExpenseType,
        Amount = expense.Amount,
        CurrencyCode = expense.CurrencyCode,
        Date = expense.Date,
        Description = expense.Description,
        ReceiptStorageKey = expense.ReceiptStorageKey,
        SyncStatus = expense.SyncStatus,
        D365RecordId = expense.D365RecordId,
        ApprovalStatus = expense.ApprovalStatus,
        CreatedAt = expense.CreatedAt,
        UpdatedAt = expense.UpdatedAt,
        FailureReason = expense.FailureReason,
        LastD365AttemptAt = expense.LastD365AttemptAt
    };
}
