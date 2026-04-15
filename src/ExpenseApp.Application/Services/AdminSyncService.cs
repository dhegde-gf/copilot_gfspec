using ExpenseApp.Application.DTOs;
using ExpenseApp.Application.Interfaces;
using ExpenseApp.Domain.Entities;
using ExpenseApp.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace ExpenseApp.Application.Services;

/// <summary>Application service for admin-initiated D365 re-sync operations.</summary>
public sealed class AdminSyncService
{
    private readonly IExpenseRepository _expenseRepository;
    private readonly IApprovalLogRepository _logRepository;
    private readonly ID365ExpenseClient _d365Client;
    private readonly ILogger<AdminSyncService> _logger;

    public AdminSyncService(
        IExpenseRepository expenseRepository,
        IApprovalLogRepository logRepository,
        ID365ExpenseClient d365Client,
        ILogger<AdminSyncService> logger)
    {
        _expenseRepository = expenseRepository;
        _logRepository = logRepository;
        _d365Client = d365Client;
        _logger = logger;
    }

    /// <summary>Returns all expenses with <see cref="ExpenseSyncStatus.D365SyncFailed"/> status.</summary>
    public async Task<IReadOnlyList<ExpenseResponse>> GetFailedAsync(CancellationToken cancellationToken = default)
    {
        var failed = await _expenseRepository.GetByStatusAsync(ExpenseSyncStatus.D365SyncFailed, cancellationToken);
        return failed.Select(MapToResponse).ToList();
    }

    /// <summary>Retries D365 sync for a single expense and writes an audit log entry.</summary>
    public async Task RetrySyncAsync(Guid expenseId, string adminOid, CancellationToken cancellationToken = default)
    {
        var expense = await _expenseRepository.GetByIdAsync(expenseId, cancellationToken)
            ?? throw new KeyNotFoundException($"Expense {expenseId} not found.");

        if (expense.SyncStatus != ExpenseSyncStatus.D365SyncFailed)
            throw new InvalidOperationException("Only D365SyncFailed expenses can be manually re-synced.");

        var now = DateTimeOffset.UtcNow;
        ApprovalOutcome outcome;

        try
        {
            var request = new D365ExpenseRequest
            {
                EmployeeNumber = expense.EmployeeNumber,
                CategoryCode = expense.ExpenseType,
                Amount = expense.Amount,
                CurrencyCode = expense.CurrencyCode,
                Date = expense.Date,
                Description = expense.Description,
                IdempotencyKey = expense.IdempotencyKey
            };

            var recordId = await _d365Client.CreateExpenseAsync(request, cancellationToken);
            expense.D365RecordId = recordId;
            expense.SyncStatus = ExpenseSyncStatus.D365Synced;
            expense.FailureReason = null;
            expense.LastD365AttemptAt = now;
            expense.UpdatedAt = now;
            await _expenseRepository.UpdateAsync(expense, cancellationToken);
            outcome = ApprovalOutcome.Success;
            _logger.LogInformation("Admin re-sync succeeded for expense {ExpenseId}.", expenseId);
        }
        catch (Exception ex)
        {
            expense.FailureReason = ex.Message;
            expense.LastD365AttemptAt = now;
            expense.UpdatedAt = now;
            await _expenseRepository.UpdateAsync(expense, cancellationToken);
            outcome = ApprovalOutcome.Denied;
            _logger.LogError(ex, "Admin re-sync failed for expense {ExpenseId}.", expenseId);
        }

        await _logRepository.AddAsync(new ApprovalLog
        {
            Id = Guid.NewGuid(),
            ExpenseId = expenseId,
            ApproverIdentity = adminOid,
            ApproverRole = "Expense.Admin",
            Action = ApprovalAction.AdminSyncRetried,
            Timestamp = now,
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
